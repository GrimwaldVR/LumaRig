using System.Collections.Generic;
using UnityEngine;

namespace LumaRig.EditorTools
{
    /// <summary>Surface finish, stored in the vertices so a whole fixture needs one material and one draw call.</summary>
    public struct Finish
    {
        public Color color; public float metal, rough;
        public float spill;  // how strongly this surface catches the fixture's own light
        public float coat;   // 1 = takes the fixture's housing color
        public float glow;   // 1 = small constant light, such as a display
        public Finish(float r, float g, float b, float metal, float rough, float spill = 0, float coat = 0, float glow = 0)
        { color = new Color(r, g, b); this.metal = metal; this.rough = rough; this.spill = spill; this.coat = coat; this.glow = glow; }

        public static readonly Finish
            Coat = new Finish(1, 1, 1, 0, 0.42f, 0, 1),
            Trim = new Finish(0.03f, 0.03f, 0.032f, 0, 0.16f),
            Rubber = new Finish(0.012f, 0.012f, 0.012f, 0, 0.85f),
            Seam = new Finish(0.006f, 0.006f, 0.006f, 0, 0.9f),
            Steel = new Finish(0.5f, 0.5f, 0.52f, 1, 0.36f),
            Bright = new Finish(0.86f, 0.86f, 0.88f, 1, 0.12f),
            Dark = new Finish(0.11f, 0.11f, 0.12f, 1, 0.45f),
            Barrel = new Finish(0.03f, 0.03f, 0.03f, 0, 0.55f, 0.5f),
            Reflector = new Finish(0.85f, 0.85f, 0.86f, 1, 0.14f, 0.7f),
            Leaf = new Finish(0.025f, 0.025f, 0.026f, 0, 0.6f, 0.35f),
            Label = new Finish(0.75f, 0.6f, 0.05f, 0, 0.5f),
            Display = new Finish(0.05f, 0.35f, 1f, 0, 0.2f, 0, 0, 1),
            Led = new Finish(0.1f, 1f, 0.2f, 0, 0.3f, 0, 0, 1);
        public Finish WithSpill(float s) { var f = this; f.spill = s; return f; }
    }

    /// <summary>Lens looks drawn by the housing shader.</summary>
    public enum LensType { Glass = 1, Fresnel = 2, Par = 3, Led = 4, Lamp = 5, LedGrid = 6, Diffuser = 7, Honeycomb = 8, ColorStrobe = 9, Ring = 10, Flash = 11 }

    /// <summary>One ring of a lofted shape: distance along the axis, half width and depth, and how square it is (2 = round, 5 = boxy).</summary>
    public struct Ring
    {
        public float y, x, z, square; public Finish? finish;
        public Ring(float y, float r) { this.y = y; x = z = r; square = 2; finish = null; }
        public Ring(float y, float x, float z, float square) { this.y = y; this.x = x; this.z = z; this.square = square; finish = null; }
        public Ring In(Finish f) { var r = this; r.finish = f; return r; } // finish from this ring onward
    }

    /// <summary>
    /// Builds housings from bevelled boxes, lofts, plates and straps. Vertices also carry what the shaders need:
    /// uv0 (kind, emitter index, spill, lens type), uv1 (lens position, metal, roughness), uv2 (color, coat), uv3 (pivot, part).
    /// </summary>
    public class MeshKit
    {
        /// <summary>1 = full models. Below 1 round parts get fewer sides and tiny parts are left out, for the copy seen from a distance.</summary>
        public static float Detail = 1;
        static bool Far { get { return Detail < 1; } }
        static int Sides(int n, int least = 5) { return Far ? Mathf.Max(Mathf.Min(n, least), Mathf.RoundToInt(n * Detail)) : n; }

        public readonly List<Vector3> verts = new List<Vector3>();
        public readonly List<Vector3> normals = new List<Vector3>();
        public readonly List<Vector4> uv0 = new List<Vector4>(), uv1 = new List<Vector4>(), uv2 = new List<Vector4>(), uv3 = new List<Vector4>();
        public readonly List<int> tris = new List<int>();

        public Vector3 pivot;
        public float part;      // 0 fixed, 1 pans, 2 pans and tilts, 3 tilts the opposite way, 4-9 mirrors, own pivots and drums: see LRPart
        public Finish finish = Finish.Coat;
        float lensIndex, lensType;
        Vector2 lensPos;

