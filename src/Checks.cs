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
        Check(!CableSetup.Valid([1, 2, 3]), "reject modified setup archive");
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
            Check(Math.Round(info.DifferenceMs) == diff && Math.Abs(info.DifferenceDb) < .1, "sync " + diff + "ms");
        }
        bool rejected = false;
        try { Probe.Estimate(new float[Probe.Length]); } catch (InvalidOperationException) { rejected = true; }
        Check(rejected, "reject silence");
        float[] data = new float[Probe.Length];
        for (int i = 0; i < data.Length; i++) data[i] = Probe.Signal(i - 22000, 0) + (i < Probe.First + 4 * Probe.Gap ? 2 : .5f) * Probe.Signal(i - 21568, 1);
        var result = Probe.Analyze(data);
        Check(Math.Abs(result.DifferenceDb - 6.02) < .1 && result.BassDifferenceDb is < -5.9 && result.DifferenceMs == -9, "different mid and bass responses");
        var noisy = new Random(717);
        for (int i = 0; i < data.Length; i++) data[i] = (float)noisy.NextDouble() - .5f;
        rejected = false;
        try { Probe.Analyze(data); } catch (InvalidOperationException) { rejected = true; }
        Check(rejected, "reject unrelated noise");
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
}
