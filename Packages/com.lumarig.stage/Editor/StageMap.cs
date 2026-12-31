using System.Collections.Generic;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LumaRig.EditorTools
{
    /// <summary>
    /// Prepares the live stage view on the desk: gives every fixture its tiny copy, draws trusses, stage and video wall, and chooses
    /// the frame so that the whole rig fits. LumaStageMap.shader does the rest while the world runs.
    /// </summary>
    [InitializeOnLoad]
    public static class StageMap
    {
        static StageMap() { EditorApplication.update += Watch; }

        // Ticking or unticking Decoration takes a light off the screen or puts it back.
        static double next; static int known; static bool looked;
        static void Watch()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 0.7;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || LumaAssets.Outdated) return;
            int now = 0; bool left = false;
            foreach (var f in Object.FindObjectsOfType<LumaFixture>()) if (f.decoration) { now = unchecked(now * 31 + 7 + f.GetInstanceID()); left |= f.transform.Find(Part) != null; }
            bool changed = looked && now != known; looked = true; known = now;
            if (changed || left) Refresh();
        }

        const string Part = "Map";
        const float Slant = 0.22f, Aspect = 0.505f / 0.3f;
        static Material Material { get { return LumaAssets.Material("LumaRig/Stage Map", "Luma Stage Map"); } }

        /// <summary>Call after lights, trusses or the desk have changed. Does nothing without a desk.</summary>
        public static void Refresh()
        {
            var desk = Object.FindObjectOfType<LumaConsole>();
            if (desk == null || desk.stageScreen == null) return;
            var fixtures = new List<LumaFixture>();
            foreach (var f in Object.FindObjectsOfType<LumaFixture>())
            {
                if (f.renderers == null || f.renderers.Length == 0 || f.renderers[0] == null) continue;
                if (f.decoration) { Remove(f); continue; }
                fixtures.Add(f);
                Copy(f);
            }
            if (fixtures.Count == 0) return;

            // seen from the desk: right is right for the operator, depth moves things up a little
            Vector3 right = desk.transform.right; right.y = 0; right.Normalize();
            Vector3 ahead = Vector3.Cross(right, Vector3.up);
            float floor = desk.transform.position.y;
            foreach (var a in Object.FindObjectsOfType<LumaStageArea>()) floor = Mathf.Max(floor, a.transform.position.y - Mathf.Abs(a.transform.lossyScale.y) / 2);

            // the square of the aim pad: the stage and half as much again around it
            Vector3 lowest = Vector3.zero, highest = Vector3.zero; bool stage = false;
            var marks = new List<Vector3>();
            foreach (var a in Object.FindObjectsOfType<LumaStageArea>()) for (int i = 0; i < 4; i++) marks.Add(Corner(a, i));
            if (marks.Count == 0) foreach (var f in fixtures) marks.Add(f.transform.position);
            foreach (var p in marks)
            {
                var q = new Vector3(Vector3.Dot(p, right), 0, Vector3.Dot(p, ahead));
                lowest = stage ? Vector3.Min(lowest, q) : q; highest = stage ? Vector3.Max(highest, q) : q; stage = true;
            }
            Vector3 half = Vector3.Max((highest - lowest) / 2, new Vector3(2, 0, 2)) * 1.5f, heart = (highest + lowest) / 2;
            desk.aimMiddle = right * heart.x + ahead * heart.z + Vector3.up * (floor + 1.1f); desk.aimRight = right * half.x; desk.aimAhead = ahead * half.z;

            var lines = new List<KeyValuePair<Vector3, Vector3>>();
            var ways = new List<Vector3>(); // both ends of the way of moving trusses, so they never leave the screen
            foreach (var t in Object.FindObjectsOfType<LumaTruss>())
            {
                var mover = t.GetComponent<LumaMover>(); Moving(t, mover);
                if (mover != null)
                {
                    foreach (var run in TrussBuilder.Runs(t)) foreach (var p in run.points) { ways.Add(t.transform.TransformPoint(p) + Vector3.up * mover.up); ways.Add(t.transform.TransformPoint(p) - Vector3.up * mover.down); }
                    continue;
                }
                foreach (var run in TrussBuilder.Runs(t))
                    for (int i = 0; i < (run.closed ? run.points.Count : run.points.Count - 1); i++)
                        lines.Add(new KeyValuePair<Vector3, Vector3>(t.transform.TransformPoint(run.points[i]), t.transform.TransformPoint(run.points[(i + 1) % run.points.Count])));
            }
            var points = new List<Vector3>();
            foreach (var f in fixtures) points.Add(f.transform.position);
            foreach (var l in lines) { points.Add(l.Key); points.Add(l.Value); }
            foreach (var a in Object.FindObjectsOfType<LumaStageArea>()) for (int i = 0; i < 4; i++) points.Add(Corner(a, i));

            points.AddRange(ways);
            // the model above the desk shows the same: everything that hangs, stands or shows video, and a meter around it
            {
                Vector3 a = Vector3.one * 1e9f, b = -a; var all = new List<Vector3>(points); all.AddRange(marks);
                var wall = Wall(); if (wall != null) { all.Add(wall.bounds.min); all.Add(wall.bounds.max); }
                foreach (var p in all) { var q = new Vector3(Vector3.Dot(p, right), p.y, Vector3.Dot(p, ahead)); a = Vector3.Min(a, q); b = Vector3.Max(b, q); }
                Undo.RecordObject(desk, "Stage model");
                desk.modelFocus = right * ((a.x + b.x) / 2) + ahead * ((a.z + b.z) / 2) + Vector3.up * floor; desk.modelHalf = new Vector3((b.x - a.x) / 2 + 1, Mathf.Max(b.y - floor, 2) + 0.6f, (b.z - a.z) / 2 + 1);
                desk.groupBall = new byte[0]; desk.Grow(); // the balls wait above the middle of the stage
            }
            Vector3 middle = Vector3.zero; foreach (var p in points) middle += p / points.Count;
            float left = 1e9f, far = -1e9f, low = 1e9f, high = -1e9f, near = 1e9f, deep = -1e9f;
            foreach (var p in points)
            {
                Vector3 q = p - middle; float x = Vector3.Dot(q, right), z = Vector3.Dot(q, ahead), y = q.y + z * Slant;
                left = Mathf.Min(left, x); far = Mathf.Max(far, x); low = Mathf.Min(low, y); high = Mathf.Max(high, y); near = Mathf.Min(near, z); deep = Mathf.Max(deep, z);
            }
            low = Mathf.Min(low, floor - middle.y + near * Slant);
            // the top line belongs to the cue, the bottom line to the levels
            float scale = Mathf.Min(2 * Aspect * 0.92f / Mathf.Max(far - left, 2), 1.62f / Mathf.Max(high - low, 1));
            Vector3 centre = middle + right * (left + far) / 2 + Vector3.up * ((low + high) / 2 + 0.01f / scale);

            Undo.RecordObject(desk, "Stage view");
            desk.stageView = new Vector4(centre.x, centre.y, centre.z, scale); desk.stageFloor = floor; desk.stageSlant = Slant;
            UdonSharpEditorUtility.CopyProxyToUdon(desk); EditorUtility.SetDirty(desk);

            var m = new MeshKit();
            foreach (var side in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back, Vector3.down }) Square(m, new Vector4(19, 0, 0, 0), side, Vector4.zero, Vector4.zero); // first, so it is behind everything
            var deck = new Color(0.03f, 0.13f, 0.19f);
            // floor grid, one line every two meters or more
            float every = Mathf.Max(2, Mathf.Ceil((far - left) / 16));
            for (float x = Mathf.Ceil(left / every) * every; x <= far; x += every) Line(m, At(middle, right, ahead, x, floor, near), At(middle, right, ahead, x, floor, deep), 0.0025f, deck * 0.45f);
            for (float z = near; z <= deep + 0.01f; z += Mathf.Max(every, (deep - near) / 8)) Line(m, At(middle, right, ahead, left, floor, z), At(middle, right, ahead, far, floor, z), 0.0025f, deck * 0.45f);
            foreach (var a in Object.FindObjectsOfType<LumaStageArea>())
            {
                var c = new Vector3[4];
                for (int i = 0; i < 4; i++) c[i] = Corner(a, i);
                for (int i = 0; i < 4; i++) Line(m, c[i], c[(i + 1) % 4], 0.005f, deck * 2.2f);
            }
            Video(m, right);
            foreach (var l in lines) Line(m, l.Key, l.Value, 0.008f, Steel);
            for (int i = -1; i < 16; i++) Square(m, new Vector4(12, i, 0, 0), Vector4.zero, Vector4.zero, Vector4.zero); // people the lights follow
            // only in the model: its frame, the ball, the line below it and where that meets the floor
            for (int i = 0; i < 4; i++)
            {
                float x = i == 0 || i == 3 ? -1 : 1, z = i < 2 ? -1 : 1, x2 = i < 2 ? 1 : -1, z2 = i == 0 || i == 3 ? -1 : 1; var frame = new Color(0.04f, 0.16f, 0.23f);
                Line(m, new Vector3(x, 0, z), new Vector3(x2, 0, z2), 0, frame * 1.6f, 17); Line(m, new Vector3(x, 1, z), new Vector3(x2, 1, z2), 0, frame * 0.5f, 17); Line(m, new Vector3(x, 0, z), new Vector3(x, 1, z), 0, frame * 0.7f, 17);
            }
            for (int i = 0; i < 4; i++) Square(m, new Vector4(18, i, 0, 0), Vector4.zero, Vector4.zero, Vector4.zero); // the light it is made of
            for (int k = 16; k >= 14; k--) Square(m, new Vector4(k, 0, 0, 0), Vector4.zero, Vector4.zero, Vector4.zero);

            // the name depends on the content, so scenes never share a drawing
            uint mark = 2166136261;
            foreach (var v in m.uv1) mark = unchecked((mark ^ (uint)Mathf.RoundToInt((v.x + v.y * 3 + v.z * 7) * 100)) * 16777619);
            string name = "Stage Map " + mark.ToString("x8");
            var child = desk.stageScreen.Find("Scenery");
            GameObject go = child != null ? child.gameObject : null;
            if (go == null) { go = new GameObject("Scenery", typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(desk.stageScreen, false); }
            go.GetComponent<MeshFilter>().sharedMesh = LumaAssets.Mesh(name, () => m.ToMesh(name, new Bounds(Vector3.zero, Vector3.one * 2)), true);
            Plain(go.GetComponent<MeshRenderer>()); go.GetComponent<MeshRenderer>().sortingOrder = 1; // the backdrop of the model comes first, then trusses, then lights
        }

        static readonly Color Steel = new Color(0.055f, 0.06f, 0.075f);

        /// <summary>A moving truss draws its own lines, so they move along with it.</summary>
        static void Moving(LumaTruss t, LumaMover mover)
        {
            var child = t.transform.Find(Part);
            if (mover == null) { if (child != null) Undo.DestroyObjectImmediate(child.gameObject); return; }
            var m = new MeshKit(); var name = string.Format(System.Globalization.CultureInfo.InvariantCulture, "Truss Map {0} {1:0.00}x{2:0.00}", t.shape, t.width, t.shape == LumaTrussShape.Rectangle ? t.depth : 0);
            foreach (var run in TrussBuilder.Runs(t)) for (int i = 0; i < (run.closed ? run.points.Count : run.points.Count - 1); i++) Line(m, run.points[i], run.points[(i + 1) % run.points.Count], 0.008f, Steel, 13);
            var go = child != null ? child.gameObject : null;
            if (go == null) { go = new GameObject(Part, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(t.transform, false); }
            go.GetComponent<MeshFilter>().sharedMesh = LumaAssets.Mesh(name, () => m.ToMesh(name, new Bounds(Vector3.zero, Vector3.one * 120)));
            Plain(go.GetComponent<MeshRenderer>()); go.GetComponent<MeshRenderer>().sortingOrder = 2;
        }

        static Vector3 At(Vector3 middle, Vector3 right, Vector3 ahead, float x, float y, float z) { Vector3 p = middle + right * x + ahead * z; p.y = y; return p; }

        static Vector3 Corner(LumaStageArea a, int i) { return a.transform.TransformPoint(new Vector3(i == 0 || i == 3 ? -0.5f : 0.5f, -0.5f, i < 2 ? -0.5f : 0.5f)); }

        /// <summary>The largest LED wall, or the screen the lights take their colors from.</summary>
        static Renderer Wall()
        {
            var video = Object.FindObjectOfType<LumaVideo>(); if (video != null && video.screen != null) return video.screen;
            Renderer wall = null; foreach (var r in Object.FindObjectsOfType<MeshRenderer>()) if (r.sharedMaterial != null && r.sharedMaterial.shader != null && r.sharedMaterial.shader.name == "LumaRig/Video Wall" && (wall == null || r.bounds.size.sqrMagnitude > wall.bounds.size.sqrMagnitude)) wall = r;
            return wall;
        }

        /// <summary>That wall as a picture.</summary>
        static void Video(MeshKit m, Vector3 right)
        {
            var video = Object.FindObjectOfType<LumaVideo>(); var wall = Wall();
            Vector3 c, half; float up;
            if (wall != null) { c = wall.bounds.center; Vector3 e = wall.bounds.extents; up = e.y; half = right * (Mathf.Abs(right.x) * e.x + Mathf.Abs(right.z) * e.z); }
            else if (video != null) { c = video.transform.position; Vector3 s = video.transform.lossyScale; up = Mathf.Abs(s.y) / 2; half = right * Mathf.Abs(s.x) / 2; }
            else return;
            Square(m, new Vector4(11, 0, 0, 0), c, new Vector4(half.x, half.y, half.z, up), Vector4.zero);
        }

        static void Line(MeshKit m, Vector3 a, Vector3 b, float width, Color color, int kind = 10) { Square(m, new Vector4(kind, 0, 0, 0), a, new Vector4(b.x, b.y, b.z, width), new Vector4(color.r, color.g, color.b, 0)); }

        static void Square(MeshKit m, Vector4 a, Vector4 b, Vector4 c, Vector4 d)
        {
            int k = m.Raw(new Vector3(-1, -1, 0), a, b, c, d);
            m.Raw(new Vector3(-1, 1, 0), a, b, c, d); m.Raw(new Vector3(1, 1, 0), a, b, c, d); m.Raw(new Vector3(1, -1, 0), a, b, c, d);
            m.Tri(k, k + 1, k + 2); m.Tri(k, k + 2, k + 3);
        }

        /// <summary>Beam, lens and pool of light for up to eight lamps of a fixture.</summary>
        public static Mesh Lamps(FixtureDef d)
        {
            var m = new MeshKit(); int count = d.emitters.Count, show = Mathf.Min(count, 8);
            for (int i = 0; i < show; i++)
            {
                var e = d.emitters[show < 2 ? 0 : Mathf.RoundToInt((float)i * (count - 1) / (show - 1))];
                Vector4 b = new Vector4(e.pos.x, e.pos.y, e.pos.z, 0), c = new Vector4(e.dir.x, e.dir.y, e.dir.z, e.radius), p = new Vector4(e.pivot.x, e.pivot.y, e.pivot.z, e.part);
                float at = d.Index(e);
                if (d.kind == LightKind.Beam)
                {
                    Square(m, new Vector4(0, -2, at, show), b, c, p);
                    Square(m, new Vector4(2, -2, at, show), b, c, p);
                }
                else if (d.kind == LightKind.Laser && !d.bloom) for (int k = 0; k < 7; k++) Square(m, new Vector4(0, k / 3f - 1, k / 6f, 1), b, c, p);
                Square(m, new Vector4(1, -2, at, show), b, c, p);
            }
            if (d.bloom) for (int arm = 0; arm < 12; arm++) for (int n = 0; n < 4; n++) Square(m, new Vector4(5, n, arm, 0), LaserBloom.Hub, Vector4.zero, Vector4.zero);
            // drawn at the desk, wherever the fixture hangs: the box is large enough that Unity never leaves it out
            return m.ToMesh(d.id + " Map", new Bounds(Vector3.zero, Vector3.one * 120));
        }

        static void Remove(LumaFixture f)
        {
            var child = f.transform.Find(Part); if (child == null) return;
            var r = child.GetComponent<MeshRenderer>(); var list = new List<Renderer>(f.renderers);
            if (list.Remove(r)) { f.renderers = list.ToArray(); LumaSpawner.Save(f); }
            Undo.DestroyObjectImmediate(child.gameObject);
        }

        static void Copy(LumaFixture f)
        {
            var filter = f.renderers[0].GetComponent<MeshFilter>();
            var d = filter == null || filter.sharedMesh == null ? null : LumaSpawner.Find(filter.sharedMesh.name.Replace(" Body", ""));
            if (d == null || d.emitters.Count == 0) return;
            var child = f.transform.Find(Part);
            var go = child != null ? child.gameObject : null;
            if (go == null) { go = new GameObject(Part, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(f.transform, false); }
            go.GetComponent<MeshFilter>().sharedMesh = LumaAssets.Mesh(d.id + " Map", () => Lamps(d));
            var r = go.GetComponent<MeshRenderer>(); Plain(r);
            r.sortingOrder = 3 + FixtureLibrary.All.IndexOf(d); // same kinds one after the other, so each kind is a single draw call
            if (System.Array.IndexOf(f.renderers, r) < 0)
            {
                f.renderers = new List<Renderer>(f.renderers) { r }.ToArray(); // from now on it gets the settings of the light
                LumaSpawner.Save(f);
            }
        }

        static void Plain(MeshRenderer r)
        {
            r.sharedMaterial = Material; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.allowOcclusionWhenDynamic = false;
        }
    }
}
