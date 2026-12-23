using System.Collections.Generic;
using UnityEngine;

namespace LumaRig.EditorTools
{
    /// <summary>Turns a LumaTruss component's settings into runs of truss, a mesh, and places to hang fixtures.</summary>
    public static class TrussBuilder
    {
        /// <summary>A continuous piece. Corners of a non-curved run get a corner block.</summary>
        public class Run
        {
            public List<Vector3> points = new List<Vector3>();
            public bool closed, curved, hang = true;
            public Run(params Vector3[] p) { points.AddRange(p); }
        }

        public static List<Run> Runs(LumaTruss t)
        {
            float w = t.width, h = t.height, d = t.depth, s = Mathf.Max(t.profileSize, 0.05f);
            var runs = new List<Run>();
            Vector3 a, b;
            switch (t.shape)
            {
                case LumaTrussShape.Straight:
                    runs.Add(new Run(new Vector3(-w / 2, 0, 0), new Vector3(w / 2, 0, 0))); break;
                case LumaTrussShape.Tower:
                    runs.Add(new Run(Vector3.zero, new Vector3(0, h, 0)) { hang = false }); break;
                case LumaTrussShape.Goalpost:
                    runs.Add(new Run(new Vector3(-w / 2, 0, 0), new Vector3(-w / 2, h, 0), new Vector3(w / 2, h, 0), new Vector3(w / 2, 0, 0))); break;
                case LumaTrussShape.StageRoof:
                    runs.Add(new Run(new Vector3(-w / 2, h, -d / 2), new Vector3(w / 2, h, -d / 2), new Vector3(w / 2, h, d / 2), new Vector3(-w / 2, h, d / 2)) { closed = true });
                    for (int i = 1; i <= t.crossBars; i++)
                    {
                        float z = -d / 2 + d * i / (t.crossBars + 1);
                        runs.Add(new Run(new Vector3(-w / 2 + s / 2, h, z), new Vector3(w / 2 - s / 2, h, z)));
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        a = new Vector3(i < 2 ? -w / 2 : w / 2, 0, i % 2 == 0 ? -d / 2 : d / 2); b = a + Vector3.up * (h - s / 2);
                        runs.Add(new Run(a, b) { hang = false });
                    }
                    break;
                case LumaTrussShape.Rectangle:
                    runs.Add(new Run(new Vector3(-w / 2, 0, -d / 2), new Vector3(w / 2, 0, -d / 2), new Vector3(w / 2, 0, d / 2), new Vector3(-w / 2, 0, d / 2)) { closed = true }); break;
                case LumaTrussShape.Circle:
                    runs.Add(Arc(w / 2, 0, 360, 48)); break;
                case LumaTrussShape.HalfCircle:
                    runs.Add(Arc(w / 2, 0, 180, 24)); break;
                case LumaTrussShape.Arch:
                    var arch = new Run { curved = true, hang = false };
                    for (int i = 0; i <= 28; i++) { float k = Mathf.PI * i / 28; arch.points.Add(new Vector3(-Mathf.Cos(k) * w / 2, Mathf.Sin(k) * h, 0)); }
                    runs.Add(arch); break;
            }
            return runs;
        }

        static Run Arc(float r, float from, float to, int steps)
        {
            var run = new Run { curved = true, closed = to - from > 359 };
            for (int i = 0; i < (run.closed ? steps : steps + 1); i++) { float k = (from + (to - from) * i / steps) * Mathf.Deg2Rad; run.points.Add(new Vector3(Mathf.Cos(k) * r, 0, Mathf.Sin(k) * r)); }
            return run;
        }

