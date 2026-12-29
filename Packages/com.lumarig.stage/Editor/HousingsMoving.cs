using UnityEngine;
using F = LumaRig.EditorTools.Finish;

namespace LumaRig.EditorTools
{
    /// <summary>Scanners, strobes, cyc light and star projector.</summary>
    public static partial class Housings
    {
        // ---------------- scanners ----------------
        /// <summary>
        /// Mirror below its small motor. The mirror turns half as far as the beam, as a real one does.
        /// The motor stays above the space the mirror turns in, and the glass sits in front of the shaft, so they never meet.
        /// </summary>
        /// <param name="roof">Height of the hood above the middle of the mirror.</param>
        static void Mirror(FixtureDef d, Vector3 at, float w, float l, float roof, float mirrorPart, float beamPart, float radius)
        {
            var m = d.body;
            const float front = 0.011f; // from the shaft to the glass
            var q = Quaternion.Euler(-45, 0, 0);
            float low = l / 2 + 0.003f;
            d.Move(0, Vector3.zero);
            m.finish = F.Dark; m.Tube(at + Up * roof, at + Up * low, w * 0.24f, w * 0.22f, 18);
            m.finish = F.Steel; m.Tube(at + Up * low, at, 0.004f, 0.004f, 10, false);
            d.Move(mirrorPart, at);
            m.finish = F.Dark; m.RoundBox(at + q * V(0, 0.004f - front, 0), V(w * 1.04f, 0.005f, l * 1.03f), 0.002f, q);
            m.Tube(at - X * w * 0.16f, at + X * w * 0.16f, 0.0065f, 0.0065f, 12); // hinge
            m.finish = F.Bright.WithSpill(1.1f); m.RoundBox(at + q * V(0, 0.0005f - front, 0), V(w, 0.004f, l), 0.0015f, q);
            d.Move(beamPart, at);
            d.Emit(at + Down * 0.012f, radius, null, null);
            m.finish = F.Coat;
        }

        /// <summary>Turns a finished housing half way round, so its mirror looks toward -Z like the displays and tilted beams do.</summary>
        static void FaceFront(FixtureDef d)
        {
            var m = d.body;
            for (int i = 0; i < m.verts.Count; i++)
            {
                m.verts[i] = Turn(m.verts[i]); m.normals[i] = Turn(m.normals[i]);
                Vector4 p = m.uv3[i]; m.uv3[i] = new Vector4(-p.x, p.y, -p.z, p.w);
            }
            foreach (var e in d.emitters) { e.pos = Turn(e.pos); e.dir = Turn(e.dir); e.pivot = Turn(e.pivot); }
        }
        static Vector3 Turn(Vector3 v) { return V(-v.x, v.y, -v.z); }

        /// <summary>Recessed lens that shines sideways onto a mirror.</summary>
        static void SideLens(FixtureDef d, Vector3 at, Vector3 dir, float r)
        {
            var m = d.body;
            m.finish = F.Dark; m.Loft(at, dir, 24, R(-0.012f, r * 1.32f), R(0.014f, r * 1.32f), R(0.018f, r * 1.24f), R(0.018f, r * 1.05f), R(0.004f, r * 1.02f).In(F.Barrel));
            m.Lens(at + dir * 0.004f, dir, r * 1.02f, 0.5f, LensType.Glass, r * 0.25f, 24);
            m.finish = F.Coat;
        }

