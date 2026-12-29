using System.Collections.Generic;
using UnityEngine;
using F = LumaRig.EditorTools.Finish;

namespace LumaRig.EditorTools
{
    /// <summary>
    /// The Laser Star: thin truss arms with small mirrors, in two halves that turn against each other, and the ways the beams take
    /// from mirror to mirror. Every pattern is worked out here once and stored in the mesh; the shader shows one of them at a time.
    /// </summary>
    public class LaserWeb
    {
        const float Hub = -2.45f, Upper = 1, Lower = 10; // parts: turns with the pan, turns the other way
        const int Chains = 32, Patterns = 6;
        static readonly F Metal = new F(0.2f, 0.2f, 0.215f, 1, 0.42f), Glass = F.Bright.WithSpill(0.02f);
        struct Mirror { public Vector3 pos; public float part; }

        readonly List<Mirror> top = new List<Mirror>(), low = new List<Mirror>(); // sorted by their direction round the hub
        readonly List<Mirror> topTips = new List<Mirror>(), lowTips = new List<Mirror>(); // the outermost ones, where the fans of beams spread
        readonly List<Mirror> lasers = new List<Mirror>(); // where the beams start: fixed below the clamp

        // ---------------- housing ----------------
        public static void Build(FixtureDef d)
        {
            var w = new LaserWeb(); d.web = w; var m = d.body; bool near = MeshKit.Detail > 0.9f;
            // pole with four small lasers at its top
            Housings.HangFrom(d);
            m.finish = F.Dark; m.RoundBox(new Vector3(0, -0.05f, 0), new Vector3(0.2f, 0.07f, 0.2f), 0.012f);
            m.finish = F.Steel; m.Tube(new Vector3(0, -0.08f, 0), new Vector3(0, Hub, 0), 0.02f, 0.02f, 12);
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 2; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var at = o * 0.13f + new Vector3(0, -0.13f, 0); var aim = (o * 0.45f + Vector3.down).normalized;
                m.finish = F.Coat; m.RoundBox(at, new Vector3(0.075f, 0.13f, 0.075f), 0.01f, Quaternion.FromToRotation(Vector3.down, aim));
                m.finish = F.Barrel.WithSpill(1); m.Tube(at + aim * 0.062f, at + aim * 0.075f, 0.018f, 0.018f, 10);
                w.lasers.Add(new Mirror { pos = at + aim * 0.08f, part = 0 });
            }
            // two hubs, one below the other
            foreach (float s in new[] { 1f, -1f })
            {
                d.Move(s > 0 ? Upper : Lower, new Vector3(0, Hub, 0));
                m.finish = F.Coat; m.Loft(new Vector3(0, Hub + s * 0.012f, 0), Vector3.up * s, 24, new Ring(0, 0.0001f), new Ring(0, 0.125f), new Ring(0.05f, 0.125f), new Ring(0.13f, 0.06f), new Ring(0.13f, 0.0001f));
                m.finish = F.Bright; m.Loft(new Vector3(0, Hub + s * 0.02f, 0), Vector3.up * s, 24, new Ring(0, 0.1255f), new Ring(0, 0.129f), new Ring(0.014f, 0.129f), new Ring(0.014f, 0.1255f));
            }
            // arms: a flat row and a steep row in each half
            int number = 0;
            foreach (float s in new[] { 1f, -1f })
                for (int row = 0; row < 2; row++)
                {
                    int count = row == 0 ? 8 : 5; float lift = row == 0 ? 15 : s > 0 ? 43 : 52;
                    for (int i = 0; i < count; i++, number++)
                    {
                        float turn = (i + (s > 0 ? 0 : 0.5f) + row * 0.35f) * 360f / count, up = lift + (i % 2 == 0 ? 4 : -4);
                        Vector3 dir = Quaternion.Euler(0, turn, 0) * (Quaternion.Euler(-up * s, 0, 0) * Vector3.forward);
                        w.Arm(d, s > 0 ? Upper : Lower, dir, 2.15f - (number * 7 % 5) * 0.11f - row * 0.12f, number, near);
                    }
                }
            foreach (var list in new[] { w.top, w.low, w.topTips, w.lowTips }) list.Sort(ByTurn);
            d.Move(0, Vector3.zero); d.Emit(new Vector3(0, Hub, 0), 0.05f, null, null);
            d.drop = -Hub + 2.1f;
        }

