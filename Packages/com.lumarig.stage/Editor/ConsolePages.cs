using UnityEngine;
using F = LumaRig.EditorTools.Finish;

namespace LumaRig.EditorTools
{
    /// <summary>
    /// The touch screen of the new desk: one glass with tabs, and a page of keys and sliders for each. Every page is an object of its
    /// own, and only the open one is active, so nobody can hit a key they do not see. Which page is open is up to each player.
    /// </summary>
    public static partial class ConsoleBuilder
    {
        static readonly string[] PageNames = { "Color", "Lasers", "Move", "Pixels", "Sound", "Presets" };
        static readonly Color[] PageTones = { new Color(1, 0.3f, 0.65f), Green, Cyan, Violet, Amber, Amber };
        const float PageLeft = -0.09f, PageRight = 0.9f;

        static void TouchScreen(Job desk, string variant)
        {
            // the glass, with a metal rim
            var m = desk.m; const float u = (PageLeft + PageRight) / 2, v = 0.4875f, w = (PageRight - PageLeft) / 2 + 0.022f, h = 0.448f;
            Vector3 up = desk.tilt * Vector3.forward;
            m.tag = Vector4.zero; m.finish = new F(0.5f, 0.52f, 0.56f, 1, 0.28f);
            m.RoundBox(desk.At(u, v, 0), new Vector3(w * 2 + 0.018f, 0.009f, h * 2 + 0.018f), 0.003f, desk.tilt);
            m.finish = new F(0.006f, 0.007f, 0.01f, 0, 0.07f); m.RoundBox(desk.At(u, v, 0.0015f), new Vector3(w * 2, 0.009f, h * 2), 0.002f, desk.tilt);
            Strip(m, 0.3f, new[] { desk.At(PageLeft, 0.829f, 0.0066f), desk.At(PageRight, 0.829f, 0.0066f) }, desk.tilt * Vector3.up, 0.004f);
            m.tag = Vector4.zero;

            desk.glass = true;
            float tab = (PageRight - PageLeft) / PageNames.Length;
            for (int i = 0; i < PageNames.Length; i++) Key(desk, PageLeft + tab * (i + 0.5f), 0.883f, tab - 0.012f, 0.084f, PageNames[i], 30, i, PageTones[i], null, "Page: " + PageNames[i]);
            desk.glass = false;

            var c = desk.console; c.pages = new GameObject[PageNames.Length];
            for (int i = 0; i < PageNames.Length; i++)
            {
                var g = new GameObject("Page " + PageNames[i]); g.transform.SetParent(desk.root, false); c.pages[i] = g;
                var j = new Job { console = c, root = g.transform, keys = desk.keys, glass = true }; j.labels = new Labels(g.transform);
                if (i == 0) ColourPage(j); else if (i == 1) LaserPage(j); else if (i == 2) MovePage(j); else if (i == 3) PixelPage(j); else if (i == 4) SoundPage(j); else PresetPage(j);
                desk.keys = j.keys;
                var view = new GameObject("Keys"); view.transform.SetParent(g.transform, false);
                string name = "Console Page " + PageNames[i] + variant;
                view.AddComponent<MeshFilter>().sharedMesh = LumaAssets.Mesh(name, () => j.m.ToMesh(name, new Bounds(new Vector3(0.4f, 1.05f, 0), new Vector3(1.6f, 0.8f, 1.4f))), true);
                view.AddComponent<MeshRenderer>().sharedMaterial = LumaAssets.Console;
                j.labels.Bake("Console Page Labels " + PageNames[i] + variant);
                g.SetActive(i == 0);
            }

            // what has to be there at once, whatever page is open
            string[] names = { "BLACKOUT", "ALL OFF", "STROBE", "FLASH", "ALL GROUPS", "MULTI", "Clear", "Less strobe (me)" }; int[] actions = { 8, 36, 9, 34, 1, 35, 13, 11 }; float[] values = { 0, 0, 8, 0, -1, 0, 0, 0 };
            Color[] tones = { Red, Red, White, White, Amber, Amber, Amber, Green };
            string[] hints = { null, "All groups off. Again: back as they were", null, "Hold: full light", null, "Select several groups", null, null };
            for (int i = 0; i < 8; i++) Key(desk, 0.985f + 0.1575f * (i % 4 + 0.5f), i < 4 ? 0.83f : 0.625f, 0.143f, 0.178f, names[i], actions[i], values[i], tones[i], null, hints[i]);
        }