        public static void Scanner(FixtureDef d)
        {
            var m = d.body;
            Clamp(d, 0);
            const float y = -0.15f, half = 0.125f;
            m.finish = F.Dark; m.Bracket(half + 0.018f, -0.02f, y - 0.02f, 0.045f, 0.006f);
            m.Knob(V(half + 0.022f, y, 0), X, 0.026f); m.Knob(V(-half - 0.022f, y, 0), -X, 0.026f);
            m.finish = F.Coat;
            m.Loft(V(0, y, -0.3f), Z, 32, Q(0, 0.001f, 0.001f, 7), Q(0, 0.095f, 0.085f, 7), Q(0.018f, 0.118f, 0.105f, 7), Q(0.2f, half, 0.112f, 7), Q(0.31f, half, 0.112f, 7), Q(0.365f, 0.098f, 0.088f, 6), Q(0.365f, 0.06f, 0.06f, 3));
            foreach (int s in new[] { -1, 1 })
            {
                m.finish = F.Trim;
                m.Plate(V(s * (half + 0.001f), y, 0), Z, Up, 0.008f, 0.003f, new Vector2(-0.25f, -0.06f), new Vector2(-0.05f, -0.075f), new Vector2(0.03f, -0.04f), new Vector2(0.03f, 0.05f), new Vector2(-0.05f, 0.075f), new Vector2(-0.25f, 0.06f));
                Vents(m, V(s * (half + 0.0056f), y, -0.17f), V(0, 0, 0.13f), V(0, 0.085f, 0), 9);
            }
            m.finish = F.Dark; m.Fins(V(0, y + 0.1f, -0.15f), V(0.17f, 0, 0), V(0, 0, 0.24f), V(0, 0.026f, 0), 13, 0.004f);
            m.Fins(V(0, y - 0.1f, -0.17f), V(0.17f, 0, 0), V(0, 0, 0.2f), V(0, -0.02f, 0), 13, 0.004f);
            // fan and display on the back
            m.Loft(V(0, y + 0.018f, -0.3f), -Z, 26, R(-0.002f, 0.045f), R(0.006f, 0.044f), R(0.006f, 0.039f), R(0.001f, 0.038f).In(F.Seam), R(0.001f, 0.0001f));
            m.finish = F.Steel; for (int i = 1; i < 4; i++) m.Loft(V(0, y + 0.018f, -0.3065f), -Z, 24, R(0, i * 0.0105f), R(0.0015f, i * 0.0105f + 0.0015f), R(0, i * 0.0105f + 0.003f));
            Display(m, V(0, y - 0.054f, -0.302f), 0.1f);
            SideLens(d, V(0, y, 0.066f), Z, 0.047f);
            // hood around the mirror, lit from below by the beam
            m.RoundBox(V(0, y + 0.1f, 0.15f), V(0.238f, 0.014f, 0.24f), 0.005f);
            m.finish = F.Leaf.WithSpill(0.9f);
            m.Quad(V(-0.108f, y + 0.0925f, 0.055f), V(0.108f, y + 0.0925f, 0.055f), V(0.108f, y + 0.0925f, 0.262f), V(-0.108f, y + 0.0925f, 0.262f));
            foreach (int s in new[] { -1, 1 })
            {
                m.finish = F.Coat; m.Plate(V(s * 0.114f, y, 0), Z, Up, 0.009f, 0.003f, new Vector2(0.03f, -0.075f), new Vector2(0.1f, -0.06f), new Vector2(0.265f, 0.045f), new Vector2(0.268f, 0.102f), new Vector2(0.03f, 0.102f));
                m.Screw(V(s * 0.1185f, y + 0.07f, 0.09f), X * s); m.Screw(V(s * 0.1185f, y + 0.08f, 0.24f), X * s);
            }
            Mirror(d, V(0, y, 0.17f), 0.108f, 0.13f, 0.093f, 7, 5, 0.045f); // turns about itself, not about the clamp
            FaceFront(d);
            d.drop = 0.27f;
        }

