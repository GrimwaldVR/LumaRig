using System.Collections.Generic;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;

namespace LumaRig.EditorTools
{
    /// <summary>Hangs a truss on cables, so it can move up and down with its lights.</summary>
    [InitializeOnLoad]
    public static class MoverSetup
    {
        static MoverSetup() { EditorApplication.update += Watch; }

        // ---------------- keeps the cables right ----------------
        static double next;
        static float last;
        /// <summary>Hangs a truss again after it was moved or resized, may go higher, or got another ceiling above it.</summary>
        static void Watch()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 0.7;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || LumaAssets.Outdated) return;
            float sum = 0; var wrong = new List<LumaMover>();
            foreach (var m in Object.FindObjectsOfType<LumaMover>())
            {
                var t = m.GetComponent<LumaTruss>(); if (t == null) continue;
                float roof = Ceiling(t);
                if (Hangs(m, t, roof)) continue;
                wrong.Add(m); sum += roof + t.transform.lossyScale.x * 5 + t.width * 3 + t.depth * 7 + m.transform.position.y + wrong.Count * 100;
            }
            bool settled = wrong.Count > 0 && sum == last; // wait until nothing is being dragged
            last = sum;
            if (!settled) return;
            foreach (var m in wrong) { var t = m.GetComponent<LumaTruss>(); Hang(m, t, Ceiling(t)); }
            StageMap.Refresh(); // draws how far they travel
        }

        static bool Hangs(LumaMover m, LumaTruss t, float roof)
        {
            var points = Points(t);
            if (m.up > roof - Headroom(m, t) + 0.01f || Mathf.Abs(m.roof - (roof - Winch)) > 0.03f || m.winches == null || m.cables == null || m.cables.Length != points.Count || (m.winches.lossyScale - Vector3.one).sqrMagnitude > 0.0001f) return false;
            for (int i = 0; i < points.Count; i++) if (m.cables[i] == null || (m.cables[i].position - t.transform.TransformPoint(points[i])).sqrMagnitude > 0.0001f) return false;
            return true;
        }

        const string Holder = "Cables";

        /// <summary>Only trusses that hang. The others stand on legs.</summary>
        public static bool Fits(LumaTruss t) { return t.shape == LumaTrussShape.Straight || t.shape == LumaTrussShape.Rectangle || t.shape == LumaTrussShape.Circle || t.shape == LumaTrussShape.HalfCircle; }

        public static LumaMover Add(LumaTruss t, float? roof = null)
        {
            var mover = t.GetComponent<LumaMover>();
            if (mover == null) mover = t.gameObject.AddUdonSharpComponent<LumaMover>();
            Undo.RecordObject(t, "Moving truss");
            t.colliders = false; // dozens of moving colliders cost a lot, and nobody stands up there
            LumaSpawner.Rebuild(t, true);
            Hang(mover, t, roof ?? Ceiling(t));
            Arrange(t.transform.parent);
            return mover;
        }

        public static void Remove(LumaTruss t)
        {
            var mover = t.GetComponent<LumaMover>();
            var cables = t.transform.Find(Holder);
            if (cables != null) Undo.DestroyObjectImmediate(cables.gameObject);
            if (mover != null) UdonSharpEditorUtility.DestroyImmediate(mover);
            Arrange(t.transform.parent);
            LightBlocking.Measure(false); StageMap.Refresh();
        }

        const float Winch = 0.27f; // height of a winch
        /// <summary>How much higher than its middle the edge gets when it leans, in metres.</summary>
        static float Lift(LumaMover m, LumaTruss t)
        {
            Vector3 size = t.transform.lossyScale;
            float half = t.shape == LumaTrussShape.Straight ? t.width * size.x : t.shape == LumaTrussShape.Rectangle ? new Vector2(t.width * size.x, t.depth * size.z).magnitude : t.width * Mathf.Max(size.x, size.z);
            return half / 2 * Mathf.Sin((m != null ? m.lean : 16) * Mathf.Deg2Rad) * 1.3f; // lean and tilt together
        }
        /// <summary>The least the middle of a truss keeps to the ceiling, so no edge runs into a winch.</summary>
        static float Headroom(LumaMover m, LumaTruss t) { return Winch + 0.45f + Lift(m, t); }

        /// <summary>Metres up to the ceiling. Without one the winches hang in the air, well above the highest point of the truss.</summary>
        static float Ceiling(LumaTruss t)
        {
            Physics.SyncTransforms();
            float best = float.MaxValue; Vector3 from = t.transform.position + Vector3.up * 0.3f;
            foreach (var hit in Physics.RaycastAll(from, Vector3.up, 60))
                if (!hit.collider.isTrigger && hit.distance < best && hit.collider.GetComponentInParent<LumaTruss>() == null && hit.collider.GetComponentInParent<LumaFixture>() == null) best = hit.distance;
            if (best < float.MaxValue) return best + 0.3f;
            var mover = t.GetComponent<LumaMover>();
            return (mover != null ? mover.up : 1) + Headroom(mover, t) + 1.2f;
        }

        static List<Vector3> Points(LumaTruss t)
        {
            var list = new List<Vector3>(); float y = t.profile == LumaTrussProfile.Pipe ? 0.02f : t.profileSize * 0.42f;
            if (t.shape == LumaTrussShape.Circle) for (int i = 0; i < 3; i++) { float a = (90 + i * 120) * Mathf.Deg2Rad; list.Add(new Vector3(Mathf.Cos(a) * t.width / 2, y, Mathf.Sin(a) * t.width / 2)); }
            else if (t.shape == LumaTrussShape.HalfCircle) for (int i = 0; i < 3; i++) { float a = (8 + i * 82) * Mathf.Deg2Rad; list.Add(new Vector3(Mathf.Cos(a) * t.width / 2, y, Mathf.Sin(a) * t.width / 2)); }
            else if (t.shape == LumaTrussShape.Rectangle) for (int i = 0; i < 4; i++) list.Add(new Vector3((i < 2 ? -0.5f : 0.5f) * t.width, y, (i % 2 == 0 ? -0.5f : 0.5f) * t.depth));
            else for (int i = -1; i <= 1; i += 2) list.Add(new Vector3(i * t.width * 0.4f, y, 0));
            return list;
        }

        static Mesh CableMesh()
        {
            var m = new MeshKit(); m.Loft(Vector3.zero, Vector3.up, 6, new Ring(0, 0.011f), new Ring(1, 0.011f));
            return m.ToMesh("Truss Cable", null, false);
        }
        static Mesh WinchMesh() // the drum the cable runs from, below its mounting plate
        {
            var m = new MeshKit();
            m.RoundBox(new Vector3(0, 0.12f, 0), new Vector3(0.42f, 0.24f, 0.26f), 0.02f);
            m.Tube(new Vector3(-0.27f, 0.12f, 0), new Vector3(0.27f, 0.12f, 0), 0.085f, 0.085f, 16);
            m.Box(new Vector3(0, 0.255f, 0), new Vector3(0.6f, 0.03f, 0.34f));
            m.Tube(new Vector3(0, -0.05f, 0), new Vector3(0, 0.01f, 0), 0.03f, 0.05f, 10);
            return m.ToMesh("Truss Winch", null, false);
        }

        static void Hang(LumaMover mover, LumaTruss t, float roof)
        {
            var old = t.transform.Find(Holder); if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            // Cables and winches are measured in metres, so the holder undoes the scale of the truss.
            Vector3 size = t.transform.lossyScale;
            var holder = new GameObject(Holder); holder.transform.SetParent(t.transform, false);
            holder.transform.localScale = new Vector3(1 / Mathf.Max(Mathf.Abs(size.x), 0.001f), 1 / Mathf.Max(Mathf.Abs(size.y), 0.001f), 1 / Mathf.Max(Mathf.Abs(size.z), 0.001f));
            var winches = new GameObject("Winches"); winches.transform.SetParent(holder.transform, false);
            var cables = new List<Transform>();
            foreach (var p in Points(t))
            {
                Vector3 at = t.transform.TransformPoint(p);
                var c = Part(holder.transform, "Cable", LumaAssets.Mesh("Truss Cable", CableMesh), LumaAssets.Truss);
                c.position = at; c.rotation = Quaternion.identity; c.localScale = new Vector3(1, roof - Winch, 1);
                cables.Add(c);
                var w = Part(winches.transform, "Winch", LumaAssets.Mesh("Truss Winch", WinchMesh), LumaAssets.Dark); w.position = at + Vector3.up * (roof - Winch);
            }
            Undo.RecordObject(mover, "Moving truss");
            if (mover.up > roof - Headroom(mover, t))
            {
                mover.up = Mathf.Max(0, roof - Headroom(mover, t));
                Debug.Log("[LumaRig] '" + t.name + "' can go up " + mover.up.ToString("0.0") + " m, then it is below the ceiling.", t);
            }
            mover.cables = cables.ToArray(); mover.winches = winches.transform; mover.roof = roof - Winch;
            Undo.RegisterCreatedObjectUndo(holder, "Moving truss");
            Describe(mover);
        }

        static Transform Part(Transform parent, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }

        /// <summary>Gives moving trusses next to each other their place in the row, from left to right.</summary>
        static void Arrange(Transform parent)
        {
            var row = new List<LumaMover>();
            foreach (var m in Object.FindObjectsOfType<LumaMover>()) if (m.transform.parent == parent) row.Add(m);
            row.Sort((a, b) => a.transform.localPosition.x.CompareTo(b.transform.localPosition.x));
            for (int i = 0; i < row.Count; i++) { Undo.RecordObject(row[i], "Moving truss"); row[i].place = row.Count < 2 ? 0.5f : (float)i / (row.Count - 1); Save(row[i]); }
        }

        /// <summary>What the truss console has to know about a truss to draw it.</summary>
        public static void Describe(LumaMover m)
        {
            var t = m.GetComponent<LumaTruss>(); if (t == null) return;
            Undo.RecordObject(m, "Moving truss");
            m.half = t.width / 2 * Mathf.Abs(t.transform.lossyScale.x); m.round = t.shape != LumaTrussShape.Straight; m.group = -1;
            var f = t.GetComponentInChildren<LumaFixture>(); if (f != null) m.group = f.group;
            Save(m);
        }

        public static void Save(LumaMover m) { UdonSharpEditorUtility.CopyProxyToUdon(m); EditorUtility.SetDirty(m); }
    }
}
