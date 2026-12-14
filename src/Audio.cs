// SPDX-License-Identifier: AGPL-3.0-only
using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace TwinBeat;

enum Source { System, File, Click, Calibrate }

// IAudioClient2 extends the 12 methods of IAudioClient. Only used on the
// calibration input so voice processing won't cancel the speaker probes.
[ComImport, Guid("726778CD-F60A-4EDA-82DE-E47610CD78AA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IRawInput
{
    void Initialize(); void GetBufferSize(); void GetStreamLatency(); void GetCurrentPadding();
    void IsFormatSupported(); void GetMixFormat(); void GetDevicePeriod(); void Start();
    void Stop(); void Reset(); void SetEventHandle(); void GetService(); void IsOffloadCapable();
    [PreserveSig] int SetClientProperties(ref AudioClientProperties properties);
}

sealed class Port : IDisposable
{
    public readonly MMDevice Device;
    public readonly AudioClient Client;
    readonly AudioRenderClient? render;
    readonly AudioCaptureClient? capture;
    readonly Mixer mixer = new();
    public long Frames;
    public int Buffer => Client.BufferSize;
    public Port(MMDeviceEnumerator e, string id, bool input = false, bool loop = false)
    {
        Device = e.GetDevice(id);
        try
        {
            Client = Device.AudioClient;
            if (input && !loop)
            {
                var field = typeof(AudioClient).GetField("audioClientInterface", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (field?.GetValue(Client) is IRawInput raw)
                {
                    var properties = new AudioClientProperties { cbSize = (uint)Marshal.SizeOf<AudioClientProperties>(), Options = AudioClientStreamOptions.Raw };
                    raw.SetClientProperties(ref properties);
                }
            }
            var flags = AudioClientStreamFlags.AutoConvertPcm | AudioClientStreamFlags.SrcDefaultQuality;
            if (loop) flags |= AudioClientStreamFlags.Loopback;
            Client.Initialize(AudioClientShareMode.Shared, flags, 800000, 0,
                WaveFormat.CreateIeeeFloatWaveFormat(Timeline.Rate, 2), Guid.Empty);
            if (input) capture = Client.AudioCaptureClient;
            else render = Client.AudioRenderClient;
        }
        catch { Client?.Dispose(); Device.Dispose(); throw; }
    }
    public unsafe void Receive(Timeline? destination, float[]? mic = null)
    {
        for (int block = 0; block < 32 && capture!.GetNextPacketSize() > 0; block++)
        {
            var data = capture.GetBuffer(out int count, out var flags);
            try
            {
                bool silent = (flags & AudioClientBufferFlags.Silent) != 0;
                float* ptr = (float*)data;
                for (int i = 0; i < count; i++)
                {
                    float l = silent ? 0 : ptr[2 * i], r = silent ? 0 : ptr[2 * i + 1];
                    destination?.Put(l, r);
                    if (mic != null && Frames < mic.Length) mic[Frames] = (l + r) * .5f;
                    Frames++;
                }
            }
            finally { capture.ReleaseBuffer(count); }
        }
    }
    public unsafe float Send(Timeline? source = null, Mix? mix = null, float trim = 1, float correction = 1)
    {
        int queued = Client.CurrentPadding;
        int count = Buffer - queued;
        if (count <= 0) return -1;
        var data = render!.GetBuffer(count);
        float peak = 0;
        try
        {
            Span<float> output = new((void*)data, count * 2);
            if (source is not null) peak = mixer.Fill(source, output, queued, mix!, trim, correction);
            else output.Clear();
            Frames += count;
        }
        finally { render.ReleaseBuffer(count, AudioClientBufferFlags.None); }
        return peak;
    }
    public void Dispose()
    {
        try { Client.Stop(); } catch { }
        Client.Dispose(); Device.Dispose();
    }
}

sealed class Engine(string first, string second, Source mode, string input)
{
    public volatile Mix A = new(), B = new();
    public volatile float LevelA, LevelB;
    public volatile bool Auto, Normalize;
    public volatile float Master = -1, Group = 1, Correction;
    public float? Reference;
    public double? MeasuredDb;
    public static (float, float) Balance(double differenceDb)
    {
        float reduction = (float)Math.Pow(10, -Math.Min(6, Math.Abs(differenceDb)) / 20);
        return differenceDb > 0 ? (1f, reduction) : (reduction, 1f);
    }
    public volatile bool Stopping;
    public Measurement? Result;
    public long Received, SentA, SentB;
    public Task Run() => Task.Factory.StartNew(Work, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    void Work()
    {
        if (first == second || (mode == Source.System && (input == first || input == second)))
            throw new InvalidOperationException("中转设备、音箱 A 和音箱 B 需要分别选择。");
        using var devices = new MMDeviceEnumerator();
        using var a = new Port(devices, first);
        using var b = new Port(devices, second);
        bool calibration = mode == Source.Calibrate;
        using var capture = mode == Source.System || calibration ? new Port(devices, input, true, !calibration) : null;
        // A silent stream keeps WASAPI loopback clocked through pauses.
        using var keepAlive = mode == Source.System ? new Port(devices, input) : null;
        using var reader = mode == Source.File ? new MediaFoundationReader(input) : null;
        ISampleProvider? song = reader?.ToSampleProvider();
        if (song?.WaveFormat.Channels == 1) song = new MonoToStereoSampleProvider(song);
        if (song != null && song.WaveFormat.Channels != 2) throw new InvalidOperationException("请选择单声道或双声道音乐。");
        if (song != null && song.WaveFormat.SampleRate != 48000) song = new WdlResamplingSampleProvider(song, 48000);
        float[] samples = new float[4800];
        float[]? mic = calibration ? new float[Probe.Length + 48000] : null;
        var stream = new Timeline();
        double delta = MeasuredDb ?? Math.Clamp(b.Device.AudioEndpointVolume.MasterVolumeLevel - a.Device.AudioEndpointVolume.MasterVolumeLevel, -3f, 3f);
        Correction = double.IsFinite(delta) ? (float)Math.Clamp(delta, -6, 6) : 0;
        var (trimA, trimB) = Balance(Correction);
        var endpoint = Reference.HasValue ? capture?.Device.AudioEndpointVolume : null;
        float masterGain = 1;
        long nextRead = 0;
        var leftProbe = new Mix(Channel.Left, Math.Min(55, Math.Min(A.Volume, B.Volume)));
        var rightProbe = leftProbe with { Mode = Channel.Right };
        long finish = long.MaxValue;
        a.Send(); b.Send(); keepAlive?.Send();
        capture?.Client.Start();
        keepAlive?.Client.Start();
        a.Client.Start(); b.Client.Start();
        var timer = Stopwatch.StartNew();
        long checkedAt = 0, prevA = 0, prevB = 0, prevInput = 0;
        while (!Stopping)
        {
            long now = timer.ElapsedMilliseconds;
            bool auto = Auto && !calibration;
            stream.Normalize = Normalize && (mode == Source.System || mode == Source.File);
            if (endpoint != null && now >= nextRead)
            {
                Master = endpoint.Mute ? 0 : endpoint.MasterVolumeLevelScalar;
                masterGain = Route.ControlGain(Master, Reference!.Value, endpoint.Mute);
                nextRead = now + 35;
            }
            keepAlive?.Send();
            capture?.Receive(calibration ? null : stream, mic);
            if (capture == null || calibration)
            {
                long due = (long)(timer.Elapsed.TotalSeconds * 48000) - stream.End;
                while (due > 0 && !Stopping)
                {
                    int size = (int)Math.Min(samples.Length / 2, due);
                    int got = song != null && finish == long.MaxValue ? song.Read(samples, 0, 2 * size) : 0;
                    if (song != null && got == 0 && finish == long.MaxValue) finish = now + Math.Max(A.Delay, B.Delay) + 650;
                    for (int j = 0; j < size; j++)
                    {
                        int t = (int)(stream.End % 33600);
                        float tick = mode == Source.Click && t < 4800 ? (float)(.12 * Math.Sin(t * .14) * Math.Exp(-t / 680d) + .16 * Math.Sin(t * .009) * Math.Exp(-t / 1500d)) : 0;
                        if (calibration) stream.Put(Probe.Signal((int)stream.End, 0), Probe.Signal((int)stream.End, 1));
                        else stream.Put(2 * j < got ? samples[2 * j] : tick, 2 * j + 1 < got ? samples[2 * j + 1] : tick);
                    }
                    due -= size;
                }
            }
            float common = masterGain * (calibration ? Math.Min(1, Group) : Group);
            float pa = a.Send(stream, calibration ? leftProbe : A, common, auto ? trimA : 1);
            float pb = b.Send(stream, calibration ? rightProbe : B, common, auto ? trimB : 1);
            if (pa >= 0) LevelA = Math.Max(pa, LevelA * .88f);
            if (pb >= 0) LevelB = Math.Max(pb, LevelB * .88f);
            SentA = a.Frames; SentB = b.Frames; Received = capture?.Frames ?? stream.End;
            if (now - checkedAt >= 1500)
            {
                if (SentA == prevA || SentB == prevB) throw new InvalidOperationException("音箱没有响应，请检查蓝牙连接后刷新。");
                if (capture != null && Received == prevInput) throw new InvalidOperationException(calibration ? "无法读取麦克风，请检查权限。" : "中转设备没有响应，请换一个输出设备。");
                prevA = SentA; prevB = SentB; prevInput = Received; checkedAt = now;
            }
            if (calibration && Received >= Probe.Length)
            {
                capture!.Client.Stop();
                try { Result = Probe.Analyze(mic!); }
                finally { Array.Clear(mic!); }
                break;
            }
            if (now >= finish || (mode == Source.Click && now >= 10500)) break;
            Thread.Sleep(4);
        }
    }
}
