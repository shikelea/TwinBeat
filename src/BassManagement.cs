// SPDX-License-Identifier: AGPL-3.0-only
using System;

namespace TwinBeat;

// All measurements are relative to A. Only the designated bass speaker gets
// fine timing and level correction, and only when automatic balance is on.
static class BassManagement
{
    internal static (Mix A, Mix B, Mix? C) Route(Mix a, Mix b, Mix? c, bool auto,
        double? midB, double? midC, double? lowB, double? lowC, int? fineB, int? fineC)
    {
        int subs = (a.Mode == Channel.Bass ? 1 : 0) + (b.Mode == Channel.Bass ? 1 : 0)
            + (c?.Mode == Channel.Bass ? 1 : 0);
        if (subs != 1) return (a, b, c);
        int sub = a.Mode == Channel.Bass ? 0 : b.Mode == Channel.Bass ? 1 : 2;
        if ((sub == 0 ? a : sub == 1 ? b : c!).Volume == 0) return (a, b, c);
        int first = sub == 0 ? 1 : 0;
        int other = c == null ? first : sub == 2 ? 1 : 2;
        float cut = 1;
        int fine = 0;
        if (auto && lowB.HasValue && (c == null || lowC.HasValue))
        {
            if (midB.HasValue && (c == null || midC.HasValue))
            {
                var gains = Engine.Trims(midB.Value, c == null ? 0 : midC!.Value, 6);
                double Level(int i) => i switch {
                    0 => 20 * Math.Log10(gains.A),
                    1 => lowB.Value + 20 * Math.Log10(gains.B),
                    _ => lowC!.Value + 20 * Math.Log10(gains.C)
                };
                // Leave 3 dB for reinforcement. Avoid overreacting to room modes
                // measured at one point and never turn up a weak speaker.
                double excess = Level(sub) - (Level(first) + Level(other)) / 2 - 3;
                cut = (float)Math.Pow(10, -Math.Clamp(.65 * excess, 0, 6) / 20);
            }
            if (fineB.HasValue && (c == null || fineC.HasValue))
            {
                int Phase(int i) => i == 0 ? 0 : (i == 1 ? fineB : fineC)!.Value;
                int delta = Phase(sub) - (Phase(first) + Phase(other)) / 2;
                if (Math.Abs(delta) <= 96) fine = delta;
            }
        }
        Mix Map(Mix m) => m with {
            Crossed = c != null || m.Mode != Channel.Bass && m.Mode != Channel.Main,
            FineFrames = m.Mode == Channel.Bass ? fine : 0,
            BassTrim = m.Mode == Channel.Bass ? cut : 1
        };
        return (Map(a), Map(b), c == null ? null : Map(c));
    }
}
