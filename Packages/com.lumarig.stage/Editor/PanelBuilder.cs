using UdonSharpEditor;
using UnityEditor;
using UnityEngine;
using F = LumaRig.EditorTools.Finish;

namespace LumaRig.EditorTools
{
    /// <summary>The personal settings panel: a standing board with faders and keys, made from the same parts as the desk.</summary>
    public static partial class ConsoleBuilder
    {
        public const float PanelDepth = 0.76f, PanelHalf = 0.68f;

        public static void Build(LumaPanel panel)
        {
            for (int i = panel.transform.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(panel.transform.GetChild(i).gameObject);
            var root = new GameObject("Board");
            root.transform.SetParent(panel.transform, false);
            // key numbers from 200, so they never match a key on the desk
            var j = new Job { panel = panel, root = root.transform, keys = 200, origin = new Vector3(0, 0.84f, -0.12f), tilt = Quaternion.Euler(-66, 0, 0) };
            j.labels = new Labels(root.transform);
            var m = j.m; Vector3 up = j.tilt * Vector3.forward;
            F shell = new F(0.05f, 0.052f, 0.058f, 0, 0.4f), deck = new F(0.022f, 0.023f, 0.027f, 0, 0.55f), edge = new F(0.5f, 0.52f, 0.56f, 1, 0.28f);

            // board, metal rim, post and foot
            m.tag = Vector4.zero;
            m.finish = deck; m.RoundBox(j.At(0, PanelDepth / 2, -0.02f), new Vector3(PanelHalf * 2, 0.04f, PanelDepth), 0.01f, j.tilt);
            m.finish = shell; m.RoundBox(j.At(0, PanelDepth / 2, -0.045f), new Vector3(PanelHalf * 2 + 0.05f, 0.05f, PanelDepth + 0.05f), 0.02f, j.tilt);
            m.finish = edge; foreach (int s in new[] { -1, 1 }) m.RoundBox(j.At(s * (PanelHalf + 0.012f), PanelDepth / 2, -0.015f), new Vector3(0.008f, 0.026f, PanelDepth * 0.94f), 0.003f, j.tilt);
            m.finish = shell; m.Plate(new Vector3(0, 0, 0.1f), Vector3.forward, Vector3.up, 0.26f, 0.02f, new Vector2(-0.12f, 0.03f), new Vector2(0.14f, 0.03f), new Vector2(0.1f, 1.2f), new Vector2(-0.02f, 1.2f), new Vector2(-0.14f, 0.85f));
            m.finish = edge; m.RoundBox(new Vector3(0, 0.018f, 0.08f), new Vector3(0.72f, 0.036f, 0.56f), 0.012f);
            Strip(m, 0, new[] { j.At(-PanelHalf, PanelDepth + 0.012f, 0.0012f), j.At(PanelHalf, PanelDepth + 0.012f, 0.0012f) }, j.tilt * Vector3.up, 0.012f);
            m.tag = Vector4.zero;

            Heading(j, -0.64f, 0.712f, "MY LIGHT SETTINGS", 0.5f, 0.042f);
            j.labels.Add("Only you see these changes", j.At(0.44f, 0.71f, 0.004f), Quaternion.LookRotation(-(j.tilt * Vector3.up), up), 0.4f, 0.03f, new Color(0.6f, 0.75f, 0.9f), TMPro.TextAlignmentOptions.Left);

            const float step = 0.185f, left = -step * 3 - 0.015f, low = 0.12f;
            string[] names = { "All lights", "Beams", "On surfaces", "Lasers", "Mirror ball", "Fixtures", "Bloom" };
            Color[] tones = { White, Cyan, Cyan, Green, Violet, Amber, new Color(1, 0.3f, 0.6f) };
            for (int i = 0; i < 7; i++)
            {
                float u = left + step * i;
                Fader(j, u, 20 + i, names[i], tones[i], low);
                j.labels.Add(names[i], j.At(u + 0.008f, 0.042f, 0.004f), Quaternion.LookRotation(-(j.tilt * Vector3.up), up), step * 0.88f, 0.034f, Color.white);
            }

            Heading(j, -0.645f, 0.654f, "QUALITY");
            string[] grades = { "Low", "Medium", "High", "Ultra" }; float[] from = { -0.645f, -0.507f, -0.359f, -0.221f, -0.035f };
            for (int i = 0; i < 4; i++) Key(j, (from[i] + from[i + 1]) / 2, 0.585f, from[i + 1] - from[i] - 0.012f, 0.1f, grades[i], 14, i, i == 3 ? Red : Cyan, i == 3 ? "Ultra: EXTREMELY HEAVY, for recording only" : null);
            j.labels.Add("Ultra is extremely heavy! Only for recording", j.At(-0.24f, 0.51f, 0.004f), Quaternion.LookRotation(-(j.tilt * Vector3.up), up), 0.4f, 0.028f, new Color(1, 0.3f, 0.25f), TMPro.TextAlignmentOptions.Right);
            Heading(j, 0.035f, 0.654f, "OPTIONS");
            string[] options = { "Less strobe", "Less glare", "Haze detail", "In mirrors", "Reset" }; int[] actions = { 11, 37, 16, 15, 17 }; Color[] lights = { Green, Green, Green, Green, Amber };
            for (int i = 0; i < 5; i++) { float w = 0.61f / 5; Key(j, 0.035f + w * (i + 0.5f), 0.585f, w - 0.01f, 0.1f, options[i], actions[i], 0, lights[i], null, i == 1 ? "Softens lights that shine into your eyes" : null); }

            var view = new GameObject("Board Model");
            view.transform.SetParent(root.transform, false);
            view.AddComponent<MeshFilter>().sharedMesh = LumaAssets.Mesh("Settings Panel", () => j.m.ToMesh("Settings Panel", new Bounds(new Vector3(0, 0.8f, 0.1f), new Vector3(1.6f, 1.8f, 1))), true);
            view.AddComponent<MeshRenderer>().sharedMaterial = LumaAssets.Console;
            j.labels.Bake("Panel Labels");
            Solid(j, j.At(0, PanelDepth / 2, -0.06f), new Vector3(PanelHalf * 2, 0.08f, PanelDepth), j.tilt);
            Solid(j, new Vector3(0, 0.45f, 0.1f), new Vector3(0.3f, 0.9f, 0.3f), Quaternion.identity);
            Undo.RegisterCreatedObjectUndo(root, "Settings panel");
            UdonSharpEditorUtility.CopyProxyToUdon(panel);
        }

        /// <summary>Keys on the name plates of a row of single lights: dimmer, brighter, color. One mesh for the row.</summary>
        /// <param name="plates">Middle of the keys on every plate, in the space of the row.</param>
        /// <param name="firstKey">Numbers from 1000 up, so they never match a key elsewhere.</param>
        public static void BuildBooths(Transform row, string name, System.Collections.Generic.IList<LumaFixture> lights, System.Collections.Generic.IList<Vector3> plates, Quaternion facing, Labels labels, int firstKey)
        {
            // the plate looks along -Z of facing; keys are built on a surface that looks up
            var j = new Job { root = row, labels = labels, keys = firstKey, tilt = facing * Quaternion.Euler(-90, 0, 0) };
            j.m.tag = Vector4.zero; var before = labels.space; labels.space = row;
            for (int i = 0; i < lights.Count; i++)
            {
                j.origin = plates[i];
                var g = new GameObject("Try " + lights[i].name); g.transform.SetParent(row, false); g.transform.localPosition = plates[i];
                j.booth = g.AddUdonSharpComponent<LumaBooth>(); j.booth.fixture = lights[i];
                UdonSharpEditorUtility.CopyProxyToUdon(j.booth);
                for (int k = 0; k < 3; k++) Key(j, (k - 1) * 0.466f, 0, 0.44f, 0.12f, Actions[19 + k], 19 + k, 0, k == 0 ? Amber : k == 1 ? White : Violet);
            }
            labels.space = before;
            var view = new GameObject("Keys");
            view.transform.SetParent(row, false);
            view.layer = 1; // does not block light, like the plates
            view.AddComponent<MeshFilter>().sharedMesh = LumaAssets.Mesh(name, () => j.m.ToMesh(name, null), true);
            view.AddComponent<MeshRenderer>().sharedMaterial = LumaAssets.Console;
        }
    }
}