        // Console parts replace the lens data with their own: kind and three values, travel, and where a point sits on the part.
        public Vector4? tag; public Vector3 travel; public System.Func<Vector3, Vector2> local;

        /// <summary>For scenery: fill this in to get pictures wrapped around round parts, in meters. By the number of the point.</summary>
        public Dictionary<int, Vector2> wrap;
        static float Around(float radius) { float c = radius * Mathf.PI * 2; return c < 0.7f ? c : Mathf.Max(1, Mathf.RoundToInt(c)); } // big ones close without a seam

        int Vert(Vector3 p, Vector3 n)
        {
            verts.Add(p); normals.Add(n);
            if (tag.HasValue)
            {
                Vector2 at = local != null ? local(p) : Vector2.zero;
                uv0.Add(tag.Value); uv1.Add(new Vector4(at.x, at.y, finish.metal, finish.rough));
                uv2.Add(new Vector4(finish.color.r, finish.color.g, finish.color.b, 0)); uv3.Add(new Vector4(travel.x, travel.y, travel.z, 0));
                return verts.Count - 1;
            }
            float kind = lensType > 0 ? 1 : finish.glow > 0 ? 2 : 0;
            uv0.Add(new Vector4(kind, lensIndex, finish.spill, lensType));
            uv1.Add(new Vector4(lensPos.x, lensPos.y, finish.metal, finish.rough));
            uv2.Add(new Vector4(finish.color.r, finish.color.g, finish.color.b, finish.coat));
            uv3.Add(new Vector4(pivot.x, pivot.y, pivot.z, part));
            return verts.Count - 1;
        }

        /// <summary>Raw vertex for the beam and laser meshes.</summary>
        public int Raw(Vector3 p, Vector4 a, Vector4 b, Vector4 c, Vector4 d)
        {
            verts.Add(p); normals.Add(Vector3.up); uv0.Add(a); uv1.Add(b); uv2.Add(c); uv3.Add(d);
            return verts.Count - 1;
        }

        /// <summary>Moves everything added since the mesh had this many points.</summary>
        public void Move(int from, Vector3 offset, Quaternion turn)
        {
            for (int i = from; i < verts.Count; i++)
            {
                verts[i] = offset + turn * verts[i]; normals[i] = turn * normals[i];
                Vector3 t = turn * new Vector3(uv3[i].x, uv3[i].y, uv3[i].z); uv3[i] = new Vector4(t.x, t.y, t.z, uv3[i].w); // travel of keys and faders
            }
        }

        public void Tri(int a, int b, int c) { tris.Add(a); tris.Add(b); tris.Add(c); }

        /// <summary>Flat quad. Points run clockwise when seen from the side the normal points to.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 n = Vector3.Cross((b - a) * 1000, (c - a) * 1000).normalized; // in mm: Unity calls very short vectors zero
            int i = Vert(a, n); Vert(b, n); Vert(c, n); Vert(d, n);
            Tri(i, i + 1, i + 2); Tri(i, i + 2, i + 3);
        }

        /// <summary>Any flat shape that is already divided into triangles, all facing <paramref name="normal"/>.</summary>
        public void Flat(Vector3[] p, int[] t, Vector3 normal)
        {
            int first = verts.Count;
            foreach (var v in p) Vert(v, normal);
            for (int i = 0; i < t.Length; i += 3)
            {
                bool flip = Vector3.Dot(Vector3.Cross(p[t[i + 1]] - p[t[i]], p[t[i + 2]] - p[t[i]]), normal) < 0;
                Tri(first + t[i], first + t[flip ? i + 2 : i + 1], first + t[flip ? i + 1 : i + 2]);
            }
        }

