using System.Collections.Generic;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;

namespace LumaRig.EditorTools
{
    /// <summary>Hangs a truss on cables, so it can move up and down with its lights.</summary>
    public static class MoverSetup
    {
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

        /// <summary>Metres up to the ceiling, or a bit above the highest point when there is none.</summary>
        static float Ceiling(LumaTruss t)
        {
            Physics.SyncTransforms();
            RaycastHit hit; var mover = t.GetComponent<LumaMover>(); float least = (mover != null ? mover.up : 1) + 1;
            Vector3 from = t.transform.position + Vector3.up * least;
            return least + (Physics.Raycast(from, Vector3.up, out hit, 40) ? hit.distance : 2);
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
            var holder = new GameObject(Holder); holder.transform.SetParent(t.transform, false);
            var winches = new GameObject("Winches"); winches.transform.SetParent(holder.transform, false);
            var cables = new List<Transform>();
            foreach (var p in Points(t))
            {
                var c = Part(holder.transform, "Cable", LumaAssets.Mesh("Truss Cable", CableMesh), LumaAssets.Truss); c.localPosition = p; c.localScale = new Vector3(1, roof - 0.27f, 1);
                cables.Add(c);
                var w = Part(winches.transform, "Winch", LumaAssets.Mesh("Truss Winch", WinchMesh), LumaAssets.Dark); w.localPosition = p + Vector3.up * (roof - 0.27f);
            }
            Undo.RecordObject(mover, "Moving truss");
            mover.cables = cables.ToArray(); mover.winches = winches.transform; mover.roof = roof - 0.27f;
            Undo.RegisterCreatedObjectUndo(holder, "Moving truss");
            Save(mover);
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
            m.half = t.width / 2; m.round = t.shape != LumaTrussShape.Straight; m.group = -1;
            var f = t.GetComponentInChildren<LumaFixture>(); if (f != null) m.group = f.group;
            Save(m);
        }

        public static void Save(LumaMover m) { UdonSharpEditorUtility.CopyProxyToUdon(m); EditorUtility.SetDirty(m); }
    }
}
