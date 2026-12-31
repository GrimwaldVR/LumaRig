using System;
using UnityEngine;
using F = LumaRig.EditorTools.Finish;

namespace LumaRig.EditorTools
{
    /// <summary>
    /// The logo and the names on the desk. They are cut into its panels: openings with walls and a lit bottom, part of the
    /// desk's one model, so there is no separate object to lose.
    /// </summary>
    public static partial class ConsoleBuilder
    {
        static readonly Color[] LogoColors = { new Color(0.95f, 0.97f, 1), new Color(0.1f, 0.78f, 1), new Color(0.56f, 0.3f, 1), new Color(1, 0.18f, 0.56f) };

        /// <summary>Reads the shapes in ConsoleLettering.</summary>
        internal class Cut
        {
            readonly byte[] data; int at;
            public Cut(string text) { data = Convert.FromBase64String(text); }
            public int Number() { int v = data[at] | data[at + 1] << 8; at += 2; return v; }
            Vector2 Point() { float x = (short)Number() * 0.0001f; return new Vector2(x, (short)Number() * 0.0001f); }
            Vector2[] Points(int n) { var p = new Vector2[n]; for (int i = 0; i < n; i++) p[i] = Point(); return p; }
            public void Shape(out Vector2[] points, out int[] triangles)
            {
                int n = Number(), t = Number();
                points = Points(n); triangles = new int[t];
                for (int i = 0; i < t; i++) triangles[i] = Number();
            }
            public Vector2[][] Edges() { var e = new Vector2[Number()][]; for (int i = 0; i < e.Length; i++) e[i] = Points(Number()); return e; }
        }

        /// <summary>
        /// A panel with openings. middle is where the coordinates of the shape start, on the front of the panel; normal points to the viewer.
        /// </summary>
        static void Engrave(MeshKit m, string shape, Vector3 middle, Vector3 normal, float thick, float depth, F panel, float light = 1)
        {
            var cut = new Cut(shape);
            Vector3 up = Vector3.up, right = Vector3.Cross(up, -normal);
            Vector2[] points = null; int[] triangles = null;
            Func<Vector2, float, Vector3> at = (p, down) => middle + right * p.x + up * p.y - normal * down;
            Action<float> flat = down => { var v = new Vector3[points.Length]; for (int i = 0; i < v.Length; i++) v[i] = at(points[i], down); m.Flat(v, triangles, normal); };
            // edges run with the solid shape on their left; outward: walls look away from it, as around the panel itself
            Action<Vector2[][], float, bool> walls = (edges, down, outward) =>
            {
                foreach (var e in edges)
                    for (int i = 0; i < e.Length; i++)
                    {
                        Vector2 a = e[i], b = e[(i + 1) % e.Length];
                        if (outward) m.Quad(at(a, 0), at(b, 0), at(b, down), at(a, down)); else m.Quad(at(a, down), at(b, down), at(b, 0), at(a, 0));
                    }
            };

            m.tag = Vector4.zero; m.finish = panel;
            cut.Shape(out points, out triangles); flat(0);
            walls(cut.Edges(), thick, true);
            int count = cut.Number();
            for (int k = 0; k < count; k++)
            {
                cut.Shape(out points, out triangles);
                float low = float.MaxValue, high = float.MinValue;
                foreach (var p in points) { low = Mathf.Min(low, p.y); high = Mathf.Max(high, p.y); }
                // beams (k > 0) fade toward the bottom and move with the bass; walls fade toward the front
                var c = LogoColors[k]; m.finish = new F(c.r, c.g, c.b, 0, 0.5f); m.tag = new Vector4(8, k > 0 ? 1 : 0, light, 0);
                m.local = p => new Vector2(Mathf.Clamp01(1 + Vector3.Dot(p - middle, normal) / depth), k > 0 ? Mathf.Clamp01((Vector3.Dot(p - middle, up) - low) / (high - low)) : 1);
                flat(depth); walls(cut.Edges(), depth, false);
                m.local = null;
            }
            m.tag = Vector4.zero;
        }

        static void Branding(Job j, float half, bool left, bool right)
        {
            var m = j.m;
            F shell = new F(0.05f, 0.052f, 0.058f, 0, 0.4f), plate = new F(0.036f, 0.038f, 0.044f, 0, 0.34f), edge = new F(0.5f, 0.52f, 0.56f, 1, 0.28f);
            foreach (int s in new[] { -1, 1 })
            {
                if (s < 0 ? !left : !right) continue;
                // panel from the floor up to the cheek
                float at = s * (half + 0.045f);
                m.tag = Vector4.zero; m.finish = shell;
                m.Plate(new Vector3(at, 0, 0), Vector3.forward, Vector3.up, 0.066f, 0.014f, new Vector2(-0.3f, 0.03f), new Vector2(0.56f, 0.03f), new Vector2(0.63f, 0.95f), new Vector2(-0.4f, 0.8f));
                m.finish = edge; m.RoundBox(new Vector3(at, 0.018f, 0.13f), new Vector3(0.12f, 0.036f, 0.98f), 0.012f);
                Engrave(m, s > 0 ? ConsoleLettering.Right : ConsoleLettering.Left, new Vector3(at + s * 0.046f, 0, 0), Vector3.right * s, 0.018f, 0.012f, plate);
            }
            if (half != HalfWidth) return; // the wing only has an end
            // the bar behind the keys, for the operator
            Engrave(m, ConsoleLettering.Front, new Vector3(0, 0, 0.429f), Vector3.back, 0.04f, 0.007f, plate, 0.9f);
            // the back faces the stage and the crowd
            m.finish = shell; m.RoundBox(new Vector3(0, 1.1f, 0.612f), new Vector3(1.7f, 0.33f, 0.03f), 0.012f);
            Engrave(m, ConsoleLettering.Back, new Vector3(0, 0, 0.64f), Vector3.forward, 0.018f, 0.012f, plate);
        }
    }
}
