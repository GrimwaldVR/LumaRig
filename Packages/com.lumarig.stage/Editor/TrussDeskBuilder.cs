using System.Collections.Generic;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;

namespace LumaRig.EditorTools
{
    /// <summary>The truss console: a unit of its own, built from the same parts as the lighting desk.</summary>
    public static partial class ConsoleBuilder
    {
        /// <summary>
        /// Moving trusses from left to right, as the operator sees them. Where they hang behind each other they form rows, the nearest first:
        /// every row gets a view of its own on the screen. rows: the row of each truss.
        /// </summary>
        static List<LumaMover> Trusses(LumaTrussDesk desk, out int[] rows)
        {
            var list = new List<LumaMover>(Object.FindObjectsOfType<LumaMover>()); Vector3 right = desk.transform.right;
            list.Sort((a, b) => Vector3.Dot(a.transform.position, right).CompareTo(Vector3.Dot(b.transform.position, right)));
            if (list.Count > LumaTrussDesk.Most)
            {
                Debug.LogWarning("[LumaRig] The truss console moves up to " + LumaTrussDesk.Most + " trusses. The other " + (list.Count - LumaTrussDesk.Most) + " keep moving by themselves.");
                list.RemoveRange(LumaTrussDesk.Most, list.Count - LumaTrussDesk.Most);
            }
            var far = new List<LumaMover>(list); Vector3 ahead = desk.transform.forward;
            System.Func<LumaMover, int> depth = m => Mathf.RoundToInt(Vector3.Dot(m.transform.position, ahead) * 10); // to 10 cm, so a pair stays a pair
            far.Sort((a, b) => depth(a) != depth(b) ? depth(a).CompareTo(depth(b)) : list.IndexOf(a).CompareTo(list.IndexOf(b)));
            var lines = new List<List<LumaMover>>();
            foreach (var m in far)
            {
                bool free = lines.Count > 0; if (free) foreach (var other in lines[lines.Count - 1]) if (Covers(m, other, right)) free = false;
                if (!free) lines.Add(new List<LumaMover>());
                lines[lines.Count - 1].Add(m);
            }
            var sorted = new List<LumaMover>(); var numbers = new List<int>();
            for (int i = 0; i < lines.Count; i++) { lines[i].Sort((a, b) => list.IndexOf(a).CompareTo(list.IndexOf(b))); foreach (var m in lines[i]) { sorted.Add(m); numbers.Add(i); } }
            rows = numbers.ToArray();
            return sorted;
        }
        /// <summary>True when two trusses would be drawn on top of each other in the same view.</summary>
        static bool Covers(LumaMover a, LumaMover b, Vector3 right)
        {
            Vector3 p = a.transform.position, q = b.transform.position;
            return Mathf.Abs(Vector3.Dot(p - q, right)) < (Half(a) + Half(b)) * 0.85f && p.y - a.down - 0.4f < q.y + b.up && q.y - b.down - 0.4f < p.y + a.up;
        }
        static float Half(LumaMover m) { var t = m.GetComponent<LumaTruss>(); return t != null ? t.width / 2 * Mathf.Abs(t.transform.lossyScale.x) : m.half; }

        /// <summary>True while the console knows every moving truss of the scene, in the right order.</summary>
        public static bool Connected(LumaTrussDesk desk)
        {
            var all = Object.FindObjectsOfType<LumaMover>(); int want = Mathf.Min(all.Length, LumaTrussDesk.Most);
            if (desk.trusses == null || desk.trusses.Length != want) return false;
            foreach (var t in desk.trusses) if (t == null) return false;
            if (Application.isPlaying || want == 0) return true;
            int[] rows; var right = Trusses(desk, out rows); bool flat = rows[want - 1] == 0;
            if (!flat && (desk.rows == null || desk.rows.Length != want) || flat && desk.rows != null && desk.rows.Length == want && desk.rows[want - 1] != 0) return false;
            for (int i = 0; i < want; i++)
            {
                if (!flat && desk.rows[i] != rows[i]) return false;
                if (desk.trusses[i] != right[i] && (desk.trusses[i].transform.position - right[i].transform.position).sqrMagnitude > 0.0001f) return false;
            }
            return true;
        }

