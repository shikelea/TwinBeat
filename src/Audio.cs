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

enum Source { System, File, Click, Calibrate, MicCheck }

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
    AudioClockClient? clock;
    ulong frequency;
    long origin;
    QueueClock estimate = new();
    public long Frames;
    public double ClockError => mixer.ClockError;
    public void ResetOutput()
    {
        Client.Stop();
        Client.Reset();
        origin = Frames;
        estimate = new();
    }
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
            else
            {
                render = Client.AudioRenderClient;
                try { clock = Client.AudioClockClient; frequency = clock.Frequency; }
                catch (COMException) { clock = null; } // Padding remains available on older drivers.
            }
        }
        catch { Client?.Dispose(); Device.Dispose(); throw; }
    }
    public unsafe float Receive(Timeline? destination, float[]? mic = null)
    {
        float peak = 0;
        for (int block = 0; block < 32 && capture!.GetNextPacketSize() > 0; block++)
        {
            var data = capture.GetBuffer(out int count, out var flags);
            try
            {
                if (destination != null && Frames != 0 && (flags & AudioClientBufferFlags.DataDiscontinuity) != 0)
                    destination.Reanchor();
                bool silent = (flags & AudioClientBufferFlags.Silent) != 0;
                float* ptr = (float*)data;
                for (int i = 0; i < count; i++)
                {
                    float l = silent ? 0 : ptr[2 * i], r = silent ? 0 : ptr[2 * i + 1];
                    destination?.Put(l, r);
                    if (destination == null)
                    {
                        float mono = (l + r) * .5f;
                        if (!float.IsFinite(mono)) mono = 0;
                        peak = Math.Max(peak, Math.Abs(mono));
                        if (mic != null && Frames < mic.Length) mic[Frames] = mono;
                    }
                    Frames++;
                }
            }
            finally { capture.ReleaseBuffer(count); }
        }
        return peak;
    }
    double ClockQueue(int queued)
    {
        if (clock == null || frequency == 0) return queued;
        try
        {
            if (!clock.GetPosition(out ulong position, out ulong stamp) || position == 0) return queued;
            double age = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency - stamp / 1e7;
            if (age is < -.001 or > .020) return queued;
            double frames = position * (double)Timeline.Rate / frequency;
            estimate.Sample(stamp / 10000d, frames);
            double played = frames + age * Timeline.Rate;
            return estimate.Update(queued, Frames - origin - played);
        }
        catch (COMException) { clock = null; return queued; }
    }

    public unsafe float Send(Timeline? source = null, Mix? mix = null, float trim = 1, float correction = 1)
    {
        int queued = Client.CurrentPadding;
        double effective = source?.FollowPlayback == true ? ClockQueue(queued) : queued;
        int count = Buffer - queued;
        if (count <= 0)
        {
            if (source != null) mixer.ObserveClock(source, effective);
            return -1;
        }
        var data = render!.GetBuffer(count);
        float peak = 0;
        try
        {
            Span<float> output = new((void*)data, count * 2);
            if (source is not null)
            {
                peak = mixer.Fill(source, output, queued, mix!, trim, correction, effective, estimate.ConfirmedSlip);
                estimate.Consume();
            }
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

// Erase calibration samples on cancellation and device errors as well as success.
sealed class ProbeBuffer(int length) : IDisposable
{
    public readonly float[] Samples = new float[length];
    public void Dispose() => Array.Clear(Samples);
}

sealed class Engine(string first, string second, Source mode, string input, string? third = null)
{
    public volatile Mix A = new(), B = new(), C = new();
    public volatile float LevelA, LevelB, LevelC, InputPeak;
    public volatile int Rounds = 2, ProbeStage = 1;
    static Task<bool> EvaluateTiming(float[] samples, int count)
    {
        // Copy only completed frames. Cancellation can erase the live buffer
        // while this short background check is still finishing.
        var prefix = samples[..Probe.DecisionFrame(count)];
        return Task.Run(() =>
        {
            try { return Probe.NeedsRetry(prefix, count); }
            finally { Array.Clear(prefix); }
        });
    }
    public Source Mode => mode;
    public static int InputDb(float peak) => (int)Math.Round(20 * Math.Log10(Math.Clamp(peak, .00025118864f, 1f)));
    // Hold short peaks long enough for the 55 ms UI timer to display them.
    void UpdateInput(float peak) => InputPeak = Math.Max(peak, InputPeak * .98f);

    void CheckInput()
    {
        using var devices = new MMDeviceEnumerator();
        using var mic = new Port(devices, input, true);
        mic.Client.Start();
        var timer = Stopwatch.StartNew();
        long last = 0;
        while (!Stopping && timer.ElapsedMilliseconds < 15000)
        {
            long before = mic.Frames;
            UpdateInput(mic.Receive(null));
            if (mic.Frames != before) last = timer.ElapsedMilliseconds;
            if (timer.ElapsedMilliseconds - last > 1500) throw new InvalidOperationException("麦克风没有响应，请检查输入设备或权限。");
            Thread.Sleep(4);
        }
    }
    public volatile bool Auto, Normalize;
    public volatile float Master = -1, Group = 1, Correction;
    public float? Reference;
    public double? MeasuredDb, MeasuredC;
    // B and C offsets are relative to A. A common shift avoids negative delays.
    public static (int A, int B, int C) Delays(int b, int c)
    {
        int shift = -Math.Min(0, Math.Min(b, c));
        return (shift, b + shift, c + shift);
    }
    public static (float A, float B, float C) Trims(double b, double c, int limit)
    {
        double floor = Math.Min(0, Math.Min(b, c));
        float Gain(double db) => (float)Math.Pow(10, -Math.Clamp(db - floor, 0, limit) / 20);
        return (Gain(0), Gain(b), Gain(c));
    }
    // Identify each output before playing the same beat through all of them.
    public static bool Audible(int speaker, long frame) => frame >= 3 * 33600 || frame / 33600 == speaker;
    public static (float, float) Balance(double differenceDb)
    {
        var trim = Trims(differenceDb, 0, 6);
        return (trim.A, trim.B);
    }
    int resetRequested, trackChanged;
    public void CheckTrack() => Interlocked.Exchange(ref trackChanged, 1);
    public volatile float SpreadMs = -1;
    public volatile bool CheckingTrack;
    public void RequestSync() => Interlocked.Exchange(ref resetRequested, 1);
    public volatile int SyncCount;
    public volatile bool Stopping;
    public Measurement? Result, ResultC;
    public long Received, SentA, SentB, SentC;
    public Task Run() => Task.Factory.StartNew(Work, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    void Work()
    {
        if (mode == Source.MicCheck) { CheckInput(); return; }
        if (first == second || first == third || second == third ||
            (mode == Source.System && (input == first || input == second || input == third)))
            throw new InvalidOperationException("音箱和中转设备需要分别选择。");
        using var devices = new MMDeviceEnumerator();
        using var a = new Port(devices, first);
        using var b = new Port(devices, second);
        using var c = third == null ? null : new Port(devices, third);
        int count = c == null ? 2 : 3;
        var plan = new ProbePlan(count);
        Task<bool>? decision = null;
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
        using var recording = calibration ? new ProbeBuffer(Probe.Duration(count, 4, ProbePlan.MaxPause) + 48000) : null;
        var mic = recording?.Samples;
        int maxBuffer = Math.Max(a.Buffer, Math.Max(b.Buffer, c?.Buffer ?? 0));
        var stream = new Timeline(followPlayback: mode == Source.System, outputBufferFrames: mode == Source.System ? maxBuffer : 0);
        var guard = new ClockGuard();
        bool identify = mode == Source.Click && c != null;
        var thirdProbe = (calibration || identify) && c != null ? new Timeline() : null;
        var secondBeat = identify ? new Timeline() : null;
        double Db(Port p)
        {
            double value = p.Device.AudioEndpointVolume.MasterVolumeLevel;
            return double.IsFinite(value) ? value : 0;
        }
        bool measured = MeasuredDb.HasValue && (c == null || MeasuredC.HasValue);
        double dbA = Db(a);
        double delta = measured ? MeasuredDb!.Value : Db(b) - dbA;
        double deltaC = c == null ? 0 : measured ? MeasuredC!.Value : Db(c) - dbA;
        Correction = (float)Math.Clamp(delta, measured ? -6 : -3, measured ? 6 : 3);
        var (trimA, trimB, trimC) = Trims(delta, deltaC, measured ? 6 : 3);
        var endpoint = Reference.HasValue ? capture?.Device.AudioEndpointVolume : null;
        float masterGain = 1;
        long nextRead = 0;
        var leftProbe = new Mix(Channel.Left, Math.Min(c == null ? 55 : Math.Min(C.Volume, 55), Math.Min(A.Volume, B.Volume)));
        var rightProbe = leftProbe with { Mode = Channel.Right };
        long finish = long.MaxValue;
        a.Send(); b.Send(); c?.Send(); keepAlive?.Send();
        capture?.Client.Start();
        keepAlive?.Client.Start();
        a.Client.Start(); b.Client.Start(); c?.Client.Start();
        var timer = Stopwatch.StartNew();
        long checkedAt = 0, prevA = 0, prevB = 0, prevC = 0, prevInput = 0;
        while (!Stopping)
        {
            long now = timer.ElapsedMilliseconds;
            if (Interlocked.Exchange(ref trackChanged, 0) != 0) stream.TrackChanged();
            bool auto = Auto && !calibration;
            stream.Normalize = Normalize && (mode == Source.System || mode == Source.File);
            if (endpoint != null && now >= nextRead)
            {
                Master = endpoint.Mute ? 0 : endpoint.MasterVolumeLevelScalar;
                masterGain = Route.ControlGain(Master, Reference!.Value, endpoint.Mute);
                nextRead = now + 35;
            }
            keepAlive?.Send();
            if (calibration) UpdateInput(capture!.Receive(null, mic));
            else capture?.Receive(stream);
            if (capture == null || calibration)
            {
                long due = (long)(timer.Elapsed.TotalSeconds * 48000) - stream.End;
                if (calibration)
                {
                    if (!plan.Decided)
                    {
                        if (capture!.Frames >= Probe.DecisionFrame(count))
                            decision ??= EvaluateTiming(mic!, count);
                        plan.Advance(stream.End + due, decision?.IsCompleted == true ? decision.GetAwaiter().GetResult() : null);
                        Rounds = plan.Rounds;
                    }
                    ProbeStage = plan.Stage(stream.End);
                }
                while (due > 0 && !Stopping)
                {
                    int size = (int)Math.Min(samples.Length / 2, due);
                    int got = song != null && finish == long.MaxValue ? song.Read(samples, 0, 2 * size) : 0;
                    if (song != null && got == 0 && finish == long.MaxValue) finish = now + Math.Max(Math.Max(A.Delay, B.Delay), C.Delay) + 650;
                    for (int j = 0; j < size; j++)
                    {
                        int t = (int)(stream.End % 33600);
                        float tick = mode == Source.Click && t < 4800 ? (float)(.12 * Math.Sin(t * .14) * Math.Exp(-t / 680d) + .16 * Math.Sin(t * .009) * Math.Exp(-t / 1500d)) : 0;
                        if (calibration)
                        {
                            int position = (int)stream.End;
                            stream.Put(plan.Signal(position, 0), plan.Signal(position, 1));
                            thirdProbe?.Put(plan.Signal(position, 2), 0);
                        }
                        else if (identify)
                        {
                            long frame = stream.End;
                            float Pulse(int speaker) => Audible(speaker, frame) ? tick : 0;
                            stream.Put(Pulse(0), Pulse(0));
                            secondBeat!.Put(Pulse(1), Pulse(1));
                            thirdProbe!.Put(Pulse(2), Pulse(2));
                        }
                        else stream.Put(2 * j < got ? samples[2 * j] : tick, 2 * j + 1 < got ? samples[2 * j + 1] : tick);
                    }
                    due -= size;
                }
            }
            bool restart = mode == Source.System && Interlocked.Exchange(ref resetRequested, 0) != 0;
            if (restart)
            {
                // Only an explicit manual sync may restart Bluetooth outputs.
                // Automatic track changes preserve the running device clocks.
                a.ResetOutput(); b.ResetOutput(); c?.ResetOutput();
                stream.ManualReset();
            }
            float common = masterGain * (calibration ? Math.Min(1, Group) : Group);
            float pa = a.Send(stream, calibration ? leftProbe : A, common, auto ? trimA : 1);
            float pb = b.Send(secondBeat ?? stream, calibration ? rightProbe : B, common, auto ? trimB : 1);
            if (c != null)
            {
                float pc = c.Send(thirdProbe ?? stream, calibration ? leftProbe : C, common, auto ? trimC : 1);
                if (pc >= 0) LevelC = Math.Max(pc, LevelC * .88f);
                SentC = c.Frames;
            }
            if (restart) { a.Client.Start(); b.Client.Start(); c?.Client.Start(); }
            if (mode == Source.System)
            {
                double min = Math.Min(a.ClockError, b.ClockError);
                double max = Math.Max(a.ClockError, b.ClockError);
                if (c != null) { min = Math.Min(min, c.ClockError); max = Math.Max(max, c.ClockError); }
                if (guard.Observe(now, max - min, stream.CheckingTrack)) stream.Reanchor();
                CheckingTrack = stream.CheckingTrack;
                SpreadMs = now < 650 ? -1 : (float)((max - min) / 48);
                SyncCount = stream.ResetId;
            }
            if (pa >= 0) LevelA = Math.Max(pa, LevelA * .88f);
            if (pb >= 0) LevelB = Math.Max(pb, LevelB * .88f);
            SentA = a.Frames; SentB = b.Frames; Received = capture?.Frames ?? stream.End;
            if (now - checkedAt >= 1500)
            {
                if (SentA == prevA || SentB == prevB || (c != null && SentC == prevC)) throw new InvalidOperationException("音箱没有响应，请检查蓝牙连接后刷新。");
                if (capture != null && Received == prevInput) throw new InvalidOperationException(calibration ? "无法读取麦克风，请检查权限。" : "中转设备没有响应，请换一个输出设备。");
                prevA = SentA; prevB = SentB; prevC = SentC; prevInput = Received; checkedAt = now;
            }
            if (calibration && plan.Decided && Received >= plan.Length)
            {
                capture!.Client.Stop();
                var results = Probe.AnalyzeAll(mic!, count, plan.Rounds, plan.Pause);
                Result = results[0];
                if (count == 3) ResultC = results[1];
                break;
            }
            if (now >= finish || (mode == Source.Click && now >= 10500)) break;
            Thread.Sleep(4);
        }
    }
}
