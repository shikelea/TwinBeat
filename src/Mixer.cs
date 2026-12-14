// SPDX-License-Identifier: AGPL-3.0-only
using System;
using NAudio.Dsp;

namespace TwinBeat;

enum Channel { Stereo, Left, Right, Mono, Bass, Main, SoftLeft, SoftRight }
record Mix(Channel Mode = Channel.Stereo, int Volume = 55, int Bass = 0, int High = 0, int Delay = 0);

// System audio has no reliable track IDs. Treat a sustained gap as a new
// measurement and use a long average across gapless playback.
sealed class SongGain
{
    double energy, average;
    int frames, quiet, blocks;
    float target = 1, gain = 1;
    public float Update(float l, float r, bool enabled)
    {
        if (!enabled)
        {
            energy = average = 0; frames = quiet = blocks = 0; target = 1;
            if (gain == 1) return 1;
        }
        else
        {
            energy += .5 * (l * l + r * r);
            if (++frames == 12000)
            {
                double power = energy / frames;
                energy = 0; frames = 0;
                if (power < .00001)
                {
                    if (++quiet >= 5) { blocks = 0; average = 0; target = 1; }
                }
                else
                {
                    quiet = 0;
                    if (power > .0004)
                    {
                        blocks = Math.Min(120, blocks + 1);
                        average += (power - average) / blocks;
                        if (blocks >= 24)
                        {
                            double db = 10 * Math.Log10(.0225 / average);
                            target = (float)Math.Pow(10, Math.Clamp(db * .6, -4, 2.5) / 20);
                        }
                    }
                }
            }
        }
        gain += (target - gain) * (enabled && quiet < 5 ? .000006f : .00008f);
        if (Math.Abs(gain - target) < .0001f) gain = target;
        return gain;
    }
}

sealed class Timeline
{
    public const int Rate = 48000;
    const int Size = 1 << 18;
    readonly float[] audio = new float[Size * 2];
    readonly SongGain song = new();
    public bool Normalize;
    public long End { get; private set; }
    public void Put(float l, float r)
    {
        int i = ((int)End & (Size - 1)) * 2;
        if (!float.IsFinite(l) || !float.IsFinite(r)) l = r = 0;

        float common = song.Update(l, r, Normalize);
        audio[i] = l * common; audio[i + 1] = r * common; End++;
    }
    public void Read(double cursor, out float l, out float r)
    {
        if (cursor < 0 || cursor + 1 >= End || cursor < End - Size) { l = r = 0; return; }
        long a = (long)cursor;
        int i = ((int)a & (Size - 1)) * 2, j = (i + 2) & (Size * 2 - 1);
        float f = (float)(cursor - a);
        l = audio[i] + f * (audio[j] - audio[i]);
        r = audio[i + 1] + f * (audio[j + 1] - audio[i + 1]);
    }
}

sealed class Mixer
{
    const int Rate = Timeline.Rate;
    // Matched fourth-order paths keep the main and bass in phase at crossover.
    sealed class Split
    {
        readonly BiQuadFilter lp1 = BiQuadFilter.LowPassFilter(Rate, 175, .707107f);
        readonly BiQuadFilter lp2 = BiQuadFilter.LowPassFilter(Rate, 175, .707107f);
        readonly BiQuadFilter hp1 = BiQuadFilter.HighPassFilter(Rate, 175, .707107f);
        readonly BiQuadFilter hp2 = BiQuadFilter.HighPassFilter(Rate, 175, .707107f);
        public float Low(float x) => lp2.Transform(lp1.Transform(x));
        public float Main(float x) => hp2.Transform(hp1.Transform(x)) + .65f * Low(x);
    }
    Split left = new(), right = new(), sub = new();
    BiQuadFilter[] lows = [], highs = [];
    Mix? previous;
    float gain, balance = 1;
    double cursor, drift;
    int lastDelay = -1;