        public static void RollerScanner(FixtureDef d)
        {
            var m = d.body;
            Clamp(d, -0.09f, 0.09f);
            const float r = 0.19f, y = -0.225f, w = 0.27f;
            m.finish = F.Dark; m.Bracket(w / 2 + 0.028f, -0.02f, y - 0.02f, 0.05f, 0.006f);
            m.Knob(V(w / 2 + 0.032f, y, 0), X, 0.028f); m.Knob(V(-w / 2 - 0.032f, y, 0), -X, 0.028f);
            // six-sided shell, bottom side open
            var p = new Vector2[6];
            for (int i = 0; i < 6; i++) { float a = (-60 + i * 60) * Mathf.Deg2Rad; p[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
            for (int i = 0; i < 5; i++)
            {
                Vector2 a = p[i], b = p[i + 1];
                Vector3 mid = V(0, y + (a.y + b.y) / 2, (a.x + b.x) / 2), n = V(0, (a.y + b.y) / 2, (a.x + b.x) / 2).normalized, along = V(0, b.y - a.y, b.x - a.x);
                var q = Quaternion.LookRotation(along.normalized, n);
                m.finish = F.Coat; m.RoundBox(mid - n * 0.006f, V(w, 0.014f, along.magnitude + 0.006f), 0.005f, q);
                m.finish = F.Leaf.WithSpill(0.5f); m.Box(mid - n * 0.0145f, V(w * 0.96f, 0.002f, along.magnitude * 0.96f), q);
                if (i == 0 || i == 4) continue;
                m.finish = F.Trim; m.RoundBox(mid + n * 0.004f, V(w * 0.72f, 0.008f, along.magnitude * 0.62f), 0.003f, q);
                m.finish = F.Dark; for (int k = -3; k <= 3; k++) m.Box(mid + n * 0.012f + X * (k * w * 0.09f), V(0.004f, 0.012f, along.magnitude * 0.52f), q);
            }
            foreach (int s in new[] { -1, 1 })
            {
                var side = new Vector2[6]; for (int i = 0; i < 6; i++) side[i] = p[i] * 1.02f;
                m.finish = F.Coat; m.Plate(V(s * (w / 2 + 0.004f), y, 0), Z, Up, 0.012f, 0.004f, side);
                m.finish = F.Trim; m.Loft(V(s * (w / 2 + 0.009f), y, 0), X * s, 30, R(0, 0.105f), R(0.006f, 0.1f), R(0.006f, 0.0001f));
                for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; m.Screw(V(s * (w / 2 + 0.015f), y + Mathf.Sin(a) * 0.082f, Mathf.Cos(a) * 0.082f), X * s); }
                // flap beside the opening
                Vector3 hinge = V(0, y - r * 0.866f, s * r * 0.5f), leaf = V(0, -0.8f, s * 0.6f).normalized;
                m.finish = F.Leaf; m.Plate(hinge, X, leaf, 0.004f, 0.0015f, new Vector2(-w * 0.49f, 0), new Vector2(w * 0.49f, 0), new Vector2(w * 0.42f, 0.085f), new Vector2(-w * 0.42f, 0.085f));
                m.finish = F.Steel; foreach (int t in new[] { -1, 1 }) m.Tube(hinge + X * (t * w * 0.3f - 0.015f), hinge + X * (t * w * 0.3f + 0.015f), 0.005f, 0.005f, 8);
                m.finish = F.Dark; m.Tube(V(s * w * 0.46f, y - 0.05f, 0), V(s * w * 0.36f, y - 0.05f, 0), 0.03f, 0.03f, 18);
            }
            // rolling drum: eight long mirrors between two rims
            var axis = V(0, y - 0.05f, 0);
            d.Move(9, axis);
            for (int i = 0; i < 8; i++)
            {
                var q = Quaternion.Euler(i * 45, 0, 0);
                m.finish = F.Bright.WithSpill(1.2f); m.RoundBox(axis + q * V(0, -0.074f, 0), V(w * 0.66f, 0.005f, 0.058f), 0.002f, q);
            }
            m.finish = F.Dark; foreach (int s in new[] { -1, 1 }) m.Loft(axis + X * (s * w * 0.33f), X * s, 26, R(-0.002f, 0.0001f), R(-0.002f, 0.083f), R(0.006f, 0.083f), R(0.008f, 0.078f), R(0.008f, 0.0001f));
            m.finish = F.Coat;
            d.Move(2, axis); d.Emit(axis + Down * 0.08f, 0.055f, null, null);
            d.drop = 0.5f;
        }

        public static void ScannerBar(FixtureDef d)
        {
            var m = d.body;
            Clamp(d, -0.25f, 0.25f);
            const float y = -0.08f, c = y - 0.115f; // c: height of lenses and mirrors
            m.RoundBox(V(0, y, 0), V(1.16f, 0.1f, 0.12f), 0.014f);
            m.finish = F.Trim; foreach (int s in new[] { -1, 1 }) m.RoundBox(V(s * 0.582f, y, 0), V(0.014f, 0.108f, 0.128f), 0.005f);
            m.finish = F.Seam; foreach (int s in new[] { -1, 1 }) m.Box(V(0, y + 0.012f, s * 0.06f), V(1.12f, 0.004f, 0.0014f));
            m.finish = F.Dark; m.Fins(V(0, y + 0.049f, 0), V(0, 0, 0.09f), V(0.4f, 0, 0), V(0, 0.014f, 0), 7, 0.004f);
            Display(m, V(0.2f, y, -0.062f), 0.1f); Sockets(m, V(0.21f, y, 0.0595f), 0.036f);
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 0.43f; d.Move(0, Vector3.zero);
                m.finish = F.Coat; m.Loft(V(x, c, -0.14f), Z, 24, R(0, 0.0001f), R(0, 0.04f), R(0.01f, 0.048f), R(0.09f, 0.05f), R(0.11f, 0.044f), R(0.13f, 0.044f));
                m.finish = F.Dark; for (int k = 0; k < 4; k++) m.Loft(V(x, c, -0.12f + k * 0.014f), Z, 22, R(0, 0.048f), R(0, 0.058f), R(0.005f, 0.058f), R(0.005f, 0.048f));
                m.RoundBox(V(x, y - 0.06f, -0.07f), V(0.03f, 0.04f, 0.08f), 0.005f);
                SideLens(d, V(x, c, -0.006f), Z, 0.033f);
                m.RoundBox(V(x, y - 0.052f, 0.07f), V(0.142f, 0.01f, 0.15f), 0.004f);
                foreach (int s in new[] { -1, 1 }) m.Plate(V(x + s * 0.068f, y - 0.05f, 0), Z, Up, 0.006f, 0.002f, new Vector2(-0.005f, -0.09f), new Vector2(0.03f, -0.085f), new Vector2(0.14f, -0.015f), new Vector2(0.144f, 0), new Vector2(-0.005f, 0));
                Mirror(d, V(x, c, 0.075f), 0.07f, 0.09f, 0.0585f, i == 1 ? 8 : 7, i == 1 ? 6 : 5, 0.032f);
            }
            FaceFront(d);
            d.drop = 0.255f;
        }

