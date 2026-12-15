// SPDX-License-Identifier: AGPL-3.0-only
using System;
using NAudio.Dsp;

namespace TwinBeat;

enum Channel { Stereo, Left, Right, Mono, Bass, Main, SoftLeft, SoftRight, Center }
record Mix(Channel Mode = Channel.Stereo, int Volume = 55, int Bass = 0, int High = 0, int Delay = 0)
{
    // Derived from the complete layout. Never persist a crossover in a single speaker profile.
    [System.Text.Json.Serialization.JsonIgnore] public bool Crossed { get; init; }
    [System.Text.Json.Serialization.JsonIgnore] public int FineFrames { get; init; }
    [System.Text.Json.Serialization.JsonIgnore] public float BassTrim { get; init; } = 1;
}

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

// WASAPI padding moves in whole periods. The device position is finer but
// includes a different fixed latency on each driver. Learn that bias instead
// of counting it twice on top of microphone calibration.
sealed class QueueClock
{
    double bias;
    int count;
    double baseline, candidate, since, previous;
    int confirmations;
    public double ConfirmedSlip { get; private set; }
    public void Consume() => ConfirmedSlip = 0;

    // QPC and device position describe the same instant. Their difference
    // removes thread scheduling noise. Accept a new plateau only after three
    // readings over at least 25 ms. Ignore pauses in observation and resets.
    public void Sample(double ms, double positionFrames)
    {
        double offset = ms * 48 - positionFrames;
        if (previous == 0 || ms - previous > 70 || ms <= previous)
        {
            baseline = offset;
            confirmations = 0;
            ConfirmedSlip = 0;
        }
        previous = ms;
        if (Math.Abs(offset - baseline) < 48 * 4)
        {
            baseline += (offset - baseline) * .08;
            confirmations = 0;
            return;
        }
        if (confirmations == 0 || Math.Abs(offset - candidate) > 48)
        {
            candidate = offset; since = ms; confirmations = 1;
            return;
        }
        if (++confirmations < 3 || ms - since < 25) return;
        ConfirmedSlip += offset - baseline;
        baseline = offset;
        confirmations = 0;
    }

    public double Update(int padding, double pending)
    {
        double diff = pending - padding;
        if (!double.IsFinite(diff) || Math.Abs(diff) > .100 * Timeline.Rate)
        {
            count = 0;
            return padding;
        }
        if (count > 0 && Math.Abs(diff - bias) > .020 * Timeline.Rate)
        {
            count = 0;
            return padding;
        }
        count = Math.Min(128, count + 1);
        bias += (diff - bias) / count;
        return count < 8 ? padding : pending - bias;
    }
}

// Compare presentation positions after removing user delays. One late poll is
// common with Bluetooth. Only a persistent difference should trigger a repair.
sealed class ClockGuard
{
    long since = -1, cooldown;
    public bool Observe(long nowMs, double spreadFrames, bool checkingTrack = false)
    {
        if (nowMs < cooldown || spreadFrames < Timeline.Rate * .006)
        {
            since = -1;
            return false;
        }
        if (since < 0) since = nowMs;
        if (nowMs - since < (checkingTrack ? 180 : 350)) return false;
        since = -1;
        cooldown = nowMs + 750;
        return true;
    }
}