    void Configure(Mix mix)
    {
        if (previous != null && previous.Mode != mix.Mode)
        {
            // Don't replay filter tails left over from the last time a preset was used.
            if (mix.Mode == Channel.Bass) sub = new();
            if (mix.Mode == Channel.Main) { left = new(); right = new(); }
            previous = null;
            gain = 0;
        }
        if (previous?.Bass != mix.Bass) lows = [BiQuadFilter.LowShelf(Rate, 150, 1, mix.Bass), BiQuadFilter.LowShelf(Rate, 150, 1, mix.Bass)];
        if (previous?.High != mix.High) highs = [BiQuadFilter.HighShelf(Rate, 4500, 1, mix.High), BiQuadFilter.HighShelf(Rate, 4500, 1, mix.High)];
        previous = mix;
    }
    public float Fill(Timeline source, Span<float> output, int queued, Mix mix, float trim = 1, float correction = 1)
    {
        Configure(mix);
        // queued samples will play before this block. Keep each endpoint on the same source clock.
        double wanted = source.End - Rate * .095 - mix.Delay * 48 + queued;
        double error = wanted - cursor;
        if (lastDelay != mix.Delay || Math.Abs(error) > Rate * .045)
        {
            cursor = wanted; drift = 0; gain = 0; lastDelay = mix.Delay;
        }
        else drift += (error - drift) * .018;
        double step = 1 + Math.Clamp(drift / (Rate * 3), -.002, .002);
        float target = mix.Volume * .01f * trim, peak = 0;
        if (target == 0) gain = 0;
        if (gain == 0) balance = correction;
        for (int i = 0; i < output.Length; i += 2)
        {
            source.Read(cursor, out float l, out float r);
            cursor += step;
            switch (mix.Mode)
            {
                case Channel.Left: r = l; break;
                case Channel.Right: l = r; break;
                case Channel.SoftLeft: l = r = .88f * l + .12f * r; break;
                case Channel.SoftRight: l = r = .88f * r + .12f * l; break;
                case Channel.Mono: l = r = (l + r) * .5f; break;
                case Channel.Bass: l = r = 1.32f * sub.Low((l + r) * .5f); break;
                case Channel.Main: l = left.Main(l); r = right.Main(r); break;
            }
            gain += (target - gain) * .004f;
            // Apply attenuation after peak protection so loud centered vocals keep
            // the same calibrated A/B ratio even at the top of the volume range.
            balance += (correction - balance) * .004f;
            l = Limit(highs[0].Transform(lows[0].Transform(l)) * gain) * balance;
            r = Limit(highs[1].Transform(lows[1].Transform(r)) * gain) * balance;
            output[i] = l; output[i + 1] = r;
            peak = Math.Max(peak, Math.Max(Math.Abs(l), Math.Abs(r)));
        }
        return peak;
    }
    static float Limit(float x)
    {
        if (!float.IsFinite(x)) return 0;
        if (Math.Abs(x) <= .85f) return x;
        return MathF.CopySign(.85f + .15f * MathF.Tanh((Math.Abs(x) - .85f) / .15f), x);
    }
}

record Measurement(double DifferenceMs, double DifferenceDb, double? BassDifferenceDb);

