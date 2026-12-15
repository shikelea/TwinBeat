// SPDX-License-Identifier: AGPL-3.0-only
using System;
using System.Linq;
using System.IO;
using System.Threading;
using System.Text;
using NAudio.Wave;

namespace TwinBeat;

static class Checks
{
    public static string Run(bool hardware)
    {
        StringBuilder log = new();
        void Check(bool ok, string name)
        {
            if (!ok) throw new Exception("FAIL " + name + "\n" + log);
            log.AppendLine("PASS " + name);
        }
        Check(LoginStartup.Command(@"C:\音乐 工具\TwinBeat.exe") == "\"C:\\音乐 工具\\TwinBeat.exe\" --startup", "quoted login path and idle launch");
        Check(!new DesktopSettings().CloseToTray, "close exits by default");
        double Tone(Channel mode, int hz, int channel = 0, int bass = 0, int volume = 60)
        {
            var ring = new Timeline();
            for (int i = 0; i < 4800; i++) ring.Put((float)Math.Sin(2 * Math.PI * hz * i / 48000) * .3f, 0);
            float[] y = new float[8600];
            new Mixer().Fill(ring, y, 0, new Mix(mode, volume, bass));
            return Math.Sqrt(y.Skip(4000).Where((_, i) => i % 2 == channel).Average(x => x * x));
        }
        Check(Tone(Channel.Left, 400, 1) > .1 && Tone(Channel.Right, 400) < .0001, "channel separation");
        Check(Tone(Channel.Bass, 40) > .05 && Tone(Channel.Bass, 1000) < .001, "sub crossover");
        Check(Tone(Channel.Main, 40) > .06 && Tone(Channel.Main, 1000) > .1, "preserve main bass");
        Check(Tone(Channel.Bass, 140) > .05 && Tone(Channel.Bass, 300) < .012, "175Hz bass fill");
        CheckCrossover(Check);
        var tuned = BassManagement.Route(new(Channel.SoftLeft), new(Channel.SoftRight), new(Channel.Bass),
            true, .6, -4.5, -2.7, 5.95, 0, -48);
        Check(tuned.A.Crossed && tuned.B.Crossed && tuned.C is { Crossed: true, BassTrim: > .49f and < .55f, FineFrames: -48 },
            "limit strong calibrated sub and advance late bass by 1 ms");
        var manual = BassManagement.Route(new(), new(), new(Channel.Bass), false, 1, 0, 1, 9, null, -48);
        Check(manual.C is { BassTrim: 1, FineFrames: 0 } && manual.A.Crossed, "manual balance retains matched crossover");
        Check(!BassManagement.Route(new(), new(), new(Channel.Bass, 0), true, 0, 0, null, null, null, null).A.Crossed,
            "muted sub leaves mains full-range");
        double direct = Tone(Channel.SoftLeft, 400), cross = Tone(Channel.SoftRight, 400);
        Check(Math.Abs(direct / cross - 88d / 12) < .01 && Math.Abs(direct + cross - Tone(Channel.Left, 400)) < .001, "natural stereo / center");
        var (a, b) = Engine.Balance(6);
        Check(a == 1 && Math.Abs(b - .501) < .001 && Engine.Balance(-6) == (b, a), "balance both directions");
        var test = new Timeline();
        for (int i = 0; i < 4800; i++) test.Put(.3f, .3f);
        var x = new Mixer(); var y = new Mixer();
        var l = new float[8600]; var r = new float[8600];
        foreach (float group in new[] { .4f, 1, .7f, 0 })
        {
            x.Fill(test, l, 0, new Mix(), group, a); y.Fill(test, r, 0, new Mix(), group, b);
            Check(group == 0 ? l.All(v => v == 0) && r.All(v => v == 0) : Math.Abs(r[^1] / l[^1] - b) < .001 && Math.Abs(l[^1] - .165 * group) < .001, "group gain " + group);
        }
        Check(Route.ControlGain(.2f, .2f, false) == 1 && Route.ControlGain(.1f, .2f, false) == .5f && Route.ControlGain(1, .2f, true) == 0, "volume and mute");
        var quiet = Route.Levels(.2f, .05f, false);
        Check(Route.ControlGain(quiet.Applied, quiet.Reference, false) == .25f, "low bridge volume retained on restart");
        Check(Route.Levels(.2f, 1, false).Applied == .2f && Route.Levels(.2f, 1, true).Applied == 0, "no maximum or unmute on handover");
        var speakerA = new Device("A", "A", true, false); var speakerB = new Device("B", "B", true, false);
        var hdmi = new Device("C", "HDMI", false, false);
        Check(Device.ResolvePair([speakerB, hdmi], "A", "B") == (null, speakerB), "missing speaker does not select HDMI");
        Check(Device.ResolvePair([hdmi, speakerB, speakerA], "A", "B") == (speakerA, speakerB), "reconnected pair keeps order");
        Check(Device.ResolvePair([hdmi, speakerA], null, null) == (speakerA, null), "single Bluetooth speaker needs manual second selection");
        var cable = new Device("D", "CABLE Input (VB-Audio Virtual Cable)", false, true);
        var voice = new Device("E", "VoiceMeeter VAIO3 Input", false, true);
        Check(Device.Relay([hdmi, voice, cable], voice.Id) == voice, "keep saved VoiceMeeter relay");
        Check(Device.Relay([hdmi, voice, cable], null) == cable, "prefer standard cable on first start");
        Check(Device.Relay([hdmi], null) == null && Device.Relay([], null) == null, "no automatic physical relay");
        Check(Device.Relay([hdmi, cable], hdmi.Id) == hdmi, "keep manual relay");
        var standard = new Device("F", "Voicemeeter Input (VB-Audio Voicemeeter VAIO)", false, true);
        Check(Device.Relay([voice, standard], null) == standard && Device.Relay([voice, standard], voice.Id) == voice,
            "prefer main VoiceMeeter input but respect saved VAIO3");
        Check(standard.IsVoiceMeeter && voice.IsVoiceMeeter && !cable.IsVoiceMeeter && !hdmi.IsVoiceMeeter,
            "distinguish VoiceMeeter from VB-CABLE and physical outputs");
        Check(!RelaySetup.Cable.Valid([1, 2, 3]) && !RelaySetup.Voice.Valid([1, 2, 3]), "reject modified setup archives");
        Check(RelaySetup.Cable.Package != RelaySetup.Voice.Package &&
            RelaySetup.Voice.Package.EndsWith("VoicemeeterSetup_v1130.zip") &&
            RelaySetup.Voice.Installer == "voicemeetersetup.exe", "separate installer paths");
        Check(Device.InitialVolume(1) < Device.InitialVolume(.35f), "quiet start for high hardware volume");
        var array = new Device("mic1", "阵列麦克风", false, false);
        var usb = new Device("mic2", "USB Audio", false, false);
        var headset = new Device("mic3", "Headset", true, false);
        Check(Device.Microphone([voice, headset, usb, array], null) == array, "prefer microphone array");
        Check(Device.Microphone([array, usb], usb.Id) == usb && Device.Microphone([array], usb.Id) == null,
            "manual microphone and unplugged selection");
        Check(Device.Microphone([headset, voice], null) == null && Device.Microphone([headset], headset.Id) == headset,
            "no automatic Bluetooth or loopback mic");
        Check(Engine.InputDb(0) == -72 && Engine.InputDb(.1f) == -20 && Engine.InputDb(1.2f) == 0, "input meter dBFS");
        var speakerC = new Device("D", "Third", true, false);
        Check(Device.Third([speakerC, speakerA, speakerB], speakerA, speakerB, null) == speakerC
            && Device.Third([speakerA, speakerB, hdmi], speakerA, speakerB, "D") == null, "third speaker selection and offline slot");
        Check(Engine.Delays(-70, 20) == (70, 0, 90) && Engine.Delays(50, -30) == (30, 80, 0), "three relative delays");
        Check(Engine.Audible(0, 0) && !Engine.Audible(1, 0) && Engine.Audible(1, 33600) &&
            !Engine.Audible(2, 33600) && Engine.Audible(2, 67200) && Enumerable.Range(0, 3).All(i => Engine.Audible(i, 100800)), "A B C then common beats");
        var gains = Engine.Trims(3, -2, 6);
        Check(gains.A < 1 && gains.B < gains.A && gains.C == 1 && gains.B > .55, "balance relative to quietest speaker");
        Check(Math.Abs(Tone(Channel.Center, 400) / direct - .25 / .88) < .001, "center fill headroom");
        var loud = new Timeline(); var silence = new Timeline();
        for (int i = 0; i < 4800; i++) { loud.Put(1, 1); silence.Put(0, 0); }
        var hot = new Mix(Channel.SoftLeft, 100);
        x.Fill(loud, l, 0, hot, 2, a); y.Fill(loud, r, 0, hot with { Mode = Channel.SoftRight }, 2, b);
        Check(l[^1] > .95 && l.Max() <= 1 && Math.Abs(r[^1] / l[^1] - b) < .001, "center balance above limiter threshold");
        x.Fill(loud, l, 0, new Mix(Channel.Bass)); x.Fill(silence, l, 0, new Mix()); x.Fill(silence, l, 0, new Mix(Channel.Bass));
        Check(l.All(v => v == 0), "no stored bass burst after preset change");
        var auto = new SongGain();
        float g = 1;
        for (int i = 0; i < 48000 * 5; i++) g = auto.Update(.4f, .4f, true);
        Check(g == 1, "short passages untouched");
        for (int i = 0; i < 48000 * 16; i++) g = auto.Update(.4f, .4f, true);
        Check(g > .62 && g < .72, "gentle song attenuation");
        for (int i = 0; i < 48000 * 4; i++) g = auto.Update(0, 0, true);
        Check(g > .99, "gap reset");
        for (int i = 0; i < 48000 * 20; i++) g = auto.Update(.05f, .05f, true);
        Check(g > 1.28 && g < 1.34, "capped boost");
        Check(Tone(Channel.Stereo, 40, 0, 6) > 1.7 * Tone(Channel.Stereo, 40), "bass shelf");
        Check(Tone(Channel.Stereo, 40, 0, 0, 0) == 0, "mute");
        var probeBuffer = new ProbeBuffer(8);
        probeBuffer.Samples[0] = .75f;
        probeBuffer.Dispose();
        Check(probeBuffer.Samples.All(v => v == 0), "erase calibration samples on dispose");
        var relay = new Timeline(followPlayback: true);
        void Noise(int frames, float amplitude)
        {
            for (int i = 0; i < frames; i++) relay.Put(amplitude, -amplitude);
        }
        Noise(48000, 0); Noise(4800, .3f);
        Noise(2400, 0); Noise(4800, .3f); Noise(24000, .001f); Noise(4800, .3f);
        Check(relay.Revision == 0, "ignore leading silence, short rests and quiet music");
        for (int i = 1; i <= 12; i++)
        {
            Noise(9600, 0); Noise(4800, .4f);
            if (relay.Revision != i) throw new Exception("Missing or duplicate anchor on track " + i);
        }
        Check(relay.Revision == 12, "one common anchor per track gap");
        Check(relay.GapEnd - relay.GapStart == 9600 && relay.ResetId == 0, "short gap keeps Bluetooth clients running");
        Noise(24000, 0); Noise(960, .3f);
        Check(relay.GapEnd - relay.GapStart == 24000 && relay.ResetId == 0, "even long gaps do not restart the outputs");
        relay.ManualReset();
        Check(relay.ResetId == 1, "manual reset still available");
        CheckTracking(Check);
        var guard = new ClockGuard();
        Check(!guard.Observe(10, 480) && !guard.Observe(11, 0) && !guard.Observe(12, 490)
            && !guard.Observe(120, 490) && guard.Observe(450, 490) && !guard.Observe(460, 490),
            "correct sustained skew, ignore isolated scheduling jitter");
        var aligned = new Timeline(followPlayback: true);
        var mixers = new[] { new Mixer(), new Mixer(), new Mixer() };
        for (int i = 0; i < 9600; i++) aligned.Put(.1f, .1f);
        // Induce small but different errors below the old 45 ms reset threshold.
        for (int i = 0; i < 3; i++) mixers[i].Fill(aligned, new float[2 * (9600 - i * 400)], 0, new Mix(Delay: i * 5));
        for (int i = 0; i < 7200; i++) aligned.Put(0, 0);
        aligned.Put(.8f, .8f);
        for (int i = 0; i < 2400; i++) aligned.Put(0, 0);
        bool together = true;
        for (int i = 0; i < 3; i++)
        {
            var block = new float[6800];
            int queued = i * 240;
            mixers[i].Fill(aligned, block, queued, new Mix(Delay: i * 5));
            int frame = Array.FindIndex(block, sample => sample > .1f) / 2;
            together &= frame + queued - i * 240 == 2159;
        }
        Check(together, "preserve first beat across three queues and calibrated delays");
        // The capture and output periods are both 10 ms but need not coincide.
        // A single padding sample one period out at onset must not move a speaker
        // by 10 ms. The last two queues are still playing the previous song.
        var change = new Timeline(followPlayback: true);
        int[] offsets = [0, 290, 195];
        var groupMixers = new[] { new Mixer(), new Mixer(), new Mixer() };
        var roles = offsets.Select(delay => new Mix(Delay: delay)).ToArray();
        var audioBlock = new float[960];
        int[] firstFrames = [-1, -1, -1];
        for (int tick = 0; tick < 210; tick++)
        {
            for (int j = 0; j < 480; j++)
            {
                float value = tick < 150 ? .2f : tick >= 170 ? .4f : 0;
                change.Put(value, value);
            }
            for (int i = 0; i < 3; i++)
            {
                // One speaker reports an extra 10 ms of padding on the onset
                // poll. It has no writable frames until the next poll.
                if (tick == 170 && i == 1)
                {
                    groupMixers[i].ObserveClock(change, 3840);
                    continue;
                }
                bool catchUp = tick == 171 && i == 1;
                var block = catchUp ? new float[1920] : audioBlock;
                int queued = catchUp ? 2880 : 3360;
                groupMixers[i].Fill(change, block, queued, roles[i]);
                int first = Array.FindIndex(block, v => v > .18f);
                if (first >= 0 && firstFrames[i] < 0)
                    firstFrames[i] = tick * 480 + first / 2 + queued - offsets[i] * 48;
                if (catchUp && block.Any(sample => sample < .09f))
                    throw new Exception("lost previous song tail");
            }
            if (tick is 171 or 205)
            {
                var positions = groupMixers.Select(m => m.Presentation(3840)).ToArray();
                Check(positions.Max() - positions.Min() < 48, $"keep trio within 1 ms through a one-period polling error at {tick}");
            }
        }
        Check(firstFrames.All(v => v >= 0) && firstFrames.Max() - firstFrames.Min() < 48,
            "first audible onset stays aligned after full-queue catch-up");
        change.ManualReset();
        for (int i = 0; i < 3; i++)
            groupMixers[i].Fill(change, audioBlock, 0, roles[i]);
        Check(groupMixers.All(m => m.Presentation(480) == change.End - 4560),
            "manual reset re-primes three queues with their original delays");
        var timeline = new Timeline();
        for (int i = 0; i < 300000; i++) timeline.Put(i == 295920 ? 1 : 0, 0);
        var buf = new float[7000];
        new Mixer().Fill(timeline, buf, 0, new Mix(Delay: 40));
        Check(Array.FindIndex(buf, x => x > 0) == 4800, "ring wrap / 40ms delay");
        foreach (int diff in new[] { -87, 0, 153 })
        {
            var rnd = new Random(124);
            float[] mic = new float[Probe.Length];
            for (int i = 0; i < mic.Length; i++) mic[i] = Probe.Signal(i - 6000, 0) + Probe.Signal(i - 6000 - diff * 48, 1) + (float)(rnd.NextDouble() - .5) * .01f;
            var info = Probe.Analyze(mic);
            if (Probe.NeedsRetry(mic[..Probe.DecisionFrame(2)], 2)) throw new Exception("stable pair retried");
            Check(Math.Round(info.DifferenceMs) == diff && Math.Abs(info.DifferenceDb) < .1, "sync " + diff + "ms");
        }
        var pairTest = new float[Probe.Duration(2, 4)];
        for (int i = 0; i < pairTest.Length; i++)
            pairTest[i] = Probe.Signal(i - 10000, 0, 2, 4) + Probe.Signal(i - (i < Probe.Start(2, 2) ? 5000 : 8000), 1, 2, 4);
        Check(Probe.NeedsRetry(pairTest[..Probe.DecisionFrame(2)], 2) && Math.Abs(Probe.AnalyzeAll(pairTest, 2, 4)[0].DifferenceMs + 2000 / 48d) < .1,
            "pair uses the same two to four round schedule");
        bool rejected = false;
        try { Probe.Estimate(new float[Probe.Length]); } catch (InvalidOperationException) { rejected = true; }
        Check(rejected, "reject silence");
        float[] data = new float[Probe.Length];
        for (int i = 0; i < data.Length; i++) data[i] = Probe.Signal(i - 22000, 0) + (i < Probe.First + 4 * Probe.Gap ? 2 : .5f) * Probe.Signal(i - 21568, 1);
        var result = Probe.Analyze(data);
        Check(Math.Abs(result.DifferenceDb - 6.02) < .1 && result.BassDifferenceDb is < -5.9 && result.DifferenceMs == -9, "different mid and bass responses");
        for (int i = 0; i < data.Length; i++)
            data[i] = Probe.Signal(i - 12000, 0) + Probe.Signal(i - 12000 - (i > Probe.Start(5, 2) ? 48 : 0), 1);
        Check(Probe.Analyze(data).BassFrames is >= -52 and <= -44, "measure residual bass phase independently of timing sweep");
        for (int i = Probe.Start(5, 2); i < data.Length; i++) data[i] *= -1;
        Check(Probe.Analyze(data).BassFrames == null, "reject ambiguous inverted bass phase");
        var noisy = new Random(717);
        for (int i = 0; i < data.Length; i++) data[i] = (float)noisy.NextDouble() - .5f;
        rejected = false;
        try { Probe.Analyze(data); } catch (InvalidOperationException) { rejected = true; }
        Check(rejected, "reject unrelated noise");
        // Replay a measured Bluetooth startup pattern without capturing any audio.
        // The first two C sweeps drift by 20 ms, then settle within 2 ms.
        float[] SimulateTrio(int[] delaysA, int[] delaysB, int[] delaysC)
        {
            var data = new float[Probe.Duration(3, 4)];
            int[][] offsets = [delaysA, delaysB, delaysC];
            for (int round = 0; round < 5; round++)
                for (int speaker = 0; speaker < 3; speaker++)
                {
                    int ms = offsets[speaker][Math.Min(round, 3)];
                    if (ms < 0) continue;
                    int start = Probe.Start(3 * round + speaker, 3);
                    for (int j = 0; j < 12000 && start + ms * 48 + j < data.Length; j++)
                        data[start + ms * 48 + j] = Probe.Signal(start + j, speaker, 3, 4);
                }
            return data;
        }
        var startup = SimulateTrio([716, 718, 718, 718], [445, 449, 457, 456], [574, 554, 537, 539]);
        Check(Probe.NeedsRetry(startup[..Probe.DecisionFrame(3)], 3), "two unstable rounds trigger exactly two extra rounds");
        foreach (int count in new[] { 2, 3 })
        {
            foreach (bool retry in new[] { false, true })
            {
                var plan = new ProbePlan(count);
                int boundary = Probe.Start(2 * count, count);
                plan.Advance(boundary + 1000, null);
                Check(plan.Pause > Probe.DecisionPause && plan.Signal(boundary + 500, 0) == 0,
                    $"hold all probes for a slow decision ({count}, {retry})");
                plan.Advance(boundary + 1200, retry);
                plan.Advance(boundary + 1400, !retry);
                int expected = retry ? 4 : 2;
                int bassStart = Probe.Start(expected * count, count, plan.Pause);
                Check(plan.Rounds == expected && plan.Stage(bassStart) == 0 &&
                    plan.Stage(bassStart - 1) == expected && plan.Signal(bassStart + 11000, 0) != 0 &&
                    plan.Signal(bassStart + count * Probe.Gap + 1000, 0) == 0 &&
                    (!retry || plan.Signal(Probe.Start(2 * count, count, plan.Pause) + 11000, 0) == 0),
                    $"single bass pass after {expected} rounds on {count} speakers");
            }
        }
        bool timeout = false;
        try { new ProbePlan(2).Advance(Probe.Duration(2, 4), null); }
        catch (InvalidOperationException ex) { timeout = ex.Message.Contains("超时"); }
        Check(timeout, "bound the decision wait when input stalls");
        var variableLevel = SimulateTrio([300, 300, 300, 300], [310, 310, 310, 310], [330, 330, 330, 330]);
        for (int round = 0; round < 4; round++)
        {
            int start = Probe.Start(round * 3 + 2, 3) + 330 * 48;
            for (int j = 0; j < 9600; j++) variableLevel[start + j] *= 1 << round;
        }
        var variableResult = Probe.AnalyzeAll(variableLevel, 3, 4);
        Check(Probe.NeedsRetry(variableLevel[..Probe.DecisionFrame(3)], 3) &&
            double.IsNaN(variableResult[1].DifferenceDb) && variableResult[1].DifferenceMs == 30,
            "unstable level triggers retry and leaves old balance intact");
        var settled = Probe.AnalyzeAll(startup, 3, 4);
        Check(Math.Abs(settled[0].DifferenceMs + 261.5) < .1 && Math.Abs(settled[1].DifferenceMs + 180) < .1,
            "ignore startup drift only after later sweeps agree");
        var trio = new float[Probe.Duration(3)];
        for (int i = 0; i < trio.Length; i++)
            trio[i] = Probe.Signal(i - 12000, 0, 3) + .5f * Probe.Signal(i - 7200, 1, 3) + 1.5f * Probe.Signal(i - 14880, 2, 3);
        Check(!Probe.NeedsRetry(trio[..Probe.DecisionFrame(3)], 3) && Probe.Duration(3, 4) - Probe.Duration(3) == 6 * Probe.Gap,
            "stable trio finishes after two rounds plus bass");
        var measured = Probe.AnalyzeAll(trio, 3);
        Check(measured[0].DifferenceMs == -100 && measured[1].DifferenceMs == 60
            && Math.Abs(measured[1].DifferenceDb - 3.52) < .1 && measured[0].BassDifferenceDb is < -5.9, "nine probes with independent delays and gains");
        for (int i = 0; i < trio.Length; i++) trio[i] = Probe.Signal(i - 12000, 0, 3) + Probe.Signal(i - 7200, 1, 3);
        Check(Probe.NeedsRetry(trio[..Probe.DecisionFrame(3)], 3), "missing speaker triggers retry");
        rejected = false;
        try { Probe.AnalyzeAll(trio, 3); } catch (InvalidOperationException) { rejected = true; }
        Check(rejected, "reject missing C probes");
        try { Probe.AnalyzeAll(trio, 3); }
        catch (InvalidOperationException failure)
        {
            Check(failure.Message.Contains("音箱 C") && !failure.Message.Contains("音箱 A"), "name missing C without blaming A");
        }
        Check(Probe.MissingLabels(1 | (1 << 4), 3) == "A、B" &&
              Probe.MissingLabels(2 | 8, 2) == "B", "group missing probes by speaker");
        int[] steady = [700, 700, 700, 700];
        var recovered = Probe.AnalyzeAll(SimulateTrio(steady, steady, [-1, 521, -1, 519]), 3, 4);
        Check(Math.Abs(recovered[1].DifferenceMs + 180) < .1, "one missing late sweep confirmed by another round");
        bool Refused(int[] shifts, string reason)
        {
            try { Probe.AnalyzeAll(SimulateTrio(steady, steady, shifts), 3, 4); }
            catch (InvalidOperationException ex) { return ex.Message.Contains(reason); }
            return false;
        }
        Check(Refused([520, 540, 560, 580], "20.0 ms"), "reject ongoing C drift and report spread");
        Check(Refused([520, 520, 520, 550], "30.0 ms"), "never use stale pair after last reading moves");
        Check(Refused([520, 520, 520, -1], "音箱 C"), "reject unconfirmed final C");
        Check(Refused([520, 530, 540, 550], "10.0 ms"), "keep 6 ms relative tolerance");
        Check(Refused([120, 120, 120, 120], "500 ms"), "reject uncorrectable latency");
        if (!hardware) return log.ToString();
        var outputs = Device.List();
        var pair = outputs.Where(d => d.Bluetooth).Take(2).ToArray();
        Check(pair.Length == 2, "two Bluetooth devices");
        var bridge = outputs.First(d => d.Virtual);
        string initial = Device.Default();
        var player = new Engine(pair[0].Id, pair[1].Id, Source.System, bridge.Id) { A = new Mix(Volume: 0), B = new Mix(Volume: 0) };
        var task = player.Run();
        Thread.Sleep(2800); player.Stopping = true; task.GetAwaiter().GetResult();
        Check(player.SentA > 48000 && player.SentB > 48000 && player.Received > 48000, $"silent WASAPI frames {player.SentA}/{player.SentB} bridge {player.Received}");
        Check(player.LevelA == 0 && player.LevelB == 0, "silent output");
        var third = Device.Third(outputs, pair[0], pair[1], null);
        if (third != null)
        {
            var silent = new Mix(Volume: 0);
            var three = new Engine(pair[0].Id, pair[1].Id, Source.System, bridge.Id, third.Id)
                { A = silent, B = silent, C = silent, Auto = true };
            var playback = three.Run();
            Thread.Sleep(1700);
            three.RequestSync();
            Thread.Sleep(2500); three.Stopping = true; playback.GetAwaiter().GetResult();
            Check(three.SentA > 144000 && three.SentB > 144000 && three.SentC > 144000 && three.Received > 144000,
                $"three Bluetooth streams {three.SentA}/{three.SentB}/{three.SentC}");
            Check(three.SyncCount > 0, "manual realignment with three active render clients");
            Check(three.LevelA == 0 && three.LevelB == 0 && three.LevelC == 0, "three muted outputs");
        }
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".wav");
        try
        {
            using (var writer = new WaveFileWriter(path, new WaveFormat(44100, 16, 1))) writer.Write(new byte[88200], 0, 88200);
            var file = new Engine(pair[0].Id, pair[1].Id, Source.File, path);
            file.Run().GetAwaiter().GetResult();
            Check(file.SentA > 48000 && file.SentB > 48000, "44.1k mono file decode and dual playback");
        }
        finally { File.Delete(path); }
        Check(initial == Device.Default(), "default unchanged");
        return log.ToString();
    }

    static void CheckTracking(Action<bool, string> check)
    {
        var clock = new QueueClock();
        clock.Sample(1000, 48000);
        clock.Sample(1010, 48000);
        clock.Sample(1020, 48960);
        check(clock.ConfirmedSlip == 0, "ignore one stale timestamp");
        for (int i = 0; i < 4; i++) clock.Sample(1040 + i * 10, (1025 + i * 10) * 48);
        check(clock.ConfirmedSlip == 720, "confirm 15 ms endpoint clock stall");
        clock.Consume();
        clock.Sample(3040, 480);
        check(clock.ConfirmedSlip == 0, "relearn after device clock reset");
        for (int i = 0; i < 100; i++) clock.Update(3360, 4080);
        check(Math.Abs(clock.Update(2880, 4080) - 3360) < 6 && clock.Update(3360, double.NaN) == 3360,
            "remove fixed driver latency and reject invalid clock estimates");
        var track = new Timeline(true);
        track.Put(.1f, .1f);
        for (int i = 0; i < 4320; i++) track.Put(0, 0);
        track.Put(.1f, .1f);
        check(track.Revision == 1 && track.CheckingTrack, "90 ms gap arms a track check");
        for (int i = 0; i < 110000; i++) track.Put(.02f, .02f);
        check(!track.CheckingTrack, "review window expires despite game audio");
        track.TrackChanged();
        check(track.CheckingTrack && track.Revision == 1 && track.ResetId == 0, "media hint alone never jumps or restarts");
        var guard = new ClockGuard();
        check(!guard.Observe(0, 360, true) && !guard.Observe(170, 360, true) && guard.Observe(185, 360, true),
            "track notification shortens confirmation, not the skew threshold");

        foreach (int ms in new[] { 5, 15, 35 })
        {
            var source = new Timeline(true);
            var m = new Mixer();
            var setting = new Mix(Delay: 148) { FineFrames = -48 };
            var output = new float[960];
            bool continuous = true;
            for (int tick = 0; tick < 250; tick++)
            {
                for (int i = 0; i < 480; i++) source.Put(.2f, .2f);
                if (tick == 150)
                {
                    source.TrackChanged();
                    for (int j = 0; j < ms * 48; j++) source.Put(.2f, .2f);
                }
                m.Fill(source, output, 3360, setting, slip: tick == 154 && ms >= 15 ? ms * 48 : 0);
                if (tick >= 150 && output.Any(x => x < .10f || !float.IsFinite(x))) continuous = false;
            }
            check(continuous && source.ResetId == 0 && Math.Abs(m.Presentation(3840) - source.End + 4560) < 48,
                $"gapless {ms} ms recovery within 1 ms in one second without a dropout");
        }
        var steady = new Timeline(true);
        var mixer = new Mixer();
        var block = new float[960];
        for (int i = 0; i < 9600; i++) steady.Put(.2f, .2f);
        mixer.Fill(steady, block, 3360, new Mix());
        for (int i = 0; i < 480; i++) steady.Put(.2f, .2f);
        mixer.Fill(steady, block, 3360, new Mix(), slip: 15 * 48);
        check(mixer.Presentation(3840) == steady.End - 4560, "reject uncorroborated position jump");
    }

    static void CheckCrossover(Action<bool, string> check)
    {
        foreach (int hz in new[] { 63, 100, 140, 165, 175, 200, 250 })
        {
            var source = new Timeline();
            var main = new Mixer();
            var sub = new Mixer();
            var a = new float[960];
            var c = new float[960];
            var layout = BassManagement.Route(new(Channel.SoftLeft), new(Channel.SoftRight), new(Channel.Bass),
                true, null, null, null, null, null, null);
            var left = layout.A;
            var bass = layout.C!;
            double energy = 0, reference = 0, product = 0;
            for (int block = 0; block < 60; block++)
            {
                for (int j = 0; j < 480; j++)
                {
                    float sample = .2f * (float)Math.Sin(source.End * 2 * Math.PI * hz / Timeline.Rate);
                    source.Put(sample, sample);
                }
                main.Fill(source, a, 3360, left);
                sub.Fill(source, c, 3360, bass);
                if (block < 10) continue;
                for (int i = 0; i < a.Length; i += 2)
                {
                    double sum = a[i] * 2 + c[i];
                    energy += sum * sum;
                    product += a[i] * c[i];
                    reference += .22 * .22 / 2;
                }
            }
            double db = 10 * Math.Log10(energy / reference);
            check(product > 0 && Math.Abs(db) < 1, $"matched 2.1 sum at {hz} Hz ({db:F2} dB)");
        }
    }
}