sealed class Timeline(bool followPlayback = false, int outputBufferFrames = 0)
{
    public const int Rate = 48000;
    const int Size = 1 << 18;
    readonly float[] audio = new float[Size * 2];
    readonly SongGain song = new();
    public bool Normalize;
    int quietFrames;
    bool heardAudio;
    public bool FollowPlayback => followPlayback;
    // The fastest output must not overtake capture when the scheduler or
    // loopback falls a period behind. Leave room for two periods and a blend.
    public int Lead { get; } = Math.Max(95 * 48, outputBufferFrames + 35 * 48);
    public long GapStart { get; private set; }
    public long GapEnd { get; private set; }
    public int Revision { get; private set; }
    public int ResetId { get; private set; }
    long trackUntil = -1;
    public bool CheckingTrack => End < trackUntil;
    public void TrackChanged() => trackUntil = End + 2 * Rate;
    public void ManualReset() { ResetId++; Revision++; }
    public void Reanchor() => Revision++;
    void WatchGap(float peak)
    {
        // A short clean gap is enough when both old and new cursors fit inside.
        // Never promote a fade or a game soundtrack into a safe interval.
        const int threshold = Rate * 80 / 1000;
        if (peak <= .0001f) quietFrames = Math.Min(2 * Rate, quietFrames + 1);
        else if (peak >= .001f)
        {
            if (heardAudio && quietFrames >= threshold)
            {
                GapStart = End - quietFrames;
                GapEnd = End;
                TrackChanged();
                Revision++;
            }
            heardAudio = true;
            quietFrames = 0;
        }
        else quietFrames = 0;
    }
    public long End { get; private set; }
    public void Put(float l, float r)
    {
        int i = ((int)End & (Size - 1)) * 2;
        if (!float.IsFinite(l) || !float.IsFinite(r)) l = r = 0;

        if (followPlayback) WatchGap(Math.Max(Math.Abs(l), Math.Abs(r)));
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
        public float Main(float x, float retained = .65f) => hp2.Transform(hp1.Transform(x)) + retained * Low(x);
    }
    Split left = new(), right = new(), sub = new();
    BiQuadFilter[] lows = [], highs = [];
    Mix? previous;
    float gain, balance = 1;
    double cursor, drift, oldCursor, speed;
    const int Fade = Rate * 12 / 1000;
    int fadeLeft, fadeLength;
    int lastDelay = int.MinValue, lastRevision = -1, lastReset;
    long lastGap;
    int observations;
    public double ClockError => drift;
    // Observe full queues as well as refill callbacks. Only sampling when a port
    // is writable biases the estimate by up to one Windows audio period.
    public void ObserveClock(Timeline source, double queued)
    {
        if (!source.FollowPlayback || lastDelay == int.MinValue) return;
        double error = source.End - source.Lead - Presentation(queued);
        if (Math.Abs(error) > Rate * .045) return;
        // 4 ms requested sleeps can actually take 16 ms. Weight by elapsed
        // input frames, not the number of polls, after the startup average.
        double elapsed = Math.Clamp(source.End - observedAt, 48, 960);
        observedAt = source.End;
        observations = Math.Min(observations + 1, 32);
        double weight = Math.Max(1d / observations, elapsed / (Rate * .120 + elapsed));
        drift += (error - drift) * weight;
    }
    long observedAt;
    public double Presentation(double queued) => cursor - queued + lastDelay;

    void Shift(double frames, long end)
    {
        oldCursor = cursor;
        fadeLeft = fadeLength = (int)Math.Clamp(end - cursor - 2, 0, Fade);
        cursor += frames;
        drift = speed = 0;
    }