        // ---------------- double-ended bar ----------------
        /// <summary>
        /// Five heads with a lens on both ends hang between the arms of a bar and tumble freely. Rings around the lenses glow,
        /// four honeycomb panels in the bar flash. Every head is its own part, so it can follow its neighbor a moment later.
        /// </summary>
        public static void DuoBar(FixtureDef d)
        {
            var m = d.body;
            const int heads = 5; const float step = 0.212f, w = heads * step + 0.03f, y = -0.083f, bh = 0.125f, bd = 0.13f, axis = -0.345f, half = 0.165f, r = 0.079f;
            Clamp(d, -0.36f, 0.36f);
            // the bar: box with a sloped front edge
            var prof = new[] { new Vector2(-bd / 2, -bh / 2), new Vector2(-bd / 2, bh * 0.3f), new Vector2(-bd * 0.36f, bh / 2), new Vector2(bd * 0.36f, bh / 2), new Vector2(bd / 2, bh * 0.3f), new Vector2(bd / 2, -bh / 2) };
            m.Plate(V(0, y, 0), Z, Up, w - 0.02f, 0.002f, prof);
            m.finish = F.Trim; foreach (int s in new[] { -1, 1 }) EndCap(m, V(s * w / 2, y, 0), prof, 1.05f);
            m.finish = F.Dark; m.Fins(V(0, y + bh / 2 + 0.004f, 0), V(0.5f, 0, 0), V(0, 0, bd * 0.6f), V(0, 0.012f, 0), 20, 0.004f);
            m.finish = F.Seam; m.Box(V(0, y - bh * 0.42f, 0), V(w * 0.98f, 0.003f, bd + 0.001f));
            m.finish = F.Coat; Display(m, V(w * 0.405f, y + 0.002f, -bd / 2 - 0.002f), 0.095f); Sockets(m, V(w * 0.36f, y, bd / 2 - 0.001f), 0.036f);
            for (int i = 0; i < 4; i++)
            {
                var p = V((i - 1.5f) * 0.187f - 0.105f, y + 0.002f, -bd / 2 - 0.0015f);
                m.finish = F.Trim; // frame around the panel
                foreach (int s in new[] { -1, 1 }) { m.Box(p + V(0, s * 0.0305f, -0.001f), V(0.146f, 0.005f, 0.006f)); m.Box(p + V(s * 0.0705f, 0, -0.001f), V(0.005f, 0.061f, 0.006f)); }
                d.Move(40 + i, p); m.FrontWindow(p, 0.137f, 0.057f, LensType.Flash);
                d.flashes.Add(new Emitter { pos = p + V(0, 0, -0.004f), dir = V(0, 0, -1), radius = 0.045f, part = 40 + i, pivot = p });
                d.Move(0, Vector3.zero);
            }
            d.flashes.Add(new Emitter { pos = V(-0.105f, y, -bd / 2 - 0.01f), dir = V(0, -0.25f, -1).normalized, radius = 0.12f, part = 44 });
            // arms between the heads
            for (int i = 0; i <= heads; i++)
            {
                float x = (i - heads / 2f) * step; bool end = i == 0 || i == heads;
                m.finish = F.Coat;
                m.Plate(V(x, 0, 0), Z, Up, 0.022f, 0.004f, new Vector2(-0.058f, y - bh / 2 + 0.004f), new Vector2(0.058f, y - bh / 2 + 0.004f), new Vector2(0.05f, axis + 0.03f), new Vector2(0.03f, axis - 0.035f), new Vector2(-0.03f, axis - 0.035f), new Vector2(-0.05f, axis + 0.03f));
                if (end) { float s = i == 0 ? -1 : 1; m.finish = F.Trim; m.Loft(V(x + s * 0.011f, axis, 0), X * s, 24, R(0, 0.026f), R(0.004f, 0.024f), R(0.004f, 0.0001f)); m.Screw(V(x + s * 0.011f, axis + 0.1f, 0.028f), X * s); m.Screw(V(x + s * 0.011f, axis + 0.1f, -0.028f), X * s); }
            }
            for (int i = 0; i < heads; i++)
            {
                var c = V((i - (heads - 1) / 2f) * step, axis, 0);
                foreach (int s in new[] { -1, 1 })
                {
                    Vector3 dir = Down * -s;
                    d.Move((s < 0 ? 20 : 30) + i, c);
                    // half a barrel: waist with cooling slots, then the lens drum with its glowing ring
                    m.finish = F.Coat;
                    m.Loft(c, dir, 30, R(0, r * 0.93f), R(0.016f, r * 0.93f), R(0.02f, r * 0.89f).In(F.Seam), R(0.027f, r * 0.89f), R(0.031f, r * 0.94f).In(F.Coat), R(0.039f, r * 0.94f), R(0.043f, r * 0.89f).In(F.Seam), R(0.05f, r * 0.89f), R(0.054f, r * 0.95f).In(F.Coat), R(0.085f, r), R(half - 0.004f, r), R(half, r * 0.98f));
                    m.Lens(c + dir * half, dir, r * 0.98f, 0.5f, LensType.Ring, 0, 30);
                    var tip = c + dir * (half + 0.0006f);
                    m.finish = F.Barrel; m.Loft(tip, dir, 28, R(0, 0.0001f), R(0, r * 0.74f)); // dark well inside the ring
                    m.finish = F.Trim.WithSpill(0.5f); m.Loft(tip, dir, 28, R(-0.001f, r * 0.77f), R(0.005f, r * 0.75f), R(0.005f, r * 0.7f), R(0.001f, r * 0.66f));
                    d.Emit(tip + dir * 0.001f, r * 0.64f, dir, LensType.Glass, 0.014f);
                }
                d.Move(20 + i, c); m.finish = F.Steel; m.Tube(c - X * (step / 2 - 0.011f), c + X * (step / 2 - 0.011f), 0.012f, 0.012f, 12, false);
            }
            d.accent = new Color(0.05f, 0.85f, 1);
            d.flash = new Color(1, 0.42f, 0.04f); d.flashLevel = 1;
            d.drop = -axis + half + 0.01f;
        }

