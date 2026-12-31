using System.Collections.Generic;
using UnityEngine;
using F = LumaRig.EditorTools.Finish;

namespace LumaRig.EditorTools
{
    public enum HeadStyle { Beam, Spot, Wash, Pixel }

    /// <summary>
    /// The fixture housings. Original designs that follow the common shapes of stage lights, not specific products.
    /// Origin is the clamp, light leaves toward -Y.
    /// </summary>
    public static partial class Housings
    {
        static readonly Vector3 Down = Vector3.down, Up = Vector3.up, X = Vector3.right, Z = Vector3.forward;
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        static Ring R(float y, float r) { return new Ring(y, r); }
        static Ring Q(float y, float x, float z, float square) { return new Ring(y, x, z, square); }

        /// <summary>How far above the origin the center of the truss tube sits inside the clamp.</summary>
        public const float ClampHeight = 0.035f;

        // ---------------- shared parts ----------------
        /// <summary>Half coupler around the truss tube, with its bolt and wing nut.</summary>
        static void Clamp(FixtureDef d, params float[] at)
        {
            var m = d.body;
            d.Move(0, Vector3.zero);
            if (at.Length == 0) at = new[] { 0f };
            foreach (float x in at)
            {
                m.finish = F.Steel;
                                var ring = new Vector3[13];
                for (int i = 0; i < 13; i++) { float t = i * Mathf.PI * 2 / 12; ring[i] = V(x, ClampHeight + Mathf.Sin(t) * 0.031f, Mathf.Cos(t) * 0.031f); }
                m.Strap(X, 0.036f, 0.008f, ring);
                m.RoundBox(V(x, -0.006f, 0), V(0.034f, 0.022f, 0.04f), 0.004f);
                m.RoundBox(V(x, ClampHeight, 0.04f), V(0.03f, 0.03f, 0.014f), 0.003f);
                m.Tube(V(x, ClampHeight - 0.03f, 0.045f), V(x, ClampHeight + 0.028f, 0.045f), 0.005f, 0.005f, 8);
                m.RoundBox(V(x, ClampHeight + 0.026f, 0.045f), V(0.034f, 0.012f, 0.008f), 0.003f);
            }
            m.finish = F.Coat;
        }

        static void Vents(MeshKit m, Vector3 center, Vector3 along, Vector3 length, int count)
        {
            var keep = m.finish; m.finish = F.Seam;
            for (int i = 0; i < count; i++)
            {
                Vector3 c = center + along * ((i + 0.5f) / count - 0.5f), n = Vector3.Cross(along, length).normalized;
                Vector3 s = along * (0.42f / count), l = length * 0.5f;
                // facing both ways costs two triangles and saves worrying about the side
                m.Quad(c - s - l + n * 0.0006f, c + s - l + n * 0.0006f, c + s + l + n * 0.0006f, c - s + l + n * 0.0006f);
                m.Quad(c - s + l - n * 0.0006f, c + s + l - n * 0.0006f, c + s - l - n * 0.0006f, c - s - l - n * 0.0006f);
            }
            m.finish = keep;
        }

        /// <summary>Menu display with four buttons, on the -Z side.</summary>
        static void Display(MeshKit m, Vector3 at, float w)
        {
            var keep = m.finish;
            m.finish = F.Trim; m.RoundBox(at, V(w, w * 0.36f, 0.006f), 0.002f);
            m.finish = F.Display; m.Box(at + V(-w * 0.16f, 0, -0.0035f), V(w * 0.52f, w * 0.22f, 0.001f));
            m.finish = F.Steel; for (int i = 0; i < 4; i++) m.Box(at + V(w * (0.21f + 0.15f * (i % 2)), w * (i < 2 ? 0.07f : -0.07f), -0.004f), V(w * 0.09f, w * 0.08f, 0.003f));
            m.finish = keep;
        }

        /// <summary>Power and data sockets on the +Z side.</summary>
        static void Sockets(MeshKit m, Vector3 at, float step, int count = 4)
        {
            var keep = m.finish;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = at + X * ((i - (count - 1) / 2f) * step);
                m.finish = i == 0 ? new F(0.05f, 0.15f, 0.6f, 0, 0.4f) : F.Steel;
                m.Loft(p, Z, 12, R(0, 0.013f), R(0.007f, 0.012f), R(0.007f, 0.009f).In(F.Seam), R(0.002f, 0.009f), R(0.002f, 0.0001f));
            }
            m.finish = keep;
        }

        /// <summary>Drum housing for a lens: lip, dark inner barrel, and the depth the lens sits at.</summary>
        static void Bezel(MeshKit m, Vector3 tip, float outer, float inner, float depth, int sides, F lip)
        {
            m.finish = lip;
            m.Loft(tip, Down, sides, R(-0.012f, inner * 0.9f), R(-0.012f, outer * 0.99f), R(-0.010f, outer), R(-0.002f, outer), R(0, outer - 0.003f), R(0, inner + 0.002f), R(-0.002f, inner).In(F.Barrel), R(-depth, inner * 0.985f));
            m.finish = F.Coat;
        }