        static float Turn(Mirror m) { return Mathf.Atan2(m.pos.z, m.pos.x); }
        static int ByTurn(Mirror a, Mirror b) { return Turn(a).CompareTo(Turn(b)); }

        void Arm(FixtureDef d, float part, Vector3 dir, float length, int number, bool near)
        {
            var m = d.body; var hub = new Vector3(0, Hub, 0); d.Move(part, hub);
            Vector3 side = Vector3.Cross(Vector3.up, dir).normalized, over = Vector3.Cross(dir, side);
            Vector3 root = hub + dir * 0.1f, end = hub + dir * length;
            // two chords with a zigzag between them
            m.finish = Metal; float wide = 0.042f, thin = 0.02f; int laces = near ? 11 : 5;
            foreach (int s in new[] { -1, 1 }) m.Tube(root + side * (s * wide), end + side * (s * thin), 0.007f, 0.006f, near ? 6 : 3, false);
            Vector3 last = root + side * -wide;
            for (int i = 1; i <= laces; i++)
            {
                float k = (float)i / laces; Vector3 next = Vector3.Lerp(root, end, k) + side * ((i % 2 == 0 ? -1 : 1) * Mathf.Lerp(wide, thin, k));
                m.Tube(last, next, 0.004f, 0.004f, near ? 4 : 3, false); last = next;
            }
            // cross rods, one lying, one standing, with a mirror on each end
            for (int r = 0; r < 2; r++)
            {
                float k = r == 0 ? 0.62f : 0.86f; Vector3 at = Vector3.Lerp(root, end, k), way = (number + r) % 2 == 0 ? side : over; float half = 0.34f - r * 0.08f;
                m.finish = Metal; m.Tube(at - way * half, at + way * half, 0.005f, 0.005f, near ? 5 : 3, false);
                Put(m, part, at + way * half, way, dir, near);
                if (r == 0) Put(m, part, at - way * half, -way, dir, near);
            }
            Put(m, part, end + dir * 0.02f, dir, side, near); (part == Upper ? topTips : lowTips).Add(part == Upper ? top[top.Count - 1] : low[low.Count - 1]);
        }

        void Put(MeshKit m, float part, Vector3 at, Vector3 stem, Vector3 lean, bool near)
        {
            Vector3 face = (-stem + lean * 0.7f + new Vector3(0, part == Upper ? -0.8f : 0.8f, 0)).normalized; // looks at the other half
            m.finish = F.Dark; m.Tube(at - stem * 0.02f, at + stem * 0.008f, 0.011f, 0.011f, near ? 8 : 4);
            m.finish = Glass; m.Loft(at + stem * 0.012f, face, near ? 14 : 6, new Ring(-0.006f, 0.0001f), new Ring(-0.006f, 0.03f), new Ring(0.001f, 0.03f), new Ring(0.003f, 0.026f), new Ring(0.003f, 0.0001f));
            (part == Upper ? top : low).Add(new Mirror { pos = at + stem * 0.012f + face * 0.004f, part = part });
        }

        // ---------------- beams ----------------
        /// <summary>The mirror at a place round the hub, 0-1.</summary>
        static Mirror At(List<Mirror> list, float turn) { int i = Mathf.RoundToInt(turn * list.Count) % list.Count; return list[i < 0 ? i + list.Count : i]; }