        // ---------------- strobes ----------------
        /// <summary>Two-leg bracket: one leg up to the clamp, one folded back as a floor stand.</summary>
        static float DoubleBracket(FixtureDef d, float half, float drop)
        {
            var m = d.body;
            Clamp(d, 0);
            float py = -0.02f - drop;
            d.Move(1, V(0, py, 0)); m.finish = F.Steel;
            m.Bracket(half + 0.02f, -0.02f, py - 0.018f, 0.036f, 0.005f);
            m.Bracket(half + 0.026f, py + drop * 0.86f, py - 0.006f, 0.036f, 0.005f, 0.85f);
            m.Knob(V(half + 0.03f, py, 0), X, 0.026f); m.Knob(V(-half - 0.03f, py, 0), -X, 0.026f);
            d.Move(2, V(0, py, 0)); m.finish = F.Coat;
            return py;
        }

        public static void LedStrobe(FixtureDef d)
        {
            var m = d.body;
            const float w = 0.46f, h = 0.25f;
            float py = DoubleBracket(d, w / 2, 0.17f); var o = V(0, py, 0);
            // cast shell with round corners
            m.Loft(o, Down, 36, Q(-0.05f, 0.001f, 0.001f, 9), Q(-0.05f, w * 0.43f, h * 0.38f, 9), Q(-0.042f, w * 0.455f, h * 0.42f, 9), Q(-0.01f, w * 0.49f, h * 0.48f, 8), Q(0, w * 0.5f, h * 0.5f, 8), Q(0.03f, w * 0.5f, h * 0.5f, 8), Q(0.038f, w * 0.485f, h * 0.475f, 8), Q(0.038f, w * 0.465f, h * 0.435f, 9), Q(0.028f, w * 0.458f, h * 0.422f, 9).In(F.Barrel), Q(0.028f, 0.001f, 0.001f, 9));
            m.finish = F.Dark; m.Fins(o + V(0, 0.048f, 0), V(w * 0.8f, 0, 0), V(0, 0, h * 0.72f), V(0, 0.024f, 0), 30, 0.003f);
            m.finish = F.Coat; m.RoundBox(o + V(0, 0.066f, 0), V(0.17f, 0.045f, h * 0.55f), 0.01f); Sockets(m, o + V(0, 0.066f, h * 0.275f - 0.001f), 0.034f); Display(m, o + V(0, 0.066f, -h * 0.275f - 0.002f), 0.1f);
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * w * 0.219f;
                m.Window(o + V(x, -0.0295f, 0), w * 0.214f, h * 0.8f, i / 3f);
                d.Emit(o + V(x, -0.04f, 0), 0.07f, null, null);
                if (i > 0) { m.finish = F.Barrel; m.Box(o + V(x - w * 0.1095f, -0.031f, 0), V(0.003f, 0.006f, h * 0.8f)); }
            }
            d.drop = -py + 0.04f;
        }