        /// <summary>Convex polygon with a normal per corner, turned so that it faces <paramref name="outward"/>.</summary>
        void Poly(Vector3 outward, Vector3[] p, Vector3[] n)
        {
            int first = verts.Count;
            for (int i = 0; i < p.Length; i++) Vert(p[i], n.Length == 1 ? n[0] : n[i]);
            bool flip = Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), outward) < 0;
            for (int i = 1; i < p.Length - 1; i++) if (flip) Tri(first, first + i + 1, first + i); else Tri(first, first + i, first + i + 1);
        }

        // ---------------- boxes ----------------
        public void Box(Vector3 center, Vector3 size) { Box(center, size, Quaternion.identity); }
        public void Box(Vector3 center, Vector3 size, Quaternion rot)
        {
            Vector3 x = rot * new Vector3(size.x / 2, 0, 0), y = rot * new Vector3(0, size.y / 2, 0), z = rot * new Vector3(0, 0, size.z / 2);
            Face(center, x, y, z); Face(center, -x, y, -z);
            Face(center, y, z, x); Face(center, -y, z, -x);
            Face(center, z, x, y); Face(center, -z, x, -y);
        }
        void Face(Vector3 c, Vector3 n, Vector3 u, Vector3 v) { c += n; Quad(c - u - v, c + u - v, c + u + v, c - u + v); }

        public void RoundBox(Vector3 center, Vector3 size, float bevel) { RoundBox(center, size, bevel, Quaternion.identity); }

        /// <summary>Box with one bevel whose normals blend between the faces, so the edge catches light like a rounded casting.</summary>
        public void RoundBox(Vector3 center, Vector3 size, float bevel, Quaternion rot)
        {
            if (Far && Mathf.Min(size.x, Mathf.Min(size.y, size.z)) < 0.004f && Mathf.Max(size.x, Mathf.Max(size.y, size.z)) < 0.03f) return;
            if (Far && bevel < 0.012f) { Box(center, size, rot); return; }
            float[] h = { size.x / 2, size.y / 2, size.z / 2 };
            bevel = Mathf.Min(bevel, Mathf.Min(h[0], Mathf.Min(h[1], h[2])) * 0.95f);
            System.Func<int, int, int, int, Vector3> P = (axis, sx, sy, sz) => center + rot * new Vector3(
                sx * (h[0] - (axis == 0 ? 0 : bevel)), sy * (h[1] - (axis == 1 ? 0 : bevel)), sz * (h[2] - (axis == 2 ? 0 : bevel)));
            System.Func<int, int, Vector3> N = (axis, s) => rot * new Vector3(axis == 0 ? s : 0, axis == 1 ? s : 0, axis == 2 ? s : 0);
            for (int s = -1; s <= 1; s += 2)
            {
                Poly(N(0, s), new[] { P(0, s, -1, -1), P(0, s, 1, -1), P(0, s, 1, 1), P(0, s, -1, 1) }, new[] { N(0, s) });
                Poly(N(1, s), new[] { P(1, -1, s, -1), P(1, 1, s, -1), P(1, 1, s, 1), P(1, -1, s, 1) }, new[] { N(1, s) });
                Poly(N(2, s), new[] { P(2, -1, -1, s), P(2, 1, -1, s), P(2, 1, 1, s), P(2, -1, 1, s) }, new[] { N(2, s) });
                for (int t = -1; t <= 1; t += 2)
                {
                    Poly(N(0, s) + N(1, t), new[] { P(0, s, t, -1), P(1, s, t, -1), P(1, s, t, 1), P(0, s, t, 1) }, new[] { N(0, s), N(1, t), N(1, t), N(0, s) });
                    Poly(N(1, s) + N(2, t), new[] { P(1, -1, s, t), P(2, -1, s, t), P(2, 1, s, t), P(1, 1, s, t) }, new[] { N(1, s), N(2, t), N(2, t), N(1, s) });
                    Poly(N(2, s) + N(0, t), new[] { P(2, t, -1, s), P(0, t, -1, s), P(0, t, 1, s), P(2, t, 1, s) }, new[] { N(2, s), N(0, t), N(0, t), N(2, s) });
                    for (int u = -1; u <= 1; u += 2)
                        Poly(N(0, s) + N(1, t) + N(2, u), new[] { P(0, s, t, u), P(1, s, t, u), P(2, s, t, u) }, new[] { N(0, s), N(1, t), N(2, u) });
                }
            }
        }

        // ---------------- round shapes ----------------
        static void Basis(Vector3 dir, out Vector3 u, out Vector3 v)
        {
            u = Vector3.Cross(Mathf.Abs(dir.y) < 0.9f ? Vector3.up : Vector3.forward, dir).normalized;
            v = Vector3.Cross(dir, u);
        }

        static Vector2 Super(float t, float square)
        {
            float c = Mathf.Cos(t), s = Mathf.Sin(t), e = 2 / square;
            return new Vector2((c < 0 ? -1 : 1) * Mathf.Pow(Mathf.Abs(c), e), (s < 0 ? -1 : 1) * Mathf.Pow(Mathf.Abs(s), e));
        }

        /// <summary>
        /// Skins a row of rings along <paramref name="axis"/>. Going outward and then back in makes lips and recesses.
        /// Shallow angles are shaded smooth, sharp ones stay crisp.
        /// </summary>
        public void Loft(Vector3 origin, Vector3 axis, int sides, params Ring[] rings)
        {
            if (Far)
            {
                bool boxy = false; foreach (var ring in rings) if (ring.square > 2.4f) boxy = true;
                sides = boxy ? Mathf.Max(8, Mathf.RoundToInt(sides * Detail / 4) * 4) : Sides(sides, sides <= 6 ? 3 : sides <= 10 ? 5 : 7);
            }
            Vector3 u, v; Basis(axis, out u, out v);
            // keep x = world x for shapes that point down
            if (Mathf.Abs(axis.y) > 0.9f) { u = Vector3.right; v = Vector3.Cross(axis, u); }
            int n = rings.Length;
            var p = new Vector3[n, sides + 1];
            for (int i = 0; i < n; i++)
                for (int k = 0; k <= sides; k++)
                {
                    Vector2 q = Super((k + 0.5f) * Mathf.PI * 2 / sides, rings[i].square);
                    p[i, k] = origin + axis * rings[i].y + u * (q.x * rings[i].x) + v * (q.y * rings[i].z);
                }
            var seg = new Vector3[n - 1, sides + 1];
            for (int i = 0; i < n - 1; i++)
                for (int k = 0; k <= sides; k++)
                {
                    int a = (k + sides - 1) % sides, b = (k + 1) % sides;
                    Vector3 around = (p[i, b] - p[i, a]) + (p[i + 1, b] - p[i + 1, a]);
                    seg[i, k] = Vector3.Cross(around, p[i + 1, k] - p[i, k]).normalized;
                }
            var keep = finish; float widest = 0, run = 0; foreach (var ring in rings) widest = Mathf.Max(widest, Mathf.Max(ring.x, ring.z));
            for (int i = 0; i < n - 1; i++)
            {
                if (rings[i].finish.HasValue) finish = rings[i].finish.Value;
                if (Mathf.Abs(rings[i].y - rings[i + 1].y) + Mathf.Abs(rings[i].x - rings[i + 1].x) + Mathf.Abs(rings[i].z - rings[i + 1].z) < 1e-5f) continue;
                int first = verts.Count;
                for (int k = 0; k <= sides; k++)
                {
                    Vector3 m = seg[i, k], a = m, b = m;
                    if (i > 0 && Vector3.Dot(m, seg[i - 1, k]) > 0.72f) a = (m + seg[i - 1, k]).normalized;
                    if (i < n - 2 && Vector3.Dot(m, seg[i + 1, k]) > 0.72f) b = (m + seg[i + 1, k]).normalized;
                    int at = Vert(p[i, k], a); Vert(p[i + 1, k], b);
                    if (wrap == null) continue;
                    if (Mathf.Abs(rings[i].y - rings[i + 1].y) < 1e-4f) for (int e = 0; e < 2; e++) { Vector3 q = p[i + e, k] - origin; wrap[at + e] = new Vector2(Vector3.Dot(q, u), Vector3.Dot(q, v)); } // a lid
                    else { float x = Around(widest) * k / sides; wrap[at] = new Vector2(x, run); wrap[at + 1] = new Vector2(x, run + Vector3.Distance(p[i, 0], p[i + 1, 0])); }
                }
                run += Vector3.Distance(p[i, 0], p[i + 1, 0]);
                for (int k = 0; k < sides; k++)
                {
                    int q = first + k * 2;
                    Tri(q, q + 2, q + 1); Tri(q + 1, q + 2, q + 3);
                }
            }
            finish = keep;
        }

        public void Tube(Vector3 a, Vector3 b, float ra, float rb, int sides, bool caps = true)
        {
            float len = Vector3.Distance(a, b);
            if (len < 1e-5f) return;
            Vector3 dir = (b - a) / len;
            if (caps) Loft(a, dir, sides, new Ring(0, 0.0001f), new Ring(0, ra), new Ring(len, rb), new Ring(len, 0.0001f));
            else Loft(a, dir, sides, new Ring(0, ra), new Ring(len, rb));
        }

        /// <summary>Smooth tube through many points, without visible joints.</summary>
        public void Sweep(IList<Vector3> path, float radius, int sides, bool closed)
        {
            sides = Sides(sides, 4);
            int n = path.Count, first = verts.Count, rows = closed ? n + 1 : n;
            Vector3 u = Vector3.zero; float run = 0;
            for (int i = 0; i < rows; i++)
            {
                if (i > 0) run += Vector3.Distance(path[i % n], path[i - 1]);
                Vector3 prev = closed ? path[(i + n - 1) % n] : path[Mathf.Max(i - 1, 0)], next = closed ? path[(i + 1) % n] : path[Mathf.Min(i + 1, n - 1)], dir = (next - prev).normalized, v;
                if (i == 0) Basis(dir, out u, out v);
                u = (u - dir * Vector3.Dot(u, dir)).normalized; // carry the frame along so the tube never twists
                v = Vector3.Cross(dir, u);
                for (int k = 0; k <= sides; k++)
                {
                    float t = k * Mathf.PI * 2 / sides; Vector3 r = u * Mathf.Cos(t) + v * Mathf.Sin(t);
                    int at = Vert(path[i % n] + r * radius, r); if (wrap != null) wrap[at] = new Vector2(Around(radius) * k / sides, run);
                }
            }
            for (int i = 0; i < rows - 1; i++)
                for (int k = 0; k < sides; k++)
                {
                    int a = first + i * (sides + 1) + k, b = a + sides + 1;
                    Tri(a, a + 1, b); Tri(a + 1, b + 1, b);
                }
        }

        public void Disc(Vector3 center, Vector3 normal, float radius, int sides)
        {
            sides = Sides(sides, 8);
            Vector3 u, v; Basis(normal, out u, out v);
            bool isLens = lensType > 0;
            lensPos = Vector2.zero;
            int c = Vert(center, normal);
            for (int i = 0; i <= sides; i++)
            {
                float t = i * Mathf.PI * 2 / sides;
                if (isLens) lensPos = new Vector2(Mathf.Cos(t), Mathf.Sin(t));
                Vert(center + (u * Mathf.Cos(t) + v * Mathf.Sin(t)) * radius, normal);
            }
            lensPos = Vector2.zero;
            for (int i = 0; i < sides; i++) Tri(c, c + i + 1, c + i + 2);
        }

        // ---------------- plates, straps, small parts ----------------
        /// <summary>Convex flat shape with thickness and a bevel. Points are in the plane of <paramref name="u"/> and <paramref name="v"/>.</summary>
        public void Plate(Vector3 o, Vector3 u, Vector3 v, float thick, float bevel, params Vector2[] pts)
        {
            Vector3 n = Vector3.Cross(u, v).normalized;
            int c = pts.Length;
            Vector2 mid = Vector2.zero;
            foreach (var q in pts) { mid.x += q.x / c; mid.y += q.y / c; }
            var outer = new Vector3[c]; var inner = new Vector3[c]; var side = new Vector3[c];
            for (int i = 0; i < c; i++)
            {
                Vector2 d = new Vector2(pts[i].x - mid.x, pts[i].y - mid.y);
                float len = Mathf.Sqrt(d.x * d.x + d.y * d.y), k = Mathf.Max(0, 1 - bevel / Mathf.Max(len, 1e-4f));
                outer[i] = o + u * pts[i].x + v * pts[i].y;
                inner[i] = o + u * (mid.x + d.x * k) + v * (mid.y + d.y * k);
                side[i] = (outer[i] - (o + u * mid.x + v * mid.y)).normalized;
            }
            for (int s = -1; s <= 1; s += 2)
            {
                var face = new Vector3[c];
                for (int i = 0; i < c; i++) face[i] = inner[i] + n * (s * thick / 2);
                Poly(n * s, face, new[] { n * s });
            }
            float edge = Mathf.Max(0, thick / 2 - bevel);
            for (int i = 0; i < c; i++)
            {
                int j = (i + 1) % c;
                Vector3 flat = ((outer[i] + outer[j]) / 2 - (o + u * mid.x + v * mid.y)).normalized;
                bool round = Vector3.Dot(side[i], side[j]) > 0.8f;
                Vector3 ni = round ? side[i] : flat, nj = round ? side[j] : flat;
                if (edge > 0) Poly(flat, new[] { outer[i] - n * edge, outer[j] - n * edge, outer[j] + n * edge, outer[i] + n * edge }, new[] { ni, nj, nj, ni });
                for (int s = -1; s <= 1; s += 2)
                    Poly(flat + n * s, new[] { outer[i] + n * (s * edge), outer[j] + n * (s * edge), inner[j] + n * (s * thick / 2), inner[i] + n * (s * thick / 2) }, new[] { ni, nj, n * s, n * s });
            }
        }

        /// <summary>Bent flat bar along a path, for brackets and handles.</summary>
        public void Strap(Vector3 across, float width, float thick, params Vector3[] path)
        {
            int n = path.Length;
            var bend = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 d = (path[Mathf.Min(i + 1, n - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                bend[i] = Vector3.Cross(across, d).normalized;
            }
            Vector3 w = across * (width / 2);
            for (int i = 0; i < n - 1; i++)
            {
                Vector3 a = path[i], b = path[i + 1], na = bend[i], nb = bend[i + 1], ta = na * (thick / 2), tb = nb * (thick / 2);
                Poly(na, new[] { a + ta - w, b + tb - w, b + tb + w, a + ta + w }, new[] { na, nb, nb, na });
                Poly(-na, new[] { a - ta - w, b - tb - w, b - tb + w, a - ta + w }, new[] { -na, -nb, -nb, -na });
                for (int s = -1; s <= 1; s += 2) Poly(across * s, new[] { a + ta + w * s, b + tb + w * s, b - tb + w * s, a - ta + w * s }, new[] { across * s });
            }
            Vector3 e0 = (path[0] - path[1]).normalized, e1 = (path[n - 1] - path[n - 2]).normalized;
            Poly(e0, new[] { path[0] + bend[0] * (thick / 2) - w, path[0] + bend[0] * (thick / 2) + w, path[0] - bend[0] * (thick / 2) + w, path[0] - bend[0] * (thick / 2) - w }, new[] { e0 });
            Poly(e1, new[] { path[n - 1] + bend[n - 1] * (thick / 2) - w, path[n - 1] + bend[n - 1] * (thick / 2) + w, path[n - 1] - bend[n - 1] * (thick / 2) + w, path[n - 1] - bend[n - 1] * (thick / 2) - w }, new[] { e1 });
        }

        /// <summary>U-shaped bracket with rounded corners: down both sides from <paramref name="top"/> to <paramref name="bottom"/>.</summary>
        public void Bracket(float halfWidth, float top, float bottom, float width, float thick, float lean = 0)
        {
            var p = new List<Vector3>();
            float r = Mathf.Min(0.035f, halfWidth * 0.5f), dir = Mathf.Sign(top - bottom);
            const int steps = 3;
            p.Add(new Vector3(-halfWidth, bottom, 0));
            for (int i = 0; i <= steps; i++) { float t = i * Mathf.PI / 2 / steps; p.Add(new Vector3(-halfWidth + r - r * Mathf.Cos(t), top - dir * (r - r * Mathf.Sin(t)), 0)); }
            for (int i = steps; i >= 0; i--) { float t = i * Mathf.PI / 2 / steps; p.Add(new Vector3(halfWidth - r + r * Mathf.Cos(t), top - dir * (r - r * Mathf.Sin(t)), 0)); }
            p.Add(new Vector3(halfWidth, bottom, 0));
            if (lean != 0) for (int i = 0; i < p.Count; i++) p[i] = new Vector3(p[i].x, p[i].y, (p[i].y - bottom) * lean);
            Strap(Vector3.forward, width, thick, p.ToArray());
        }

        /// <summary>Star grip that locks a bracket.</summary>
        public void Knob(Vector3 at, Vector3 dir, float r = 0.022f)
        {
            var keep = finish;
            if (Far) { finish = Finish.Rubber; Tube(at, at + dir * 0.025f, r * 0.95f, r * 0.85f, 7); finish = keep; return; }
            finish = Finish.Steel; Tube(at - dir * 0.004f, at + dir * 0.006f, r * 0.75f, r * 0.75f, 12);
            finish = Finish.Rubber;
            Tube(at + dir * 0.005f, at + dir * 0.026f, r * 0.7f, r * 0.62f, 10);
            Vector3 u, v; Basis(dir, out u, out v);
            for (int i = 0; i < 5; i++) { float t = i * Mathf.PI * 2 / 5; Vector3 o = at + (u * Mathf.Cos(t) + v * Mathf.Sin(t)) * r * 0.72f; Tube(o + dir * 0.007f, o + dir * 0.024f, r * 0.33f, r * 0.3f, 6); }
            finish = keep;
        }

        public void Screw(Vector3 at, Vector3 dir, float r = 0.006f)
        {
            if (Far) return;
            var keep = finish; finish = Finish.Steel; Tube(at, at + dir * r * 0.6f, r, r * 0.8f, 6); finish = keep;
        }

        public void Cable(float r, params Vector3[] p)
        {
            var keep = finish; finish = Finish.Rubber;
            // smooth the control points once
            var q = new List<Vector3> { p[0] };
            for (int i = 0; i < p.Length - 1; i++) { q.Add(p[i] * 0.72f + p[i + 1] * 0.28f); q.Add(p[i] * 0.28f + p[i + 1] * 0.72f); }
            q.Add(p[p.Length - 1]);
            for (int i = 0; i < q.Count - 1; i++) Tube(q[i], q[i + 1], r, r, 6, false);
            finish = keep;
        }

        /// <summary>Row of cooling fins standing on a surface.</summary>
        public void Fins(Vector3 center, Vector3 along, Vector3 length, Vector3 height, int count, float thick)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 c = center + along * ((i + 0.5f) / count - 0.5f) + height * 0.5f;
                Box(c, Abs(along.normalized) * thick + Abs(length) + Abs(height));
            }
        }
        static Vector3 Abs(Vector3 v) { return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); }

        /// <summary>Fins around a round body whose axis is vertical.</summary>
        public void RadialFins(Vector3 center, float inner, float outer, float height, int count, float thick)
        {
            if (Far) { count = Mathf.Max(count / 2, 6); thick *= 1.7f; }
            for (int i = 0; i < count; i++)
            {
                var q = Quaternion.Euler(0, i * 360f / count, 0);
                Box(center + q * new Vector3(0, 0, (inner + outer) / 2), new Vector3(thick, height, outer - inner), q);
            }
        }

        // ---------------- lenses ----------------
        /// <summary>Lens for emitter <paramref name="index"/> (0-1). Bulge lifts the middle like a real convex lens.</summary>
        public void Lens(Vector3 center, Vector3 normal, float radius, float index, LensType type = LensType.Glass, float bulge = 0, int sides = 16)
        {
            lensIndex = index; lensType = (float)(int)type;
            if (bulge <= 0) { Disc(center, normal, radius, sides); lensType = 0; return; }
            Vector3 u, v; Basis(normal, out u, out v);
            sides = Sides(sides, 8);
            int rings = Far ? 1 : radius < 0.045f ? 2 : 4;
            int first = verts.Count;
            for (int r = 0; r <= rings; r++)
                for (int i = 0; i <= sides; i++)
                {
                    float k = (float)r / rings, t = i * Mathf.PI * 2 / sides;
                    Vector3 d = u * Mathf.Cos(t) + v * Mathf.Sin(t);
                    lensPos = new Vector2(Mathf.Cos(t) * k, Mathf.Sin(t) * k);
                    Vert(center + d * (radius * k) + normal * (bulge * (1 - k * k)), (normal + d * (2 * bulge * k / radius)).normalized);
                }
            for (int r = 0; r < rings; r++)
                for (int i = 0; i < sides; i++)
                {
                    int a = first + r * (sides + 1) + i, b = a + sides + 1;
                    if (r > 0) Tri(a, b, a + 1);
                    Tri(a + 1, b, b + 1);
                }
            lensPos = Vector2.zero; lensType = 0;
        }

        /// <summary>Flat glowing window facing down, for panels and strobes. Pattern size follows meters, not the window.</summary>
        public void Window(Vector3 center, float w, float d, float index, LensType type = LensType.LedGrid)
        {
            lensIndex = index; lensType = (float)(int)type;
            int first = verts.Count;
            for (int i = 0; i < 4; i++)
            {
                float x = (i == 0 || i == 3 ? -1 : 1) * w / 2, z = (i < 2 ? -1 : 1) * d / 2;
                lensPos = new Vector2(x, z);
                Vert(center + new Vector3(x, 0, z), Vector3.down);
            }
            Tri(first, first + 1, first + 2); Tri(first, first + 2, first + 3);
            lensPos = Vector2.zero; lensType = 0;
        }

        /// <summary>The same facing -Z, for the front of a bar.</summary>
        public void FrontWindow(Vector3 center, float w, float h, LensType type)
        {
            lensIndex = 0.5f; lensType = (float)(int)type;
            int first = verts.Count;
            for (int i = 0; i < 4; i++)
            {
                float x = (i == 0 || i == 3 ? -1 : 1) * w / 2, y = (i < 2 ? -1 : 1) * h / 2;
                lensPos = new Vector2(x, y);
                Vert(center + new Vector3(x, y, 0), Vector3.back);
            }
            Tri(first, first + 2, first + 1); Tri(first, first + 3, first + 2);
            lensPos = Vector2.zero; lensType = 0;
        }

        /// <summary>Polygon corner for frames that point down. The first edge faces -Z.</summary>
        public static Vector3 Corner(int i, int n, float r) { float t = (i + 0.5f) * Mathf.PI * 2 / n - Mathf.PI / 2; return new Vector3(Mathf.Cos(t) * r, 0, Mathf.Sin(t) * r); }

        /// <summary>Flat-sided frame with n sides. Rings give height (downward) and corner radius, like a loft.</summary>
        public void Prism(Vector3 origin, int n, params Ring[] rings)
        {
            var keep = finish;
            for (int k = 0; k < rings.Length - 1; k++)
            {
                if (rings[k].finish.HasValue) finish = rings[k].finish.Value;
                for (int i = 0; i < n; i++)
                {
                    Vector3 a = origin + Vector3.down * rings[k].y, b = origin + Vector3.down * rings[k + 1].y;
                    Quad(a + Corner(i, n, rings[k].x), a + Corner(i + 1, n, rings[k].x), b + Corner(i + 1, n, rings[k + 1].x), b + Corner(i, n, rings[k + 1].x));
                }
            }
            finish = keep;
        }

        /// <summary>
        /// Honeycomb reflector: small cells glowing in the accent color, with bright bars in the main color behind them.
        /// Bars above 0 run outward from the middle; below 0 they form an inner frame with that many sides.
        /// </summary>
        public void Honeycomb(Vector3 center, int n, float r, int bars)
        {
            lensIndex = 0.5f; lensType = (float)(int)LensType.Honeycomb;
            var keep = finish; finish.coat = 0; finish.metal = bars; finish.rough = r * Mathf.Cos(Mathf.PI / n);
            lensPos = Vector2.zero;
            int c = Vert(center, Vector3.down);
            for (int i = 0; i <= n; i++) { Vector3 p = Corner(i, n, r); lensPos = new Vector2(p.x, p.z); Vert(center + p, Vector3.down); }
            for (int i = 0; i < n; i++) Tri(c, c + 1 + i, c + 2 + i);
            lensPos = Vector2.zero; lensType = 0; finish = keep;
        }

        /// <summary>Glowing tube segment along x.</summary>
        public void GlowTube(Vector3 a, Vector3 b, float r, float index, int sides = 14)
        {
            lensIndex = index; lensType = (float)(int)LensType.Diffuser;
            Tube(a, b, r, r, sides, false);
            lensType = 0;
        }

        /// <summary>Ball of flat mirrors.</summary>
        public void Ball(Vector3 center, float radius, int rows, int columns)
        {
            var keep = finish;
            for (int r = 0; r < rows; r++)
            {
                float mid = Mathf.PI * (0.5f - (r + 0.5f) / rows);
                int cols = Mathf.Max(5, Mathf.RoundToInt(columns * Mathf.Cos(mid))); // square mirrors, like the real thing
                for (int c = 0; c < cols; c++)
                {
                    float tone = 0.7f + 0.25f * Mathf.Abs(Mathf.Sin(r * 12.9f + c * 78.2f));
                    finish = new Finish(tone, tone, tone * 1.02f, 1, 0.04f);
                    Vector3 a = Dir(r, c, rows, cols), b = Dir(r, c + 1, rows, cols), d = Dir(r + 1, c, rows, cols), e = Dir(r + 1, c + 1, rows, cols);
                    Quad(center + b * radius, center + a * radius, center + d * radius, center + e * radius);
                }
            }
            finish = keep;
        }
        static Vector3 Dir(int r, int c, int rows, int columns)
        {
            float lat = Mathf.Clamp(Mathf.PI * (0.5f - (float)r / rows), -1.53f, 1.53f), lon = Mathf.PI * 2 * c / columns;
            return new Vector3(Mathf.Cos(lat) * Mathf.Sin(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Cos(lon));
        }

        // ---------------- output ----------------
        public Mesh ToMesh(string name, Bounds? bounds, bool shaderData = true)
        {
            var m = new Mesh { name = name };
            if (verts.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(verts); m.SetNormals(normals);
            if (shaderData) { m.SetUVs(0, uv0); m.SetUVs(1, uv1); m.SetUVs(2, uv2); m.SetUVs(3, uv3); }
            m.SetTriangles(tris, 0);
            if (bounds.HasValue) m.bounds = bounds.Value; else m.RecalculateBounds();
            return m;
        }
    }
}
