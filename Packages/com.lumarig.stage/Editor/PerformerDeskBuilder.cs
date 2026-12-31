using UdonSharpEditor;
using UnityEditor;
using UnityEngine;

namespace LumaRig.EditorTools
{
    /// <summary>The performer console for backstage or the green room, built from the same parts as the lighting desk.</summary>
    public static partial class ConsoleBuilder
    {
        /// <summary>Groups of the desk that hold follow spots. The spot keys of the performer console work on these.</summary>
        static bool[] SpotGroups()
        {
            var list = new bool[16];
            foreach (var f in Object.FindObjectsOfType<LumaFixture>()) if (!f.decoration && f.motion == LumaMotion.FollowTarget && f.group >= 0 && f.group < 16) list[f.group] = true;
            return list;
        }

        /// <summary>True while the desk and the performer console know each other and all follow spots.</summary>
        public static bool Connected(LumaPerformerDesk desk)
        {
            var c = Object.FindObjectOfType<LumaConsole>();
            if (c == null || desk.console != c || c.performerDesk != desk || c.callText == null || c.spotGroups == null || c.spotGroups.Length != 16) return false;
            var want = SpotGroups();
            for (int i = 0; i < 16; i++) if (want[i] != c.spotGroups[i]) return false;
            return true;
        }