        public static void ColorStrobe(FixtureDef d)
        {
            var m = d.body;
            const float w = 0.44f, h = 0.27f;
            float py = DoubleBracket(d, w / 2, 0.18f); var o = V(0, py, 0);
            m.RoundBox(o + Up * 0.012f, V(w, 0.075f, h), 0.012f);
            m.finish = F.Dark; m.Fins(o + V(0, 0.048f, 0), V(0, 0, h * 0.8f), V(w * 0.86f, 0, 0), V(0, 0.02f, 0), 17, 0.004f);
            m.finish = F.Coat; m.RoundBox(o + V(0, 0.066f, 0), V(0.2f, 0.04f, h * 0.5f), 0.01f); Sockets(m, o + V(0, 0.066f, h * 0.25f - 0.001f), 0.034f); Display(m, o + V(0, 0.066f, -h * 0.25f - 0.002f), 0.1f);
            Frame(m, o + V(0, -0.0245f, 0), w * 0.99f, h * 0.985f, 0.02f, 0.02f);
            m.Window(o + V(0, -0.03f, 0), w * 0.9f, h * 0.835f, 0.5f, LensType.ColorStrobe);
            d.Emit(o + Down * 0.046f, 0.12f, null, null);
            d.drop = -py + 0.045f;
        }

