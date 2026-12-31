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
        static readonly Vector3 Block = new Vector3(0, 0.45f, 0.255f); // middle of the solid part
        static readonly Color Amber = new Color(1, 0.55f, 0.12f), Cyan = new Color(0.15f, 0.7f, 1), Violet = new Color(0.65f, 0.35f, 1), Green = new Color(0.2f, 1, 0.45f), Red = new Color(1, 0.08f, 0.06f), White = new Color(0.9f, 0.93f, 1);

        // action numbers shared with LumaConsole.shader
        static readonly string[] Actions = { "", "Select", "Toggle", "Color", "Motion", "Pixels", "Cue", "AutoCue", "Blackout", "Strobe", "Follow", "ReduceStrobe", "LowQuality", "Clear", "Quality", "Mirrors", "HazeDetail", "Reset", "Perform", "Dimmer", "Brighter", "Color", "SavePreset", "Preset", "Shape", "Truss", "TrussStop", "TrussSave", "TrussPreset", "Laser", "Page", "Part", "Band", "PartOwn", "Flash", "Multi", "AllOff", "LessGlare", "MySpot", "SpotColor", "Signal", "AimMode", "AimCenter", "Pilot", "Scheme", "NextLook", "Model", "Music", "Rate", "Smooth" };

        class Job
        {
            public LumaConsole console; public LumaPanel panel; public LumaBooth booth; public LumaTrussDesk truss; public LumaPerformerDesk backstage; public Transform root; /// <summary>Keys lie flat on the touch screen.</summary>
            public bool glass; public Vector3 origin = Front; public MeshKit m = new MeshKit(); public Labels labels; public int keys;
            public Quaternion tilt = Quaternion.Euler(-Slope, 0, 0);
            /// <summary>Point on the desk: across, up the slope, above the surface.</summary>
            public Vector3 At(float u, float v, float h) { return origin + tilt * new Vector3(u, h, v); }
        }

        /// <summary>Creates or replaces the desk below a console. Its settings are not touched.</summary>
        public static void Build(LumaConsole console)
        {
            for (int i = console.transform.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(console.transform.GetChild(i).gameObject);
            console.Grow(); KnowGroups(console);
            var root = new GameObject("Desk");
            root.transform.SetParent(console.transform, false);
            var j = new Job { console = console, root = root.transform };
            j.labels = new Labels(root.transform);

            // desks with other cues or colors look different, so they need a model of their own
            uint mark = 2166136261;
            foreach (char ch in string.Join("|", console.cueNames) + "|" + string.Join("|", System.Array.ConvertAll(console.palette, x => x.ToString()))) mark = unchecked((mark ^ ch) * 16777619);
            string variant = (console.performerDesk != null ? " Call" : "") + (console.touch ? " Touch" : "") + (console.large ? " Big" : "") + " " + mark.ToString("x8");

            console.nameFields = new UnityEngine.UI.InputField[console.large ? 16 : 8]; console.nameTexts = new UnityEngine.UI.Text[console.nameFields.Length];
            if (console.large) Wing(j);
            int first = console.large ? 8 : 0;
            Body(j, HalfWidth, !console.large, true);
            Groups(j, -1.545f, first);
            Masters(j);
            console.pages = null;
            if (console.touch) TouchScreen(j, variant); else Programmer(j);
            Monitors(j, first);
            Clock(j);
            Ball(j);
            console.callText = null;
            if (console.performerDesk != null) CallSign(j);
            Branding(j, HalfWidth, !console.large, true);

            for (int i = 0; i < j.m.uv0.Count; i++) if (j.m.uv0[i].x == 5) j.m.uv0[i] = new Vector4(5, j.m.uv0[i].y, j.m.uv0[i].z, 1); // its light strips flash along with the call sign

            var view = new GameObject("Desk Model");
            view.transform.SetParent(root.transform, false);
            view.AddComponent<MeshFilter>().sharedMesh = LumaAssets.Mesh("Console Desk" + variant, () => j.m.ToMesh("Console Desk" + variant, console.large ? new Bounds(new Vector3(-0.85f, 1, -0.2f), new Vector3(5.7f, 2.6f, 2.6f)) : new Bounds(new Vector3(0, 1, 0), new Vector3(4, 2.6f, 2))), true);
            var r = view.AddComponent<MeshRenderer>();
            r.sharedMaterial = LumaAssets.Console;
            j.labels.Bake("Console Labels" + variant);

            // Solid parts, so players cannot walk through. Only the rear half is solid: whoever works the desk can lean in and reach
            // the top row. A body that touches something solid stops, however far the hands still have to go.
            Solid(j, Block, new Vector3(3.3f, 0.9f, 0.45f), Quaternion.identity);
            Undo.RegisterCreatedObjectUndo(root, "Console desk");
            UdonSharpEditorUtility.CopyProxyToUdon(console); // it now knows its text fields
            StageMap.Refresh();
            EditorUtility.SetDirty(console);
        }

        static void Solid(Job j, Vector3 pos, Vector3 size, Quaternion rot)
        {
            var g = new GameObject("Collider", typeof(BoxCollider));
            g.transform.SetParent(j.root, false);
            g.transform.localPosition = pos; g.transform.localRotation = rot;
            g.GetComponent<BoxCollider>().size = size;
        }

        // ---------------- fader wing of the big desk ----------------
        /// <summary>Groups 1-8 to the left of the desk, turned toward the operator. It is built like a desk of its own, then moved into place.</summary>
        static void Wing(Job main)
        {
            const float half = 0.79f; var turn = Quaternion.Euler(0, -24, 0);
            Vector3 corner = main.At(-HalfWidth, 0, 0); // the two fronts meet here
            var holder = new GameObject("Wing"); holder.transform.SetParent(main.root, false);
            var j = new Job { console = main.console, root = holder.transform, m = main.m, labels = main.labels, keys = main.keys };
            Vector3 place = corner - turn * j.At(half, 0, 0);
            holder.transform.localPosition = place; holder.transform.localRotation = turn;
            j.labels.space = holder.transform; int from = j.m.verts.Count;
            Body(j, half, true, false);
            Groups(j, -0.623f, 0);
            Monitor(j, new Vector3(0.16f, 1.68f, 0.52f), Quaternion.Euler(9, 0, 0), 3, "GROUPS 1-8", 0, 1);
            Branding(j, half, true, false);
            j.m.Move(from, place, turn);
            Solid(j, Block, new Vector3(half * 2, 0.9f, 0.45f), Quaternion.identity);
            main.labels.space = main.root; main.keys = j.keys;

            // the wedge between the two, closed at the top and at the back
            var m = main.m; m.tag = Vector4.zero;
            System.Func<float, float, Vector3> a = (v, h) => main.At(-HalfWidth, v, h), b = (v, h) => place + turn * j.At(half, v, h);
            m.finish = new F(0.022f, 0.023f, 0.027f, 0, 0.55f); m.Flat(new[] { a(0, -0.001f), b(Depth, 0), a(Depth, 0) }, new[] { 0, 1, 2 }, Vector3.up);
            m.finish = new F(0.05f, 0.052f, 0.058f, 0, 0.4f); m.Flat(new[] { a(0, -0.12f), b(Depth, -0.12f), a(Depth, -0.12f) }, new[] { 0, 2, 1 }, Vector3.down);
            Vector3 p = new Vector3(-HalfWidth, 1.1f, 0.52f), q = place + turn * new Vector3(half, 1.1f, 0.52f); // back panel
            m.RoundBox((p + q) / 2, new Vector3(Vector3.Distance(p, q) + 0.1f, 0.338f, 0.156f), 0.028f, Quaternion.FromToRotation(Vector3.right, p - q));
            Strip(m, 0.2f, new[] { a(0.02f, 0.0015f), (a(Depth, 0.0015f) + b(Depth, 0.0015f)) / 2 + Vector3.back * 0.06f }, Vector3.up, 0.012f);
            m.tag = Vector4.zero;
        }

        // ---------------- shell ----------------
        /// <param name="left">Close the left end. Left open where the wing joins.</param>
        static void Body(Job j, float half, bool left, bool right)
        {
            var m = j.m; m.tag = Vector4.zero;
            F shell = new F(0.05f, 0.052f, 0.058f, 0, 0.4f), deck = new F(0.022f, 0.023f, 0.027f, 0, 0.55f), edge = new F(0.5f, 0.52f, 0.56f, 1, 0.28f);
            // deck, front lip with a soft armrest, rear riser
            m.finish = deck; m.RoundBox(j.At(0, Depth / 2, -0.03f), new Vector3(half * 2, 0.06f, Depth), 0.008f, j.tilt);
            m.finish = shell; m.RoundBox(j.At(0, Depth / 2, -0.085f), new Vector3(half * 2 + 0.06f, 0.07f, Depth - 0.03f), 0.02f, j.tilt);
            m.finish = new F(0.018f, 0.018f, 0.02f, 0, 0.75f);
            m.Loft(j.At(-half, -0.035f, -0.025f), Vector3.right, 24, new Ring(0, 0.001f), new Ring(0, 0.03f), new Ring(0.012f, 0.045f), new Ring(half * 2 - 0.012f, 0.045f), new Ring(half * 2, 0.03f), new Ring(half * 2, 0.001f));
            // swept side cheeks
            foreach (int s in new[] { -1, 1 })
            {
                if (s < 0 ? !left : !right) continue;
                m.tag = Vector4.zero; m.finish = shell;
                m.Plate(new Vector3(s * (half + 0.045f), 0, 0), Vector3.forward, Vector3.up, 0.075f, 0.018f, new Vector2(-0.57f, 0.87f), new Vector2(-0.44f, 0.76f), new Vector2(0.62f, 0.9f), new Vector2(0.7f, 1.3f), new Vector2(0.66f, 1.42f), new Vector2(0.46f, 1.32f), new Vector2(-0.52f, 0.98f), new Vector2(-0.58f, 0.94f));
                m.finish = edge; m.Plate(new Vector3(s * (half + 0.085f), 0, 0), Vector3.forward, Vector3.up, 0.008f, 0.003f, new Vector2(-0.44f, 0.86f), new Vector2(0.5f, 0.98f), new Vector2(0.58f, 1.26f), new Vector2(0.5f, 1.25f), new Vector2(-0.45f, 0.92f));
                Strip(m, s, new[] { new Vector3(s * (half + 0.09f), 0.885f, -0.42f), new Vector3(s * (half + 0.09f), 1.0f, 0.5f), new Vector3(s * (half + 0.09f), 1.24f, 0.57f) }, Vector3.right * s);
            }
            m.tag = Vector4.zero;
            // two sculpted legs and a crossbeam
            foreach (int s in new[] { -1, 1 })
            {
                m.finish = shell; m.Plate(new Vector3(s * (half - 0.45f), 0, 0), Vector3.forward, Vector3.up, 0.16f, 0.02f, new Vector2(-0.3f, 0.04f), new Vector2(0.45f, 0.04f), new Vector2(0.38f, 0.9f), new Vector2(-0.12f, 0.8f));
                m.finish = edge; m.RoundBox(new Vector3(s * (half - 0.45f), 0.02f, 0.07f), new Vector3(0.34f, 0.04f, 0.95f), 0.012f);
                Strip(m, 0.5f, new[] { new Vector3(s * (half - 0.45f), 0.08f, -0.302f), new Vector3(s * (half - 0.45f), 0.78f, -0.128f) }, new Vector3(0, 0.24f, -0.97f), 0.1f);
                m.tag = Vector4.zero;
            }
            m.finish = shell; m.RoundBox(new Vector3(0, 0.5f, 0.22f), new Vector3((half - 0.45f) * 2, 0.5f, 0.06f), 0.02f);
            m.finish = edge; int slats = Mathf.RoundToInt((half - 0.2f) / 0.2f) - 2; for (int i = -slats; i <= slats; i++) m.RoundBox(new Vector3(i * 0.2f, 0.5f, 0.186f), new Vector3(0.12f, 0.4f, 0.014f), 0.004f);
            // light under the armrest
            Strip(m, 0, new[] { j.At(-half, -0.052f, -0.075f), j.At(half, -0.052f, -0.075f) }, new Vector3(0, -0.35f, -0.94f));
            m.tag = Vector4.zero;
            // seams that divide the deck into fields
            m.finish = new F(0.09f, 0.095f, 0.11f, 1, 0.35f);
            if (half == HalfWidth) foreach (float u in new[] { -0.12f, 0.93f }) m.Box(j.At(u, Depth / 2, 0.001f), new Vector3(0.006f, 0.004f, Depth * 0.93f), j.tilt);
            // back panel with sockets
            m.finish = shell; m.RoundBox(new Vector3(0, 1.1f, 0.52f), new Vector3(half * 2, 0.34f, 0.16f), 0.03f);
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
        static void Screen(MeshKit m, int mode, Vector3 c, Vector3 u, Vector3 v, int first = 0)
        {
            Vector3 n = Vector3.Cross(v, u).normalized; float w = u.magnitude, h = v.magnitude;
            m.tag = Vector4.zero; m.finish = new F(0.012f, 0.012f, 0.014f, 0, 0.25f);
            m.Plate(c - n * 0.006f, u.normalized, v.normalized, 0.012f, 0.003f, new Vector2(-w - 0.014f, -h - 0.014f), new Vector2(w + 0.014f, -h - 0.014f), new Vector2(w + 0.014f, h + 0.014f), new Vector2(-w - 0.014f, h + 0.014f));
            m.tag = new Vector4(4, mode, w / h, first); m.local = p => new Vector2(Vector3.Dot(p - c, u) / (w * w) * 0.5f + 0.5f, Vector3.Dot(p - c, v) / (h * h) * 0.5f + 0.5f);
            Vector3 o = c + n * 0.0012f;
            m.Quad(o - u - v, o - u + v, o + u + v, o + u - v);
            m.local = null; m.tag = Vector4.zero;
        }

        // ---------------- keys ----------------
        static void Key(Job j, float u, float v, float w, float h, string label, int action, float value, Color color, string warning = null, string hint = null)
        {
            var m = j.m; int id = j.keys++; float room = warning != null ? w * 0.3f : 0; // room for the warning triangle
            // dark well, then the lit cap
            m.tag = Vector4.zero; m.finish = F.Seam; if (!j.glass) m.Box(j.At(u, v, 0.001f), new Vector3(w + 0.006f, 0.003f, h + 0.006f), j.tilt);
            Vector3 c = j.At(u, v, j.glass ? 0.0085f : 0.012f), n = j.tilt * Vector3.up, x = Vector3.right, y = j.tilt * Vector3.forward;
            m.tag = new Vector4(3, action, value, id); m.travel = n * (j.glass ? 0.0015f : 0.009f); m.finish = new F(color.r, color.g, color.b, 0, 0.35f);
            m.local = p => new Vector2(Vector3.Dot(p - c, x) / w + 0.5f, Vector3.Dot(p - c, y) / h + 0.5f);
            m.RoundBox(c, new Vector3(w, j.glass ? 0.006f : 0.024f, h), j.glass ? 0.0025f : 0.006f, j.tilt);
            m.local = null; m.travel = Vector3.zero; m.tag = Vector4.zero;
            if (label.Length > 0) j.labels.Add(label, j.At(u + room / 2, v, j.glass ? 0.0135f : 0.0275f), Quaternion.LookRotation(-n, y), w * 0.88f - room, h * 0.7f, Color.white);
            if (warning != null) Triangle(j, u - w / 2 + room * 0.68f, v, h * 0.4f);

            var g = new GameObject(Actions[action] + " " + (label.Length > 0 ? label : value.ToString()), typeof(BoxCollider));
            g.transform.SetParent(j.root, false);
            // As flat as the key looks. A taller box would catch pointers from further away that aim at the row behind it.
            g.transform.localPosition = j.At(u, v, 0.013f); g.transform.localRotation = j.tilt;
            var box = g.GetComponent<BoxCollider>(); box.size = new Vector3(w + 0.01f, 0.026f, h + 0.01f); box.isTrigger = true;
            var b = g.AddUdonSharpComponent<LumaButton>();
            b.console = j.console; b.panel = j.panel; b.booth = j.booth; b.truss = j.truss; b.backstage = j.backstage; b.action = Actions[action]; b.value = value; b.keyId = id;
            UdonSharpEditorUtility.CopyProxyToUdon(b);
            Reach(b, hint ?? warning ?? (label.Length > 0 ? label : "Color"));
        }

        /// <summary>Glowing warning triangle on top of a key.</summary>
        static void Triangle(Job j, float u, float v, float size)
        {
            var m = j.m; Vector3 y = j.tilt * Vector3.forward; float w = size * 0.58f, h = size / 2;
            m.tag = new Vector4(6, 0, 1, 0); m.finish = new F(1, 0.72f, 0.05f, 0, 0.4f); // a part that always glows
            m.Plate(j.At(u, v, 0.0245f), Vector3.right, y, 0.002f, 0.0004f, new Vector2(-w, -h), new Vector2(w, -h), new Vector2(0, h));
            m.tag = Vector4.zero; m.finish = new F(0.02f, 0.02f, 0.02f, 0, 0.6f);
            m.Box(j.At(u, v + size * 0.03f, 0.0262f), new Vector3(size * 0.09f, 0.0012f, size * 0.36f), j.tilt);
            m.Box(j.At(u, v - size * 0.31f, 0.0262f), new Vector3(size * 0.1f, 0.0012f, size * 0.1f), j.tilt);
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

            Grab(j, j.At(u, low, 0.022f), Quaternion.LookRotation(j.tilt * Vector3.down, up), index, label, travel, 0.125f, 0.044f);
        }

        /// <summary>The part of a fader that is held. Y runs along the track.</summary>
        static void Grab(Job j, Vector3 at, Quaternion rot, int index, string label, float travel, float wide, float thick)
        {
            var g = new GameObject("Fader " + label, typeof(BoxCollider));
            g.transform.SetParent(j.root, false);
            g.transform.localPosition = at; g.transform.localRotation = rot;
            var box = g.GetComponent<BoxCollider>(); box.center = new Vector3(0, travel / 2, 0); box.size = new Vector3(wide, travel + 0.08f, thick); box.isTrigger = true;
            var f = g.AddUdonSharpComponent<LumaFader>();
            f.console = j.console; f.panel = j.panel; f.truss = j.truss; f.backstage = j.backstage; f.index = index; f.travel = travel;
            UdonSharpEditorUtility.CopyProxyToUdon(f);
            Reach(f, "Hold and move: " + label);
        }

        /// <summary>Eight groups, starting with this one.</summary>
        static void Groups(Job j, float left, int first)
        {
            const float step = 0.178f;
            Heading(j, left - 0.06f, 0.9f, "GROUPS (click a name to change it)", 0.6f);
            Vector3 mid = j.At(left + step * 3.5f, 0.8f, 0.006f), up = j.tilt * Vector3.forward;
            Screen(j.m, 4, mid, Vector3.right * step * 4, up * 0.075f, first);
            for (int i = 0; i < 8; i++)
            {
                float u = left + step * i;
                Fader(j, u, first + i < 8 ? i : 100 + first + i, "Group " + (first + i + 1), Amber);
                Key(j, u, 0.635f, 0.158f, 0.115f, "Select", 1, first + i, Amber);
                Key(j, u, 0.5f, 0.158f, 0.115f, "On", 2, first + i, Green);
            }
            NameFields(j, left, step, 0.79f, first);
        }

        static void Masters(Job j)
        {
            float[] at = { 1.045f, 1.225f, 1.405f, 1.565f };
            string[] names = { "Master", "Haze", "Speed", "Strobe" }; Color[] tones = { White, Cyan, Violet, Red };
            for (int i = 0; i < 4; i++) { Fader(j, at[i], 8 + i, names[i], tones[i]); Heading(j, at[i] - 0.06f, 0.455f, names[i].ToUpper(), 0.13f); }
        }

        /// <summary>A row of keys that share the width between u0 and u1.</summary>
        static void Row(Job j, float u0, float u1, float v, float h, string heading, int action, string[] names, float first, Color color, Color[] colors = null)
        {
            Heading(j, u0, v + h / 2 + 0.019f, heading, heading.Length > 12 ? 0.6f : 0.3f);
            float w = (u1 - u0) / names.Length;
            for (int i = 0; i < names.Length; i++) Key(j, u0 + w * (i + 0.5f), v, w - 0.012f, h, names[i], action, first + i, colors == null ? color : colors[i]);
        }

        static void Programmer(Job j)
        {
            const float a = -0.095f, b = 0.905f;
            var c = j.console;
            Row(j, a, b, 0.095f, 0.1f, "CUES (press again to turn off)", 6, c.cueNames, 0, Amber);

            var tones = new List<Color> { new Color(0.45f, 0.47f, 0.5f) }; tones.AddRange(c.palette);
            // own color, the palette, and the video screen
            const float wide = 0.13f; float each = (b - a - wide) / tones.Count;
            Heading(j, a, 0.294f, "COLOR");
            for (int i = 0; i < tones.Count; i++) Key(j, a + each * (i + 0.5f), 0.232f, each - 0.012f, 0.083f, i == 0 ? "Own" : "", 3, i - 1, tones[i]);
            Key(j, b - wide / 2, 0.232f, wide - 0.012f, 0.083f, "Video", 3, 101, Cyan);

            string[] moves = { "Own", "Still", "Sweep", "Nod", "Circle", "Eight", "Ballyhoo", "Snap", "Bounce", "Follow" }; float[] numbers = { -1, 0, 1, 2, 3, 4, 5, 6, 8, 9 };
            Heading(j, a, 0.496f, "MOTION");
            for (int i = 0; i < 10; i++) { float w = (b - a) / 5; Key(j, a + w * (i % 5 + 0.5f), i < 5 ? 0.44f : 0.358f, w - 0.012f, 0.072f, moves[i], 4, numbers[i], Cyan); }

            Row(j, a, b, 0.553f, 0.072f, "PIXELS", 5, new[] { "Own", "Chase", "Wave", "Sparkle", "Center", "Meter", "Ripple" }, 0, Violet);
            Row(j, a, b, 0.665f, 0.072f, "LASERS", 29, new[] { "Own", "Fan", "Tunnel", "Wave", "Cross", "Burst", "Web", "Sheet", "All" }, 0, Green);

            float q = (b - a) / 6;
            Key(j, a + q * 0.5f, 0.778f, q - 0.012f, 0.082f, "BLACKOUT", 8, 0, Red); Key(j, a + q * 1.5f, 0.778f, q - 0.012f, 0.082f, "STROBE", 9, 8, White);
            Key(j, a + q * 2.5f, 0.778f, q - 0.012f, 0.082f, "AUTO CUE", 7, 12, Green); Key(j, a + q * 3.5f, 0.778f, q - 0.012f, 0.082f, "ALL GROUPS", 1, -1, Amber);
            Key(j, a + q * 4.5f, 0.778f, q - 0.012f, 0.082f, "Clear", 13, 0, Amber); Key(j, a + q * 5.5f, 0.778f, q - 0.012f, 0.082f, "Less strobe (me)", 11, 0, Green);

            // follower lights: who they are on, and one key to switch them
            Heading(j, a, 0.93f, "FOLLOWER LIGHTS", 0.4f);
            PersonField(j, a + 0.345f, 0.875f, 0.66f, 0.078f); Key(j, a + 0.845f, 0.875f, 0.298f, 0.08f, "FOLLOW", 10, 0, Violet);

            // color sheet above the masters
            Heading(j, 0.985f, 0.932f, "PICK A COLOR");
            ColourSheet(j, 1.285f, 0.775f, 0.62f, 0.265f);

            // presets: every player keeps five of their own
            const float left = 0.985f, save = 0.15f, slot = (0.62f - save) / 5;
            Heading(j, left - 0.008f, 0.617f, "MY PRESETS (SAVE, then a number)", 0.6f);
            Key(j, left - 0.01f + save / 2, 0.548f, save - 0.012f, 0.088f, "SAVE", 22, 0, Red, null, "Save this look: press, then a number");
            for (int i = 0; i < LumaConsole.PresetSlots; i++) Key(j, left - 0.01f + save + slot * (i + 0.5f), 0.548f, slot - 0.012f, 0.088f, (i + 1).ToString(), 23, i, Green, null, "Preset " + (i + 1));
        }

        // ---------------- monitor wall ----------------
        static void Monitors(Job j, int first)
        {
            // the outer screens turn toward the operator
            for (int i = 0; i < 3; i++)
                Monitor(j, new Vector3((i - 1) * 1.075f, 1.68f, i == 1 ? 0.6f : 0.49f), Quaternion.Euler(9, (i - 1) * 13, 0), i == 0 ? 3 : i, i == 0 ? (first > 0 ? "GROUPS 9-16" : "GROUPS") : i == 1 ? "STAGE" : "SOUND", i == 0 ? first : first + 8, i);
        }

        /// <summary>The time of the player who looks at it, on the bar between the keys and the screens.</summary>
        static void Clock(Job j)
        {
            Vector3 c = new Vector3(-0.755f, 1.264f, 0.424f); var q = Quaternion.Euler(20, 0, 0); var m = j.m;
            m.tag = Vector4.zero; m.finish = new F(0.05f, 0.052f, 0.058f, 0, 0.4f);
            m.RoundBox(c + q * new Vector3(0, 0, 0.034f), new Vector3(0.38f, 0.122f, 0.06f), 0.014f, q);
            m.RoundBox(new Vector3(c.x, 1.24f, 0.5f), new Vector3(0.36f, 0.1f, 0.12f), 0.014f);
            Screen(m, 10, c + q * new Vector3(0, 0, 0.003f), q * Vector3.right * 0.157f, q * Vector3.up * 0.043f);
            var sheet = Sheet(j, "Clock", c + q * new Vector3(0, 0, 0.0005f), q, 0.314f, 0.086f);
            j.console.clockText = Write(Area(sheet, "Time", 0, 0, 0.29f, 0.072f), "", 64, new Color(0.45f, 0.85f, 1), FontStyle.Bold);
            var g = new GameObject("Clock Key", typeof(BoxCollider)); g.transform.SetParent(j.root, false);
            g.transform.localPosition = c; g.transform.localRotation = q;
            var box = g.GetComponent<BoxCollider>(); box.size = new Vector3(0.35f, 0.11f, 0.026f); box.isTrigger = true;
            var b = g.AddUdonSharpComponent<LumaButton>(); b.console = j.console; b.action = "Clock"; b.keyId = -2;
            UdonSharpEditorUtility.CopyProxyToUdon(b);
            Reach(b, "Your local time: 24 or 12 hours");
        }

        /// <summary>Sign on the bar between the keys and the middle screen. It flashes while a performer calls, until somebody presses it.</summary>
        static void CallSign(Job j)
        {
            Vector3 c = new Vector3(0, 1.264f, 0.424f); var q = Quaternion.Euler(20, 0, 0); var m = j.m;
            m.tag = Vector4.zero; m.finish = new F(0.05f, 0.052f, 0.058f, 0, 0.4f);
            m.RoundBox(c + q * new Vector3(0, 0, 0.034f), new Vector3(1.085f, 0.122f, 0.06f), 0.014f, q);
            m.RoundBox(new Vector3(0, 1.24f, 0.5f), new Vector3(1.05f, 0.1f, 0.12f), 0.014f); // it rests on the bar
            Screen(m, 9, c + q * new Vector3(0, 0, 0.003f), q * Vector3.right * 0.505f, q * Vector3.up * 0.043f);
            var sheet = Sheet(j, "Call Sign", c + q * new Vector3(0, 0, 0.0005f), q, 1.01f, 0.086f);
            j.console.callText = Write(Area(sheet, "Call", 0, 0, 0.96f, 0.072f), "", 64, Color.white, FontStyle.Bold);
            var g = new GameObject("Seen", typeof(BoxCollider)); g.transform.SetParent(j.root, false);
            g.transform.localPosition = c; g.transform.localRotation = q;
            var box = g.GetComponent<BoxCollider>(); box.size = new Vector3(1.05f, 0.11f, 0.026f); box.isTrigger = true;
            var b = g.AddUdonSharpComponent<LumaButton>(); b.console = j.console; b.action = "Seen"; b.keyId = -2;
            UdonSharpEditorUtility.CopyProxyToUdon(b);
            Reach(b, "Seen: stops the flashing and tells the performer");
        }

        /// <param name="first">First group on the screen. For the stage view: how many groups there are.</param>
        static void Monitor(Job j, Vector3 c, Quaternion q, int mode, string title, int first, float phase)
        {
            var m = j.m;
            F shell = new F(0.05f, 0.052f, 0.058f, 0, 0.4f), edge = new F(0.5f, 0.52f, 0.56f, 1, 0.28f);
            m.tag = Vector4.zero; m.finish = shell; m.RoundBox(c + q * new Vector3(0, 0, 0.045f), new Vector3(1.085f, 0.72f, 0.06f), 0.02f, q);
            m.finish = edge; m.RoundBox(c + q * new Vector3(0, -0.352f, 0.02f), new Vector3(1.06f, 0.014f, 0.05f), 0.004f, q);
            m.finish = F.Dark; for (int k = -6; k <= 6; k++) m.Box(c + q * new Vector3(k * 0.06f, 0, 0.085f), new Vector3(0.006f, 0.45f, 0.03f), q);
            Solid(j, c + q * new Vector3(0, 0, 0.055f), new Vector3(1.085f, 0.72f, 0.05f), q); // behind the glass, so it never catches a pointer meant for the screen
            Screen(m, mode, c + q * new Vector3(0, -0.012f, 0.006f), q * Vector3.right * 0.505f, q * Vector3.up * 0.3f, first);
            if (mode == 3) NameHeads(j, c + q * new Vector3(0, -0.012f, 0.0035f), q, 1.01f, 0.6f, first);
            if (mode == 1)
            {
                StatusLine(j, c + q * new Vector3(0, -0.012f, 0.0035f), q, 1.01f, 0.6f);
                var live = new GameObject("Stage View"); live.transform.SetParent(j.root, false); // the lights draw themselves here, see StageMap
                live.transform.localPosition = c + q * new Vector3(0, -0.012f, 0.0041f); live.transform.localRotation = q;
                j.console.stageScreen = live.transform;
                SwapButton(j, c + q * new Vector3(0, -0.012f, 0.003f), q, 1.01f, 0.6f);
            }
            Strip(m, phase, new[] { c + q * new Vector3(-0.53f, 0.338f, 0.0135f), c + q * new Vector3(0.53f, 0.338f, 0.0135f) }, q * Vector3.back, 0.012f);
            m.tag = Vector4.zero;
            j.labels.Add(title, c + q * new Vector3(-0.405f, 0.313f, 0.012f), q, 0.2f, 0.024f, new Color(0.75f, 0.82f, 0.95f), TMPro.TextAlignmentOptions.Left);
            // hinge arm
            m.finish = F.Dark; m.RoundBox(new Vector3(c.x, 1.36f, c.z + (c.z > 0.55f ? 0.09f : 0.11f)), new Vector3(0.16f, 0.32f, 0.05f), 0.012f);
        }
    }
}