        /// <summary>Corner offsets of the main tubes, in the (side, up) plane of the run.</summary>
        static Vector2[] Chords(LumaTrussProfile p, float s)
        {
            float h = s / 2;
            switch (p)
            {
                case LumaTrussProfile.Pipe: return new[] { Vector2.zero };
                case LumaTrussProfile.Ladder: return new[] { new Vector2(0, -h), new Vector2(0, h) };
                case LumaTrussProfile.Triangle: return new[] { new Vector2(-h, h * 0.8f), new Vector2(h, h * 0.8f), new Vector2(0, -h * 0.932f) };
                default: return new[] { new Vector2(-h, -h), new Vector2(-h, h), new Vector2(h, h), new Vector2(h, -h) };
            }
        }

        public static MeshKit Build(LumaTruss t)
        {
            var m = new MeshKit();
            float s = Mathf.Max(t.profileSize, 0.05f), tube = Mathf.Clamp(s * 0.085f, 0.012f, 0.03f);
            if (t.profile == LumaTrussProfile.Pipe) tube = 0.024f;
            var chords = Chords(t.profile, s);
            foreach (var run in Runs(t))
            {
                if (run.curved) { Curve(m, run, chords, s, tube); continue; }
                int n = run.points.Count, legs = run.closed ? n : n - 1;
                for (int i = 0; i < legs; i++)
                {
                    Vector3 a = run.points[i], b = run.points[(i + 1) % n], dir = (b - a).normalized;
                    if (t.profile != LumaTrussProfile.Pipe)
                    {
                        if (run.closed || i > 0) a += dir * s / 2;
                        if (run.closed || i < legs - 1) b -= dir * s / 2;
                    }
                    Straight(m, a, b, chords, s, tube);
                }
                if (t.profile != LumaTrussProfile.Pipe)
                    for (int i = run.closed ? 0 : 1; i < (run.closed ? n : n - 1); i++) Corner(m, run.points[i], s, tube);
                if (t.basePlates) foreach (var p in run.points) if (Mathf.Abs(p.y) < 0.001f && !run.hang || t.shape == LumaTrussShape.Goalpost && Mathf.Abs(p.y) < 0.001f)
                    BasePlate(m, p, chords, s, tube);
            }
            return m;
        }

        static void Frame(Vector3 dir, out Vector3 side, out Vector3 up)
        {
            side = Mathf.Abs(dir.y) > 0.99f ? Vector3.right : Vector3.Cross(Vector3.up, dir).normalized;
            up = Vector3.Cross(dir, side);
        }

        const int TubeSides = 9, BraceSides = 5;

        /// <summary>Welded brace. End frames get a flare where they meet the main tubes, the many diagonals stay simple.</summary>
        static void Brace(MeshKit m, Vector3 a, Vector3 b, float r, bool flare = false)
        {
            float len = Vector3.Distance(a, b);
            if (len < 0.02f) return;
            if (!flare) { m.Tube(a, b, r, r, BraceSides, false); return; }
            float w = Mathf.Min(r * 2.2f, len * 0.2f);
            m.Loft(a, (b - a) / len, 7, new Ring(0, r * 1.45f), new Ring(w, r), new Ring(len - w, r), new Ring(len, r * 1.45f));
        }

        /// <summary>Coupler where two sections meet: two collars, the seam, and the locking pins.</summary>
        static void Coupler(MeshKit m, Vector3 p, Vector3 dir, Vector3 side, float tube)
        {
            float r = tube * 1.32f;
            m.Loft(p - dir * 0.062f, dir, TubeSides, new Ring(0, tube), new Ring(0.006f, r), new Ring(0.0595f, r), new Ring(0.062f, r * 0.88f), new Ring(0.0645f, r), new Ring(0.118f, r), new Ring(0.124f, tube));
            if (MeshKit.Detail >= 1) foreach (float k in new[] { -0.032f, 0.032f }) m.Tube(p + dir * k - side * r * 1.3f, p + dir * k + side * r * 1.45f, tube * 0.3f, tube * 0.24f, 6);
        }