    void Configure(Mix mix)
    {
        if (previous != null && (previous.Mode != mix.Mode || previous.Crossed != mix.Crossed))
        {
            // Don't replay filter tails left over from the last time a preset was used.
            if (mix.Mode == Channel.Bass) sub = new();
            if (mix.Mode == Channel.Main || mix.Crossed) { left = new(); right = new(); }
            previous = null;
            gain = 0;
        }
        if (previous?.Bass != mix.Bass) lows = [BiQuadFilter.LowShelf(Rate, 150, 1, mix.Bass), BiQuadFilter.LowShelf(Rate, 150, 1, mix.Bass)];
        if (previous?.High != mix.High) highs = [BiQuadFilter.HighShelf(Rate, 4500, 1, mix.High), BiQuadFilter.HighShelf(Rate, 4500, 1, mix.High)];
        previous = mix;
    }
    public float Fill(Timeline source, Span<float> output, int queued, Mix mix, float trim = 1, float correction = 1,
        double? clockQueue = null, double slip = 0)
    {
        Configure(mix);
        // queued samples will play before this block. Keep each endpoint on the same source clock.
        int delay = mix.Delay * 48 + mix.FineFrames;
        double wanted = source.End - source.Lead - delay + queued;
        double error = wanted - cursor;
        if (lastReset != source.ResetId || lastDelay == int.MinValue || !source.FollowPlayback &&
            (lastDelay != delay || Math.Abs(error) > Rate * .045))
        {
            gain = 0;
            cursor = wanted; drift = speed = 0; observations = fadeLeft = 0;
            observedAt = source.End;
            lastDelay = delay; lastReset = source.ResetId;
            lastRevision = source.Revision; lastGap = source.GapEnd;
        }
        else if (source.FollowPlayback)
        {
            if (lastDelay != delay || Math.Abs(error) > Rate * .045)
            {
                Shift(lastDelay != delay ? lastDelay - delay : error, source.End);
                lastDelay = delay;
            }
            else if (Math.Abs(slip) >= 4 * 48 && Math.Abs(error - slip) < Math.Abs(error) &&
                Math.Abs(error - slip) < 12 * 48 && fadeLeft == 0)
            {
                // Confirm with the raw queue too, so stale clock readings
                // cannot correct a position we already repaired.
                Shift(slip, source.End);
            }
            ObserveClock(source, clockQueue ?? queued);
            // At a shared onset a delayed output can still be playing the previous
            // track. Wait for its own cursor to enter the same silent interval.
            if (lastGap != source.GapEnd)
            {
                double corrected = cursor + drift;
                if (cursor >= source.GapEnd) lastGap = source.GapEnd;
                else if (Math.Min(cursor, corrected) >= source.GapStart && corrected < source.GapEnd)
                {
                    cursor = corrected; drift = speed = 0;
                    lastGap = source.GapEnd;
                }
            }
            else if (lastRevision != source.Revision && Math.Abs(drift) >= Rate * .006 && fadeLeft == 0)
            {
                // A persistent queue displacement needs more than pitch-safe
                // slewing. Blend the two read heads before EQ and crossover.
                Shift(drift, source.End);
            }
            lastRevision = source.Revision;
            // A stalled output may otherwise read past the last captured
            // sample and inject zeroes. Recover while there is room to blend.
            if (cursor + output.Length / 2 + 96 >= source.End)
                Shift(wanted - cursor, source.End);
        }
        else drift += (error - drift) * .018;
        double limit = !source.FollowPlayback ? .002 : source.CheckingTrack ? .008 : .005;
        double ramp = !source.FollowPlayback ? 3 : source.CheckingTrack ? .22 : .38;
        double desired = Math.Clamp(drift / (Rate * ramp), -limit, limit);
        if (!source.FollowPlayback) speed = desired;
        float target = mix.Volume * .01f * trim * mix.BassTrim, peak = 0;
        if (target == 0) gain = 0;
        if (gain == 0) balance = correction;
        for (int i = 0; i < output.Length; i += 2)
        {
            source.Read(cursor, out float l, out float r);
            if (fadeLeft > 0)
            {
                source.Read(oldCursor++, out float oldL, out float oldR);
                float blend = fadeLeft-- / (float)fadeLength;
                blend *= blend * (3 - 2 * blend);
                l += (oldL - l) * blend; r += (oldR - r) * blend;
            }
            speed += (desired - speed) * .001;
            cursor += 1 + speed;
            if (source.FollowPlayback) drift -= speed;
            switch (mix.Mode)
            {
                case Channel.Left: r = l; break;
                case Channel.Right: l = r; break;
                case Channel.SoftLeft: l = r = .88f * l + .12f * r; break;
                case Channel.SoftRight: l = r = .88f * r + .12f * l; break;
                case Channel.Center: l = r = (l + r) * .25f; break;
                case Channel.Mono: l = r = (l + r) * .5f; break;
                case Channel.Bass: l = r = (mix.Crossed ? 1.2f : 1.32f) * sub.Low((l + r) * .5f); break;
                case Channel.Main: l = left.Main(l); r = right.Main(r); break;
            }
            // Both mains retain 45% of the lows. With a 1.2x mono sub the
            // coherent sum ranges from 2.1 at DC to 2.0 above the crossover.
            if (mix.Crossed && mix.Mode is not (Channel.Bass or Channel.Main))
            {
                l = left.Main(l, .45f);
                r = right.Main(r, .45f);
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

record Measurement(double DifferenceMs, double DifferenceDb, double? BassDifferenceDb, int? BassFrames = null);

// Keep all devices streaming silence while the two-round check runs. Moving
// the boundary for every output and the analyzer together preserves alignment.
sealed class ProbePlan(int count)
{
    public const int MaxPause = Probe.DecisionPause + 72000; // up to 1.5 s extra at 48 kHz
    public int Pause { get; private set; } = Probe.DecisionPause;
    public int Rounds { get; private set; } = 2;
    public bool Decided { get; private set; }
    public int Length => Probe.Duration(count, Rounds, Pause);

    public void Advance(long end, bool? retry)
    {
        if (Decided) return;
        if (retry.HasValue)
        {
            Rounds = retry.Value ? 4 : 2;
            Decided = true;
            return;
        }
        while (end > Probe.Start(2 * count, count, Pause))
        {
            if (Pause >= MaxPause) throw new InvalidOperationException("等待校准数据超时，请检查麦克风后重试。");
            Pause += 4800;
        }
    }

    // 1–4 are timing rounds. Zero marks the single bass pass.
    public int Stage(long frame)
    {
        if (frame < Probe.Start(count, count)) return 1;
        if (frame < Probe.Start(2 * count, count, Pause)) return 2;
        if (frame >= Probe.Start(Rounds * count, count, Pause)) return 0;
        return frame < Probe.Start(3 * count, count, Pause) ? 3 : 4;
    }
    public float Signal(int position, int speaker) => Probe.Signal(position, speaker, count, Rounds, Pause);
}

static class Probe
{
    // Leave room for high-latency Bluetooth devices and a 200 ms sweep.
    public const int Gap = 48000, First = 60000, DecisionPause = 28800;
    public const int Length = First + Gap * 6 + DecisionPause + 18000;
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
    public static int Start(int slot, int count, int pause = DecisionPause)
        => First + slot * Gap + (slot >= 2 * count ? pause : 0);
    public static int Duration(int count, int rounds = 2, int pause = DecisionPause)
        => Start(count * (rounds + 1), count, pause) + 18000;
    public static int DecisionFrame(int count) => First + 2 * count * Gap + sweep.Length;
    public static float Signal(int position, int speaker, int count = 2, int rounds = 2, int pause = DecisionPause)
    {
        int elapsed = position - First;
        if (elapsed < 0) return 0;
        if (elapsed >= 2 * count * Gap)
        {
            elapsed -= pause;
            if (elapsed < 2 * count * Gap) return 0;
        }
        int slot = elapsed / Gap, sample = elapsed % Gap;
        if (slot % count != speaker) return 0;
        if (slot < rounds * count) return sample < sweep.Length ? sweep[sample] : 0;
        return slot < (rounds + 1) * count && sample < bass.Length ? bass[sample] : 0;
    }
    public static int Estimate(float[] mic) => (int)Math.Round(Analyze(mic).DifferenceMs);
    public static Measurement Analyze(float[] mic) => AnalyzeAll(mic, 2)[0];
    internal static string MissingLabels(int mask, int count)
    {
        var labels = new System.Collections.Generic.List<string>();
        for (int i = 0; i < count; i++)
            if ((mask & ((1 << i) | (1 << (i + count)))) != 0) labels.Add(((char)('A' + i)).ToString());
        return string.Join("、", labels);
    }
    public static bool NeedsRetry(float[] prefix, int count)
    {
        try
        {
            var initial = AnalyzeAll(prefix, count, includeBass: false);
            return Array.Exists(initial, m => !double.IsFinite(m.DifferenceDb));
        }
        catch (InvalidOperationException) { return true; }
    }

    public static Measurement[] AnalyzeAll(float[] mic, int count, int rounds = 2, int pause = DecisionPause, bool includeBass = true)
    {
        int[] times = new int[rounds * count];
        double[] levels = new double[rounds * count];
        int missing = 0;
        if (Array.TrueForAll(mic, x => Math.Abs(x) < .000001f))
            throw new InvalidOperationException("麦克风没有收到声音，请检查静音键、输入设备及麦克风权限。");
        for (int n = 0; n < times.Length; n++)
        {
            int origin = Start(n, count, pause);
            int from = origin - 1200, to = Math.Min(mic.Length - sweep.Length, from + Gap);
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
            times[n] -= origin;
        }

        // Require the final round to agree with a previous complete round. Prefer
        // the most recent confirmation, so a transient at Bluetooth startup can settle.
        int last = (rounds - 1) * count;
        int mask = (1 << count) - 1;
        string? failure = null;
        Measurement[]? chosen = null;
        for (int prev = last - count; prev >= 0; prev -= count)
        {
            int absent = (missing >> last) & mask;
            if (absent == 0) absent = (missing >> prev) & mask;
            if (absent != 0)
            {
                failure ??= $"未识别音箱 {MissingLabels(absent, count)} 的测试音。请检查音箱是否发声，或换用其他麦克风。";
                continue;
            }
            string? mismatch = null;
            for (int i = 0; i < count; i++)
            {
                int spread = Math.Abs(times[last + i] - times[prev + i]);
                if (spread > 48 * 12)
                    mismatch ??= $"音箱 {(char)('A' + i)} 两轮延迟相差 {spread / 48d:F1} ms。请检查该音箱的蓝牙连接。";
            }
            var results = new Measurement[count - 1];
            for (int i = 1; i < count; i++)
            {
                int a = times[prev + i] - times[prev], b = times[last + i] - times[last];
                if (Math.Max(Math.Abs(a), Math.Abs(b)) > 48 * 500)
                    mismatch ??= $"音箱 A 与 {(char)('A' + i)} 时差超过 500 ms，超出可补偿范围。";
                else if (Math.Abs(a - b) > 48 * 6)
                    mismatch ??= $"音箱 A 与 {(char)('A' + i)} 的相对时差变化了 {Math.Abs(a - b) / 48d:F1} ms。请检查蓝牙连接。";
                double diff = Ratio(levels[prev] + levels[last], levels[prev + i] + levels[last + i]);
                double error = Math.Abs(Ratio(levels[prev], levels[prev + i]) - Ratio(levels[last], levels[last + i]));
                if (error > 4 || Math.Min(levels[prev], levels[last]) <= 0 || Math.Min(levels[prev + i], levels[last + i]) <= 0)
                    diff = double.NaN;
                results[i - 1] = new Measurement((a + b) / 96d, diff, null);
            }
            if (mismatch != null) { failure ??= mismatch; continue; }
            chosen ??= results;
            if (Array.TrueForAll(results, r => double.IsFinite(r.DifferenceDb))) { chosen = results; break; }
        }
        if (chosen == null) throw new InvalidOperationException(failure);
        if (includeBass)
        {
            double BassAt(int i) => Response(mic, Start(rounds * count + i, count, pause) + times[last + i], bass, 2200, 16);
            double reference = BassAt(0);
            for (int i = 1; i < count; i++)
            {
                double power = BassAt(i);
                if (reference > 0 && power > 0)
                {
                    int Origin(int speaker) => Start(rounds * count + speaker, count, pause) + times[last + speaker];
                    chosen[i - 1] = chosen[i - 1] with {
                        BassDifferenceDb = Ratio(reference, power),
                        BassFrames = PhaseOffset(mic, Origin(0), Origin(i))
                    };
                }
            }
        }
        return chosen;
    }
    // Compare phase after the broadband arrival difference has been removed.
    // Reject weak, wrapped or inconsistent phase. A late sub needs fewer frames.
    static int? PhaseOffset(float[] mic, int a, int b)
    {
        double sum = 0, min = 96, max = -96;
        for (int center = 1800; center <= 7200; center += 1800)
        {
            double hz = 85 + 560 * center / 48000d;
            (double phase, bool good) Analyze(int origin)
            {
                double re = 0, im = 0, energy = 0;
                for (int j = center - 960; j < center + 960; j++)
                {
                    double t = j / 48000d, sample = mic[origin + j];
                    var (sine, cosine) = Math.SinCos(2 * Math.PI * (85 * t + 280 * t * t));
                    re += sample * sine; im += sample * cosine; energy += sample * sample;
                }
                return (Math.Atan2(im, re), re * re + im * im > 480 * energy);
            }
            var x = Analyze(a); var y = Analyze(b);
            if (!x.good || !y.good) return null;
            double frames = Math.IEEERemainder(y.phase - x.phase, 2 * Math.PI) * 48000 / (2 * Math.PI * hz);
            if (Math.Abs(frames) > 96) return null;
            min = Math.Min(min, frames); max = Math.Max(max, frames); sum += frames;
        }
        return max - min <= 24 ? (int)Math.Round(sum / 4) : null;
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