        /// <summary>Keys in a grid between the edges of the page. top: middle of the first row.</summary>
        static float Grid(Job j, float top, float h, int columns, string heading, int action, string[] names, float[] values, Color color, Color[] colors = null)
        {
            Heading(j, PageLeft, top + h / 2 + 0.018f, heading, 0.7f, 0.028f);
            float w = (PageRight - PageLeft) / columns;
            for (int i = 0; i < names.Length; i++) Key(j, PageLeft + w * (i % columns + 0.5f), top - i / columns * (h + 0.012f), w - 0.012f, h, names[i], action, values[i], colors == null ? color : colors[i]);
            return top - (names.Length - 1) / columns * (h + 0.012f) - h / 2; // lower edge
        }
        static float[] Count(int n, int first = 0) { var a = new float[n]; for (int i = 0; i < n; i++) a[i] = first + i; return a; }

        static void ColourPage(Job j)
        {
            Grid(j, 0.735f, 0.078f, 4, "WHICH PART", 31, new[] { "Beam", "Second color", "Rings", "Flash panels" }, Count(4), PageTones[0]);
            Slider(j, PageLeft + 0.03f, PageRight - 0.21f, 0.624f, 140, "BRIGHTNESS OF THIS PART", PageTones[0], false);
            Key(j, PageRight - 0.08f, 0.63f, 0.148f, 0.07f, "Own", 33, 0, Amber, null, "Own brightness");
            var p = j.console.palette; int n = p.Length + 4; var names = new string[n]; var values = new float[n]; var tones = new Color[n];
            names[0] = "Own"; values[0] = -1; tones[0] = new Color(0.45f, 0.47f, 0.5f);
            for (int i = 0; i < p.Length; i++) { names[i + 1] = ""; values[i + 1] = i; tones[i + 1] = p[i]; }
            string[] more = { "Video", "Rainbow", "Music" }; Color[] with = { Cyan, Violet, new Color(1, 0.3f, 0.65f) };
            for (int i = 0; i < 3; i++) { names[p.Length + 1 + i] = more[i]; values[p.Length + 1 + i] = 101 + i; tones[p.Length + 1 + i] = with[i]; }
            float low = Grid(j, 0.52f, 0.072f, Mathf.CeilToInt(n / 2f), "COLOR", 3, names, values, Cyan, tones);
            Heading(j, PageLeft, low - 0.024f, "PICK ANY COLOR", 0.5f, 0.028f);
            float top = low - 0.044f; ColourSheet(j, (PageLeft + PageRight) / 2, (top + 0.062f) / 2, PageRight - PageLeft, top - 0.062f);
        }

        static void LaserPage(Job j)
        {
            Grid(j, 0.715f, 0.108f, 5, "LASER PATTERN", 29, new[] { "Own", "Fan", "Tunnel", "Wave", "Cross", "Burst", "Web", "Sheet", "All" }, Count(9), Green);
            Slider(j, PageLeft + 0.03f, PageRight - 0.03f, 0.44f, 130, "NUMBER OF BEAMS", Green);
            Slider(j, PageLeft + 0.03f, PageRight - 0.03f, 0.29f, 131, "WIDTH", Green);
            Slider(j, PageLeft + 0.03f, PageRight - 0.03f, 0.14f, 132, "SPEED OF THE PATTERN", Green);
        }

        static void MovePage(Job j)
        {
            Grid(j, 0.72f, 0.1f, 4, "MOVEMENT", 4, new[] { "Own", "Still", "Sweep", "Nod", "Circle", "Eight", "Ballyhoo", "Snap", "Spin", "Bounce", "Follow" }, new float[] { -1, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 }, Cyan);
            Slider(j, PageLeft + 0.03f, PageRight - 0.03f, 0.31f, 10, "SPEED", Cyan, false);
            Slider(j, PageLeft + 0.03f, PageRight - 0.03f, 0.15f, 133, "SIZE OF THE MOVEMENT", Cyan);
        }

        static void PixelPage(Job j)
        {
            Grid(j, 0.715f, 0.108f, 4, "PIXEL EFFECT", 5, new[] { "Own", "Chase", "Wave", "Sparkle", "Center", "Meter", "Ripple" }, Count(7), Violet);
            Slider(j, PageLeft + 0.03f, PageRight - 0.03f, 0.44f, 134, "SPEED OF THE EFFECT", Violet);
            Slider(j, PageLeft + 0.03f, PageRight - 0.03f, 0.29f, 131, "WIDTH OF THE BEAMS", Violet);
            Slider(j, PageLeft + 0.03f, PageRight - 0.03f, 0.14f, 135, "STROBE OF THIS GROUP", Red, false);
        }

