using System.Collections.Generic;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;

namespace LumaRig.EditorTools
{
    /// <summary>The truss console: a unit of its own, built from the same parts as the lighting desk.</summary>
    public static partial class ConsoleBuilder
    {
        /// <summary>What a console moves. Trusses are sorted by row, the nearest first, and from left to right. Trusses that hang behind each other are in different rows: every row gets a view of its own.</summary>
        class TrussPlan { public List<LumaMover> all = new List<LumaMover>(); public List<int> rows = new List<int>(), groups = new List<int>(); public LumaMover[] leads = new LumaMover[0]; public float[] order; }

        static TrussPlan Plan(LumaTrussDesk desk)
        {
            var plan = new TrussPlan(); var list = new List<LumaMover>(Object.FindObjectsOfType<LumaMover>()); Vector3 right = desk.transform.right, ahead = desk.transform.forward;
            list.Sort((a, b) => Vector3.Dot(a.transform.position, right).CompareTo(Vector3.Dot(b.transform.position, right)));
            var far = new List<LumaMover>(list);
            System.Func<LumaMover, int> depth = m => Mathf.RoundToInt(Vector3.Dot(m.transform.position, ahead) * 10); // to 10 cm, so a pair stays a pair
            far.Sort((a, b) => depth(a) != depth(b) ? depth(a).CompareTo(depth(b)) : list.IndexOf(a).CompareTo(list.IndexOf(b)));
            var lines = new List<List<LumaMover>>();
            foreach (var m in far)
            {
                bool free = lines.Count > 0; if (free) foreach (var other in lines[lines.Count - 1]) if (Covers(m, other, right)) free = false;
                if (!free && lines.Count < 16) lines.Add(new List<LumaMover>());
                lines[lines.Count - 1].Add(m);
            }
            for (int i = 0; i < lines.Count; i++) { lines[i].Sort((a, b) => list.IndexOf(a).CompareTo(list.IndexOf(b))); foreach (var m in lines[i]) { plan.all.Add(m); plan.rows.Add(i); } }

            // groups chosen in the Inspector first. The rest get a number each, or share the numbers that are left with their neighbors
            const int Most = LumaTrussDesk.Most; var taken = new bool[Most]; int without = 0;
            foreach (var m in plan.all) if (m.deskGroup > 0) taken[Mathf.Min(m.deskGroup, Most) - 1] = true; else without++;
            var left = new List<int>(); for (int g = 0; g < Most; g++) if (!taken[g]) left.Add(g); if (left.Count == 0) left.Add(Most - 1);
            int next = 0, last = -1;
            foreach (var m in plan.all)
            {
                int g = m.deskGroup > 0 ? Mathf.Min(m.deskGroup, Most) - 1 : left[without <= left.Count ? next++ : next++ * left.Count / without];
                plan.groups.Add(g); last = Mathf.Max(last, g);
            }

            // the truss the others of its group follow: not a mirrored one, and as close to the middle of the group as possible
            plan.leads = new LumaMover[last + 1]; plan.order = new float[last + 1]; int wings = 0, wing = 0;
            for (int g = 0; g <= last; g++)
            {
                float sum = 0; int n = 0; bool plain = false, mirrored = false; plan.order[g] = -1;
                for (int i = 0; i < plan.all.Count; i++) if (plan.groups[i] == g) if (plan.all[i].mirror) mirrored = true; else plain = true;
                System.Func<int, bool> may = i => plan.groups[i] == g && (!plain || !plan.all[i].mirror);
                for (int i = 0; i < plan.all.Count; i++) if (may(i)) { sum += plan.all[i].place; n++; }
                for (int i = 0; i < plan.all.Count; i++) if (may(i) && (plan.leads[g] == null || Mathf.Abs(plan.all[i].place - sum / n) < Mathf.Abs(plan.leads[g].place - sum / n) - 0.001f)) plan.leads[g] = plan.all[i];
                if (plain && mirrored) { wings++; plan.order[g] = 0; }
            }
            for (int g = 0; g <= last; g++) if (plan.order[g] >= 0) plan.order[g] = wings < 2 ? 0.5f : wing++ / (float)(wings - 1);
            return plan;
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
            if (desk.trusses == null) return false;
            if (desk.all != null) foreach (var t in desk.all) if (t == null) return false;
            if (Application.isPlaying) return true;
            var plan = Plan(desk); int n = plan.all.Count;
            if (desk.all == null || desk.groups == null || desk.rows == null || desk.all.Length != n || desk.groups.Length != n || desk.rows.Length != n || desk.trusses.Length != plan.leads.Length) return false;
            for (int i = 0; i < n; i++) if (desk.all[i] != plan.all[i] || desk.groups[i] != plan.groups[i] || desk.rows[i] != plan.rows[i]) return false;
            for (int g = 0; g < plan.leads.Length; g++) if (desk.trusses[g] != plan.leads[g]) return false;
            return true;
        }