        public static void SlimStrobe(FixtureDef d)
        {
            var m = d.body;
            const float w = 0.5f, py = -0.13f;
            Clamp(d, 0);
            var o = V(0, py, 0);
            d.Move(1, o); m.finish = F.Dark; m.Bracket(w / 2 + 0.018f, -0.02f, py - 0.016f, 0.03f, 0.005f); m.Knob(V(w / 2 + 0.021f, py, 0), X, 0.018f); m.Knob(V(-w / 2 - 0.021f, py, 0), -X, 0.018f);
            d.Move(2, o); m.finish = F.Coat;
            var prof = new[] { new Vector2(-0.04f, 0.036f), new Vector2(0.04f, 0.036f), new Vector2(0.056f, 0.02f), new Vector2(0.056f, -0.03f), new Vector2(-0.056f, -0.03f), new Vector2(-0.056f, 0.02f) };
            m.Plate(o, Z, Up, w - 0.02f, 0.002f, prof);
            m.finish = F.Trim; foreach (int s in new[] { -1, 1 }) EndCap(m, o + X * (s * w / 2), prof, 1.07f);
            m.finish = F.Dark; m.Fins(o + V(0, 0.034f, 0), V(w * 0.8f, 0, 0), V(0, 0, 0.066f), V(0, 0.014f, 0), 26, 0.003f);
            m.finish = F.Trim.WithSpill(0.6f); // reflector lips
            foreach (int s in new[] { -1, 1 }) m.Plate(o + V(0, -0.03f, s * 0.044f), X, V(0, -1, s * 0.5f).normalized, 0.003f, 0.001f, new Vector2(-w * 0.48f, 0), new Vector2(w * 0.48f, 0), new Vector2(w * 0.48f, 0.024f), new Vector2(-w * 0.48f, 0.024f));
            for (int i = 0; i < 6; i++)
            {
                var p = o + V((i - 2.5f) * w * 0.16f, -0.0315f, 0);
                m.Window(p, w * 0.156f, 0.083f, i / 5f); d.Emit(p + Down * 0.012f, 0.045f, null, null);
            }
            Display(m, o + V(0.1f, -0.002f, -0.0585f), 0.06f); Sockets(m, o + V(0.1f, -0.003f, 0.0555f), 0.032f, 3);
            d.drop = 0.18f;
        }
        static void EndCap(MeshKit m, Vector3 at, Vector2[] profile, float grow)
        {
            var cap = new Vector2[profile.Length];
            for (int i = 0; i < cap.Length; i++) cap[i] = profile[i] * grow;
            m.Plate(at, Z, Up, 0.018f, 0.005f, cap);
        }

        public static void CapStrobe(FixtureDef d)
        {
            var m = d.body;
            Clamp(d, 0);
            m.Loft(V(0, -0.014f, 0), Down, 28, R(0, 0.0001f), R(0, 0.026f), R(0.012f, 0.032f), R(0.05f, 0.034f), R(0.056f, 0.052f), R(0.062f, 0.055f), R(0.082f, 0.055f), R(0.086f, 0.05f), R(0.086f, 0.0001f));
            m.finish = F.Dark; m.RadialFins(V(0, -0.045f, 0), 0.03f, 0.042f, 0.03f, 18, 0.003f);
            m.finish = F.Steel; m.Loft(V(0, -0.1f, 0), Down, 28, R(0, 0.048f), R(0.003f, 0.051f), R(0.006f, 0.048f));
            m.Cable(0.0035f, V(0.03f, -0.04f, 0), V(0.07f, -0.035f, 0), V(0.05f, 0, 0.03f), V(0.02f, 0.01f, 0.045f));
            d.Emit(V(0, -0.104f, 0), 0.046f, null, LensType.Lamp, 0.045f);
            d.drop = 0.15f;
        }

