using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LumaRig.EditorTools
{
    /// <summary>
    /// Makes light stop at walls, whichever side you look from. From every fixture this renders the distance to its surroundings
    /// and stores it as one small map per fixture, which the light shaders read. Nothing is computed at runtime.
    /// Fixtures, trusses, transparent surfaces, players and movable props do not block light.
    /// </summary>
    [InitializeOnLoad]
    public static class LightBlocking
    {
        public const int Size = 96;     // map width and height, same as LR_BLOCK in LumaCore
        const int Face = 192, MaxMaps = 2048;

        static LightBlocking()
        {
            EditorApplication.update += Watch;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaved += scene => Rest();
        }

        // Saving or importing makes Unity load the maps again. The shaders then hold an empty texture and light runs through the
        // walls, although every light is still measured. Handing the maps over again is all it takes.
        class Reloaded : AssetPostprocessor
        {
            static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
            {
                foreach (string path in imported) if (path.StartsWith(Folder)) { Rest(); return; }
            }
        }
        static void Rest()
        {
            next = EditorApplication.timeSinceStartup + 2; last = Vector3.zero; // nothing is measured until Unity has settled
            EditorApplication.delayCall -= Restore; EditorApplication.delayCall += Restore;
        }

        /// <summary>Shows the maps that are already there to the lights again. Measures nothing.</summary>
        public static void Restore()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Texture2DArray maps = null;
            foreach (var f in Fixtures())
            {
                if (f.blocking == null && f.blockSlot > 0) // the link was lost, the map was not
                {
                    if (maps == null) maps = AssetDatabase.LoadAssetAtPath<Texture2DArray>(PathOf(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name));
                    if (maps != null && maps.width == Size && f.blockSlot + Mathf.Max(f.blockCount, 1) - 1 <= maps.depth) f.blocking = maps;
                }
                f.Apply();
            }
            SceneView.RepaintAll();
        }
        const string Folder = LumaAssets.Root + "/Light Blocking";
        static string PathOf(string scene) { return Folder + "/" + (string.IsNullOrEmpty(scene) ? "Unsaved scene" : scene) + ".asset"; }

        public static bool Auto { get { return EditorPrefs.GetBool("LumaRig.AutoBlocking", true); } set { if (value != Auto) EditorPrefs.SetBool("LumaRig.AutoBlocking", value); } }

        static bool Usable(LumaFixture f) { return f.renderers != null && f.renderers.Length > 1 && f.renderers[1] != null; }
        static bool Fresh(LumaFixture f)
        {
            int count; float down, step; Way(f, out down, out count, out step);
            return f.blocking != null && f.blockSlot > 0 && Mathf.Max(f.blockCount, 1) == count && (count < 2 || Mathf.Abs(f.blockStep - step) < 0.001f)
                && (f.transform.TransformPoint(f.blockLocal) - Vector3.up * down - f.blockOrigin).sqrMagnitude < 0.0004f;
        }

        /// <summary>A light on a moving truss is measured about every 0.7 m of its way.</summary>
        static void Way(LumaFixture f, out float down, out int count, out float step)
        {
            var mover = f.GetComponentInParent<LumaMover>(); down = 0; count = 1; step = 0;
            if (mover == null || mover.down + mover.up < 0.05f) return;
            down = mover.down; count = Mathf.Clamp(Mathf.CeilToInt((mover.down + mover.up) / 0.7f) + 1, 2, 16); step = (mover.down + mover.up) / (count - 1);
        }
        static int Maps(LumaFixture f) { float down, step; int count; Way(f, out down, out count, out step); return count; }

        /// <summary>Gives every fixture its map numbers, in one row for each. False when the set has no room left.</summary>
        static bool Number(List<LumaFixture> work, HashSet<int> used, int size, List<int> slots)
        {
            slots.Clear(); int slot = 1;
            foreach (var f in work)
            {
                int count = Maps(f), free = 0;
                while (free < count) { if (used.Contains(slot + free)) { slot += free + 1; free = 0; } else free++; }
                if (slot + count - 1 > size) return false;
                slots.Add(slot); slot += count;
            }
            return true;
        }

        static List<LumaFixture> Fixtures()
        {
            var list = new List<LumaFixture>();
            foreach (var f in Object.FindObjectsOfType<LumaFixture>(true)) if (Usable(f)) list.Add(f);
            return list;
        }

        /// <summary>Fixtures that were never measured, or moved since.</summary>
        public static int Waiting { get { int n = 0; foreach (var f in Fixtures()) if (!Fresh(f)) n++; return n; } }

        // ---------------- automatic ----------------
        static double next;
        static Vector3 last, tried;
        static void Watch()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 0.7;
            if (!Auto || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || LumaAssets.Outdated) return;
            Vector3 sum = Vector3.zero; int n = 0; LumaFixture first = null;
            foreach (var f in Fixtures()) if (!Fresh(f)) { if (first == null) first = f; n++; sum += f.transform.position + Vector3.one * n; }
            bool settled = n > 0 && sum == last; // wait until nothing is being dragged
            last = sum;
            if (settled && sum != tried) { tried = sum; Debug.Log("[LumaRig] Measuring walls for " + n + (n == 1 ? " light" : " lights") + ", because " + Why(first), first); Measure(false); } // never loops on something it cannot measure
        }

        static string Why(LumaFixture f)
        {
            if (f.blockSlot < 1) return "'" + f.name + "' is new.";
            if (f.blocking == null) return "'" + f.name + "' lost its map.";
            float down, step; int count; Way(f, out down, out count, out step);
            if (Mathf.Max(f.blockCount, 1) != count || count > 1 && Mathf.Abs(f.blockStep - step) >= 0.001f) return "the way of the truss of '" + f.name + "' has changed.";
            return "'" + f.name + "' has moved by " + (f.transform.TransformPoint(f.blockLocal) - Vector3.up * down - f.blockOrigin).magnitude.ToString("0.00") + " m.";
        }

        // ---------------- measuring ----------------
        /// <param name="all">False: only fixtures that are new or have moved.</param>
        public static void Measure(bool all)
        {
            var fixtures = Fixtures();
            var work = new List<LumaFixture>(); var used = new HashSet<int>();
            Texture2DArray maps = null;
            foreach (var f in fixtures) if (maps == null) maps = f.blocking as Texture2DArray;
            if (maps != null && (maps.width != Size || !maps.isReadable)) maps = null;
            foreach (var f in fixtures)
                if (!all && maps != null && f.blocking == maps && Fresh(f)) for (int i = 0; i < Maps(f); i++) used.Add(f.blockSlot + i); else work.Add(f);
            if (work.Count == 0) return;
            int total = 0; foreach (var f in fixtures) total += Maps(f);
            if (total > MaxMaps) { Debug.LogWarning("[LumaRig] Light blocking supports " + MaxMaps + " fixtures per scene, and a light on a moving truss counts once for every 0.7 m it travels. This scene has " + total + "."); return; }
            var shader = Shader.Find("Hidden/LumaRig/Surroundings");
            if (shader == null) { Debug.LogError("[LumaRig] The shader 'Hidden/LumaRig/Surroundings' was not found."); return; }

            var slots = new List<int>();
            if (maps == null || !Number(work, used, maps.depth, slots))
            {
                maps = Create(Mathf.Min(MaxMaps, (total / 16 + 1) * 16));
                work = fixtures; used.Clear(); Number(work, used, maps.depth, slots);
            }

            var hidden = HideNonBlockers();
            var target = new RenderTexture(Face, Face, 24, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear);
            var read = new Texture2D(Face, Face, TextureFormat.RFloat, false, true);
            var go = EditorUtility.CreateGameObjectWithHideFlags("LumaRig Surroundings Camera", HideFlags.HideAndDontSave, typeof(Camera));
            var active = RenderTexture.active; float lod = QualitySettings.lodBias;
            try
            {
                QualitySettings.lodBias = 100;
                var cam = go.GetComponent<Camera>();
                cam.enabled = false; cam.fieldOfView = 90; cam.aspect = 1; cam.nearClipPlane = 0.02f;
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear;
                cam.allowMSAA = false; cam.allowHDR = true; cam.useOcclusionCulling = false; cam.renderingPath = RenderingPath.Forward;
                cam.cullingMask = ~LayerMask.GetMask("TransparentFX", "UI", "Player", "PlayerLocal", "UiMenu", "Pickup", "PickupNoEnvironment", "MirrorReflection", "InternalUI");
                cam.targetTexture = target;

                var faces = new float[6][];
                for (int i = 0; i < 6; i++) faces[i] = new float[Face * Face];
                for (int n = 0; n < work.Count; n++)
                {
                    if (work.Count > 12) EditorUtility.DisplayProgressBar("LumaRig", "Measuring where light is blocked", (float)n / work.Count);
                    var f = work[n];
                    float down, step; int count; Way(f, out down, out count, out step);
                    f.blockLocal = LightCentre(f);
                    f.blockOrigin = f.transform.TransformPoint(f.blockLocal) - Vector3.up * down;
                    f.blocking = maps; f.blockSlot = slots[n]; f.blockCount = count; f.blockStep = step;
                    cam.farClipPlane = Mathf.Max(5, f.length * f.transform.lossyScale.y * 1.1f + 2);
                    for (int k = 0; k < count; k++)
                    {
                        go.transform.position = f.blockOrigin + Vector3.up * (step * k);
                        for (int i = 0; i < 6; i++)
                        {
                            go.transform.rotation = Quaternion.LookRotation(Forward[i], Up[i]);
                            cam.RenderWithShader(shader, "");
                            RenderTexture.active = target;
                            read.ReadPixels(new Rect(0, 0, Face, Face), 0, 0, false);
                            read.GetRawTextureData<float>().CopyTo(faces[i]);
                        }
                        maps.SetPixelData(Unfold(faces, Face, Size), 0, slots[n] - 1 + k);
                    }
                }
                maps.Apply(false);
                EditorUtility.SetDirty(maps);
            }
            finally
            {
                foreach (var r in hidden) if (r != null) r.forceRenderingOff = false;
                QualitySettings.lodBias = lod;
                RenderTexture.active = active;
                Object.DestroyImmediate(go); target.Release(); Object.DestroyImmediate(target); Object.DestroyImmediate(read);
                EditorUtility.ClearProgressBar();
            }
            AssetDatabase.SaveAssetIfDirty(maps); // right away, so saving the scene does not touch it again
            foreach (var f in work) LumaSpawner.Save(f);
            Rest();
            StageMap.Refresh(); // the same lights moved on the desk's stage view
            if (!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
            SceneView.RepaintAll();
        }

        static Texture2DArray Create(int count)
        {
            var maps = new Texture2DArray(Size, Size, count, TextureFormat.RHalf, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            LumaAssets.Folder(Folder);
            string path = PathOf(scene);
            if (string.IsNullOrEmpty(scene)) path = AssetDatabase.GenerateUniqueAssetPath(path); // another scene may still use the last one
            else AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(maps, path);
            return maps;
        }

        static List<Renderer> HideNonBlockers()
        {
            var list = new List<Renderer>();
            foreach (var r in Object.FindObjectsOfType<Renderer>())
            {
                if (r.forceRenderingOff) continue;
                bool solid = (r is MeshRenderer) && r.shadowCastingMode != ShadowCastingMode.ShadowsOnly
                    && r.GetComponentInParent<LumaFixture>() == null && r.GetComponentInParent<LumaTruss>() == null && r.GetComponentInParent<Rigidbody>() == null;
                if (solid)
                {
                    solid = false;
                    foreach (var m in r.sharedMaterials) if (m != null && m.renderQueue <= 2500) solid = true;
                }
                if (solid) continue;
                r.forceRenderingOff = true;
                list.Add(r);
            }
            return list;
        }

        /// <summary>The point the light comes from: the pivot of a moving head, the middle of the lenses otherwise.</summary>
        static Vector3 LightCentre(LumaFixture f)
        {
            var filter = f.renderers[1].GetComponent<MeshFilter>();
            var at = new List<Vector4>(); var pivot = new List<Vector4>();
            if (filter != null && filter.sharedMesh != null) { filter.sharedMesh.GetUVs(1, at); filter.sharedMesh.GetUVs(3, pivot); }
            if (at.Count == 0) return Vector3.zero;
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < at.Count; i++) { Vector4 p = i < pivot.Count && pivot[i].w > 1.5f ? pivot[i] : at[i]; sum += new Vector3(p.x, p.y, p.z); }
            return sum / at.Count;
        }

        // ---------------- six square views to one unfolded octahedron ----------------
        public static readonly Vector3[] Forward = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        public static readonly Vector3[] Up = { Vector3.up, Vector3.up, Vector3.back, Vector3.forward, Vector3.up, Vector3.up };

        /// <summary>Faces hold 1 / depth, bottom row first. The result holds 1 / (|x| + |y| + |z|) as half floats; LRLit in LumaCore reads it.</summary>
        public static ushort[] Unfold(float[][] faces, int face, int size)
        {
            var map = new ushort[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x * 2f / (size - 1) - 1, v = y * 2f / (size - 1) - 1, down = 1 - Mathf.Abs(u) - Mathf.Abs(v);
                    Vector3 p = down >= 0 ? new Vector3(u, -down, v) : new Vector3((1 - Mathf.Abs(v)) * (u >= 0 ? 1 : -1), -down, (1 - Mathf.Abs(u)) * (v >= 0 ? 1 : -1));
                    float ax = Mathf.Abs(p.x), ay = Mathf.Abs(p.y), az = Mathf.Abs(p.z);
                    int i = ax >= ay && ax >= az ? (p.x > 0 ? 0 : 1) : ay >= az ? (p.y > 0 ? 2 : 3) : (p.z > 0 ? 4 : 5);
                    float depth = Vector3.Dot(p, Forward[i]);
                    float px = Mathf.Clamp((Vector3.Dot(p, Vector3.Cross(Up[i], Forward[i])) / depth * 0.5f + 0.5f) * face - 0.5f, 0, face - 1.001f);
                    float py = Mathf.Clamp((Vector3.Dot(p, Up[i]) / depth * 0.5f + 0.5f) * face - 0.5f, 0, face - 1.001f);
                    int ix = (int)px, iy = (int)py; float fx = px - ix, fy = py - iy;
                    var f = faces[i]; int k = iy * face + ix;
                    float inv = Mathf.Lerp(Mathf.Lerp(f[k], f[k + 1], fx), Mathf.Lerp(f[k + face], f[k + face + 1], fx), fy);
                    map[y * size + x] = Mathf.FloatToHalf(inv * depth);
                }
            return map;
        }
    }
}
