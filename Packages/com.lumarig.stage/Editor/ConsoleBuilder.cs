using System.Collections.Generic;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;
using F = LumaRig.EditorTools.Finish;

namespace LumaRig.EditorTools
{
    /// <summary>
    /// Builds the lighting desk: one mesh for everything you see, and an invisible collider per key and fader.
    /// The operator stands on the -Z side. Keys are at least 8 cm wide so a VR hand or pointer hits them easily.
    /// </summary>
    public static partial class ConsoleBuilder
    {
        const float Slope = 15, HalfWidth = 1.65f, Depth = 0.98f;
        static readonly Vector3 Front = new Vector3(0, 0.93f, -0.5f); // middle of the front edge
        static readonly Color Amber = new Color(1, 0.55f, 0.12f), Cyan = new Color(0.15f, 0.7f, 1), Violet = new Color(0.65f, 0.35f, 1), Green = new Color(0.2f, 1, 0.45f), Red = new Color(1, 0.08f, 0.06f), White = new Color(0.9f, 0.93f, 1);

        // action numbers shared with LumaConsole.shader
        static readonly string[] Actions = { "", "Select", "Toggle", "Color", "Motion", "Pixels", "Cue", "AutoCue", "Blackout", "Strobe", "Follow", "ReduceStrobe", "LowQuality", "Clear", "Quality", "Mirrors", "HazeDetail", "Reset", "Perform" };

        class Job
        {
            public LumaConsole console; public LumaPanel panel; public Transform root; public Vector3 origin = Front; public MeshKit m = new MeshKit(); public Labels labels; public int keys;
            public Quaternion tilt = Quaternion.Euler(-Slope, 0, 0);
            /// <summary>Point on the desk: across, up the slope, above the surface.</summary>
            public Vector3 At(float u, float v, float h) { return origin + tilt * new Vector3(u, h, v); }
        }