        /// <summary>Creates or replaces the console and connects it to every truss on cables.</summary>
        public static void Build(LumaTrussDesk desk)
        {
            for (int i = desk.transform.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(desk.transform.GetChild(i).gameObject);
            Undo.RecordObject(desk, "Truss console");
            int[] rows; desk.trusses = Trusses(desk, out rows).ToArray(); desk.rows = rows;
            foreach (var t in desk.trusses) MoverSetup.Describe(t);

            var root = new GameObject("Console"); root.transform.SetParent(desk.transform, false);
            const float half = 0.79f;
            var j = new Job { truss = desk, root = root.transform, keys = 400 }; // numbers no other key has
            j.labels = new Labels(root.transform);
            Body(j, half, true, true);
            Branding(j, half, true, true);
            var m = j.m; m.tag = Vector4.zero; m.finish = new Finish(0.09f, 0.095f, 0.11f, 1, 0.35f);
            m.Box(j.At(0.165f, 0.235f, 0.001f), new Vector3(0.006f, 0.004f, 0.42f), j.tilt);

            // shapes: what a show needs most, so they are the biggest and the nearest
            const float a = -0.74f, b = 0.14f; float w = (b - a) / 3;
            Heading(j, a, 0.336f, "SHAPES (all trusses)", 0.6f);
            string[] names = { "LOW", "STAIRS", "WAVE", "HIGH", "V", "ROOF" }; int[] numbers = { 5, 4, 2, 0, 1, 3 };
            for (int i = 0; i < 6; i++) Key(j, a + w * (i % 3 + 0.5f), i < 3 ? 0.105f : 0.244f, w - 0.012f, 0.125f, names[i], 24, numbers[i], Cyan);
            Key(j, a + w * 0.75f, 0.43f, w * 1.5f - 0.012f, 0.115f, "AUTO", 24, 6, Green, null, "Auto: one shape after the other");
            Key(j, a + w * 2.25f, 0.43f, w * 1.5f - 0.012f, 0.115f, "STOP", 26, 0, Red, null, "Stop: everything stays where it is");

            // faders
            float[] at = { 0.245f, 0.395f, 0.545f, 0.69f }; string[] faders = { "Height", "Lean", "Tilt", "Speed" }; Color[] tones = { Amber, Cyan, Violet, White };
            for (int i = 0; i < 4; i++) { Fader(j, at[i], 30 + i, faders[i], tones[i]); Heading(j, at[i] - 0.05f, 0.455f, faders[i].ToUpper(), 0.12f); }

            // which truss they move
            int count = Mathf.Max(desk.trusses.Length, 1); const float right = 0.74f, all = 0.24f; float each = Mathf.Min((right - a - all) / count, 0.33f);
            Heading(j, a, 0.698f, "FADERS MOVE", 0.4f);
            Key(j, a + all / 2, 0.61f, all - 0.012f, 0.115f, "ALL", 25, -1, Amber, null, "Faders move all trusses");
            for (int i = 0; i < desk.trusses.Length; i++) Key(j, a + all + each * (i + 0.5f), 0.61f, each - 0.012f, 0.115f, (i + 1).ToString(), 25, i, Amber, null, "Faders move truss " + (i + 1));

            // presets of the player
            float slot = (right - a - all) / LumaTrussDesk.PresetSlots;
            Heading(j, a, 0.887f, "MY PRESETS (SAVE, then a number)", 0.6f);
            Key(j, a + all / 2, 0.802f, all - 0.012f, 0.11f, "SAVE", 27, 0, Red, null, "Save these positions: press, then a number");
            for (int i = 0; i < LumaTrussDesk.PresetSlots; i++) Key(j, a + all + slot * (i + 0.5f), 0.802f, slot - 0.012f, 0.11f, (i + 1).ToString(), 28, i, Green, null, "Preset " + (i + 1));

            Vector3 c = new Vector3(0, 1.68f, 0.52f); var q = Quaternion.Euler(9, 0, 0);
            Monitor(j, c, q, 7, "TRUSSES", 0, 0);
            var sheet = Sheet(j, "Status", c + q * new Vector3(0, -0.012f, 0.0035f), q, 1.01f, 0.6f);
            desk.statusText = Write(Area(sheet, "On now", -0.25f, -0.265f, 0.46f, 0.046f), "", 52, new Color(1, 0.62f, 0.12f), FontStyle.Bold);
            desk.detailText = Write(Area(sheet, "Faders", 0.25f, -0.265f, 0.44f, 0.034f), "", 34, new Color(0.62f, 0.75f, 0.88f));

            string variant = " " + desk.trusses.Length;
            var view = new GameObject("Console Model"); view.transform.SetParent(root.transform, false);
            view.AddComponent<MeshFilter>().sharedMesh = LumaAssets.Mesh("Truss Console" + variant, () => j.m.ToMesh("Truss Console" + variant, new Bounds(new Vector3(0, 1, 0), new Vector3(2, 2.6f, 2))), true);
            view.AddComponent<MeshRenderer>().sharedMaterial = LumaAssets.Console;
            j.labels.Bake("Truss Console Labels" + variant);
            Solid(j, Block, new Vector3(half * 2, 0.9f, 0.45f), Quaternion.identity);
            Undo.RegisterCreatedObjectUndo(root, "Truss console");
            UdonSharpEditorUtility.CopyProxyToUdon(desk); EditorUtility.SetDirty(desk);
        }
    }
}