        static void Straight(MeshKit m, Vector3 a, Vector3 b, Vector2[] chords, float s, float tube)
        {
            float len = Vector3.Distance(a, b);
            if (len < 0.02f) return;
            Vector3 dir = (b - a) / len, side, up;
            Frame(dir, out side, out up);
            foreach (var c in chords) m.Tube(a + side * c.x + up * c.y, b + side * c.x + up * c.y, tube, tube, TubeSides, chords.Length == 1);
            if (chords.Length < 2) return;

            // sections of about two metres, each framed at both ends and joined by couplers
            int sections = Mathf.Max(1, Mathf.RoundToInt(len / 2f));
            float part = len / sections;
            int faces = chords.Length == 2 ? 1 : chords.Length, bays = Mathf.Max(1, Mathf.RoundToInt((part - 0.16f) / (s * 1.55f)));
            for (int k = 0; k < sections; k++)
            {
                float from = part * k + (k > 0 ? 0.085f : tube), to = part * (k + 1) - (k < sections - 1 ? 0.085f : tube);
                for (int f = 0; f < faces; f++)
                {
                    Vector2 p = chords[f], q = chords[(f + 1) % chords.Length];
                    Vector3 pa = a + side * p.x + up * p.y, qa = a + side * q.x + up * q.y, inset = (qa - pa).normalized * tube * 0.8f;
                    pa += inset; qa -= inset;
                    for (int i = 0; i < bays; i++)
                    {
                        float x0 = from + (to - from) * i / bays, xm = from + (to - from) * (i + 0.5f) / bays, x1 = from + (to - from) * (i + 1) / bays;
                        Brace(m, pa + dir * (x0 + 0.012f), qa + dir * (xm - 0.012f), tube * 0.42f);
                        Brace(m, qa + dir * (xm + 0.012f), pa + dir * (x1 - 0.012f), tube * 0.42f);
                    }
                    Brace(m, pa + dir * from, qa + dir * from, tube * 0.55f, true);
                    Brace(m, pa + dir * to, qa + dir * to, tube * 0.55f, true);
                }
                if (k > 0) foreach (var c in chords) Coupler(m, a + side * c.x + up * c.y + dir * (part * k), dir, side, tube);
            }
        }

        static void Corner(MeshKit m, Vector3 c, float s, float tube)
        {
            float h = s / 2;
            for (int axis = 0; axis < 3; axis++)
                for (int k = 0; k < 4; k++)
                {
                    float u = (k & 1) == 0 ? -h : h, v = (k & 2) == 0 ? -h : h;
                    Vector3 o = axis == 0 ? new Vector3(0, u, v) : axis == 1 ? new Vector3(u, 0, v) : new Vector3(u, v, 0);
                    Vector3 d = axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward;
                    m.Tube(c + o - d * (h + tube), c + o + d * (h + tube), tube, tube, TubeSides, false);
                    foreach (int e in new[] { -1, 1 }) m.Loft(c + o + d * (e * h), d * e, TubeSides, new Ring(-0.045f, tube), new Ring(-0.04f, tube * 1.32f), new Ring(0.004f, tube * 1.32f), new Ring(0.006f, 0.0001f));
                }
        }

        static void BasePlate(MeshKit m, Vector3 p, Vector2[] chords, float s, float tube)
        {
            m.RoundBox(p + Vector3.up * 0.009f, new Vector3(s * 2.1f, 0.018f, s * 2.1f), 0.004f);
            foreach (var c in chords) m.Loft(p + new Vector3(c.x, 0.016f, c.y), Vector3.up, TubeSides, new Ring(0, tube * 2f), new Ring(0.008f, tube * 1.9f), new Ring(0.012f, tube * 1.35f), new Ring(0.05f, tube * 1.3f), new Ring(0.056f, tube));
            for (int i = 0; i < 4; i++)
            {
                Vector3 bolt = p + new Vector3((i & 1) * 2 - 1, 0, (i & 2) - 1) * s * 0.93f;
                m.Tube(bolt + Vector3.up * 0.016f, bolt + Vector3.up * 0.028f, 0.012f, 0.012f, 6);
            }
        }

