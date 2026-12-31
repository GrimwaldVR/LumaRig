using UnityEngine;
using F = LumaRig.EditorTools.Finish;

namespace LumaRig.EditorTools
{
    /// <summary>
    /// The Laser Bloom: twelve arms around a hub, each with a second arm that swings on its end like the petal of a flower, a
    /// counterweight, and a laser on the tip. The star stands upright and faces -Z. LumaCore.cginc moves it, with the same sizes.
    /// </summary>
    public static class LaserBloom
    {
        const float Hinge = 1.4f, Depth = -0.16f, Swing = 0.96f; const int Arms = 12;
        public static readonly Vector3 Hub = new Vector3(0, -2.05f, -0.3f);
        static readonly F Black = new F(0.045f, 0.045f, 0.05f, 0.6f, 0.38f), Brass = new F(0.85f, 0.55f, 0.18f, 1, 0.28f), Tube = new F(0.02f, 0.02f, 0.023f, 0.2f, 0.22f);
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        public static void Build(FixtureDef d)
        {
            var m = d.body; bool near = MeshKit.Detail > 0.9f; d.bloom = true;
            Housings.HangFrom(d);
            // mast behind the star and the hub it carries
            m.finish = F.Dark; m.Tube(V(0, -0.02f, 0), V(0, Hub.y - 0.2f, 0), 0.03f, 0.03f, 14); m.RoundBox(V(0, Hub.y, -0.05f), V(0.2f, 0.26f, 0.16f), 0.015f);
            m.finish = Black; m.Loft(Hub + V(0, 0, 0.17f), Vector3.back, 36, new Ring(0, 0.0001f), new Ring(0, 0.2f), new Ring(0.02f, 0.225f), new Ring(0.1f, 0.225f), new Ring(0.12f, 0.2f), new Ring(0.17f, 0.2f), new Ring(0.18f, 0.19f), new Ring(0.18f, 0.0001f));
            for (int i = 0; i < Arms; i++) { float a = (i + 0.5f) * Mathf.PI / 6; m.Screw(Hub + V(Mathf.Cos(a) * 0.172f, Mathf.Sin(a) * 0.172f, -0.01f), Vector3.back, 0.008f); }
            m.finish = F.Steel; m.Loft(Hub + V(0, 0, -0.01f), Vector3.back, 28, new Ring(0, 0.13f), new Ring(0.012f, 0.128f), new Ring(0.012f, 0.1f));
            m.Ball(Hub + V(0, 0, -0.05f), 0.105f, near ? 14 : 8, near ? 28 : 14);

            for (int k = 0; k < Arms; k++)
            {
                // fixed arm: two plates with round holes and four tubes between them
                d.Move(0, Vector3.zero); int from = m.verts.Count;
                foreach (int s in new[] { -1, 1 })
                {
                    m.finish = Black;
                    m.Plate(V(0, s * 0.036f, 0), Vector3.right, Vector3.forward, 0.006f, 0.0015f, new Vector2(0.19f, -0.05f), new Vector2(Hinge - 0.05f, -0.036f), new Vector2(Hinge + 0.03f, Depth), new Vector2(Hinge - 0.03f, Depth - 0.03f), new Vector2(Hinge - 0.13f, -0.052f), new Vector2(0.19f, -0.062f));
                    m.finish = Tube; foreach (float z in new[] { -0.045f, 0.045f }) m.Tube(V(0.17f, s * 0.03f, z), V(Hinge - 0.02f, s * 0.026f, z * 0.8f), 0.011f, 0.011f, near ? 10 : 5);
                    m.finish = F.Steel; m.Tube(V(Hinge, s * 0.036f, Depth), V(Hinge, s * 0.05f, Depth), 0.02f, 0.02f, near ? 14 : 6);
                }
                m.finish = Black; int ribs = near ? 9 : 4; // cross braces, a zigzag seen from the front
                for (int i = 0; i < ribs; i++) { float x0 = Mathf.Lerp(0.22f, Hinge - 0.08f, (float)i / ribs), x1 = Mathf.Lerp(0.22f, Hinge - 0.08f, (i + 1f) / ribs); int s = i % 2 == 0 ? 1 : -1; m.Tube(V(x0, -s * 0.03f, 0), V(x1, s * 0.03f, 0), 0.006f, 0.006f, near ? 6 : 3, false); }
                m.RoundBox(V(Hinge - 0.1f, 0, 0.005f), V(0.12f, 0.062f, 0.085f), 0.008f); // motor
                m.Move(from, Hub, Quaternion.Euler(0, 0, k * 360f / Arms));

                // swinging arm, stored pointing to the front
                d.Move(50 + k, Hub); var h = V(Hinge, 0, Depth);
                m.finish = F.Steel; m.Tube(h - Vector3.up * 0.034f, h + Vector3.up * 0.034f, 0.014f, 0.014f, near ? 12 : 6);
                m.finish = Black; m.RoundBox(h, V(0.05f, 0.05f, 0.075f), 0.008f);
                m.finish = Tube; foreach (int s in new[] { -1, 1 }) m.Tube(h + V(s * 0.014f, 0, -0.02f), h + V(s * 0.009f, 0, -Swing + 0.03f), 0.008f, 0.007f, near ? 8 : 4);
                m.finish = Black; for (int i = 1; i < (near ? 6 : 3); i++) m.Box(h + V(0, 0, -Swing * i / (near ? 6f : 3f)), V(0.044f, 0.018f, 0.012f));
                m.RoundBox(h + V(0, 0, -Swing + 0.012f), V(0.03f, 0.075f, 0.03f), 0.004f);
                m.finish = F.Steel; m.Tube(h + V(0, 0, 0.03f), h + V(0, 0, 0.4f), 0.006f, 0.006f, near ? 8 : 4);
                m.finish = Brass; m.Loft(h + V(0, 0, 0.29f), Vector3.forward, near ? 18 : 8, new Ring(0, 0.0001f), new Ring(0, 0.022f), new Ring(0.004f, 0.026f), new Ring(0.066f, 0.026f), new Ring(0.07f, 0.022f), new Ring(0.07f, 0.0001f));

                // laser on the tip, stored around its own joint
                d.Move(70 + k, Hub);
                m.finish = F.Coat; m.RoundBox(V(0, 0, -0.012f), V(0.062f, 0.056f, 0.13f), 0.008f);
                m.finish = F.Trim; m.RoundBox(V(0, 0, -0.078f), V(0.066f, 0.06f, 0.012f), 0.004f);
                m.finish = F.Barrel.WithSpill(1); m.Loft(V(0, 0, -0.082f), Vector3.back, near ? 18 : 8, new Ring(0, 0.022f), new Ring(0.012f, 0.021f), new Ring(0.012f, 0.016f), new Ring(0.004f, 0.015f));
                m.Lens(V(0, 0, -0.087f), Vector3.back, 0.0155f, (float)k / (Arms - 1), LensType.Glass, 0.003f, 14);
            }
            m.finish = F.Coat; d.Move(0, Vector3.zero);
            d.Emit(Hub + V(0, 0, -0.5f), 0.05f, Vector3.back, null);
            d.drop = -Hub.y + 2.4f;
        }