        // ---------------- moving heads ----------------
        /// <summary>Base box, turning yoke with two shaped arms, and the pivot of the head.</summary>
        static float YokeFrame(FixtureDef d, float halfInner, float armLength, float depth)
        {
            var m = d.body;
            float w = halfInner * 2 + 0.1f, bh = Mathf.Clamp(w * 0.32f, 0.07f, 0.11f), py = -0.02f - bh - 0.02f - armLength;
            float t = Mathf.Clamp(halfInner * 0.38f, 0.026f, 0.044f);
            Clamp(d, w > 0.24f ? new[] { -w * 0.3f, w * 0.3f } : new[] { 0f });

            // base
            m.finish = F.Dark; m.RoundBox(V(0, -0.014f, 0), V(w * 0.85f, 0.008f, 0.05f), 0.003f);
            m.finish = F.Coat;
            float by = -0.018f - bh / 2, bd = w * 0.92f;
            m.RoundBox(V(0, by, 0), V(w, bh, bd), bh * 0.2f);
            m.finish = F.Seam; m.Box(V(0, by - bh * 0.18f, 0), V(w * 1.002f, 0.003f, bd * 0.96f)); m.Box(V(0, by - bh * 0.18f, 0), V(w * 0.96f, 0.003f, bd * 1.002f));
            m.finish = F.Coat;
            Display(m, V(0, by + bh * 0.1f, -bd / 2 - 0.002f), Mathf.Min(0.12f, w * 0.42f));
            Sockets(m, V(0, by + bh * 0.1f, bd / 2 - 0.001f), Mathf.Min(0.036f, w * 0.16f));
            for (int s = -1; s <= 1; s += 2)
            {
                Vents(m, V(s * (w / 2 + 0.0004f), by + bh * 0.14f, 0), V(0, 0, bd * 0.6f), V(0, bh * 0.35f, 0), 9);
                for (int z = -1; z <= 1; z += 2) m.Screw(V(s * w * 0.43f, by - bh / 2, z * bd * 0.42f), Down);
            }

            // yoke
            var pivot = V(0, py, 0);
            d.Move(1, pivot);
            float top = -0.018f - bh;
            m.finish = F.Dark; m.Tube(V(0, top + 0.004f, 0), V(0, top - 0.012f, 0), w * 0.36f, w * 0.34f, 28);
            m.finish = F.Coat;
            float cross = Mathf.Clamp(armLength * 0.2f, 0.03f, 0.06f), arm = halfInner + 0.008f + t / 2, wide = depth * 0.62f, tail = depth * 0.42f;
            m.RoundBox(V(0, top - 0.01f - cross / 2, 0), V((arm + t / 2) * 2, cross, wide * 1.7f), cross * 0.28f);
            for (int s = -1; s <= 1; s += 2)
            {
                // arm: wide at the shoulder, round at the tilt axis
                var p = new List<Vector2> { new Vector2(-wide * 0.85f, top - 0.012f), new Vector2(wide * 0.85f, top - 0.012f) };
                int n = 8;
                for (int i = 0; i <= n; i++) { float a = Mathf.PI * i / n; p.Add(new Vector2(Mathf.Cos(a) * tail, py - Mathf.Sin(a) * tail)); }
                m.finish = F.Coat;
                m.Plate(V(s * arm, 0, 0), Z, Up, t, t * 0.3f, p.ToArray());
                // glossy side cover and axis cap
                m.finish = F.Trim;
                float mid = (top - 0.05f + py) / 2, half = Mathf.Abs(top - 0.05f - py) / 2;
                if (half > 0.03f) m.Plate(V(s * (arm + t / 2 + 0.001f), 0, 0), Z, Up, 0.005f, 0.002f, new Vector2(-wide * 0.5f, mid + half * 0.85f), new Vector2(wide * 0.5f, mid + half * 0.85f), new Vector2(tail * 0.6f, mid - half * 0.45f), new Vector2(-tail * 0.6f, mid - half * 0.45f));
                m.finish = F.Dark; m.Tube(V(s * (arm + t / 2 - 0.001f), py, 0), V(s * (arm + t / 2 + 0.007f), py, 0), tail * 0.52f, tail * 0.46f, 20);
                for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + 0.78f; m.Screw(V(s * (arm + t / 2 + 0.006f), py + Mathf.Sin(a) * tail * 0.32f, Mathf.Cos(a) * tail * 0.32f), X * s, 0.004f); }
                m.finish = F.Dark; m.Tube(V(s * (halfInner - 0.02f), py, 0), V(s * (arm - t / 2), py, 0), tail * 0.45f, tail * 0.45f, 14, false);
            }
            d.Move(2, pivot);
            m.finish = F.Coat;
            return py;
        }

        public static void Head(FixtureDef d, float r, float len, HeadStyle style)
        {
            var m = d.body;
            bool squat = style == HeadStyle.Wash || style == HeadStyle.Pixel;
            float half = r * 1.1f, back = len * (squat ? 0.42f : 0.42f), front = len - back;
            float py = YokeFrame(d, half, Mathf.Max(back, r * 0.9f) + 0.055f, r * (squat ? 0.95f : 1.25f));
            var o = V(0, py, 0);

            if (style == HeadStyle.Beam)
            {
                // finned tail, waist, wide bright-ringed nose
                m.Loft(o, Down, 30, Q(-back, 0.001f, 0.001f, 2.6f), Q(-back, r * 0.55f, r * 0.62f, 2.6f), Q(-back + 0.012f, r * 0.72f, r * 0.8f, 2.8f), Q(-back * 0.35f, r * 0.95f, r * 1.0f, 2.8f),
                    Q(-back * 0.35f + 0.002f, r * 0.9f, r * 0.95f, 2.8f).In(F.Seam), Q(-back * 0.35f + 0.006f, r * 0.9f, r * 0.95f, 2.8f), Q(-back * 0.35f + 0.008f, r * 0.96f, r * 1.0f, 2.8f).In(F.Coat),
                    Q(front * 0.35f, r * 0.9f, r * 0.94f, 2.4f), Q(front * 0.7f, r * 0.96f, r * 0.96f, 2), R(front * 0.92f, r * 1.02f), R(front - 0.01f, r * 1.02f));
                m.finish = F.Dark;
                m.Fins(o + V(0, back * 0.68f, r * 0.72f), V(r * 0.9f, 0, 0), V(0, back * 0.5f, 0), V(0, 0, r * 0.26f), 8, 0.003f);
                m.Fins(o + V(0, back * 0.68f, -r * 0.72f), V(r * 0.9f, 0, 0), V(0, back * 0.5f, 0), V(0, 0, -r * 0.26f), 8, 0.003f);
                Bezel(m, o + Down * front, r * 1.04f, r * 0.93f, 0.02f, 30, F.Dark);
                d.Emit(o + Down * (front - 0.018f), r * 0.92f, null, LensType.Glass, r * 0.16f);
            }
            else if (style == HeadStyle.Spot)
            {
                // boxy lamp house that narrows into a round zoom barrel
                m.Loft(o, Down, 32, Q(-back, 0.001f, 0.001f, 4), Q(-back, r * 0.8f, r * 0.9f, 4.5f), Q(-back + 0.014f, r * 0.94f, r * 1.06f, 4.5f), Q(front * 0.12f, r * 1.0f, r * 1.12f, 4.5f),
                    Q(front * 0.12f + 0.003f, r * 0.95f, r * 1.06f, 4.5f).In(F.Seam), Q(front * 0.12f + 0.008f, r * 0.95f, r * 1.06f, 4.5f), Q(front * 0.12f + 0.011f, r * 1.0f, r * 1.1f, 4.5f).In(F.Coat),
                    Q(front * 0.5f, r * 0.98f, r * 1.04f, 3.4f), Q(front * 0.72f, r * 0.9f, r * 0.92f, 2.2f), R(front - 0.01f, r * 0.9f));
                m.finish = F.Trim;
                for (int s = -1; s <= 1; s += 2) m.RoundBox(o + V(0, back * 0.35f, s * r * 1.1f), V(r * 1.1f, back * 0.7f, 0.012f), 0.004f);
                Vents(m, o + V(0, back * 0.4f, r * 1.1f + 0.0068f), V(0, back * 0.5f, 0), V(r * 0.85f, 0, 0), 7);
                Vents(m, o + V(0, back * 0.4f, -r * 1.1f - 0.0068f), V(0, back * 0.5f, 0), V(r * 0.85f, 0, 0), 7);
                Vents(m, o + V(0, back + 0.0008f, 0), V(0, 0, r * 1.2f), V(r * 1.1f, 0, 0), 8);
                Bezel(m, o + Down * front, r * 0.95f, r * 0.82f, 0.028f, 30, F.Dark);
                d.Emit(o + Down * (front - 0.026f), r * 0.81f, null, LensType.Glass, r * 0.2f);
            }
            else
            {
                // shallow bowl with ribs and a wide face
                m.Loft(o, Down, 34, Q(-back, 0.001f, 0.001f, 2.4f), Q(-back, r * 0.5f, r * 0.5f, 2.4f), Q(-back + 0.012f, r * 0.62f, r * 0.62f, 2.4f), Q(-back * 0.45f, r * 0.84f, r * 0.84f, 2.2f), R(0, r * 0.99f),
                    R(0.003f, r * 0.94f).In(F.Seam), R(0.008f, r * 0.94f), R(0.011f, r * 1.0f).In(F.Coat), R(front * 0.6f, r * 1.05f), R(front - 0.01f, r * 1.05f));
                m.finish = F.Dark; m.RadialFins(o + V(0, back * 0.42f, 0), r * 0.5f, r * 0.9f, back * 0.62f, 20, 0.004f);
                Vents(m, o + V(0, back + 0.0008f, 0), V(0, 0, r * 0.7f), V(r * 0.6f, 0, 0), 6);
                Vector3 face = o + Down * (front - 0.008f);
                Bezel(m, o + Down * front, r * 1.07f, r * 0.98f, 0.008f, 34, F.Trim);
                m.finish = F.Barrel; m.Disc(face + Up * 0.002f, Down, r * 0.985f, 32);
                float lens = r * 0.195f;
                if (style == HeadStyle.Wash) { d.Emit(face, r * 0.95f, null, null); foreach (var p in Hex(r * 0.76f, 2)) Cell(m, face + V(p.x, 0, p.y), lens, 0.5f); }
                else foreach (var p in Hex(r * 0.76f, 2))
                {
                    float k = Mathf.Tan(9 * Mathf.Deg2Rad) / r;
                    CellRing(m, face + V(p.x, 0, p.y), lens);
                    d.Emit(face + V(p.x, -0.004f, p.y), lens * 0.9f, V(p.x * k, -1, p.y * k), LensType.Led, lens * 0.25f);
                }
            }
            d.drop = -py + front;
        }

        static void CellRing(MeshKit m, Vector3 at, float r)
        {
            m.finish = F.Trim.WithSpill(0.5f);
            m.Loft(at, Down, r < 0.03f ? 9 : 12, R(-0.001f, r * 1.08f), R(0.004f, r * 1.04f), R(0.004f, r * 0.92f), R(0, r * 0.9f));
        }
        static void Cell(MeshKit m, Vector3 at, float r, float index)
        {
            CellRing(m, at, r);
            m.Lens(at + Down * 0.003f, Down, r * 0.92f, index, LensType.Led, r * 0.25f, 10);
        }

        static IEnumerable<Vector2> Hex(float r, int rings)
        {
            yield return Vector2.zero;
            for (int k = 1; k <= rings; k++)
                for (int i = 0; i < 6 * k; i++) { float a = i * Mathf.PI * 2 / (6 * k); yield return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * k / rings; }
        }

        public static void TiltBar(FixtureDef d, int bars, int lenses, float w)
        {
            var m = d.body;
            float depth = bars == 1 ? 0.16f : 0.34f, py = -0.25f;
            Clamp(d, -w * 0.22f, w * 0.22f);
            m.RoundBox(V(0, -0.062f, 0), V(w * 0.55f, 0.086f, Mathf.Min(depth, 0.24f)), 0.016f);
            m.finish = F.Seam; m.Box(V(0, -0.078f, 0), V(w * 0.551f, 0.003f, Mathf.Min(depth, 0.24f) * 0.9f)); m.finish = F.Coat;
            Display(m, V(bars == 1 ? 0 : 0.08f, -0.055f, -Mathf.Min(depth, 0.24f) / 2 - 0.002f), bars == 1 ? 0.11f : 0.1f);
            Sockets(m, V(0, -0.055f, Mathf.Min(depth, 0.24f) / 2 - 0.001f), 0.034f);
            d.Move(1, V(0, py, 0));
            m.finish = F.Dark; m.Tube(V(0, -0.1f, 0), V(0, -0.118f, 0), 0.075f, 0.075f, 24);
            m.finish = F.Coat;
            m.RoundBox(V(0, -0.135f, 0), V(w + 0.13f, 0.036f, depth * 0.72f), 0.012f);
            for (int s = -1; s <= 1; s += 2)
            {
                float e = depth * 0.36f;
                m.Plate(V(s * (w / 2 + 0.043f), 0, 0), Z, Up, 0.042f, 0.012f, new Vector2(-e, -0.13f), new Vector2(e, -0.13f), new Vector2(e, py), new Vector2(e * 0.7f, py - 0.045f), new Vector2(-e * 0.7f, py - 0.045f), new Vector2(-e, py));
                m.finish = F.Trim; m.RoundBox(V(s * (w / 2 + 0.066f), -0.21f, 0), V(0.006f, 0.085f, depth * 0.45f), 0.002f);
                m.finish = F.Coat;
            }
            for (int b = 0; b < bars; b++)
            {
                float z = bars == 1 ? 0 : (b == 0 ? 0.085f : -0.085f);
                d.Move(b == 0 ? 2 : 3, V(0, py, z));
                m.finish = F.Coat;
                // rounded extrusion along x
                m.Loft(V(-w / 2, py, z), X, 20, Q(0, 0.001f, 0.001f, 3), Q(0, 0.05f, 0.05f, 3), Q(0.008f, 0.057f, 0.057f, 3), Q(w - 0.008f, 0.057f, 0.057f, 3), Q(w, 0.05f, 0.05f, 3), Q(w, 0.001f, 0.001f, 3));
                m.finish = F.Dark; m.Fins(V(0, py + 0.054f, z), V(w * 0.92f, 0, 0), V(0, 0, 0.07f), V(0, 0.012f, 0), 34, 0.003f);
                float r = Mathf.Min(0.043f, w / lenses * 0.42f);
                m.finish = F.Trim; m.RoundBox(V(0, py - 0.056f, z), V(w * 0.985f, 0.012f, 0.096f), 0.004f);
                for (int i = 0; i < lenses; i++)
                {
                    var p = V((-0.5f + (i + 0.5f) / lenses) * w * 0.97f, py - 0.063f, z);
                    CellRing(m, p, r); d.Emit(p + Down * 0.002f, r * 0.9f, null, LensType.Glass, r * 0.3f);
                }
            }
            d.drop = 0.33f;
        }

        // ---------------- cans and spots ----------------
        /// <summary>Bracket with locking knobs. Returns the height of the tilt axis; leaves the kit on the tilting part.</summary>
        public static void HangFrom(FixtureDef d) { Clamp(d, 0); }
        static float Hanger(FixtureDef d, float half, float drop, float width = 0.034f, bool turns = true)
        {
            var m = d.body;
            Clamp(d, 0);
            float py = -0.02f - drop;
            d.Move(turns ? 1 : 0, V(0, py, 0));
            m.finish = F.Dark; m.Bracket(half + 0.014f, -0.02f, py - 0.02f, width, 0.005f);
            m.Knob(V(half + 0.017f, py, 0), X); m.Knob(V(-half - 0.017f, py, 0), -X);
            d.Move(2, V(0, py, 0));
            m.finish = F.Coat;
            return py;
        }

        /// <summary>Flat color frame with cut corners and a round opening, plus its clips.</summary>
        static void GelFrame(MeshKit m, Vector3 at, float half, float hole)
        {
            int n = 24;
            var keep = m.finish;
            for (int i = 0; i < n; i++)
            {
                Vector3 a0 = Oct(i, n, half), a1 = Oct(i + 1, n, half), b0 = Circ(i, n, hole), b1 = Circ(i + 1, n, hole), t = Up * 0.004f;
                m.Quad(at + a0, at + a1, at + b1, at + b0);
                m.finish = keep.WithSpill(0.6f); m.Quad(at + b0 + t, at + b1 + t, at + a1 + t, at + a0 + t); m.finish = keep;
                m.Quad(at + a0 + t, at + a1 + t, at + a1, at + a0);
                m.Quad(at + b0, at + b1, at + b1 + t, at + b0 + t);
            }
            m.finish = F.Steel;
            for (int i = 0; i < 3; i++) { float a = i * Mathf.PI / 2; m.RoundBox(at + V(Mathf.Cos(a) * half * 0.93f, -0.003f, Mathf.Sin(a) * half * 0.93f), i % 2 == 0 ? V(0.018f, 0.014f, 0.045f) : V(0.045f, 0.014f, 0.018f), 0.003f); }
            m.finish = keep;
        }
        static Vector3 Circ(int i, int n, float r) { float t = (i + 0.5f) * Mathf.PI * 2 / n; return V(Mathf.Cos(t) * r, 0, Mathf.Sin(t) * r); }
        static Vector3 Oct(int i, int n, float half)
        {
            float t = (i + 0.5f) * Mathf.PI * 2 / n, c = Mathf.Cos(t), s = Mathf.Sin(t);
            float k = Mathf.Min(half / Mathf.Max(Mathf.Max(Mathf.Abs(c), Mathf.Abs(s)), 1e-3f), half * 1.62f / (Mathf.Abs(c) + Mathf.Abs(s)));
            return V(c * k, 0, s * k);
        }

        public static void ParCan(FixtureDef d, float r, float len)
        {
            var m = d.body;
            float py = Hanger(d, r, Mathf.Max(r + 0.02f, len * 0.42f)), front = len * 0.58f, back = len * 0.42f;
            var o = V(0, py, 0);
            m.Loft(o, Down, 32, R(-back, 0.0001f), R(-back, r * 0.4f), R(-back + 0.02f, r * 0.44f), R(-back + 0.022f, r * 0.7f), R(-back + 0.035f, r * 0.86f), R(-back + 0.06f, r * 0.97f),
                R(-0.012f, r * 0.985f), R(-0.010f, r * 1.02f), R(0.010f, r * 1.02f), R(0.012f, r * 0.985f), // rolled bead
                R(front - 0.02f, r), R(front - 0.018f, r * 1.05f), R(front, r * 1.05f), R(front, r * 0.98f), R(front - 0.006f, r * 0.975f).In(F.Reflector), R(front * 0.25f, r * 0.94f));
            { m.finish = F.Seam; for (int i = 0; i < 10; i++) { float a = i * Mathf.PI * 2 / 10; m.Tube(o + V(Mathf.Cos(a) * r * 0.56f, back - 0.0215f, Mathf.Sin(a) * r * 0.56f), o + V(Mathf.Cos(a) * r * 0.56f, back - 0.0205f, Mathf.Sin(a) * r * 0.56f), r * 0.07f, r * 0.07f, 8); } }
            m.finish = F.Rubber; m.Tube(o + Up * back, o + Up * (back + 0.018f), 0.016f, 0.012f, 10);
            m.Cable(0.0045f, o + Up * (back + 0.015f), o + V(0.01f, back + 0.05f, 0.02f), o + V(0.03f, back + 0.02f, r * 0.9f), V(0.02f, -0.03f, 0.05f), V(0.005f, 0.0f, 0.045f));
            m.finish = F.Coat; GelFrame(m, o + Down * (front + 0.006f), r * 1.16f, r * 0.96f);
            d.Emit(o + Down * front * 0.35f, r * 0.93f, null, LensType.Par, r * 0.12f);
            d.drop = -py + front;
        }

        public static void FlatPar(FixtureDef d, float r)
        {
            var m = d.body;
            Clamp(d, 0);
            float py = -0.02f - r * 1.15f;
            d.Move(1, V(0, py, 0));
            m.finish = F.Dark;
            m.Bracket(r + 0.022f, -0.02f, py - 0.02f, 0.032f, 0.005f);
            m.Bracket(r + 0.028f, py + r * 1.0f, py - 0.01f, 0.032f, 0.005f, 0.75f); // second leg, folded back
            m.Knob(V(r + 0.032f, py, 0), X); m.Knob(V(-r - 0.032f, py, 0), -X);
            d.Move(2, V(0, py, 0));
            m.finish = F.Coat;
            var o = V(0, py, 0);
            m.Loft(o, Down, 34, R(-0.045f, 0.0001f), R(-0.045f, r * 0.68f), R(-0.038f, r * 0.74f), R(-0.02f, r * 0.78f), R(-0.018f, r * 0.9f), R(0.03f, r * 0.94f));
            m.RadialFins(o + Down * 0.002f, r * 0.85f, r * 1.04f, 0.04f, 36, 0.0035f);
            m.RoundBox(o + Up * 0.055f, V(r * 1.05f, 0.03f, r * 0.7f), 0.008f);
            Display(m, o + V(0, 0.056f, -r * 0.35f - 0.002f), 0.07f); Sockets(m, o + V(0, 0.056f, r * 0.35f - 0.001f), 0.03f, 3);
            Bezel(m, o + Down * 0.036f, r * 1.05f, r * 0.92f, 0.012f, 34, F.Trim);
            m.finish = F.Barrel; m.Disc(o + Down * 0.024f, Down, r * 0.93f, 30);
            d.Emit(o + Down * 0.03f, r * 0.85f, null, null);
            foreach (var p in Hex(r * 0.72f, 2)) Cell(m, o + V(p.x, -0.026f, p.y), r * 0.165f, 0.5f);
            d.drop = -py + 0.04f;
        }

        public static void Fresnel(FixtureDef d)
        {
            var m = d.body;
            const float r = 0.1f, front = 0.13f, back = 0.13f;
            float py = Hanger(d, 0.122f, 0.17f);
            var o = V(0, py, 0);
            m.Loft(o, Down, 30, Q(-back, 0.001f, 0.001f, 5), Q(-back, 0.095f, 0.095f, 5), Q(-back + 0.012f, 0.11f, 0.11f, 5), Q(front - 0.04f, 0.115f, 0.115f, 5), Q(front - 0.02f, 0.118f, 0.118f, 4), Q(front, 0.118f, 0.118f, 4), R(front, r), R(front - 0.02f, r * 0.98f).In(F.Barrel));
            m.finish = F.Dark; // stacked top vents
            for (int i = 0; i < 6; i++) m.RoundBox(o + V(0, back - 0.02f - i * 0.03f, 0), V(0.243f, 0.008f, 0.17f), 0.003f);
            for (int s = -1; s <= 1; s += 2) Vents(m, o + V(0, 0.03f, s * 0.1145f), V(0, 0.15f, 0), V(0.14f, 0, 0), 9);
            m.finish = F.Coat;
            m.Knob(o + V(0, -0.02f, 0.115f), Z, 0.018f);
            // barn doors: frame, two wide and two narrow leaves
            Vector3 f = o + Down * (front + 0.012f);
            m.finish = F.Leaf; GelFrame(m, f, 0.13f, r * 1.02f);
            for (int i = 0; i < 4; i++)
            {
                bool wide = i % 2 == 0; float open = wide ? 32 : 38, top = wide ? 0.115f : 0.085f, end = wide ? 0.15f : 0.07f, l = wide ? 0.15f : 0.12f;
                var turn = Quaternion.Euler(0, i * 90, 0); Vector3 hinge = f + turn * V(0, -0.002f, 0.128f), outw = turn * Z, side = turn * X;
                Vector3 leaf = (outw * Mathf.Sin(open * Mathf.Deg2Rad) + Down * Mathf.Cos(open * Mathf.Deg2Rad)).normalized;
                m.finish = F.Leaf; m.Plate(hinge, side, leaf, 0.003f, 0.001f, new Vector2(-top, 0), new Vector2(top, 0), new Vector2(end, l), new Vector2(-end, l));
                m.finish = F.Steel; for (int s = -1; s <= 1; s += 2) m.Tube(hinge + side * (s * top * 0.6f - 0.015f), hinge + side * (s * top * 0.6f + 0.015f), 0.004f, 0.004f, 7);
            }
            d.Emit(o + Down * (front - 0.018f), r * 0.97f, null, LensType.Fresnel, 0.012f);
            d.drop = -py + front + 0.12f;
        }

        public static void Profile(FixtureDef d)
        {
            var m = d.body;
            float py = Hanger(d, 0.1f, 0.24f);
            var o = V(0, py, 0);
            const float r = 0.078f, back = 0.24f, gate = 0.03f, front = 0.36f;
            m.Loft(o, Down, 28, Q(-back, 0.001f, 0.001f, 3), Q(-back, 0.05f, 0.05f, 3), Q(-back + 0.012f, 0.062f, 0.062f, 3), Q(-back + 0.05f, 0.07f, 0.07f, 3.4f), Q(-back + 0.055f, 0.092f, 0.092f, 3.4f), Q(-0.05f, 0.092f, 0.092f, 3.4f), Q(-0.045f, 0.08f, 0.08f, 4));
            m.finish = F.Dark; m.RadialFins(o + V(0, 0.12f, 0), 0.075f, 0.102f, 0.1f, 28, 0.003f);
            m.finish = F.Coat; m.RoundBox(o + V(0, 0.0f, 0), V(0.185f, 0.095f, 0.185f), 0.014f);
            m.finish = F.Steel; // four framing shutters
            for (int i = 0; i < 4; i++) { var t = Quaternion.Euler(0, i * 90, 0); m.RoundBox(o + V(0, -gate + 0.012f * (i % 2), 0) + t * V(0.01f, 0, 0.115f), V(0.055f, 0.003f, 0.06f), 0.001f, t); m.finish = F.Rubber; m.Tube(o + V(0, -gate + 0.012f * (i % 2), 0) + t * V(0.01f, 0, 0.14f), o + V(0, -gate + 0.012f * (i % 2), 0) + t * V(0.01f, 0, 0.165f), 0.007f, 0.009f, 8); m.finish = F.Steel; }
            m.finish = F.Coat;
            m.Loft(o + Down * 0.045f, Down, 28, R(0, r * 0.92f), R(0.16f, r * 0.92f), R(0.162f, r * 1.02f), R(front - 0.075f, r * 1.02f), R(front - 0.073f, r * 1.12f), R(front - 0.047f, r * 1.12f), R(front - 0.047f, r * 0.94f), R(front - 0.075f, r * 0.93f).In(F.Barrel));
            m.finish = F.Dark; m.Knob(o + V(0, -0.15f, r * 0.92f), Z, 0.016f); m.Knob(o + V(0, -0.25f, r * 1.02f), Z, 0.016f);
            m.finish = F.Coat; GelFrame(m, o + Down * (front + 0.004f), r * 1.22f, r * 0.96f);
            d.Emit(o + Down * (front - 0.025f), r * 0.92f, null, LensType.Glass, 0.016f);
            d.drop = -py + front;
        }

        public static void FollowSpot(FixtureDef d)
        {
            var m = d.body;
            float py = YokeFrame(d, 0.125f, 0.3f, 0.11f);
            var o = V(0, py, 0);
            m.Loft(o, Down, 30, Q(-0.36f, 0.001f, 0.001f, 4.5f), Q(-0.36f, 0.095f, 0.115f, 4.5f), Q(-0.345f, 0.11f, 0.13f, 4.5f), Q(0.05f, 0.11f, 0.13f, 4.5f), Q(0.07f, 0.1f, 0.11f, 3.4f), R(0.12f, 0.088f), R(0.4f, 0.088f), R(0.402f, 0.1f), R(0.44f, 0.1f));
            Vents(m, o + V(0, 0.2f, 0.1306f), V(0, 0.24f, 0), V(0.15f, 0, 0), 12); Vents(m, o + V(0, 0.2f, -0.1306f), V(0, 0.24f, 0), V(0.15f, 0, 0), 12);
            m.finish = F.Trim; for (int s = -1; s <= 1; s += 2) m.RoundBox(o + V(s * 0.111f, 0.2f, 0), V(0.006f, 0.24f, 0.17f), 0.002f);
            m.finish = F.Steel; // iris and focus levers, rear handles
            for (int i = 0; i < 3; i++) { m.Tube(o + V(-0.02f + i * 0.02f, -0.16f - i * 0.05f, 0.08f), o + V(-0.02f + i * 0.02f, -0.16f - i * 0.05f, 0.125f), 0.004f, 0.004f, 7); m.finish = F.Rubber; m.Tube(o + V(-0.02f + i * 0.02f, -0.16f - i * 0.05f, 0.122f), o + V(-0.02f + i * 0.02f, -0.16f - i * 0.05f, 0.145f), 0.009f, 0.009f, 9); m.finish = F.Steel; }
            m.finish = F.Rubber; m.Strap(X, 0.02f, 0.012f, o + V(0, 0.36f, -0.07f), o + V(0, 0.42f, -0.06f), o + V(0, 0.42f, 0.06f), o + V(0, 0.36f, 0.07f));
            Bezel(m, o + Down * 0.45f, 0.103f, 0.09f, 0.03f, 30, F.Dark);
            d.Emit(o + Down * 0.425f, 0.089f, null, LensType.Glass, 0.02f);
            d.drop = -py + 0.45f;
        }

        public static void PinSpot(FixtureDef d)
        {
            var m = d.body;
            const float r = 0.048f;
            float py = Hanger(d, r + 0.004f, 0.095f, 0.02f);
            var o = V(0, py, 0);
            m.Loft(o, Down, 24, R(-0.07f, 0.0001f), R(-0.07f, r * 0.62f), R(-0.062f, r * 0.76f), R(-0.02f, r * 0.8f), R(0.0f, r), R(0.055f, r * 1.02f));
            m.finish = F.Dark; m.RadialFins(o + Up * 0.04f, r * 0.7f, r * 0.98f, 0.04f, 18, 0.0025f);
            Bezel(m, o + Down * 0.065f, r * 1.07f, r * 0.9f, 0.018f, 24, F.Trim);
            m.Cable(0.003f, o + Up * 0.07f, o + V(0, 0.1f, 0.02f), o + V(0, 0.06f, 0.07f), V(0, -0.02f, 0.05f));
            d.Emit(o + Down * 0.05f, r * 0.89f, null, LensType.Glass, 0.012f);
            d.drop = -py + 0.065f;
        }

        public static void ParBar(FixtureDef d)
        {
            var m = d.body;
            Clamp(d, -0.18f, 0.18f);
            m.finish = F.Steel; m.Loft(V(-0.62f, -0.035f, 0), X, 12, Q(0, 0.001f, 0.001f, 4.5f), Q(0, 0.018f, 0.018f, 4.5f), Q(1.24f, 0.018f, 0.018f, 4.5f), Q(1.24f, 0.001f, 0.001f, 4.5f));
            m.finish = F.Rubber; m.RoundBox(V(-0.62f, -0.035f, 0), V(0.014f, 0.042f, 0.042f), 0.004f); m.RoundBox(V(0.62f, -0.035f, 0), V(0.014f, 0.042f, 0.042f), 0.004f);
            m.finish = F.Coat; m.RoundBox(V(0, -0.085f, 0), V(0.2f, 0.06f, 0.11f), 0.01f); Display(m, V(-0.047f, -0.085f, -0.057f), 0.085f); Sockets(m, V(0, -0.085f, 0.054f), 0.034f);
            var pivot = V(0, -0.2f, 0);
            const float r = 0.088f;
            for (int i = 0; i < 4; i++)
            {
                float x = -0.48f + i * 0.32f; var o = V(x, -0.2f, 0);
                d.Move(0, Vector3.zero); m.finish = F.Dark;
                m.Strap(Z, 0.026f, 0.005f, V(x - r - 0.012f, -0.215f, 0), V(x - r - 0.012f, -0.07f, 0), V(x - r + 0.01f, -0.054f, 0), V(x + r - 0.01f, -0.054f, 0), V(x + r + 0.012f, -0.07f, 0), V(x + r + 0.012f, -0.215f, 0));
                m.Knob(V(x + r + 0.015f, -0.2f, 0), X, 0.017f); m.Knob(V(x - r - 0.015f, -0.2f, 0), -X, 0.017f);
                d.Move(2, pivot); m.finish = F.Coat;
                m.Loft(o, Down, 26, R(-0.045f, 0.0001f), R(-0.045f, r * 0.66f), R(-0.036f, r * 0.75f), R(-0.01f, r * 0.8f), R(-0.008f, r * 0.94f), R(0.03f, r * 0.97f));
                m.RadialFins(o, r * 0.85f, r * 1.02f, 0.03f, 24, 0.003f);
                Bezel(m, o + Down * 0.038f, r * 1.03f, r * 0.92f, 0.01f, 26, F.Trim);
                m.finish = F.Barrel; m.Disc(o + Down * 0.029f, Down, r * 0.93f, 24);
                d.Emit(o + Down * 0.034f, r * 0.88f, null, null);
                foreach (var p in Hex(r * 0.58f, 1)) Cell(m, o + V(p.x, -0.031f, p.y), r * 0.25f, i / 3f);
            }
            d.drop = 0.25f;
        }

        public static void Uplight(FixtureDef d)
        {
            var m = d.body;
            Clamp(d, 0);
            d.Move(2, V(0, -0.1f, 0)); m.finish = F.Coat;
            m.Loft(V(0, -0.02f, 0), Down, 32, Q(0, 0.001f, 0.001f, 5), Q(0, 0.075f, 0.075f, 5), Q(0.01f, 0.085f, 0.085f, 5), Q(0.13f, 0.085f, 0.085f, 5), Q(0.14f, 0.078f, 0.078f, 5), Q(0.14f, 0.068f, 0.068f, 5), Q(0.13f, 0.066f, 0.066f, 5).In(F.Barrel), Q(0.13f, 0.001f, 0.001f, 5));
            m.finish = F.Rubber; m.Loft(V(0, -0.06f, 0), Down, 32, Q(0, 0.0855f, 0.0855f, 5), Q(0.001f, 0.087f, 0.087f, 5), Q(0.018f, 0.087f, 0.087f, 5), Q(0.019f, 0.0855f, 0.0855f, 5));
            m.finish = F.Coat; Display(m, V(0, -0.115f, -0.086f), 0.07f);
            { m.finish = F.Led; m.Tube(V(0.055f, -0.115f, -0.085f), V(0.055f, -0.115f, -0.087f), 0.003f, 0.003f, 8); }
            d.Emit(V(0, -0.155f, 0), 0.06f, null, null);
            foreach (int s in new[] { -1, 1 }) foreach (int t in new[] { -1, 1 }) Cell(m, V(s * 0.031f, -0.151f, t * 0.031f), 0.027f, 0.5f);
            d.drop = 0.16f;
        }

        // ---------------- floods, bars, panels ----------------
        public static void Flood(FixtureDef d, float w, float h, float thick)
        {
            var m = d.body;
            Clamp(d, 0);
            float py = -0.02f - Mathf.Max(h / 2 + 0.03f, 0.13f), face = py - thick / 2;
            d.Move(1, V(0, py, 0));
            m.finish = F.Dark; m.Bracket(w / 2 + 0.02f, -0.02f, py - 0.02f, 0.036f, 0.006f);
            m.Knob(V(w / 2 + 0.024f, py, 0), X); m.Knob(V(-w / 2 - 0.024f, py, 0), -X);
            d.Move(2, V(0, py, 0)); m.finish = F.Coat;
            m.RoundBox(V(0, py, 0), V(w, thick, h), 0.014f);
            m.finish = F.Dark; m.Fins(V(0, py + thick / 2 - 0.002f, 0), V(w * 0.9f, 0, 0), V(0, 0, h * 0.86f), V(0, 0.026f, 0), 26, 0.0035f);
            m.finish = F.Coat; m.RoundBox(V(0, py + thick / 2 + 0.018f, 0), V(w * 0.34f, 0.045f, h * 0.5f), 0.008f);
            Sockets(m, V(0, py + thick / 2 + 0.02f, h * 0.25f - 0.001f), 0.03f, 3);
            Frame(m, V(0, face, 0), w * 0.96f, h * 0.95f, 0.014f, 0.012f);
            m.Window(V(0, face - 0.002f, 0), w * 0.9f, h * 0.87f, 0.5f);
            d.Emit(V(0, face - 0.012f, 0), Mathf.Min(w, h) * 0.45f, null, null);
            d.drop = -face + 0.02f;
        }

        /// <summary>Rectangular glass frame around a window that faces down.</summary>
        static void Frame(MeshKit m, Vector3 c, float w, float d, float width, float height)
        {
            var keep = m.finish; m.finish = F.Trim.WithSpill(0.35f);
            for (int s = -1; s <= 1; s += 2)
            {
                m.RoundBox(c + V(0, -height / 2, s * (d / 2 - width / 2)), V(w, height, width), 0.003f);
                m.RoundBox(c + V(s * (w / 2 - width / 2), -height / 2, 0), V(width, height, d - width * 2 + 0.002f), 0.003f);
            }
            for (int s = -1; s <= 1; s += 2) for (int t = -1; t <= 1; t += 2) m.Screw(c + V(s * (w / 2 - width / 2), -height, t * (d / 2 - width / 2)), Down, 0.005f);
            m.finish = keep;
        }

        public static void CityFlood(FixtureDef d)
        {
            var m = d.body;
            Clamp(d, -0.3f, 0.3f);
            m.RoundBox(V(0, -0.055f, 0), V(0.72f, 0.075f, 0.2f), 0.016f); Display(m, V(0, -0.05f, -0.102f), 0.12f); Sockets(m, V(0, -0.05f, 0.099f), 0.038f);
            d.Move(1, V(0, -0.25f, 0)); m.finish = F.Dark;
            for (int s = -1; s <= 1; s += 2) m.Plate(V(s * 0.475f, 0, 0), Z, Up, 0.012f, 0.004f, new Vector2(-0.1f, -0.03f), new Vector2(0.1f, -0.03f), new Vector2(0.06f, -0.27f), new Vector2(0.03f, -0.3f), new Vector2(-0.03f, -0.3f), new Vector2(-0.06f, -0.27f));
            m.RoundBox(V(0, -0.036f, 0), V(0.96f, 0.012f, 0.16f), 0.004f);
            m.Knob(V(0.482f, -0.25f, 0), X, 0.03f); m.Knob(V(-0.482f, -0.25f, 0), -X, 0.03f);
            d.Move(2, V(0, -0.25f, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                var c = V(0, -0.29f, s * 0.215f);
                m.finish = F.Coat; m.RoundBox(c, V(0.9f, 0.085f, 0.39f), 0.02f);
                m.finish = F.Dark; m.Fins(c + V(0, 0.04f, 0), V(0.8f, 0, 0), V(0, 0, 0.33f), V(0, 0.04f, 0), 34, 0.004f);
                Frame(m, c + V(0, -0.042f, 0), 0.87f, 0.36f, 0.018f, 0.014f);
                m.finish = F.Barrel; m.Quad(c + V(-0.42f, -0.043f, -0.165f), c + V(0.42f, -0.043f, -0.165f), c + V(0.42f, -0.043f, 0.165f), c + V(-0.42f, -0.043f, 0.165f));
                for (int z = 0; z < 4; z++) for (int x = 0; x < 10; x++) m.Lens(c + V((x - 4.5f) * 0.081f, -0.046f, (z - 1.5f) * 0.08f), Down, 0.034f, s < 0 ? 0 : 1, LensType.Led, 0, 12);
                d.Emit(c + V(0, -0.05f, 0), 0.16f, null, null);
            }
            m.finish = F.Dark; m.RoundBox(V(0, -0.27f, 0), V(0.8f, 0.05f, 0.05f), 0.01f);
            d.drop = 0.36f;
        }

        public static void Bar(FixtureDef d, float w, int lenses, float r, float thick, bool tall = false)
        {
            var m = d.body;
            float py = -0.02f - thick / 2 - 0.055f, dep = tall ? 0.1f : 0.085f;
            Clamp(d, -w * 0.3f, w * 0.3f);
            d.Move(1, V(0, py, 0));
            foreach (int s in new[] { -1, 1 })
            {
                m.finish = F.Dark; m.Strap(X, 0.03f, 0.005f, V(s * w * 0.3f, py, -dep / 2 - 0.006f), V(s * w * 0.3f, -0.035f, -dep / 2 - 0.006f), V(s * w * 0.3f, -0.02f, -dep / 2 + 0.012f), V(s * w * 0.3f, -0.02f, dep / 2 - 0.012f), V(s * w * 0.3f, -0.035f, dep / 2 + 0.006f), V(s * w * 0.3f, py, dep / 2 + 0.006f));
                m.Knob(V(s * w * 0.3f, py, -dep / 2 - 0.009f), -Z, 0.016f);
            }
            d.Move(2, V(0, py, 0)); m.finish = F.Coat;
            m.RoundBox(V(0, py, 0), V(w * 0.985f, thick, dep), 0.012f);
            m.finish = F.Trim; foreach (int s in new[] { -1, 1 }) m.RoundBox(V(s * w * 0.4975f, py, 0), V(0.014f, thick + 0.008f, dep + 0.008f), 0.005f);
            m.finish = F.Dark; m.Fins(V(0, py + thick / 2 - 0.001f, 0), V(0, 0, dep * 0.8f), V(w * 0.94f, 0, 0), V(0, 0.012f, 0), 7, 0.004f);
            foreach (int s in new[] { -1, 1 }) { m.finish = F.Seam; m.Box(V(0, py + thick * 0.12f, s * dep / 2), V(w * 0.95f, 0.004f, 0.0014f)); }
            Display(m, V(w * 0.12f, py + thick * 0.0f, -dep / 2 - 0.002f), 0.06f);
            m.Cable(0.005f, V(-w * 0.5f, py, 0), V(-w * 0.54f, py + 0.01f, 0.01f), V(-w * 0.52f, -0.03f, 0.04f), V(-w * 0.4f, 0.0f, 0.045f));
            float face = py - thick / 2;
            m.finish = F.Trim; m.RoundBox(V(0, face, 0), V(w * 0.95f, 0.01f, dep * 0.86f), 0.003f);
            for (int i = 0; i < lenses; i++)
            {
                var p = V((-0.5f + (i + 0.5f) / lenses) * w * 0.93f, face - 0.0055f, 0);
                CellRing(m, p, r); d.Emit(p + Down * 0.002f, r * 0.9f, null, tall ? LensType.Glass : LensType.Led, r * 0.3f);
            }
            d.drop = -face + 0.02f;
        }

        public static void PixelTube(FixtureDef d)
        {
            var m = d.body;
            Clamp(d, -0.3f, 0.3f);
            float y = -0.075f;
            foreach (int s in new[] { -1, 1 }) { m.finish = F.Steel; m.Tube(V(s * 0.3f, -0.015f, 0), V(s * 0.3f, y + 0.02f, 0), 0.005f, 0.005f, 8); m.finish = F.Dark; Collar(m, V(s * 0.3f, y, 0), 0.027f, 0.016f); }
            m.finish = F.Coat; m.RoundBox(V(0.3f, -0.0355f, 0), V(0.1f, 0.03f, 0.026f), 0.004f); // driver
            d.Move(2, V(0, y, 0));
            for (int i = 0; i < 16; i++) { float x = -0.48f + i * 0.06f; m.GlowTube(V(x, y, 0), V(x + 0.06f, y, 0), 0.023f, i / 15f); }
            foreach (int s in new[] { -1, 1 })
            {
                m.finish = F.Dark; m.Loft(V(s * 0.475f, y, 0), X * s, 20, R(0, 0.0235f), R(0, 0.027f), R(0.045f, 0.027f), R(0.05f, 0.023f), R(0.05f, 0.0001f));
                m.finish = F.Rubber; Collar(m, V(s * 0.505f, y, 0), 0.029f, 0.01f);
            }
            for (int i = 0; i < 4; i++) d.Emit(V(-0.375f + i * 0.25f, y - 0.02f, 0), 0.1f, null, null);
            d.drop = 0.1f;
        }
        static void Collar(MeshKit m, Vector3 c, float r, float w) { m.Loft(c - X * w / 2, X, 18, R(0, r * 0.88f), R(0, r), R(w, r), R(w, r * 0.88f)); }

        public static void LampStrip(FixtureDef d)
        {
            var m = d.body;
            Clamp(d, -0.35f, 0.35f);
            float py = -0.095f;
            d.Move(2, V(0, py, 0)); m.finish = F.Coat;
            m.RoundBox(V(0, py + 0.012f, 0), V(1.06f, 0.09f, 0.1f), 0.01f);
            m.finish = F.Dark; foreach (int s in new[] { -1, 1 }) m.RoundBox(V(s * 0.35f, py + 0.065f, 0), V(0.04f, 0.03f, 0.05f), 0.005f);
            Sockets(m, V(0.3f, py + 0.015f, 0.049f), 0.034f, 3);
            for (int i = 0; i < 10; i++)
            {
                var p = V(-0.4725f + i * 0.105f, py - 0.034f, 0);
                m.finish = F.Trim; m.Loft(p, Down, 22, R(0, 0.0001f), R(0, 0.05f), R(0.022f, 0.05f), R(0.026f, 0.047f), R(0.026f, 0.0445f), R(0.018f, 0.043f).In(F.Reflector), R(-0.012f, 0.026f), R(-0.02f, 0.012f), R(-0.02f, 0.0001f));
                d.Emit(p + Down * 0.016f, 0.042f, null, LensType.Lamp, 0.006f);
            }
            d.drop = 0.16f;
        }

        public static void Matrix(FixtureDef d)
        {
            var m = d.body;
            const float w = 0.62f, thick = 0.09f;
            Clamp(d, -0.18f, 0.18f);
            float py = -0.11f, face = py - thick / 2;
            d.Move(2, V(0, py, 0));
            m.finish = F.Dark; m.RoundBox(V(0, -0.04f, 0), V(0.46f, 0.03f, 0.08f), 0.006f);
            m.finish = F.Coat; m.RoundBox(V(0, py, 0), V(w, thick, w), 0.016f);
            foreach (int s in new[] { -1, 1 }) { m.finish = F.Steel; m.RoundBox(V(s * (w / 2 + 0.002f), py, 0), V(0.008f, 0.03f, 0.12f), 0.003f); m.finish = F.Rubber; foreach (int t in new[] { -1, 1 }) m.RoundBox(V(s * w * 0.485f, py, t * w * 0.485f), V(0.035f, thick + 0.012f, 0.035f), 0.008f); }
            Display(m, V(0, py, -w / 2 - 0.002f), 0.1f); Sockets(m, V(0, py, w / 2 - 0.001f), 0.036f);
            m.finish = F.Barrel; m.RoundBox(V(0, face, 0), V(w * 0.95f, 0.012f, w * 0.95f), 0.004f);
            for (int y = 0; y < 5; y++) for (int x = 0; x < 5; x++)
            {
                var p = V((x - 2) * 0.115f, face - 0.006f, (y - 2) * 0.115f);
                m.finish = F.Trim.WithSpill(0.5f); m.Loft(p, Down, 18, R(0, 0.054f), R(0.01f, 0.051f), R(0.01f, 0.047f), R(0.002f, 0.044f).In(F.Reflector));
                d.Emit(p + Down * 0.003f, 0.044f, null, LensType.Glass, 0.012f);
            }
            d.drop = 0.18f;
        }

        // ---------------- blinders and strobes ----------------
        public static void Blinder(FixtureDef d, int columns, int rows)
        {
            var m = d.body;
            const float s = 0.2f, r = 0.083f;
            float w = columns * s, h = rows * s;
            Clamp(d, columns > 2 ? new[] { -0.2f, 0.2f } : new[] { 0f });
            float py = -0.02f - Mathf.Max(0.15f, h / 2 + 0.03f);
            d.Move(1, V(0, py, 0)); m.finish = F.Dark; m.Bracket(w / 2 + 0.022f, -0.02f, py - 0.02f, 0.04f, 0.006f);
            m.Knob(V(w / 2 + 0.026f, py, 0), X, 0.026f); m.Knob(V(-w / 2 - 0.026f, py, 0), -X, 0.026f);
            d.Move(2, V(0, py, 0));
            m.finish = F.Dark; m.RoundBox(V(0, py + 0.02f, 0), V(w * 0.96f, 0.05f, Mathf.Min(h, 0.2f) * 0.6f), 0.01f);
            for (int y = 0; y < rows; y++) for (int x = 0; x < columns; x++)
            {
                var c = V((x - (columns - 1) / 2f) * s, py, (y - (rows - 1) / 2f) * s);
                m.finish = F.Coat; // each lamp in its own rounded pod
                m.Loft(c, Down, rows * columns > 4 ? 20 : 26, Q(-0.055f, 0.001f, 0.001f, 3), Q(-0.055f, 0.045f, 0.045f, 3), Q(-0.045f, 0.056f, 0.056f, 3), Q(0.0f, 0.09f, 0.09f, 3.6f), Q(0.02f, 0.097f, 0.097f, 4.2f), Q(0.052f, 0.097f, 0.097f, 4.2f), Q(0.058f, 0.092f, 0.092f, 4f), R(0.058f, r * 1.02f), R(0.05f, r).In(F.Reflector), R(0.02f, r * 0.78f), R(0.0f, r * 0.42f), R(-0.006f, 0.0001f));
                m.finish = F.Dark; for (int i = 0; i < 3; i++) m.RoundBox(c + V(0, 0.047f - i * 0.016f, 0), V(0.115f + i * 0.02f, 0.004f, 0.115f + i * 0.02f), 0.0015f);
                m.Screw(c + V(0.085f, -0.056f, 0.085f), Down); m.Screw(c + V(-0.085f, -0.056f, -0.085f), Down);
                d.Emit(c + Down * 0.044f, r * 0.98f, null, LensType.Lamp, 0.014f);
            }
            d.softness = 1; d.haze = 0.5f; d.color = new Color(1, 0.74f, 0.42f);
            d.drop = -py + 0.06f;
        }

        public static void RetroLamp(FixtureDef d)
        {
            var m = d.body;
            const float r = 0.19f;
            Clamp(d, 0);
            float py = -0.02f - r - 0.05f; var o = V(0, py, 0);
            d.Move(1, o); m.finish = F.Dark; m.Bracket(r + 0.03f, -0.02f, py - 0.02f, 0.04f, 0.006f);
            m.Knob(V(r + 0.034f, py, 0), X, 0.026f); m.Knob(V(-r - 0.034f, py, 0), -X, 0.026f);
            d.Move(2, o); m.finish = F.Coat;
            m.Loft(o, Down, 40, R(-0.12f, 0.0001f), R(-0.12f, 0.045f), R(-0.11f, 0.055f), R(-0.075f, 0.06f), R(-0.07f, 0.1f), R(-0.04f, r * 0.8f), R(0.0f, r * 0.97f), R(0.02f, r * 1.03f), R(0.045f, r * 1.05f), R(0.052f, r * 1.02f), R(0.052f, r * 0.97f),
                R(0.045f, r * 0.96f).In(new F(0.9f, 0.62f, 0.4f, 1, 0.22f, 0.7f)), R(0.01f, r * 0.86f), R(-0.025f, r * 0.62f), R(-0.04f, r * 0.3f), R(-0.04f, 0.0001f));
            m.finish = F.Dark; m.RadialFins(o + Up * 0.09f, 0.05f, 0.075f, 0.04f, 20, 0.003f);
            m.finish = F.Steel; // lamp holder and front ring stays
            m.Tube(o + Up * 0.04f, o + Down * 0.002f, 0.03f, 0.026f, 18);
            for (int i = 0; i < 3; i++) { float a = i * Mathf.PI * 2 / 3; m.Strap(Vector3.Cross(Down, V(Mathf.Cos(a), 0, Mathf.Sin(a))), 0.006f, 0.003f, o + V(Mathf.Cos(a) * r * 0.97f, -0.048f, Mathf.Sin(a) * r * 0.97f), o + V(Mathf.Cos(a) * 0.06f, -0.052f, Mathf.Sin(a) * 0.06f)); }
            m.finish = F.Steel; m.Loft(o + Down * 0.05f, Down, 24, R(0, 0.056f), R(0.004f, 0.06f), R(0.008f, 0.056f), R(0.004f, 0.05f), R(0, 0.056f));
            d.Emit(o + Down * 0.03f, 0.046f, null, LensType.Lamp, 0.03f);
            d.emitters[0].radius = 0.1f;
            d.drop = -py + 0.055f;
        }

        /// <summary>Flat polygon blinder with a honeycomb front.</summary>
        public static void HoneycombBlinder(FixtureDef d, int sides, float r, int bars)
        {
            var m = d.body;
            Clamp(d, 0);
            float reach = sides == 3 ? r * 0.87f : sides == 4 ? r * 0.71f : r, py = -0.02f - Mathf.Max(r * 0.62f, 0.14f), t = 0.055f; var o = V(0, py, 0);
            d.Move(1, o); m.finish = F.Dark; m.Bracket(reach + 0.02f, -0.02f, py - 0.02f, 0.036f, 0.006f);
            m.Knob(V(reach + 0.024f, py, 0), X, 0.026f); m.Knob(V(-reach - 0.024f, py, 0), -X, 0.026f);
            m.finish = F.Steel; foreach (int s in new[] { -1, 1 }) m.Tube(V(s * reach * 0.6f, py, 0), V(s * (reach + 0.02f), py, 0), 0.01f, 0.01f, 10, false);
            d.Move(2, o); m.finish = F.Coat;
            m.Prism(o, sides, R(-t, 0.0001f), R(-t, r * 0.72f), R(-t + 0.006f, r * 0.76f), R(-t + 0.03f, r * 0.97f), R(-t + 0.036f, r), R(t - 0.006f, r), R(t, r * 0.985f), R(t, r * 0.925f), R(t - 0.016f, r * 0.91f).In(F.Barrel));
            m.Honeycomb(o + Down * (t - 0.014f), sides, r * 0.912f, bars);
            // electronics box with fins, display and sockets on the back
            float bw = Mathf.Min(r * 0.8f, 0.2f);
            m.RoundBox(o + Up * (t + 0.018f), V(bw, 0.04f, bw * 0.75f), 0.008f);
            m.finish = F.Dark; m.Fins(o + V(0, t + 0.037f, 0), V(bw * 0.85f, 0, 0), V(0, 0, bw * 0.6f), V(0, 0.012f, 0), 14, 0.003f);
            m.finish = F.Coat; Display(m, o + V(0, t + 0.018f, -bw * 0.375f - 0.002f), 0.08f); Sockets(m, o + V(0, t + 0.018f, bw * 0.375f - 0.001f), 0.032f);
            for (int i = 0; i < sides; i++) m.Screw(o + MeshKit.Corner(i, sides, r * 0.952f) + Down * t, Down, 0.005f);
            d.Emit(o + Down * (t + 0.004f), r * 0.6f, null, null);
            d.softness = 1; d.haze = 0.2f; d.color = new Color(1, 0.62f, 0.26f);
            d.accent = new Color(0.75f, 0.05f, 1f);
            d.drop = -py + t;
        }

        // ---------------- effects ----------------
        public static void MirrorBall(FixtureDef d)
        {
            var m = d.body;
            Clamp(d, 0);
            m.RoundBox(V(0, -0.05f, 0), V(0.11f, 0.065f, 0.11f), 0.012f); m.Cable(0.004f, V(0.05f, -0.05f, 0), V(0.09f, -0.05f, 0.01f), V(0.07f, -0.01f, 0.03f), V(0.02f, 0.01f, 0.045f));
            d.Move(1, V(0, -0.65f, 0));
            m.finish = F.Steel; m.Tube(V(0, -0.08f, 0), V(0, -0.1f, 0), 0.014f, 0.014f, 12); m.Tube(V(0, -0.1f, 0), V(0, -0.385f, 0), 0.0035f, 0.0035f, 6, false);
            m.finish = F.Dark; m.Loft(V(0, -0.38f, 0), Down, 18, R(0, 0.0001f), R(0, 0.022f), R(0.018f, 0.04f), R(0.024f, 0.04f));
            // dark core, so the gaps between the mirrors are not see-through
            var core = new Ring[13]; for (int i = 0; i < 13; i++) { float a = Mathf.PI * i / 12; core[i] = R(-Mathf.Cos(a) * 0.2485f, Mathf.Max(0.0001f, Mathf.Sin(a) * 0.2485f)); }
            m.finish = F.Dark; m.Loft(V(0, -0.65f, 0), Down, 32, core);
            m.Ball(V(0, -0.65f, 0), 0.25f, 26, 52);
            for (int i = 0; i < 18; i++) { float y = 1 - 2 * (i + 0.5f) / 18, r = Mathf.Sqrt(1 - y * y), a = i * 2.39996f; var v = V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); d.Emit(V(0, -0.65f, 0) + v * 0.26f, 0.012f, v, null); }
            d.drop = 0.9f;
        }

        static void Rays(FixtureDef d, float y, float ring, int count, float open, float r)
        {
            var m = d.body;
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2 / count, t = open * Mathf.Deg2Rad;
                var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var dir = o * Mathf.Sin(t) + Down * Mathf.Cos(t); var p = o * ring + V(0, y, 0);
                { m.finish = F.Trim.WithSpill(0.5f); m.Loft(p, dir, 14, R(-0.03f, r * 1.15f), R(0.004f, r * 1.3f), R(0.007f, r * 1.2f), R(0.007f, r * 1.02f), R(0.0f, r)); }
                d.Emit(p + dir * 0.002f, r, dir, LensType.Glass, r * 0.35f);
            }
        }

        public static void Derby(FixtureDef d)
        {
            var m = d.body;
            Hanger(d, 0.155f, 0.09f, 0.034f, false); // only the lens dome below the box turns
            d.Move(0, Vector3.zero); m.finish = F.Coat;
            m.RoundBox(V(0, -0.105f, 0), V(0.3f, 0.12f, 0.28f), 0.022f);
            Vents(m, V(0, -0.1f, 0.1405f), V(0.2f, 0, 0), V(0, 0.05f, 0), 12); Display(m, V(0.085f, -0.1f, -0.142f), 0.09f);
            m.finish = F.Dark; m.Loft(V(0, -0.163f, 0), Down, 28, R(0, 0.136f), R(0.006f, 0.136f), R(0.006f, 0.128f), R(0.0f, 0.127f));
            d.Move(1, V(0, -0.18f, 0));
            m.finish = F.Trim; m.Loft(V(0, -0.16f, 0), Down, 28, R(0, 0.125f), R(0.012f, 0.122f), R(0.035f, 0.11f), R(0.06f, 0.082f), R(0.075f, 0.045f), R(0.08f, 0.0001f));
            Rays(d, -0.193f, 0.112f, 12, 48, 0.016f);
            foreach (var p in Hex(0.045f, 1)) m.Lens(V(p.x, -0.233f + (p.x * p.x + p.y * p.y) * 5f, p.y), Down, 0.012f, 0.5f, LensType.Glass, 0.004f, 10);
            d.drop = 0.25f;
        }

        public static void Spinner(FixtureDef d)
        {
            var m = d.body;
            Clamp(d, -0.06f, 0.06f);
            m.finish = F.Coat; m.Loft(V(0, -0.018f, 0), Down, 30, R(0, 0.0001f), R(0, 0.115f), R(0.01f, 0.125f), R(0.07f, 0.125f), R(0.08f, 0.11f), R(0.08f, 0.0001f));
            Display(m, V(0, -0.055f, -0.126f), 0.08f); Sockets(m, V(0, -0.055f, 0.121f), 0.03f, 3);
            d.Move(1, V(0, -0.2f, 0));
            m.finish = F.Dark; m.Tube(V(0, -0.098f, 0), V(0, -0.115f, 0), 0.06f, 0.06f, 20);
            m.finish = F.Coat; m.Loft(V(0, -0.115f, 0), Down, 34, R(0, 0.0001f), R(0, 0.13f), R(0.02f, 0.185f), R(0.05f, 0.205f), R(0.075f, 0.205f), R(0.078f, 0.198f).In(F.Trim), R(0.1f, 0.18f), R(0.125f, 0.13f), R(0.135f, 0.1f), R(0.14f, 0.0001f));
            m.finish = F.Dark; m.RadialFins(V(0, -0.135f, 0), 0.11f, 0.185f, 0.03f, 24, 0.004f);
            Rays(d, -0.21f, 0.182f, 8, 62, 0.026f); Rays(d, -0.253f, 0.075f, 5, 25, 0.026f);
            d.drop = 0.28f;
        }

        public static void Beacon(FixtureDef d)
        {
            var m = d.body;
            Clamp(d, 0);
            m.finish = F.Coat; m.Loft(V(0, -0.018f, 0), Down, 28, R(0, 0.0001f), R(0, 0.085f), R(0.012f, 0.1f), R(0.05f, 0.1f), R(0.055f, 0.092f), R(0.055f, 0.0001f));
            m.Cable(0.004f, V(0.09f, -0.045f, 0), V(0.13f, -0.045f, 0), V(0.1f, -0.0f, 0.03f), V(0.03f, 0.01f, 0.045f));
            // protective cage
            {
                m.finish = F.Steel;
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                    m.Strap(Vector3.Cross(o, Up), 0.004f, 0.004f, o * 0.094f + Down * 0.07f, o * 0.096f + Down * 0.17f, o * 0.075f + Down * 0.215f, o * 0.02f + Down * 0.235f);
                }
                m.Loft(V(0, -0.14f, 0), Down, 28, R(0, 0.095f), R(0.002f, 0.099f), R(0.004f, 0.095f), R(0.002f, 0.092f), R(0, 0.095f)); m.Tube(V(0, -0.232f, 0), V(0, -0.24f, 0), 0.024f, 0.02f, 12);
            }
            d.Move(1, V(0, -0.15f, 0));
            m.finish = F.Dark; m.Tube(V(0, -0.072f, 0), V(0, -0.09f, 0), 0.04f, 0.036f, 16);
            foreach (int s in new[] { -1, 1 })
            {
                m.finish = F.Coat; m.Loft(V(0, -0.15f, 0), Z * s, 22, R(0.0f, 0.0001f), R(0.002f, 0.022f), R(0.02f, 0.046f), R(0.04f, 0.054f), R(0.042f, 0.054f), R(0.042f, 0.051f), R(0.036f, 0.05f).In(F.Reflector), R(0.015f, 0.03f), R(0.01f, 0.0001f));
                d.Emit(V(0, -0.15f, s * 0.036f), 0.048f, Z * s, LensType.Lamp, 0.006f);
            }
            d.drop = 0.24f;
        }

        public static void Projector(FixtureDef d, float len)
        {
            var m = d.body;
            float py = Hanger(d, 0.09f, len * 0.45f + 0.03f), back = len * 0.5f, front = len * 0.5f; var o = V(0, py, 0);
            m.Loft(o, Down, 28, Q(-back, 0.001f, 0.001f, 5), Q(-back, 0.072f, 0.08f, 5), Q(-back + 0.012f, 0.085f, 0.095f, 5), Q(front - 0.06f, 0.085f, 0.095f, 5), Q(front - 0.045f, 0.07f, 0.075f, 3), R(front - 0.04f, 0.062f), R(front - 0.01f, 0.062f));
            m.finish = F.Dark; foreach (int s in new[] { -1, 1 }) m.Fins(o + V(0, 0.02f, s * 0.094f), V(0.13f, 0, 0), V(0, len * 0.55f, 0), V(0, 0, s * 0.014f), 12, 0.003f);
            Display(m, o + V(0, back + 0.001f, 0), 0.0f + 0.05f);
            Bezel(m, o + Down * front, 0.066f, 0.054f, 0.014f, 26, F.Dark);
            d.Emit(o + Down * (front - 0.012f), 0.053f, null, LensType.Glass, 0.02f);
            d.drop = -py + front;
        }

        // ---------------- lasers ----------------
        public static void LaserBox(FixtureDef d)
        {
            var m = d.body;
            float py = Hanger(d, 0.15f, 0.13f); var o = V(0, py, 0);
            m.RoundBox(o, V(0.28f, 0.15f, 0.2f), 0.012f);
            m.finish = F.Dark; foreach (int s in new[] { -1, 1 }) m.Fins(o + V(0, 0.005f, s * 0.099f), V(0, 0.12f, 0), V(0.25f, 0, 0), V(0, 0, s * 0.018f), 11, 0.004f);
            m.finish = F.Trim; m.RoundBox(o + Down * 0.075f, V(0.255f, 0.008f, 0.175f), 0.003f);
            m.finish = F.Dark; m.Loft(o + Down * 0.078f, Down, 26, R(0, 0.052f), R(0.012f, 0.05f), R(0.012f, 0.038f), R(0.004f, 0.037f).In(F.Barrel), R(0.004f, 0.0001f));
            
            {
                m.finish = F.Label; m.Box(o + V(0.095f, -0.0795f, 0.04f), V(0.045f, 0.001f, 0.045f)); m.Box(o + V(-0.09f, -0.0795f, 0.055f), V(0.06f, 0.001f, 0.016f));
                m.finish = F.Seam; m.Box(o + V(0.095f, -0.0802f, 0.04f), V(0.005f, 0.001f, 0.026f));
                m.finish = F.Led; m.Tube(o + V(-0.1f, -0.078f, -0.055f), o + V(-0.1f, -0.081f, -0.055f), 0.004f, 0.004f, 8);
                m.finish = F.Steel; m.Tube(o + V(-0.075f, 0.074f, 0), o + V(-0.075f, 0.082f, 0), 0.012f, 0.012f, 12);
                m.finish = F.Coat;
            }
            m.Lens(o + Down * 0.0845f, Down, 0.036f, 0.5f, LensType.Glass, 0);
            d.Emit(o + Down * 0.088f, 0.02f, null, null);
            d.drop = -py + 0.09f;
        }

        public static void LaserBar(FixtureDef d)
        {
            var m = d.body;
            Bar(d, 1.05f, 0, 0, 0.1f);
            float y = -d.drop + 0.02f - 0.006f;
            for (int i = 0; i < 8; i++)
            {
                var p = V(-0.48f + i * 0.13714f, y, 0);
                m.finish = F.Dark; m.Loft(p, Down, 16, R(0, 0.03f), R(0.01f, 0.027f), R(0.01f, 0.018f), R(0.003f, 0.017f).In(F.Barrel), R(0.003f, 0.0001f));
                m.Lens(p + Down * 0.005f, Down, 0.017f, i / 7f, LensType.Glass, 0, 12);
            }
            { m.finish = F.Label; m.Box(V(0.41f, y - 0.0005f, 0.026f), V(0.05f, 0.001f, 0.014f)); }
            d.Emit(V(0, y - 0.01f, 0), 0.02f, null, null);
        }
    }
}