        static void Curve(MeshKit m, Run run, Vector2[] chords, float s, float tube)
        {
            int n = run.points.Count, legs = run.closed ? n : n - 1;
            var rings = new Vector3[n][];
            for (int i = 0; i < n; i++)
            {
                Vector3 prev = run.closed ? run.points[(i + n - 1) % n] : run.points[Mathf.Max(i - 1, 0)], next = run.closed ? run.points[(i + 1) % n] : run.points[Mathf.Min(i + 1, n - 1)];
                Vector3 dir = (next - prev).normalized, side, up;
                // keep one frame along the curve: vertical arches lie in XY, rings in XZ
                bool vertical = Mathf.Abs(run.points[0].z - run.points[n / 2].z) < 0.001f && Mathf.Abs(run.points[n / 2].y - run.points[0].y) > 0.001f;
                side = vertical ? Vector3.forward : Vector3.Cross(Vector3.up, dir).normalized;
                up = Vector3.Cross(dir, side);
                rings[i] = new Vector3[chords.Length];
                for (int c = 0; c < chords.Length; c++) rings[i][c] = run.points[i] + side * chords[c].x + up * chords[c].y;
            }
            int faces = chords.Length == 1 ? 0 : chords.Length == 2 ? 1 : chords.Length;
            for (int c = 0; c < chords.Length; c++)
            {
                var path = new List<Vector3>();
                foreach (var ring in rings) path.Add(ring[c]);
                m.Sweep(path, tube, TubeSides, run.closed);
            }
            for (int i = 0; i < legs; i++)
            {
                var p = rings[i]; var q = rings[(i + 1) % n];
                for (int f = 0; f < faces; f++)
                {
                    int g = (f + 1) % chords.Length;
                    bool flip = i % 2 == 1;
                    Brace(m, flip ? p[g] : p[f], flip ? q[f] : q[g], tube * 0.42f);
                    if (i % 4 == 0) Brace(m, p[f], p[g], tube * 0.5f);
                }
            }
        }

        /// <summary>Evenly spaced hanging points under every horizontal piece. A fixture placed there has its long side along the truss.</summary>
        public static List<Pose> HangPoints(LumaTruss t, int count)
        {
            var legs = new List<KeyValuePair<Vector3, Vector3>>();
            float total = 0, s = Mathf.Max(t.profileSize, 0.05f);
            foreach (var run in Runs(t))
            {
                if (!run.hang) continue;
                int n = run.points.Count, c = run.closed ? n : n - 1;
                for (int i = 0; i < c; i++)
                {
                    Vector3 a = run.points[i], b = run.points[(i + 1) % n];
                    if (Mathf.Abs(b.y - a.y) > 0.01f) continue;
                    legs.Add(new KeyValuePair<Vector3, Vector3>(a, b)); total += Vector3.Distance(a, b);
                }
            }
            var result = new List<Pose>();
            // the clamp closes around a bottom tube, so hang from that tube and not from the middle of the truss
            Vector2 tube = Vector2.zero;
            foreach (var c in Chords(t.profile, s)) if (c.y < tube.y - 0.001f) tube = c;
            for (int i = 0; i < count && legs.Count > 0; i++)
            {
                float at = total * (i + 0.5f) / count;
                foreach (var leg in legs)
                {
                    float len = Vector3.Distance(leg.Key, leg.Value);
                    if (at > len) { at -= len; continue; }
                    Vector3 dir = (leg.Value - leg.Key) / len;
                    result.Add(new Pose(leg.Key + dir * at + Vector3.Cross(Vector3.up, dir).normalized * tube.x + Vector3.up * (tube.y - Housings.ClampHeight), Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up), Vector3.up)));
                    break;
                }
            }
            return result;
        }
    }
}
