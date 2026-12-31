using System;
using System.Collections.Generic;
using UnityEngine;
using F = LumaRig.EditorTools.Finish;

namespace LumaRig.EditorTools
{
    /// <summary>
    /// The logo on every light: a raised pad on the housing with the logo cut into it, as on a cast housing. It is part of the
    /// light's one model and moves with the part it sits on. The copy drawn from a distance goes without.
    /// </summary>
    static class Engraving
    {
        // painted ground of the cut: faintly lit, so the logo can be made out in a dark club
        static readonly F[] Inks = { Ink(0.5f, 0.52f, 0.56f), Ink(0.05f, 0.5f, 0.66f), Ink(0.42f, 0.2f, 0.72f), Ink(0.68f, 0.1f, 0.38f) };
        static F Ink(float r, float g, float b) { return new F(r, g, b, 0, 0.5f, 0, 0, 1); }

        static readonly Vector3 Front = Vector3.back, Left = Vector3.left, Right = Vector3.right;
        const float Skirt = 0.02f; // how far the pad reaches into the housing, to close gaps over fins and round corners

        /// <summary>
        /// Where the logo goes. Points only say where to aim: the pad settles on whatever is outermost there. Width is that of the pad;
        /// a wide one is about a quarter as high, a tall one half as high.
        /// </summary>
        public static void Mark(FixtureDef d)
        {
            if (MeshKit.Detail < 1) return;
            switch (d.id)
            {
                case "Beam Head": Sides(d, 0, -0.145f, 0.094f); break;
                case "Spot Head": Sides(d, 0, -0.164f, 0.11f); break;
                case "Wash Head": Sides(d, 0, -0.17f, 0.136f); break;
                case "Bee-Eye Head": Sides(d, 0, -0.172f, 0.144f); break;
                case "Mini Head": Sides(d, 0, -0.124f, 0.064f); break;
                case "Hybrid Head": Sides(d, 0, -0.174f, 0.132f); break;
                case "Follow Spot": Sides(d, 0, -0.173f, 0.1f); break;
                case "Tilting Beam Bar": Wide(d, -0.16f, -0.0555f, 0.18f, Front); break;
                case "Spider": Wide(d, -0.066f, -0.0555f, 0.14f, Front); break;
                case "Duo Beam Bar": Wide(d, 0.322f, -0.08f, 0.122f, Front); break;
                case "Scanner": Sides(d, -0.128f, -0.11f, 0.15f); break;
                case "Roller Scanner": Sides(d, 0, -0.354f, 0.17f); break;
                case "Scanner Bar": Wide(d, 0.215f, -0.095f, 0.165f, Front); break;

                case "PAR Can": case "PAR Can Polished": Bent(d, 0, -0.28f, 0.13f, true); break;
                case "Short PAR": Bent(d, 0, -0.188f, 0.108f, true); break;
                case "Flat LED PAR": Bent(d, 0, -0.166f, 0.13f, false); break;
                case "Fresnel": Wide(d, 0, -0.27f, 0.13f, Front); break;
                case "Profile Spot": Bent(d, 0, -0.504f, 0.104f, true); break;
                case "Pin Spot": Bent(d, 0, -0.142f, 0.066f, true); break;
                case "PAR Bar": Tall(d, 0.05f, -0.085f, 0.082f, Front); break;
                case "Battery Uplight": Pad(d, new Vector3(0, -0.044f, 0), Front, 0.09f, HousingLettering.Wide, 0.26f, false, true); break; // stands on the floor

                case "LED Flood": Wide(d, 0, -0.18f, 0.18f, Front); break;
                case "City Flood": Wide(d, 0, -0.29f, 0.19f, Front); break;
                case "Cyc Light": Tall(d, -0.135f, -0.23f, 0.13f, Front); break;
                case "Wall Washer Bar": case "Blacklight Bar": case "Pixel Wash Bar": Wide(d, -0.02f, -0.134f, 0.15f, Front); break;
                case "Pixel Beam Bar": Wide(d, -0.03f, -0.155f, 0.19f, Front); break;
                case "Laser Bar": Wide(d, -0.03f, -0.139f, 0.16f, Front); break;
                case "Pixel Tube": Wide(d, 0.3f, -0.0355f, 0.092f, Front); break;
                case "Lamp Strip": Wide(d, 0, -0.083f, 0.24f, Front); break;
                case "Pixel Panel": Wide(d, -0.16f, -0.11f, 0.22f, Front); break;

                case "Blinder 2-Lite": Wide(d, 0.1f, -0.2055f, 0.112f, Front); break;
                case "Blinder 4-Lite": Wide(d, 0.1f, -0.2855f, 0.112f, Front); break;
                case "Blinder 8-Lite": Wide(d, 0.1f, -0.2855f, 0.112f, Front); break;
                case "LED Strobe": Wide(d, 0, -0.205f, 0.112f, Front); break;
                case "Color Strobe": Wide(d, 0, -0.186f, 0.18f, Front); break;
                case "Slim Strobe": Wide(d, -0.07f, -0.135f, 0.16f, Front); break;
                case "Cap Strobe": Bent(d, 0, -0.086f, 0.07f, false); break;
                case "Retro Lamp": Bent(d, 0, -0.2925f, 0.094f, false); break;
                case "Honeycomb Octo": Wide(d, 0, -0.174f, 0.14f, Front); break;
                case "Honeycomb Tri": Wide(d, 0, -0.202f, 0.21f, Front); break;
                case "Honeycomb Hex": Wide(d, 0, -0.174f, 0.17f, Front); break;
                case "Honeycomb Square": Wide(d, 0, -0.189f, 0.22f, Front); break;
                case "Honeycomb Mini": Wide(d, 0, -0.174f, 0.076f, Front); break;

                case "Mirror Ball": Tall(d, 0, -0.05f, 0.09f, Front); break;
                case "Derby": Tall(d, -0.055f, -0.104f, 0.15f, Front); break;
                case "Spinner": Bent(d, 52, -0.058f, 0.11f, false); break;
                case "Beacon": Bent(d, 0, -0.049f, 0.12f, false); break;
                case "Star Projector": Bent(d, 48, -0.07f, 0.1f, false); break;
                case "Moonflower": Sides(d, 0, -0.18f, 0.095f); break;
                case "Water Projector": Sides(d, 0, -0.218f, 0.095f); break;

                case "Laser Star": Wide(d, 0, -0.05f, 0.17f, Front); break;
                case "Laser Bloom": Tall(d, 0, LaserBloom.Hub.y - 0.1545f, 0.075f, Front); break;
                default: if (d.kind == LightKind.Laser) Tall(d, 0, -0.147f, 0.17f, Front); else Debug.LogWarning("LumaRig: no place for the logo on " + d.id); break;
            }
        }