        /// <summary>Creates or replaces the desk below a console. Its settings are not touched.</summary>
        public static void Build(LumaConsole console)
        {
            for (int i = console.transform.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(console.transform.GetChild(i).gameObject);
            var root = new GameObject("Desk");
            root.transform.SetParent(console.transform, false);
            var j = new Job { console = console, root = root.transform };
            j.labels = new Labels(root.transform);

            // desks with other cues or colours look different, so they need a model of their own
            uint mark = 2166136261;
            foreach (char ch in string.Join("|", console.cueNames) + "|" + string.Join("|", System.Array.ConvertAll(console.palette, x => x.ToString()))) mark = unchecked((mark ^ ch) * 16777619);
            string variant = " " + mark.ToString("x8");

            Body(j);
            Faders(j);
            Programmer(j);
            Monitors(j);

            var view = new GameObject("Desk Model");
            view.transform.SetParent(root.transform, false);
            view.AddComponent<MeshFilter>().sharedMesh = LumaAssets.Mesh("Console Desk" + variant, () => j.m.ToMesh("Console Desk" + variant, new Bounds(new Vector3(0, 1, 0), new Vector3(4, 2.6f, 2))), true);
            var r = view.AddComponent<MeshRenderer>();
            r.sharedMaterial = LumaAssets.Console;
            j.labels.Bake("Console Labels" + variant);

            // solid parts, so players cannot walk through
            Solid(j, new Vector3(0, 0.45f, 0.1f), new Vector3(3.3f, 0.9f, 0.75f), Quaternion.identity);
            Solid(j, j.At(0, Depth / 2, -0.07f), new Vector3(3.4f, 0.1f, Depth), j.tilt);
            Solid(j, new Vector3(0, 1.62f, 0.56f), new Vector3(3.2f, 0.75f, 0.12f), Quaternion.identity);
            Undo.RegisterCreatedObjectUndo(root, "Console desk");
            UdonSharpEditorUtility.CopyProxyToUdon(console); // it now knows its text fields
            EditorUtility.SetDirty(console);
        }

        static void Solid(Job j, Vector3 pos, Vector3 size, Quaternion rot)
        {
            var g = new GameObject("Collider", typeof(BoxCollider));
            g.transform.SetParent(j.root, false);
            g.transform.localPosition = pos; g.transform.localRotation = rot;
            g.GetComponent<BoxCollider>().size = size;
        }

        // ---------------- shell ----------------
        static void Body(Job j)
        {
            var m = j.m; m.tag = Vector4.zero;
            F shell = new F(0.05f, 0.052f, 0.058f, 0, 0.4f), deck = new F(0.022f, 0.023f, 0.027f, 0, 0.55f), edge = new F(0.5f, 0.52f, 0.56f, 1, 0.28f);
            // deck, front lip with a soft armrest, rear riser
            m.finish = deck; m.RoundBox(j.At(0, Depth / 2, -0.03f), new Vector3(HalfWidth * 2, 0.06f, Depth), 0.008f, j.tilt);
            m.finish = shell; m.RoundBox(j.At(0, Depth / 2, -0.085f), new Vector3(HalfWidth * 2 + 0.06f, 0.07f, Depth - 0.03f), 0.02f, j.tilt);
            m.finish = new F(0.018f, 0.018f, 0.02f, 0, 0.75f);
            m.Loft(j.At(-HalfWidth, -0.035f, -0.025f), Vector3.right, 24, new Ring(0, 0.001f), new Ring(0, 0.03f), new Ring(0.012f, 0.045f), new Ring(HalfWidth * 2 - 0.012f, 0.045f), new Ring(HalfWidth * 2, 0.03f), new Ring(HalfWidth * 2, 0.001f));
            // swept side cheeks
            foreach (int s in new[] { -1, 1 })
            {
                m.tag = Vector4.zero; m.finish = shell;
                m.Plate(new Vector3(s * (HalfWidth + 0.045f), 0, 0), Vector3.forward, Vector3.up, 0.075f, 0.018f, new Vector2(-0.57f, 0.87f), new Vector2(-0.44f, 0.76f), new Vector2(0.62f, 0.9f), new Vector2(0.7f, 1.3f), new Vector2(0.66f, 1.42f), new Vector2(0.46f, 1.32f), new Vector2(-0.52f, 0.98f), new Vector2(-0.58f, 0.94f));
                m.finish = edge; m.Plate(new Vector3(s * (HalfWidth + 0.085f), 0, 0), Vector3.forward, Vector3.up, 0.008f, 0.003f, new Vector2(-0.44f, 0.86f), new Vector2(0.5f, 0.98f), new Vector2(0.58f, 1.26f), new Vector2(0.5f, 1.25f), new Vector2(-0.45f, 0.92f));
                Strip(m, s, new[] { new Vector3(s * (HalfWidth + 0.09f), 0.885f, -0.42f), new Vector3(s * (HalfWidth + 0.09f), 1.0f, 0.5f), new Vector3(s * (HalfWidth + 0.09f), 1.24f, 0.57f) }, Vector3.right * s);
            }
            m.tag = Vector4.zero;
            // two sculpted legs and a crossbeam
            foreach (int s in new[] { -1, 1 })
            {
                m.finish = shell; m.Plate(new Vector3(s * 1.2f, 0, 0), Vector3.forward, Vector3.up, 0.16f, 0.02f, new Vector2(-0.3f, 0.04f), new Vector2(0.45f, 0.04f), new Vector2(0.38f, 0.9f), new Vector2(-0.12f, 0.8f));
                m.finish = edge; m.RoundBox(new Vector3(s * 1.2f, 0.02f, 0.07f), new Vector3(0.34f, 0.04f, 0.95f), 0.012f);
                Strip(m, 0.5f, new[] { new Vector3(s * 1.2f, 0.08f, -0.302f), new Vector3(s * 1.2f, 0.78f, -0.128f) }, new Vector3(0, 0.24f, -0.97f), 0.1f);
                m.tag = Vector4.zero;
            }
            m.finish = shell; m.RoundBox(new Vector3(0, 0.5f, 0.22f), new Vector3(2.4f, 0.5f, 0.06f), 0.02f);
            m.finish = edge; for (int i = -5; i <= 5; i++) m.RoundBox(new Vector3(i * 0.2f, 0.5f, 0.186f), new Vector3(0.12f, 0.4f, 0.014f), 0.004f);
            // light under the armrest
            Strip(m, 0, new[] { j.At(-HalfWidth, -0.052f, -0.075f), j.At(HalfWidth, -0.052f, -0.075f) }, new Vector3(0, -0.35f, -0.94f));
            m.tag = Vector4.zero;
            // seams that divide the deck into fields
            m.finish = new F(0.09f, 0.095f, 0.11f, 1, 0.35f);
            foreach (float u in new[] { -0.12f, 0.93f }) m.Box(j.At(u, Depth / 2, 0.001f), new Vector3(0.006f, 0.004f, Depth * 0.93f), j.tilt);
            // back panel with sockets
            m.finish = shell; m.RoundBox(new Vector3(0, 1.1f, 0.52f), new Vector3(HalfWidth * 2, 0.34f, 0.16f), 0.03f);
        }

        /// <summary>Glowing line along a path.</summary>
        static void Strip(MeshKit m, float phase, Vector3[] path, Vector3 normal, float width = 0.018f)
        {
            m.finish = F.Trim;
            float at = phase;
            for (int i = 0; i < path.Length - 1; i++)
            {
                Vector3 a = path[i], b = path[i + 1], d = (b - a).normalized, w = Vector3.Cross(d, normal).normalized * width / 2; float len = Vector3.Distance(a, b);
                m.tag = new Vector4(5, at, len, 0); m.local = p => new Vector2(Vector3.Dot(p - a, d) / len, 0);
                m.Quad(a - w, b - w, b + w, a + w); m.Quad(a + w, b + w, b - w, a - w); // seen from either side
                at += len;
            }
            m.local = null;
        }

        /// <summary>Glass with live graphics. u and v are its half axes.</summary>
        static void Screen(MeshKit m, int mode, Vector3 c, Vector3 u, Vector3 v)
        {
            Vector3 n = Vector3.Cross(v, u).normalized; float w = u.magnitude, h = v.magnitude;
            m.tag = Vector4.zero; m.finish = new F(0.012f, 0.012f, 0.014f, 0, 0.25f);
            m.Plate(c - n * 0.006f, u.normalized, v.normalized, 0.012f, 0.003f, new Vector2(-w - 0.014f, -h - 0.014f), new Vector2(w + 0.014f, -h - 0.014f), new Vector2(w + 0.014f, h + 0.014f), new Vector2(-w - 0.014f, h + 0.014f));
            m.tag = new Vector4(4, mode, w / h, 0); m.local = p => new Vector2(Vector3.Dot(p - c, u) / (w * w) * 0.5f + 0.5f, Vector3.Dot(p - c, v) / (h * h) * 0.5f + 0.5f);
            Vector3 o = c + n * 0.0012f;
            m.Quad(o - u - v, o - u + v, o + u + v, o + u - v);
            m.local = null; m.tag = Vector4.zero;
        }

        // ---------------- keys ----------------
        static void Key(Job j, float u, float v, float w, float h, string label, int action, float value, Color color)
        {
            var m = j.m; int id = j.keys++;
            // dark well, then the lit cap
            m.tag = Vector4.zero; m.finish = F.Seam; m.Box(j.At(u, v, 0.001f), new Vector3(w + 0.006f, 0.003f, h + 0.006f), j.tilt);
            Vector3 c = j.At(u, v, 0.012f), n = j.tilt * Vector3.up, x = Vector3.right, y = j.tilt * Vector3.forward;
            m.tag = new Vector4(3, action, value, id); m.travel = n * 0.009f; m.finish = new F(color.r, color.g, color.b, 0, 0.35f);
            m.local = p => new Vector2(Vector3.Dot(p - c, x) / w + 0.5f, Vector3.Dot(p - c, y) / h + 0.5f);
            m.RoundBox(c, new Vector3(w, 0.024f, h), 0.006f, j.tilt);
            m.local = null; m.travel = Vector3.zero; m.tag = Vector4.zero;
            if (label.Length > 0) j.labels.Add(label, j.At(u, v, 0.0275f), Quaternion.LookRotation(-n, y), w * 0.88f, h * 0.7f, Color.white);

            var g = new GameObject(Actions[action] + " " + (label.Length > 0 ? label : value.ToString()), typeof(BoxCollider));
            g.transform.SetParent(j.root, false);
            g.transform.localPosition = j.At(u, v, 0.03f); g.transform.localRotation = j.tilt;
            var box = g.GetComponent<BoxCollider>(); box.size = new Vector3(w + 0.008f, 0.06f, h + 0.008f); box.isTrigger = true;
            var b = g.AddUdonSharpComponent<LumaButton>();
            b.console = j.console; b.panel = j.panel; b.action = Actions[action]; b.value = value; b.keyId = id;
            UdonSharpEditorUtility.CopyProxyToUdon(b);
            Reach(b, label.Length > 0 ? label : "Colour");
        }

        static void Reach(UdonSharp.UdonSharpBehaviour b, string text)
        {
            var u = UdonSharpEditorUtility.GetBackingUdonBehaviour(b);
            u.interactText = text; u.proximity = 4;
        }

        static void Heading(Job j, float u, float v, string text, float w = 0.3f, float h = 0.03f)
        {
            j.labels.Add(text, j.At(u + w / 2, v, 0.016f), Quaternion.LookRotation(j.tilt * Vector3.down, j.tilt * Vector3.forward), w, h, new Color(0.7f, 0.78f, 0.9f), TMPro.TextAlignmentOptions.Left);
        }

        // ---------------- faders ----------------
        static void Fader(Job j, float u, int index, string label, Color color, float low = 0.08f)
        {
            var m = j.m; const float travel = 0.3f; Vector3 up = j.tilt * Vector3.forward;
            m.tag = Vector4.zero; m.finish = F.Seam; m.RoundBox(j.At(u, low + travel / 2, 0.001f), new Vector3(0.014f, 0.004f, travel + 0.07f), 0.001f, j.tilt);
            m.finish = new F(0.25f, 0.26f, 0.29f, 1, 0.4f); // scale
            for (int i = 0; i <= 10; i++) m.Box(j.At(u - 0.034f, low + travel * i / 10, 0.0008f), new Vector3(i % 5 == 0 ? 0.02f : 0.011f, 0.0016f, 0.002f), j.tilt);
            // level ladder
            Vector3 a = j.At(u + 0.05f, low, 0.003f);
            m.tag = new Vector4(7, index, 0, 0); m.finish = F.Seam; m.local = p => new Vector2(0, Vector3.Dot(p - a, up) / travel);
            m.Quad(a - Vector3.right * 0.006f, a - Vector3.right * 0.006f + up * travel, a + Vector3.right * 0.006f + up * travel, a + Vector3.right * 0.006f);
            m.local = null;
            // big cap with a grip and a lit line
            m.travel = up * travel; m.tag = new Vector4(6, index, 0, 0); m.finish = new F(0.34f, 0.35f, 0.38f, 0, 0.32f);
            m.RoundBox(j.At(u, low, 0.03f), new Vector3(0.078f, 0.036f, 0.066f), 0.009f, j.tilt);
            m.finish = F.Rubber; for (int i = -2; i <= 2; i++) if (i != 0) m.Box(j.At(u, low + i * 0.011f, 0.0485f), new Vector3(0.068f, 0.003f, 0.005f), j.tilt);
            m.tag = new Vector4(6, index, 1, 0); m.finish = new F(color.r, color.g, color.b, 0, 0.3f); m.Box(j.At(u, low, 0.0487f), new Vector3(0.07f, 0.004f, 0.006f), j.tilt);
            m.travel = Vector3.zero; m.tag = Vector4.zero;

            var g = new GameObject("Fader " + label, typeof(BoxCollider));
            g.transform.SetParent(j.root, false);
            g.transform.localPosition = j.At(u, low, 0.03f);
            g.transform.localRotation = Quaternion.LookRotation(j.tilt * Vector3.down, up); // Y runs along the track
            var box = g.GetComponent<BoxCollider>(); box.center = new Vector3(0, travel / 2, 0); box.size = new Vector3(0.125f, travel + 0.08f, 0.08f); box.isTrigger = true;
            var f = g.AddUdonSharpComponent<LumaFader>();
            f.console = j.console; f.panel = j.panel; f.index = index; f.travel = travel;
            UdonSharpEditorUtility.CopyProxyToUdon(f);
            Reach(f, "Hold and move: " + label);
        }

        static void Faders(Job j)
        {
            const float left = -1.545f, step = 0.178f;
            Heading(j, left - 0.06f, 0.9f, "GROUPS (click a name to change it)", 0.6f);
            Vector3 mid = j.At(left + step * 3.5f, 0.8f, 0.006f), up = j.tilt * Vector3.forward;
            Screen(j.m, 4, mid, Vector3.right * step * 4, up * 0.075f);
            for (int i = 0; i < 8; i++)
            {
                float u = left + step * i;
                Fader(j, u, i, "Group " + (i + 1), Amber);
                Key(j, u, 0.635f, 0.158f, 0.115f, "Select", 1, i, Amber);
                Key(j, u, 0.5f, 0.158f, 0.115f, "On", 2, i, Green);
            }
            NameFields(j, left, step, 0.79f);
            float[] at = { 1.045f, 1.225f, 1.405f, 1.565f };
            string[] names = { "Master", "Haze", "Speed", "Strobe" }; Color[] tones = { White, Cyan, Violet, Red };
            for (int i = 0; i < 4; i++) { Fader(j, at[i], 8 + i, names[i], tones[i]); Heading(j, at[i] - 0.06f, 0.455f, names[i].ToUpper(), 0.13f); }
        }

        /// <summary>A row of keys that share the width between u0 and u1.</summary>
        static void Row(Job j, float u0, float u1, float v, float h, string heading, int action, string[] names, float first, Color color, Color[] colors = null)
        {
            Heading(j, u0, v + h / 2 + 0.019f, heading);
            float w = (u1 - u0) / names.Length;
            for (int i = 0; i < names.Length; i++) Key(j, u0 + w * (i + 0.5f), v, w - 0.012f, h, names[i], action, first + i, colors == null ? color : colors[i]);
        }

        static void Programmer(Job j)
        {
            const float a = -0.095f, b = 0.905f;
            var c = j.console;
            Row(j, a, b, 0.1f, 0.115f, "CUES", 6, c.cueNames, 0, Amber);

            var tones = new List<Color> { new Color(0.45f, 0.47f, 0.5f) }; tones.AddRange(c.palette);
            // own colour, the palette, and the video screen
            const float wide = 0.13f; float each = (b - a - wide) / tones.Count;
            Heading(j, a, 0.319f, "COLOUR");
            for (int i = 0; i < tones.Count; i++) Key(j, a + each * (i + 0.5f), 0.25f, each - 0.012f, 0.1f, i == 0 ? "Own" : "", 3, i - 1, tones[i]);
            Key(j, b - wide / 2, 0.25f, wide - 0.012f, 0.1f, "Video", 3, 101, Cyan);

            string[] moves = { "Own", "Still", "Sweep", "Nod", "Circle", "Eight", "Ballyhoo", "Snap", "Bounce", "Follow" }; float[] numbers = { -1, 0, 1, 2, 3, 4, 5, 6, 8, 9 };
            Heading(j, a, 0.541f, "MOTION");
            for (int i = 0; i < 10; i++) { float w = (b - a) / 5; Key(j, a + w * (i % 5 + 0.5f), i < 5 ? 0.48f : 0.385f, w - 0.012f, 0.083f, moves[i], 4, numbers[i], Cyan); }

            Row(j, a, b, 0.6f, 0.083f, "PIXELS", 5, new[] { "Own", "Chase", "Wave", "Sparkle", "Centre", "Meter", "Ripple" }, 0, Violet);

            float q = (b - a) / 6;
            Key(j, a + q * 0.5f, 0.745f, q - 0.012f, 0.12f, "BLACKOUT", 8, 0, Red); Key(j, a + q * 1.5f, 0.745f, q - 0.012f, 0.12f, "STROBE", 9, 8, White);
            Key(j, a + q * 2.5f, 0.745f, q - 0.012f, 0.12f, "AUTO CUE", 7, 12, Green); Key(j, a + q * 3.5f, 0.745f, q - 0.012f, 0.12f, "ALL GROUPS", 1, -1, Amber);
            Key(j, a + q * 4.5f, 0.745f, q - 0.012f, 0.12f, "Clear", 13, 0, Amber); Key(j, a + q * 5.5f, 0.745f, q - 0.012f, 0.12f, "Less strobe (me)", 11, 0, Green);

            // follower lights: who they are on, and one key to switch them
            Heading(j, a, 0.932f, "FOLLOWER LIGHTS", 0.4f);
            PersonField(j, a + 0.345f, 0.868f, 0.66f, 0.088f); Key(j, a + 0.845f, 0.868f, 0.298f, 0.09f, "FOLLOW", 10, 0, Violet);

            // colour sheet above the masters
            Heading(j, 0.985f, 0.932f, "PICK A COLOUR");
            ColourSheet(j, 1.285f, 0.705f, 0.62f, 0.4f);
        }

        // ---------------- monitor wall ----------------
        static void Monitors(Job j)
        {
            var m = j.m;
            F shell = new F(0.05f, 0.052f, 0.058f, 0, 0.4f), edge = new F(0.5f, 0.52f, 0.56f, 1, 0.28f);
            int[] mode = { 3, 1, 2 }; string[] titles = { "GROUPS", "STAGE", "SOUND" };
            for (int i = 0; i < 3; i++)
            {
                // the outer screens turn toward the operator
                var q = Quaternion.Euler(9, (i - 1) * 13, 0); Vector3 c = new Vector3((i - 1) * 1.075f, 1.68f, i == 1 ? 0.6f : 0.49f);
                m.tag = Vector4.zero; m.finish = shell; m.RoundBox(c + q * new Vector3(0, 0, 0.045f), new Vector3(1.085f, 0.72f, 0.06f), 0.02f, q);
                m.finish = edge; m.RoundBox(c + q * new Vector3(0, -0.352f, 0.02f), new Vector3(1.06f, 0.014f, 0.05f), 0.004f, q);
                m.finish = F.Dark; for (int k = -6; k <= 6; k++) m.Box(c + q * new Vector3(k * 0.06f, 0, 0.085f), new Vector3(0.006f, 0.45f, 0.03f), q);
                Screen(m, mode[i], c + q * new Vector3(0, -0.012f, 0.006f), q * Vector3.right * 0.505f, q * Vector3.up * 0.3f);
                if (i == 0) NameHeads(j, c + q * new Vector3(0, -0.012f, 0.0035f), q, 1.01f, 0.6f);
                Strip(m, i, new[] { c + q * new Vector3(-0.53f, 0.338f, 0.0135f), c + q * new Vector3(0.53f, 0.338f, 0.0135f) }, q * Vector3.back, 0.012f);
                m.tag = Vector4.zero;
                j.labels.Add(titles[i], c + q * new Vector3(-0.405f, 0.313f, 0.012f), q, 0.2f, 0.024f, new Color(0.75f, 0.82f, 0.95f), TMPro.TextAlignmentOptions.Left);
                // hinge arm
                m.finish = F.Dark; m.RoundBox(new Vector3(c.x, 1.36f, i == 1 ? 0.69f : 0.6f), new Vector3(0.16f, 0.32f, 0.05f), 0.012f);
            }
            j.labels.Add("LumaRig", new Vector3(-1.2f, 1.225f, 0.4395f), Quaternion.identity, 0.34f, 0.06f, new Color(0.8f, 0.85f, 0.95f));
            j.labels.Add("designed by Grimwald", new Vector3(1.2f, 1.225f, 0.4395f), Quaternion.identity, 0.42f, 0.05f, new Color(0.8f, 0.85f, 0.95f));
            Branding(j);
        }
    }
}