        // ---------------- rebuilt older fixtures ----------------
        public static void CycLight(FixtureDef d)
        {
            var m = d.body;
            const float w = 0.46f;
            float py = Hanger(d, w / 2, 0.19f); var o = V(0, py, 0);
            // asymmetric wedge, deep at the back
            var prof = new[] { new Vector2(-0.12f, -0.075f), new Vector2(-0.125f, 0.03f), new Vector2(-0.085f, 0.095f), new Vector2(0.02f, 0.1f), new Vector2(0.11f, 0.03f), new Vector2(0.125f, -0.075f) };
            m.Plate(o, Z, Up, w - 0.024f, 0.002f, prof);
            m.finish = F.Trim; foreach (int s in new[] { -1, 1 }) EndCap(m, o + X * (s * (w / 2 - 0.008f)), prof, 1.04f);
            m.finish = F.Dark; m.Fins(o + V(0, 0.097f, -0.032f), V(w * 0.84f, 0, 0), V(0, 0, 0.1f), V(0, 0.022f, 0), 28, 0.003f);
            Frame(m, o + V(0, -0.074f, 0), w * 0.94f, 0.235f, 0.014f, 0.014f);
            m.finish = F.Barrel; m.Quad(o + V(-w * 0.44f, -0.0765f, -0.1f), o + V(w * 0.44f, -0.0765f, -0.1f), o + V(w * 0.44f, -0.0765f, 0.1f), o + V(-w * 0.44f, -0.0765f, 0.1f));
            for (int y = 0; y < 2; y++) for (int x = 0; x < 6; x++) Cell(m, o + V((x - 2.5f) * 0.068f, -0.078f, (y - 0.5f) * 0.088f), 0.031f, 0.5f);
            m.finish = F.Leaf; m.Plate(o + V(0, -0.078f, 0.118f), X, V(0, -0.9f, 0.45f).normalized, 0.003f, 0.001f, new Vector2(-w * 0.46f, 0), new Vector2(w * 0.46f, 0), new Vector2(w * 0.46f, 0.1f), new Vector2(-w * 0.46f, 0.1f));
            m.finish = F.Coat; Display(m, o + V(0, 0, -0.1245f), 0.1f);
            d.Emit(o + Down * 0.088f, 0.1f, null, null);
            d.drop = -py + 0.17f;
        }

        public static void StarProjector(FixtureDef d)
        {
            var m = d.body;
            Clamp(d, 0);
            m.Loft(V(0, -0.018f, 0), Down, 30, R(0, 0.0001f), R(0, 0.09f), R(0.012f, 0.102f), R(0.03f, 0.105f), R(0.032f, 0.1f).In(F.Seam), R(0.036f, 0.1f), R(0.038f, 0.105f).In(F.Coat), R(0.066f, 0.105f), R(0.074f, 0.095f), R(0.074f, 0.0001f));
            Display(m, V(0, -0.07f, -0.106f), 0.06f); Sockets(m, V(0, -0.07f, 0.101f), 0.028f, 3);
            var c = V(0, -0.18f, 0); const float r = 0.088f;
            d.Move(1, c);
            m.finish = F.Dark; m.Tube(V(0, -0.09f, 0), V(0, -0.11f, 0), 0.05f, 0.05f, 22);
            m.finish = F.Trim; m.Loft(c + Up * r, Down, 32, R(0, 0.045f), R(0.02f, 0.057f), R(0.045f, 0.077f), R(0.075f, 0.087f), R(0.1f, 0.0875f), R(0.13f, 0.077f), R(0.155f, 0.057f), R(0.17f, 0.032f), R(0.176f, 0.0001f));
            for (int k = 0; k < 4; k++) for (int i = 0; i < 9 - k * 2; i++) // rings of small projection lenses
            {
                float a = (i + 0.5f * (k % 2)) * Mathf.PI * 2 / (9 - k * 2), e = (k == 0 ? -14 : -8 + k * 26) * Mathf.Deg2Rad, s = 0.012f + 0.002f * (k % 2);
                var dir = V(Mathf.Cos(a) * Mathf.Cos(e), -Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e)); var p = c + dir * (r - 0.004f);
                m.finish = F.Dark; m.Loft(p, dir, 14, R(-0.006f, s * 1.35f), R(0.008f, s * 1.35f), R(0.011f, s * 1.2f), R(0.011f, s), R(0.005f, s * 0.96f).In(F.Barrel));
                m.Lens(p + dir * 0.006f, dir, s, 0.5f, LensType.Glass, 0.004f, 12);
            }
            d.Emit(c + Down * (r + 0.004f), 0.02f, null, LensType.Glass, 0.007f);
            d.drop = 0.28f;
        }
    }
}