        static void Wide(FixtureDef d, float x, float y, float width, Vector3 normal) { Pad(d, new Vector3(x, y, 0), normal, width, HousingLettering.Wide, 0.26f, false); }
        static void Tall(FixtureDef d, float x, float y, float width, Vector3 normal) { Pad(d, new Vector3(x, y, 0), normal, width, HousingLettering.Tall, 0.5f, false); }
        /// <summary>On both outer sides, z along the light.</summary>
        static void Sides(FixtureDef d, float z, float y, float width) { foreach (var n in new[] { Left, Right }) Pad(d, new Vector3(0, y, z), n, width, HousingLettering.Wide, 0.26f, false); }
        /// <summary>Follows a round housing that stands around the middle. turn: degrees to the right of the front.</summary>
        static void Bent(FixtureDef d, float turn, float y, float width, bool tall)
        {
            Pad(d, new Vector3(0, y, 0), Quaternion.Euler(0, -turn, 0) * Front, width, tall ? HousingLettering.TallBent : HousingLettering.WideBent, tall ? 0.5f : 0.26f, true);
        }

        static void Pad(FixtureDef d, Vector3 point, Vector3 normal, float width, string shape, float ratio, bool bent, bool stands = false)
        {
            var m = d.body; var turn = Quaternion.LookRotation(-normal, stands ? Vector3.down : Vector3.up);
            // feel for the surface under the pad: how far out it is, and which part it belongs to
            float high = float.MinValue; int found = -1; const int nx = 9, ny = 5;
            for (int pass = 0; pass < (bent ? 2 : 1); pass++) // round ones: first the radius, then again at the right angles
                for (int i = 0; i < nx * ny; i++)
                {
                    float x = ((i % nx) / (nx - 1f) - 0.5f) * width * 0.98f, y = ((i / nx) / (ny - 1f) - 0.5f) * width * ratio * 0.9f, h; int t;
                    var o = bent ? point + Vector3.up * y : point + turn * new Vector3(x, y, 0);
                    var n = bent ? turn * Quaternion.Euler(0, pass == 0 ? 0 : -x / high * Mathf.Rad2Deg, 0) * Vector3.back : normal;
                    if (Hit(m, o, n, out h, out t) && h > high) { high = h; found = t; }
                }
            if (found < 0) { Debug.LogWarning("LumaRig: nothing below the logo on " + d.id); return; }
            Vector4 part = m.uv3[found];

            float depth = Mathf.Clamp(width * 0.013f, 0.0009f, 0.0024f), raise = depth + 0.0004f;
            var keepFinish = m.finish; var keepPivot = m.pivot; float keepPart = m.part;
            m.pivot = new Vector3(part.x, part.y, part.z); m.part = part.w;
            int from = m.verts.Count;
            Cut(m, shape, width, raise, depth);

            // from the drawing board (viewer at -Z, the surface at z = 0) onto the housing
            for (int i = from; i < m.verts.Count; i++)
            {
                Vector3 p = m.verts[i], n = m.normals[i];
                if (bent)
                {
                    float a = p.x / high; var q = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
                    p = q * new Vector3(0, p.y, p.z - high); n = q * n;
                    m.verts[i] = point + turn * p;
                }
                else m.verts[i] = point + normal * high + turn * p;
                m.normals[i] = turn * n;
            }
            m.finish = keepFinish; m.pivot = keepPivot; m.part = keepPart;
        }