        /// <summary>The console of the scene, brought up to date after a truss got another group.</summary>
        public static void Regroup() { foreach (var d in Object.FindObjectsOfType<LumaTrussDesk>()) if (!Connected(d)) Build(d); }

        /// <summary>Creates or replaces the console and connects it to every truss on cables.</summary>
        public static void Build(LumaTrussDesk desk)
        {
            for (int i = desk.transform.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(desk.transform.GetChild(i).gameObject);
            Undo.RecordObject(desk, "Truss console");
            var plan = Plan(desk); desk.trusses = plan.leads; desk.all = plan.all.ToArray(); desk.groups = plan.groups.ToArray(); desk.rows = plan.rows.ToArray();
            for (int i = 0; i < desk.all.Length; i++) { Undo.RecordObject(desk.all[i], "Truss console"); desk.all[i].order = plan.order[desk.groups[i]]; MoverSetup.Describe(desk.all[i]); }
            var used = new List<int>(); for (int g = 0; g < desk.trusses.Length; g++) if (desk.trusses[g] != null) used.Add(g);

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
            Heading(j, a, 0.336f, "SHAPES (all groups)", 0.6f);
            string[] names = { "LOW", "STAIRS", "WAVE", "HIGH", "V", "ROOF" }; int[] numbers = { 5, 4, 2, 0, 1, 3 };
            for (int i = 0; i < 6; i++) Key(j, a + w * (i % 3 + 0.5f), i < 3 ? 0.105f : 0.244f, w - 0.012f, 0.125f, names[i], 24, numbers[i], Cyan);
            Key(j, a + w * 0.75f, 0.43f, w * 1.5f - 0.012f, 0.115f, "AUTO", 24, 6, Green, null, "Auto: one shape after the other");
            Key(j, a + w * 2.25f, 0.43f, w * 1.5f - 0.012f, 0.115f, "STOP", 26, 0, Red, null, "Stop: everything stays where it is");

            // faders
            float[] at = { 0.245f, 0.395f, 0.545f, 0.69f }; string[] faders = { "Height", "Lean", "Tilt", "Speed" }; Color[] tones = { Amber, Cyan, Violet, White };
            for (int i = 0; i < 4; i++) { Fader(j, at[i], 30 + i, faders[i], tones[i]); Heading(j, at[i] - 0.05f, 0.455f, faders[i].ToUpper(), 0.12f); }

            // which group they move
            int count = Mathf.Max(used.Count, 1); const float right = 0.74f, all = 0.24f; float each = Mathf.Min((right - a - all) / count, 0.33f);
            Heading(j, a, 0.698f, "FADERS MOVE", 0.4f);
            Key(j, a + all / 2, 0.61f, all - 0.012f, 0.115f, "ALL", 25, -1, Amber, null, "Faders move all groups");
            for (int i = 0; i < used.Count; i++) Key(j, a + all + each * (i + 0.5f), 0.61f, each - 0.012f, 0.115f, (used[i] + 1).ToString(), 25, used[i], Amber, null, "Faders move group " + (used[i] + 1));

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

            string variant = " " + used.Count; if (used.Count != desk.trusses.Length) { variant += " of"; foreach (int g in used) variant += " " + (g + 1); }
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