        public static void BuildLight(MeshKit m)
        {
            Vector4 none = Vector4.zero; const int parts = 6;
            for (int k = 0; k < Arms; k++)
            {
                for (int n = 0; n < 8; n++)
                    for (int s = 0; s <= parts; s++) // split along the beam so brightness and width come out even
                    {
                        float y = Mathf.Pow((float)s / parts, 1.6f); var hub = new Vector4(Hub.x, Hub.y, Hub.z, n);
                        int a = m.Raw(Vector3.zero, new Vector4(y, -1, 2, k), hub, none, none); m.Raw(Vector3.zero, new Vector4(y, 1, 2, k), hub, none, none);
                        if (s < parts) { m.Tri(a, a + 2, a + 1); m.Tri(a + 1, a + 2, a + 3); }
                    }
                var c = new Vector4(Hub.x, Hub.y, Hub.z, 0);
                int q = m.Raw(Vector3.zero, new Vector4(-1, -1, 1, k), c, none, none);
                m.Raw(Vector3.zero, new Vector4(1, -1, 1, k), c, none, none); m.Raw(Vector3.zero, new Vector4(1, 1, 1, k), c, none, none); m.Raw(Vector3.zero, new Vector4(-1, 1, 1, k), c, none, none);
                m.Tri(q, q + 1, q + 2); m.Tri(q, q + 2, q + 3);
            }
        }
    }
}