        const int Fans = 8;
        /// <summary>
        /// The mirrors a chain meets. Eight thick beams come from the lasers; each one hits a mirror that splits it into a fan of up
        /// to four, k = 0-3, and those jump on. So the eye finds a structure and not a tangle.
        /// </summary>
        List<Mirror> Path(int pattern, int chain, System.Random random)
        {
            int fan = chain % Fans, k = chain / Fans; float turn = (fan * 3 % Fans) / (float)Fans, open = (k == 0 ? -0.5f : k == 1 ? 0.5f : k == 2 ? -1.5f : 1.5f);
            var p = new List<Mirror> { lasers[(int)(turn * 4) % 4] };
            if (pattern == 0) { p.Add(At(topTips, turn)); p.Add(At(lowTips, turn + open * 0.13f)); p.Add(At(topTips, turn + open * 0.26f)); p.Add(At(lowTips, turn + open * 0.39f)); }                 // crown: fans that spread round the star
            else if (pattern == 1) { float four = fan % 4 / 4f; p.Add(At(topTips, four)); p.Add(At(low, (chain * 5 % 32) / 32f)); p.Add(At(topTips, four + 0.5f)); p.Add(At(lowTips, turn + open * 0.1f)); } // fans: four mirrors hold everything
            else if (pattern == 2) { float at = turn + (k + 0.5f) / 32f; p.Add(At(top, at)); p.Add(At(lowTips, at + 0.18f)); p.Add(At(topTips, at + 0.36f)); }                                               // cage: slanted struts, they twist
            else if (pattern == 3) { p.Add(At(topTips, turn)); p.Add(At(lowTips, turn + 0.5f + open * 0.06f)); p.Add(At(topTips, turn + 0.1f + open * 0.12f)); p.Add(At(low, turn + 0.6f + open * 0.06f)); }  // straight through the middle
            else if (pattern == 4) { p.Add(At(topTips, turn)); p.Add(At(topTips, turn + 0.38f)); p.Add(At(lowTips, turn + 0.38f + open * 0.05f)); p.Add(At(lowTips, turn + 0.76f + open * 0.05f)); }          // a star in each half
            else { p.Add(topTips[fan * 5 % topTips.Count]); for (int i = 0; i < 3; i++) p.Add(i % 2 == 0 ? low[random.Next(low.Count)] : top[random.Next(top.Count)]); }                                      // wild
            return p;
        }

        public Mesh LightMesh(string name, Bounds bounds)
        {
            var m = new MeshKit(); var random = new System.Random(7);
            for (int pattern = 0; pattern < Patterns; pattern++)
                for (int c = 0; c < Chains; c++)
                {
                    var path = Path(pattern, c, random); int jumps = path.Count - 1; bool leaves = c % Fans == 1 || c % Fans == 4, first = c < Fans; int all = jumps + (leaves ? 1 : 0);
                    for (int j = 0; j < jumps; j++)
                    {
                        if (j == 0 && !first) continue; // the fan shares the beam from the laser
                        Beam(m, j == 0 ? 3 : 0, pattern, c, j, all, path[j], path[j + 1], 4);
                        Sprite(m, 1, pattern, c, j, all, path[j], path[j + 1]);
                    }
                    if (!leaves) continue;
                    var end = path[jumps]; Vector3 way = end.pos - path[jumps - 1].pos, side = end.pos; way.y = side.y = 0;
                    var to = new Mirror { pos = (side.normalized + way.normalized * 0.6f + new Vector3(0, (float)random.NextDouble() * 0.8f - 0.5f, 0)).normalized, part = end.part };
                    Beam(m, 2, pattern, c, jumps, all, end, to, 8);
                }
            return m.ToMesh(name, bounds);
        }

        static void Sprite(MeshKit m, int kind, int pattern, int chain, int jump, int jumps, Mirror from, Mirror to)
        {
            Vector4 a, b, d; Data(from, to, chain, jump, jumps, out a, out b, out d);
            int q = m.Raw(Vector3.zero, new Vector4(-1, -1, kind, pattern), a, b, d);
            m.Raw(Vector3.zero, new Vector4(-1, 1, kind, pattern), a, b, d); m.Raw(Vector3.zero, new Vector4(1, 1, kind, pattern), a, b, d); m.Raw(Vector3.zero, new Vector4(1, -1, kind, pattern), a, b, d);
            m.Tri(q, q + 1, q + 2); m.Tri(q, q + 2, q + 3);
        }

        static void Data(Mirror from, Mirror to, int chain, int jump, int jumps, out Vector4 a, out Vector4 b, out Vector4 d)
        {
            a = new Vector4(from.pos.x, from.pos.y, from.pos.z, from.part); b = new Vector4(to.pos.x, to.pos.y, to.pos.z, to.part); d = new Vector4(Hub, chain, jump, jumps);
        }

        static void Beam(MeshKit m, int kind, int pattern, int chain, int jump, int jumps, Mirror from, Mirror to, int steps)
        {
            Vector4 a, b, d; Data(from, to, chain, jump, jumps, out a, out b, out d);
            for (int s = 0; s <= steps; s++)
            {
                float y = kind == 2 ? Mathf.Pow((float)s / steps, 1.6f) : (float)s / steps;
                int k = m.Raw(Vector3.zero, new Vector4(y, -1, kind, pattern), a, b, d);
                m.Raw(Vector3.zero, new Vector4(y, 1, kind, pattern), a, b, d);
                if (s < steps) { m.Tri(k, k + 2, k + 1); m.Tri(k + 1, k + 2, k + 3); }
            }
        }
    }
}