        static void SoundPage(Job j)
        {
            Grid(j, 0.7f, 0.15f, 5, "LISTENS TO", 32, new[] { "Own", "Bass", "Low mids", "High mids", "Treble" }, Count(5), Amber);
            Slider(j, PageLeft + 0.03f, PageRight - 0.03f, 0.44f, 136, "HOW STRONGLY IT REACTS", Amber);
            Slider(j, PageLeft + 0.03f, PageRight - 0.03f, 0.26f, 137, "RUNS FROM LIGHT TO LIGHT", Amber, false);
        }

        static void PresetPage(Job j)
        {
            float low = Grid(j, 0.715f, 0.108f, 4, "CUES (press again to turn off)", 6, j.console.cueNames, Count(j.console.cueNames.Length), Amber);
            // auto cue takes the free place after the last cue, or a row of its own
            int n = j.console.cueNames.Length; float w = (PageRight - PageLeft) / 4, v = 0.715f - n / 4 * 0.12f;
            Key(j, PageLeft + w * (n % 4 + 0.5f), v, w - 0.012f, 0.108f, "AUTO CUE", 7, 12, Green); low = Mathf.Min(low, v - 0.054f);
            const float save = 0.24f; float slot = (PageRight - PageLeft - save) / LumaConsole.PresetSlots, at = low - 0.115f;
            Heading(j, PageLeft, at + 0.072f, "MY PRESETS (SAVE, then a number)", 0.7f, 0.028f);
            Key(j, PageLeft + save / 2, at, save - 0.012f, 0.108f, "SAVE", 22, 0, Red, null, "Save this look: press, then a number");
            for (int i = 0; i < LumaConsole.PresetSlots; i++) Key(j, PageLeft + save + slot * (i + 0.5f), at, slot - 0.012f, 0.108f, (i + 1).ToString(), 23, i, Green, null, "Preset " + (i + 1));
            at -= 0.17f;
            Heading(j, PageLeft, at + 0.068f, "FOLLOWER LIGHTS", 0.5f, 0.028f);
            PersonField(j, PageLeft + 0.33f, at, 0.65f, 0.1f); Key(j, PageRight - 0.155f, at, 0.298f, 0.1f, "FOLLOW", 10, 0, Violet);
        }

        /// <summary>Slider that lies across the page. The mark in the middle is where everything is as the fixtures are set.</summary>
        static void Slider(Job j, float u0, float u1, float v, int index, string label, Color color, bool middle = true)
        {
            var m = j.m; float travel = u1 - u0; Vector3 along = Vector3.right, up = j.tilt * Vector3.forward;
            Heading(j, u0 - 0.03f, v + 0.053f, middle ? label + "  (middle = own)" : label, 0.8f, 0.028f);
            m.tag = Vector4.zero; m.finish = new F(0.1f, 0.105f, 0.12f, 0, 0.3f); m.RoundBox(j.At(u0 + travel / 2, v, 0.0065f), new Vector3(travel + 0.05f, 0.003f, 0.02f), 0.001f, j.tilt);
            if (middle) { m.tag = new Vector4(6, 0, 1, 0); m.finish = new F(0.35f, 0.38f, 0.45f, 0, 0.4f); m.Box(j.At(u0 + travel / 2, v, 0.0072f), new Vector3(0.004f, 0.003f, 0.05f), j.tilt); }
            Vector3 a = j.At(u0, v, 0.0084f), side = up * 0.006f;
            m.tag = new Vector4(7, index, 0, 0); m.finish = F.Seam; m.local = p => new Vector2(0, Vector3.Dot(p - a, along) / travel);
            m.Quad(a + side, a + side + along * travel, a - side + along * travel, a - side);
            m.local = null;
            m.travel = along * travel; m.tag = new Vector4(6, index, 0, 0); m.finish = new F(0.34f, 0.35f, 0.38f, 0, 0.32f);
            m.RoundBox(j.At(u0, v, 0.012f), new Vector3(0.05f, 0.014f, 0.064f), 0.005f, j.tilt);
            m.tag = new Vector4(6, index, 1, 0); m.finish = new F(color.r, color.g, color.b, 0, 0.3f); m.Box(j.At(u0, v, 0.0194f), new Vector3(0.006f, 0.002f, 0.054f), j.tilt);
            m.travel = Vector3.zero; m.tag = Vector4.zero;
            Grab(j, j.At(u0, v, 0.014f), Quaternion.LookRotation(j.tilt * Vector3.down, along), index, label, travel, 0.075f, 0.03f);
        }
    }
}