        /// <summary>Creates or replaces the console and connects it to the lighting desk.</summary>
        public static void Build(LumaPerformerDesk desk)
        {
            for (int i = desk.transform.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(desk.transform.GetChild(i).gameObject);
            Undo.RecordObject(desk, "Performer console");
            desk.console = Object.FindObjectOfType<LumaConsole>();
            if (desk.console != null)
            {
                Undo.RecordObject(desk.console, "Performer console");
                desk.console.performerDesk = desk; desk.console.spotGroups = SpotGroups();
                if (desk.console.callText == null) Build(desk.console); // it gets a call sign
                UdonSharpEditorUtility.CopyProxyToUdon(desk.console); EditorUtility.SetDirty(desk.console);
            }

            var root = new GameObject("Console"); root.transform.SetParent(desk.transform, false);
            const float half = 0.79f;
            var j = new Job { backstage = desk, root = root.transform, keys = 500 }; // numbers no other key has
            j.labels = new Labels(root.transform);
            Body(j, half, true, true);
            Branding(j, half, true, true);
            var m = j.m; m.tag = Vector4.zero; m.finish = new Finish(0.09f, 0.095f, 0.11f, 1, 0.35f);
            const float a = -0.74f, b = 0.74f, split = 0.3f;

            // nearest: signals to the operator
            Heading(j, a, 0.183f, "TELL THE LIGHTING DESK (press again to take it back)", 0.9f);
            int n = Mathf.Clamp(desk.signals.Length, 0, 4); float w = (b - a) / Mathf.Max(n, 1);
            for (int i = 0; i < n; i++) Key(j, a + w * (i + 0.5f), 0.1f, w - 0.012f, 0.125f, desk.signals[i], 40, i, i < desk.signalColors.Length ? desk.signalColors[i] : White, null, "Tell the lighting desk: " + desk.signals[i]);
            m.tag = Vector4.zero; m.finish = new Finish(0.09f, 0.095f, 0.11f, 1, 0.35f);
            m.Box(j.At(0, 0.222f, 0.001f), new Vector3(b - a, 0.004f, 0.006f), j.tilt);

            // my spot
            w = (split - a) / 3;
            Heading(j, a, 0.875f, "MY SPOT", 0.6f);
            string[] names = { "FOLLOW ME", "ONLY ME", "NO SPOT" }, hints = { "The spots follow me on stage, shared with the others", "All follower lights on me, for a solo", "No spot follows me" };
            for (int i = 0; i < 3; i++) Key(j, a + w * (i + 0.5f), 0.785f, w - 0.012f, 0.135f, names[i], 38, i, i == 0 ? Green : i == 1 ? Amber : Red, null, hints[i]);

            // color of the spots
            Heading(j, a, 0.668f, "COLOR OF THE SPOTS (everyone sees it)", 0.7f);
            var palette = desk.console != null ? desk.console.palette : new Color[0]; int colors = Mathf.Min(palette.Length, 9), across = 5; w = (split - a) / across;
            for (int i = 0; i <= colors; i++)
                Key(j, a + w * (i % across + 0.5f), 0.585f - i / across * 0.122f, w - 0.012f, 0.11f, i == 0 ? "Own" : "", 39, i - 1, i == 0 ? White : palette[i - 1], null, i == 0 ? "Spots in their own color" : "Color of the spots");

            // for this player alone
            Heading(j, a, 0.352f, "ONLY FOR YOU", 0.3f);
            Key(j, a + 0.17f, 0.285f, 0.328f, 0.085f, "Less strobe", 11, 0, Violet, null, "Strobes become soft pulses, only for you");

            m.tag = Vector4.zero; m.finish = new Finish(0.09f, 0.095f, 0.11f, 1, 0.35f);
            m.Box(j.At(split + 0.022f, 0.56f, 0.001f), new Vector3(0.006f, 0.004f, 0.62f), j.tilt);
            const float low = 0.36f;
            Fader(j, 0.44f, 41, "Brightness of the spots", Amber, low); Fader(j, 0.64f, 40, "Less glare, only for you", Cyan, low);
            Heading(j, 0.36f, 0.76f, "SPOTS", 0.17f); Heading(j, 0.555f, 0.76f, "LESS GLARE", 0.2f);
            Heading(j, 0.36f, 0.725f, "everyone", 0.17f, 0.024f); Heading(j, 0.555f, 0.725f, "only you", 0.2f, 0.024f);

            Vector3 c = new Vector3(0, 1.68f, 0.52f); var q = Quaternion.Euler(9, 0, 0);
            Monitor(j, c, q, 8, "PERFORMERS", 0, 0);
            var sheet = Sheet(j, "Status", c + q * new Vector3(0, -0.012f, 0.0035f), q, 1.01f, 0.6f);
            desk.youText = Write(Area(sheet, "You", 0, 0.165f, 0.92f, 0.12f), "The spots follow you on stage", 72, new Color(1, 0.62f, 0.12f), FontStyle.Bold);
            desk.clockText = Write(Area(sheet, "Time", 0.36f, 0.262f, 0.24f, 0.05f), "", 42, new Color(0.45f, 0.85f, 1), FontStyle.Bold);
            desk.stageText = Write(Area(sheet, "On stage", 0, 0.045f, 0.92f, 0.08f), "On stage: nobody", 50, new Color(0.85f, 0.7f, 1));
            desk.lightText = Write(Area(sheet, "Cue", 0, -0.065f, 0.92f, 0.07f), "Cue: none", 46, new Color(0.55f, 0.85f, 1));
            desk.signalText = Write(Area(sheet, "Signal", 0, -0.215f, 0.92f, 0.07f), "No signal sent", 46, new Color(0.45f, 1, 0.6f));

            // other signals or colors make other keys, so they need a model of their own
            uint mark = 2166136261;
            foreach (char ch in string.Join("|", desk.signals) + "|" + string.Join("|", System.Array.ConvertAll(desk.signalColors, x => x.ToString())) + "|" + string.Join("|", System.Array.ConvertAll(palette, x => x.ToString()))) mark = unchecked((mark ^ ch) * 16777619);
            string variant = " " + mark.ToString("x8");
            var view = new GameObject("Console Model"); view.transform.SetParent(root.transform, false);
            view.AddComponent<MeshFilter>().sharedMesh = LumaAssets.Mesh("Performer Console" + variant, () => j.m.ToMesh("Performer Console" + variant, new Bounds(new Vector3(0, 1, 0), new Vector3(2, 2.6f, 2))), true);
            view.AddComponent<MeshRenderer>().sharedMaterial = LumaAssets.Console;
            j.labels.Bake("Performer Console Labels" + variant);
            Solid(j, Block, new Vector3(half * 2, 0.9f, 0.45f), Quaternion.identity);
            Undo.RegisterCreatedObjectUndo(root, "Performer console");
            UdonSharpEditorUtility.CopyProxyToUdon(desk); EditorUtility.SetDirty(desk);
        }
    }
}
