using System.Collections.Generic;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LumaRig.EditorTools
{
    /// <summary>Puts fixtures, trusses, consoles and the scene setup into the open scene.</summary>
    public static class LumaSpawner
    {
        public static LumaFixture Fixture(FixtureDef d, Transform parent, Vector3 localPos, Quaternion localRot)
        {
            var go = new GameObject(d.name);
            Undo.RegisterCreatedObjectUndo(go, "Add " + d.name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;

            var renderers = new List<Renderer>();
            renderers.Add(Part(go, "Body", LumaAssets.Mesh(d.id + " Body", d.BodyMesh), LumaAssets.Body, true));
            var mat = d.bloom ? LumaAssets.LaserBloom : d.web != null ? LumaAssets.LaserWeb : d.kind == LightKind.Laser ? LumaAssets.Laser : d.kind == LightKind.Dots ? LumaAssets.Dots : LumaAssets.Beam;
            renderers.Add(Part(go, "Light", LumaAssets.Mesh(d.id + " Light", d.LightMesh), mat, false));
            LightMaterials(renderers[1], d);
            if (d.kind == LightKind.MirrorBall) renderers.Add(Part(go, "Dots", LumaAssets.Mesh(d.id + " Dots", d.DotsMesh), LumaAssets.Dots, false));

            var f = go.AddUdonSharpComponent<LumaFixture>();
            f.renderers = renderers.ToArray();
            f.isLaser = d.kind == LightKind.Laser;
            f.color = d.color; f.intensity = d.intensity; f.angle = d.angle; f.length = d.length; f.softness = d.softness; f.haze = d.haze; f.strobe = d.strobe;
            f.pattern = d.pattern; f.patternSpin = d.spin; f.laserPattern = d.laser; f.laserBeams = d.beams; f.pixelEffect = d.pixels;
            f.tilt = d.tilt; f.motion = d.motion; f.speed = d.speed; f.panSize = d.panSize; f.tiltSize = d.tiltSize;
            f.audioAmount = d.audio; f.band = d.band;
            f.housingColor = d.housing; f.housingPolish = d.polish; f.accentColor = d.accent; f.flashColor = d.flash; f.flashIntensity = d.flashLevel;
            AddFar(f, d);
            Save(f);
            HazeSetup.Ensure();
            return f;
        }

        static void LightMaterials(Renderer light, FixtureDef d)
        {
            if (d.kind == LightKind.Beam || d.kind == LightKind.MirrorBall) light.sharedMaterials = new[] { d.blacklight ? LumaAssets.Blacklight : LumaAssets.BeamSurface, LumaAssets.Beam };
        }

        /// <summary>
        /// From about 7 m (at Unity's normal LOD setting) a fixture is drawn with a model that has under half the triangles.
        /// At that size the difference is below a pixel.
        /// </summary>
        static void AddFar(LumaFixture f, FixtureDef d)
        {
            var body = f.renderers[0];
            var child = f.transform.Find("Body Far");
            var mesh = LumaAssets.Mesh(d.id + " Body Far", d.FarMesh);
            Renderer far;
            if (child == null)
            {
                far = Part(f.gameObject, "Body Far", mesh, body.sharedMaterial, true);
                var list = new List<Renderer>(f.renderers) { far };
                f.renderers = list.ToArray();
            }
            else { far = child.GetComponent<Renderer>(); child.GetComponent<MeshFilter>().sharedMesh = mesh; }
            far.sharedMaterial = body.sharedMaterial;
            Vector3 low = Vector3.one * 100, high = Vector3.one * -100;
            foreach (var v in d.body.verts) { low = Vector3.Min(low, v); high = Vector3.Max(high, v); }
            Swap(f.gameObject, body, far, (low + high) / 2, Mathf.Max(high.x - low.x, Mathf.Max(high.y - low.y, high.z - low.z)), 7);
        }

        static void Swap(GameObject go, Renderer near, Renderer far, Vector3 center, float size, float distance)
        {
            var group = go.GetComponent<LODGroup>();
            if (group == null) group = go.AddComponent<LODGroup>();
            float height = Mathf.Clamp(size / (2 * distance * 0.577f), 0.01f, 0.97f); // share of the screen height at a 60 degree view
            group.SetLODs(new[] { new LOD(height, new[] { near }), new LOD(0, new[] { far }) });
            group.localReferencePoint = center; group.size = size;
        }

        /// <summary>Applies the settings to the preview and copies them into the Udon behavior VRChat runs.</summary>
        public static void Save(LumaFixture f)
        {
            f.Apply();
            UdonSharpEditorUtility.CopyProxyToUdon(f);
            EditorUtility.SetDirty(f);
        }

        /// <summary>Fixtures whose model was dropped, and what they become.</summary>
        static readonly Dictionary<string, string> Replaced = new Dictionary<string, string> { { "Strobe", "Color Strobe" }, { "Strobe Bar", "Slim Strobe" } };

        /// <summary>Brings fixtures and trusses placed with an older LumaRig up to date and deletes models nobody uses. Settings are kept.</summary>
        public static int UpgradeScene()
        {
            LumaAssets.RebuildAll();
            int count = 0;
            foreach (var f in Object.FindObjectsOfType<LumaFixture>())
            {
                if (f.renderers == null || f.renderers.Length == 0 || f.renderers[0] == null) continue;
                var filter = f.renderers[0].GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                string name = filter.sharedMesh.name.Replace(" Body", "");
                if (name == "Colour Strobe") // renamed in 0.8.5, nothing else about it changed
                {
                    name = "Color Strobe"; f.name = f.name.Replace("Colour Strobe", name);
                    var same = Find(name); filter.sharedMesh = LumaAssets.Mesh(same.id + " Body", same.BodyMesh);
                    foreach (var r in f.renderers) if (r != null && r.name == "Light") r.GetComponent<MeshFilter>().sharedMesh = LumaAssets.Mesh(same.id + " Light", same.LightMesh);
                }
                bool swapped = Replaced.ContainsKey(name);
                if (swapped) name = Replaced[name];
                var d = Find(name);
                if (d == null) continue;
                f.renderers[0].reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                if (swapped)
                {
                    filter.sharedMesh = LumaAssets.Mesh(d.id + " Body", d.BodyMesh);
                    foreach (var r in f.renderers) if (r != null && r.name == "Light") r.GetComponent<MeshFilter>().sharedMesh = LumaAssets.Mesh(d.id + " Light", d.LightMesh);
                    f.name = d.name; f.accentColor = d.accent; f.intensity = d.intensity;
                }
                Tidy(f, d);
                AddFar(f, d);
                if (f.renderers.Length > 1 && f.renderers[1] != null) LightMaterials(f.renderers[1], d);
                Save(f);
                count++;
            }
            foreach (var t in Object.FindObjectsOfType<LumaTruss>()) Rebuild(t, true, true);
            foreach (var c in Object.FindObjectsOfType<LumaConsole>()) { ConsoleBuilder.Build(c); UdonSharpEditorUtility.CopyProxyToUdon(c); }
            foreach (var b in Object.FindObjectsOfType<LumaButton>()) if (b.action == "Perform" && b.transform.parent != null && b.transform.parent.parent != null) ConsoleBuilder.BuildPerformer(b.transform.parent.parent, b.console);
            foreach (var d in Object.FindObjectsOfType<LumaTrussDesk>()) ConsoleBuilder.Build(d);
            foreach (var d in Object.FindObjectsOfType<LumaPerformerDesk>()) ConsoleBuilder.Build(d);
            ConnectAreas();
            foreach (var p in Object.FindObjectsOfType<LumaPanel>()) ConsoleBuilder.Build(p);
            ConsoleBuilder.RefreshCredits();
            if (count > 0) HazeSetup.Ensure();
            BloomSetup.Connect();
            LightBlocking.Measure(true);
            StageMap.Refresh();
            int removed = LumaAssets.RemoveUnused();
            UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
            Debug.Log("[LumaRig] Updated " + count + " fixtures and removed " + removed + " unused models.");
            return count;
        }

        /// <summary>Removes copies of the housing or the beam that were duplicated by accident. Nothing moves them, so they hang there beside the real one.</summary>
        static void Tidy(LumaFixture f, FixtureDef d)
        {
            for (int i = f.transform.childCount - 1; i >= 0; i--)
            {
                var child = f.transform.GetChild(i).gameObject; var filter = child.GetComponent<MeshFilter>(); var r = child.GetComponent<MeshRenderer>();
                if (r == null || filter == null || filter.sharedMesh == null || System.Array.IndexOf(f.renderers, r) >= 0 || child.name == "Body Far") continue;
                string mesh = filter.sharedMesh.name;
                if (mesh == d.id + " Body" || mesh == d.id + " Body Far" || mesh == d.id + " Light" || mesh == d.id + " Dots") Undo.DestroyObjectImmediate(child);
            }
        }

        static Renderer Part(GameObject parent, string name, Mesh mesh, Material mat, bool solid)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = solid ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = solid ? LightProbeUsage.BlendProbes : LightProbeUsage.Off;
            r.reflectionProbeUsage = solid ? ReflectionProbeUsage.BlendProbes : ReflectionProbeUsage.Off;
            return r;
        }

        // ---------------- truss ----------------
        public static LumaTruss Truss(LumaTrussShape shape, LumaTrussProfile profile, Transform parent, Vector3 pos)
        {
            var go = new GameObject(ObjectNames.NicifyVariableName(shape.ToString()) + " Truss", typeof(MeshFilter), typeof(MeshRenderer));
            Undo.RegisterCreatedObjectUndo(go, "Add Truss");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var t = go.AddComponent<LumaTruss>();
            t.shape = shape; t.profile = profile;
            Rebuild(t, true);
            return t;
        }

        /// <param name="save">Store the mesh as an asset. Off while a slider is being dragged.</param>
        public static void Rebuild(LumaTruss t, bool save, bool refresh = false)
        {
            string key = string.Format(System.Globalization.CultureInfo.InvariantCulture, "Truss {0} {1} {2:0.00} {3:0.00}x{4:0.00}x{5:0.00} {6}{7}",
                t.shape, t.profile, t.profileSize, t.width, t.height, t.depth, t.crossBars, t.basePlates ? "b" : "");
            // identical trusses share one mesh asset
            var mesh = save ? LumaAssets.Mesh(key, () => TrussBuilder.Build(t).ToMesh(key, null, false), refresh) : TrussBuilder.Build(t).ToMesh(key, null, false);
            t.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = t.GetComponent<MeshRenderer>();
            if (r.sharedMaterial == null) r.sharedMaterial = LumaAssets.Truss;
            if (!save) return;

            // fewer triangles from a distance
            string farKey = key + " Far";
            var farMesh = LumaAssets.Mesh(farKey, () => { MeshKit.Detail = 0.5f; try { return TrussBuilder.Build(t).ToMesh(farKey, null, false); } finally { MeshKit.Detail = 1; } }, refresh);
            var farChild = t.transform.Find("Far");
            if (farChild == null) farChild = Part(t.gameObject, "Far", farMesh, r.sharedMaterial, true).transform;
            farChild.GetComponent<MeshFilter>().sharedMesh = farMesh; farChild.GetComponent<Renderer>().sharedMaterial = r.sharedMaterial;
            var box = mesh.bounds;
            Swap(t.gameObject, r, farChild.GetComponent<Renderer>(), box.center, Mathf.Max(box.size.x, Mathf.Max(box.size.y, box.size.z)), 14);

            var old = t.transform.Find("Colliders");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            if (t.colliders)
            {
                var holder = new GameObject("Colliders");
                holder.transform.SetParent(t.transform, false);
                foreach (var run in TrussBuilder.Runs(t))
                {
                    int n = run.points.Count;
                    for (int i = 0; i < (run.closed ? n : n - 1); i++)
                    {
                        Vector3 a = run.points[i], b = run.points[(i + 1) % n];
                        var c = new GameObject("Collider", typeof(BoxCollider));
                        c.transform.SetParent(holder.transform, false);
                        c.transform.localPosition = (a + b) / 2;
                        c.transform.localRotation = Quaternion.FromToRotation(Vector3.forward, b - a);
                        float s = t.profile == LumaTrussProfile.Pipe ? 0.05f : t.profileSize + 0.05f;
                        c.GetComponent<BoxCollider>().size = new Vector3(s, s, Vector3.Distance(a, b));
                    }
                }
                Undo.RegisterCreatedObjectUndo(holder, "Truss colliders");
            }
            EditorUtility.SetDirty(t);
        }

        public static List<LumaFixture> Hang(LumaTruss t, FixtureDef d, int count, int group)
        {
            var list = new List<LumaFixture>();
            foreach (var pose in TrussBuilder.HangPoints(t, count))
            {
                var f = Fixture(d, t.transform, pose.position, pose.rotation);
                f.group = group;
                list.Add(f);
            }
            Spread(list, 1, 0.3f, 0);
            return list;
        }

        /// <summary>Gives a row of fixtures rising phase, audio delay and pan, which is what makes waves and fans.</summary>
        public static void Spread(IList<LumaFixture> row, float phase, float delay, float pan)
        {
            for (int i = 0; i < row.Count; i++)
            {
                Undo.RecordObject(row[i], "Spread fixtures");
                float k = row.Count < 2 ? 0 : (float)i / (row.Count - 1);
                row[i].phase = Mathf.Repeat(phase * i / Mathf.Max(row.Count, 1), 1);
                row[i].audioDelay = Mathf.Clamp01(delay * k);
                if (pan != 0) row[i].pan = (k * 2 - 1) * pan;
                Save(row[i]);
            }
        }

        // ---------------- scene setup ----------------
        const string DepthLightName = "LumaRig Depth Light (keep)";
        public static Light DepthLight() { foreach (var l in Object.FindObjectsOfType<Light>()) if (l.name.StartsWith("LumaRig Depth Light")) return l; return null; }

        /// <summary>Other directional lights with real-time shadows. Each one draws the whole rig again.</summary>
        public static List<Light> Suns()
        {
            var list = new List<Light>();
            foreach (var l in Object.FindObjectsOfType<Light>())
                if (l.type == LightType.Directional && l.shadows != LightShadows.None && l.enabled && l.lightmapBakeType != LightmapBakeType.Baked && !l.name.StartsWith("LumaRig Depth Light")) list.Add(l);
            return list;
        }

        public static bool HasDepthLight()
        {
            foreach (var l in Object.FindObjectsOfType<Light>())
                if (l.type == LightType.Directional && l.shadows != LightShadows.None && l.enabled && l.lightmapBakeType != LightmapBakeType.Baked) return true;
            return false;
        }

        /// <summary>
        /// Unity only renders the depth texture that beams need when a shadow-casting real-time directional light
        /// exists. This one is black, and only covers a layer nobody uses.
        /// </summary>
        [MenuItem("GameObject/LumaRig/Depth Light", false, 10)]
        public static void AddDepthLight()
        {
            if (DepthLight() != null) { Selection.activeGameObject = DepthLight().gameObject; return; } // one is enough
            var go = new GameObject(DepthLightName);
            Undo.RegisterCreatedObjectUndo(go, "Add depth light");
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional; l.color = Color.black; l.intensity = 0.001f;
            l.shadows = LightShadows.Hard; l.shadowStrength = 0; l.lightmapBakeType = LightmapBakeType.Realtime;
            l.cullingMask = 1 << 2; // Ignore Raycast
        }

        // ---------------- console ----------------
        public static LumaConsole Console(Transform parent, Vector3 pos, Quaternion rot, string[] names = null, bool large = false, bool touch = true)
        {
            var go = new GameObject("LumaRig Console");
            Undo.RegisterCreatedObjectUndo(go, "Add console");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot;
            var c = go.AddUdonSharpComponent<LumaConsole>();
            c.large = large; c.touch = touch;
            if (names != null) for (int i = 0; i < names.Length && i < 16; i++) c.groupNames[i] = names[i];
            UdonSharpEditorUtility.CopyProxyToUdon(c);
            ConsoleBuilder.Build(c);
            ConnectAreas();
            BloomSetup.Connect();
            return c;
        }

        /// <summary>A console of its own that moves the trusses on cables.</summary>
        public static LumaTrussDesk TrussDesk(Transform parent, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject("LumaRig Truss Console");
            Undo.RegisterCreatedObjectUndo(go, "Add truss console");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot;
            var d = go.AddUdonSharpComponent<LumaTrussDesk>();
            ConsoleBuilder.Build(d);
            return d;
        }

        /// <summary>Console for performers, backstage or in the green room.</summary>
        public static LumaPerformerDesk PerformerDesk(Transform parent, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject("LumaRig Performer Console");
            Undo.RegisterCreatedObjectUndo(go, "Add performer console");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot;
            var d = go.AddUdonSharpComponent<LumaPerformerDesk>();
            ConsoleBuilder.Build(d);
            return d;
        }

        /// <summary>Marks a stage: people inside the box are followed.</summary>
        public static LumaStageArea StageArea(Transform parent, Vector3 center, Vector3 size)
        {
            var go = new GameObject("LumaRig Stage Area");
            Undo.RegisterCreatedObjectUndo(go, "Add stage area");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = center; go.transform.localScale = size;
            var area = go.AddComponent<LumaStageArea>();
            ConnectAreas();
            return area;
        }

        /// <summary>True when every console knows every stage area.</summary>
        /// <summary>Lights (and pieces of the arena's backstage corner) that stand exactly inside another one of the same kind. Of each pair the decoration stays.</summary>
        public static List<GameObject> Doubled()
        {
            var twice = new List<GameObject>(); var seen = new Dictionary<string, LumaFixture>();
            foreach (var f in Object.FindObjectsOfType<LumaFixture>())
            {
                if (f.renderers == null || f.renderers.Length == 0 || f.renderers[0] == null) continue;
                var filter = f.renderers[0].GetComponent<MeshFilter>(); if (filter == null || filter.sharedMesh == null) continue;
                string key = Place(f.transform) + filter.sharedMesh.name; LumaFixture other;
                if (!seen.TryGetValue(key, out other)) { seen[key] = f; continue; }
                bool swap = f.decoration && !other.decoration; if (swap) seen[key] = f;
                twice.Add(swap ? other.gameObject : f.gameObject);
            }
            var arena = GameObject.Find("LumaRig Arena"); var boxes = new HashSet<string>();
            if (arena != null) for (int i = 0; i < arena.transform.childCount; i++) { var t = arena.transform.GetChild(i); if ((t.gameObject.name == "Backstage wall" || t.gameObject.name == "Backstage step") && !boxes.Add(Place(t) + t.gameObject.name)) twice.Add(t.gameObject); }
            twice.RemoveAll(g => PrefabUtility.IsPartOfPrefabInstance(g) && !PrefabUtility.IsOutermostPrefabInstanceRoot(g)); // Unity does not let go of those
            return twice;
        }
        static string Place(Transform t) { return Whole(t.position * 500) + Whole(t.up * 200) + Whole(t.forward * 200); }

        static string Whole(Vector3 v) { return Mathf.RoundToInt(v.x) + " " + Mathf.RoundToInt(v.y) + " " + Mathf.RoundToInt(v.z) + " "; }

        public static void RemoveDoubled()
        {
            var twice = Doubled();
            foreach (var g in twice) Undo.DestroyObjectImmediate(g);
            Debug.Log("[LumaRig] Removed " + twice.Count + " doubled objects. Ctrl+Z brings them back.");
            LightBlocking.Measure(false); StageMap.Refresh();
        }

        public static bool AreasConnected()
        {
            var areas = Object.FindObjectsOfType<LumaStageArea>();
            if (areas.Length == 0) return false;
            foreach (var c in Object.FindObjectsOfType<LumaConsole>())
            {
                if (c.stageAreas == null || c.stageAreas.Length != areas.Length) return false;
                foreach (var a in areas) if (System.Array.IndexOf(c.stageAreas, a.transform) < 0) return false;
            }
            return true;
        }

        public static void ConnectAreas()
        {
            var areas = Object.FindObjectsOfType<LumaStageArea>(); var list = new Transform[areas.Length];
            for (int i = 0; i < areas.Length; i++) list[i] = areas[i].transform;
            foreach (var c in Object.FindObjectsOfType<LumaConsole>())
            {
                Undo.RecordObject(c, "Connect stage areas");
                c.stageAreas = list;
                UdonSharpEditorUtility.CopyProxyToUdon(c); EditorUtility.SetDirty(c);
            }
        }

        public static bool HasPerformerButton() { foreach (var b in Object.FindObjectsOfType<LumaButton>()) if (b.action == "Perform") return true; return false; }

        /// <summary>Button for the stage: the lights follow whoever presses it. Needs a console.</summary>
        public static GameObject PerformerButton(Transform parent, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject("LumaRig Performer Button");
            Undo.RegisterCreatedObjectUndo(go, "Add performer button");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot;
            ConsoleBuilder.BuildPerformer(go.transform, Object.FindObjectOfType<LumaConsole>());
            return go;
        }

        /// <summary>Personal settings. Uses the world's bloom if there is any.</summary>
        public static LumaPanel Panel(Transform parent, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject("LumaRig Settings Panel");
            Undo.RegisterCreatedObjectUndo(go, "Add settings panel");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot;
            var p = go.AddUdonSharpComponent<LumaPanel>();
            ConsoleBuilder.Build(p);
            BloomSetup.Connect();
            return p;
        }

        public static FixtureDef Find(string name) { return FixtureLibrary.All.Find(d => d.name == name); }

        /// <summary>Stands a fixture upside down on a floor, light going up.</summary>
        public static LumaFixture Floor(Transform parent, FixtureDef d, Vector3 pos, int group)
        {
            var f = Fixture(d, parent, pos, Quaternion.Euler(0, 0, 180));
            f.group = group; Save(f);
            return f;
        }
    }
}