static class Probe
{
    public const int Gap = 40800, First = 60000, Length = First + Gap * 6 + 18000;
    static readonly float[] sweep = MakeSweep();
    static readonly float[] bass = MakeBass();
    static float[] MakeBass()
    {
        float[] result = new float[12000];
        for (int i = 0; i < result.Length; i++)
        {
            double t = i / 48000d;
            result[i] = (float)(.20 * Math.Sin(2 * Math.PI * (85 * t + 280 * t * t)) *
                Math.Min(1, Math.Min(i, result.Length - i) / 1200d));
        }
        return result;
    }
    static float[] MakeSweep()
    {
        var samples = new float[9600];
        for (int i = 0; i < samples.Length; i++)
        {
            double t = i / 48000.0;
            samples[i] = (float)(.18 * Math.Sin(2 * Math.PI * (430 * t + 5400 * t * t)) *
                Math.Min(1, Math.Min(i, samples.Length - i) / 1400d));
        }
        return samples;
    }
    public static float Signal(int position, int speaker)
    {
        int offset = position - First - speaker * Gap;
        if (offset >= 4 * Gap && offset < 4 * Gap + bass.Length) return bass[offset - 4 * Gap];
        return offset >= 0 && offset < 4 * Gap && offset % (2 * Gap) < sweep.Length ? sweep[offset % (2 * Gap)] : 0;
    }
    public static int Estimate(float[] mic) => (int)Math.Round(Analyze(mic).DifferenceMs);
    public static Measurement Analyze(float[] mic)
    {
        int[] times = new int[4];
        double[] levels = new double[6];
        int missing = 0;
        if (Array.TrueForAll(mic, x => Math.Abs(x) < .000001f))
            throw new InvalidOperationException("麦克风没有收到声音，请检查静音键、输入设备及麦克风权限。");
        for (int n = 0; n < 4; n++)
        {
            int from = First + n * Gap - 1200, to = Math.Min(mic.Length - sweep.Length, from + Gap);
            double best = 0, sum = 0;
            for (int k = from; k < to; k += 4)
            {
                double value = 0;
                for (int j = 0; j < sweep.Length; j += 5) value += mic[k + j] * sweep[j];
                sum += value * value;
                if (Math.Abs(value) > best) { best = Math.Abs(value); times[n] = k; }
            }
            if (best < .0002 || best * best < sum * 112 / Math.Max(1, to - from))
                missing |= 1 << n;
            levels[n] = Response(mic, times[n], sweep, 360, 4);
        }
        int a = times[1] - times[0] - Gap, b = times[3] - times[2] - Gap;
        if (missing != 0)
            throw new InvalidOperationException("未能识别全部测试音。请靠近音箱或关闭麦克风降噪。");
        if (Math.Abs(a - b) > 48 * 6 || Math.Abs(a) > 48 * 500 || Math.Abs(times[2] - times[0] - 2 * Gap) > 48 * 12 ||
            Math.Abs(times[3] - times[1] - 2 * Gap) > 48 * 12) throw new InvalidOperationException("两次测量差异较大，请在安静环境重试。");
        for (int i = 0; i < 2; i++)
            levels[i + 4] = Response(mic, times[i + 2] + 2 * Gap, bass, 2200, 16);
        double diff = Ratio(levels[0] + levels[2], levels[1] + levels[3]);
        double repeatError = Math.Abs(Ratio(levels[0], levels[1]) - Ratio(levels[2], levels[3]));
        if (repeatError > 4 || Array.Exists(levels[..4], p => p <= 0)) diff = double.NaN;
        double? sub = levels[4] > 0 && levels[5] > 0 ? Ratio(levels[4], levels[5]) : null;
        return new Measurement((a + b) / 96d, diff, sub);
    }
    static double Ratio(double x, double y) => 10 * Math.Log10((y + 1e-15) / (x + 1e-15));
    // Integrate the matched-filter energy around the direct sound. Background
    // noise and reflections outside this window shouldn't decide the balance.
    static double Response(float[] data, int start, float[] signal, int radius, int step)
    {
        if (start < 11000 || start + radius + signal.Length > data.Length) return 0;
        double energy = 0, noise = 0;
        for (int offset = -radius; offset <= radius; offset += step)
        {
            double direct = 0, early = 0;
            for (int j = 0; j < signal.Length; j += 4)
            {
                direct += data[start + offset + j] * signal[j];
                early += data[start + offset + j - 8400] * signal[j];
            }
            energy += direct * direct; noise += early * early;
        }
        return energy > noise * 2 ? energy - noise : 0;
    }
}