        /// <summary>Draws the pad with the logo cut into it.</summary>
        static void Cut(MeshKit m, string shape, float width, float raise, float depth)
        {
            var cut = new ConsoleBuilder.Cut(shape); Vector2[] points; int[] triangles;
            Func<Vector2, float, float, Vector3> at = (p, z, grow) => new Vector3(p.x * width + Mathf.Sign(p.x) * grow, p.y * width + Mathf.Sign(p.y) * grow, z);
            Action<Vector2[], int[], float> flat = (v, t, z) => { var o = new Vector3[v.Length]; for (int i = 0; i < o.Length; i++) o[i] = at(v[i], z, 0); m.Flat(o, t, Vector3.back); };

            m.finish = F.Coat;
            cut.Shape(out points, out triangles); flat(points, triangles, -raise);
            foreach (var e in cut.Edges()) // sloped sides, as on a casting
                for (int i = 0; i < e.Length; i++) { Vector2 a = e[i], b = e[(i + 1) % e.Length]; m.Quad(at(a, -raise, 0), at(b, -raise, 0), at(b, 0, raise * 0.5f), at(a, 0, raise * 0.5f)); m.Quad(at(a, 0, raise * 0.5f), at(b, 0, raise * 0.5f), at(b, Skirt, raise * 0.5f), at(a, Skirt, raise * 0.5f)); }
            for (int k = 0, count = cut.Number(); k < count; k++)
            {
                m.finish = Inks[k]; cut.Shape(out points, out triangles); flat(points, triangles, depth - raise);
                m.finish = F.Coat;
                foreach (var e in cut.Edges())
                    for (int i = 0; i < e.Length; i++) { Vector2 a = e[i], b = e[(i + 1) % e.Length]; m.Quad(at(a, depth - raise, 0), at(b, depth - raise, 0), at(b, -raise, 0), at(a, -raise, 0)); }
            }
        }

        /// <summary>The outermost surface on the line through o along n, measured from o.</summary>
        static bool Hit(MeshKit m, Vector3 o, Vector3 n, out float height, out int corner)
        {
            height = float.MinValue; corner = -1;
            for (int i = 0; i < m.tris.Count; i += 3)
            {
                Vector3 a = m.verts[m.tris[i]], e1 = m.verts[m.tris[i + 1]] - a, e2 = m.verts[m.tris[i + 2]] - a, c = Vector3.Cross(n, e2);
                float det = Vector3.Dot(e1, c); if (Mathf.Abs(det) < 1e-12f) continue;
                Vector3 s = o - a; float u = Vector3.Dot(s, c) / det; if (u < 0 || u > 1) continue;
                Vector3 q = Vector3.Cross(s, e1); float v = Vector3.Dot(n, q) / det; if (v < 0 || u + v > 1) continue;
                float t = Vector3.Dot(e2, q) / det; if (t > height) { height = t; corner = m.tris[i]; }
            }
            return corner >= 0;
        }
    }
}
