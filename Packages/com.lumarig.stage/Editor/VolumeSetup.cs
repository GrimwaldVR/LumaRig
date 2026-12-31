#if LUMARIG_LIGHT_VOLUMES
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;
using VRCLightVolumes;
using VRCLightVolumes.Editor;

namespace LumaRig.EditorTools
{
    /// <summary>
    /// Light of the rig for VRC Light Volumes (3.0 or newer): one additive volume over the whole rig, without a bake. Its place in the atlas is
    /// only reserved, and LumaVolume.shader writes the light of all lamps that LumaGlow knows into it while the world runs. However many lights hang there,
    /// it stays one volume. This file is only compiled when the package is in the project, see LumaRig.Editor.asmdef.
    /// </summary>
    [InitializeOnLoad]
    public static class VolumeSetup
    {
        public const string Name = "LumaRig Light Volume";
        const float Voxel = 0.6f;
        static VolumeSetup() { EditorApplication.update += Watch; }

        public static LightVolumeInstance Find()
        {
            foreach (var v in Object.FindObjectsOfType<LightVolumeInstance>()) if (v.gameObject.name == Name) return v;
            return null;
        }
        static LightVolumeManager Manager(LightVolumeInstance v) { return v.LightVolumeManager != null ? v.LightVolumeManager : Object.FindObjectOfType<LightVolumeManager>(); }

        static Material Maker { get { return LumaAssets.Material("Hidden/LumaRig/Volume", "Luma Volume"); } }
        static CustomRenderTexture Target()
        {
            string path = LumaAssets.Root + "/Light Volume Atlas.asset";
            var t = AssetDatabase.LoadAssetAtPath<CustomRenderTexture>(path);
            if (t == null)
            {
                LumaAssets.Folder(LumaAssets.Root);
                // Light Volumes gives it the size of the atlas
                t = new CustomRenderTexture(16, 16, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { dimension = UnityEngine.Rendering.TextureDimension.Tex3D, volumeDepth = 16, updateMode = CustomRenderTextureUpdateMode.Realtime, initializationMode = CustomRenderTextureUpdateMode.OnLoad, initializationColor = Color.black, wrapMode = TextureWrapMode.Clamp };
                t.material = Maker; AssetDatabase.CreateAsset(t, path);
            }
            if (t.material != Maker) { t.material = Maker; EditorUtility.SetDirty(t); }
            return t;
        }

        /// <summary>What is still missing. Null when the light arrives.</summary>
        public static string Problem()
        {
            var v = Find(); if (v == null) return "Optional. Avatars, and every material with light volumes, take the light of the show. One volume for the whole rig, live, without a bake.";
            var m = Manager(v);
            if (m == null) return "The Light Volume Manager is missing.";
            if (Object.FindObjectOfType<LumaGlow>() == null) return "The stage glow was taken away. The volume gets its light from it.";
            if (m.LightVolumeAtlasBase == null || v.BoundsUvwMin0.w <= 0) return "The atlas of the light volumes is not packed yet. This takes a few seconds; press the button if it stays like this.";
            if (!m.Editor.ContainsPostProcessor(Target())) return "The light of the rig is not connected to the light volumes.";
            return null;
        }

        public static void Add()
        {
            if (string.IsNullOrEmpty(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path)) { EditorUtility.DisplayDialog("LumaRig", "Please save the scene first. Light Volumes keeps its data next to it.", "OK"); return; }
            var glow = Object.FindObjectOfType<LumaGlow>(); if (glow == null) glow = GlowSetup.Add();
            var v = Find(); bool made = v == null;
            if (made)
            {
                // the menu of Light Volumes, because it also makes and connects the manager
                Selection.activeGameObject = null;
                if (EditorApplication.ExecuteMenuItem("GameObject/Light Volume") && Selection.activeGameObject != null) v = Selection.activeGameObject.GetComponent<LightVolumeInstance>();
                if (v == null) { Debug.LogError("[LumaRig] Light Volumes did not make a volume. Check the Console for errors of that package."); return; }
                v.gameObject.name = Name;
            }
            var m = Manager(v); if (m == null) { Debug.LogError("[LumaRig] The scene has no Light Volume Manager."); return; }
            Undo.RecordObject(v, "Light volume of the rig");
            v.IsAdditive = true; v.Bake = false; v.ReserveUVSpace = true; v.AdaptiveResolution = false; v.IsDynamic = false; v.Color = Color.white; v.SmoothBlending = 0.5f; if (made) v.Intensity = 2.5f;
            if (v.LightVolumeManager == null) v.LightVolumeManager = m;
            if (made || Automatic(v, glow)) Place(v, glow); v.Resolution = Points(Now(v).size); Save(v);
            m.Editor.RegisterPostProcessor(Target());
            m.Editor.GenerateAtlas(); // runs in the background, Watch() does the rest
            Selection.activeGameObject = v.gameObject;
        }

        public static void Remove()
        {
            var v = Find(); if (v == null) return;
            var m = Manager(v); if (m != null) m.Editor.UnregisterPostProcessor(Target());
            Undo.DestroyObjectImmediate(v.gameObject);
        }

        static void Save(LightVolumeInstance v) { v.UpdateTransform(); EditorUtility.SetDirty(v); UdonSharpEditorUtility.CopyProxyToUdon(v); }

        /// <summary>The lamps, and the room they hang in: everything solid that touches the box around the lamps.</summary>
        static Bounds Room(LumaGlow glow)
        {
            var lamps = new Bounds(glow.low + glow.size / 2, glow.size); var all = lamps;
            foreach (var r in Object.FindObjectsOfType<MeshRenderer>())
            {
                var b = r.bounds; if (Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) > 120 || !b.Intersects(lamps)) continue; // no sky domes
                if (r.GetComponentInParent<LumaFixture>() != null || r.GetComponentInParent<Rigidbody>() != null) continue; // a light itself has very large bounds
                all.Encapsulate(b);
            }
            return all;
        }
        static bool Near(Vector3 a, Vector3 b) { return (a - b).sqrMagnitude < 0.0004f; }
        static Bounds Now(LightVolumeInstance v) { var s = v.transform.lossyScale; return new Bounds(v.transform.position, new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z))); }

        /// <summary>False as soon as somebody gave the volume another size or place than LumaRig did. Then it stays theirs.</summary>
        public static bool Automatic(LightVolumeInstance v, LumaGlow glow)
        {
            var b = Now(v);
            if (glow.volumeSize == Vector3.zero) return Near(b.min, glow.low) && Near(b.size, glow.size); // made before 0.8.6 b, around the lamps only
            return Near(b.min, glow.volumeLow) && Near(b.size, glow.volumeSize);
        }

        /// <summary>Around the room, and from now on LumaRig keeps it there.</summary>
        static void Place(LightVolumeInstance v, LumaGlow glow)
        {
            var t = v.transform; var b = Room(glow);
            if (Near(b.min, glow.volumeLow) && Near(b.size, glow.volumeSize) && Near(Now(v).min, b.min) && Near(Now(v).size, b.size)) return; // already there
            Undo.RecordObject(t, "Light volume of the rig"); Undo.RecordObject(glow, "Light volume of the rig");
            if (t.parent != null) t.SetParent(null);
            t.position = b.center; t.rotation = Quaternion.identity; t.localScale = b.size; glow.volumeLow = b.min; glow.volumeSize = b.size;
            EditorUtility.SetDirty(t); EditorUtility.SetDirty(glow); UdonSharpEditorUtility.CopyProxyToUdon(glow);
        }
        public static void Fit() { var v = Find(); var glow = Object.FindObjectOfType<LumaGlow>(); if (v != null && glow != null) { Place(v, glow); Save(v); } }

        /// <summary>One point for about every 0.6 m, fewer in large rooms.</summary>
        static Vector3Int Points(Vector3 size) { return new Vector3Int(Mathf.Clamp(Mathf.RoundToInt(size.x / Voxel), 4, 48), Mathf.Clamp(Mathf.RoundToInt(size.y / Voxel), 4, 20), Mathf.Clamp(Mathf.RoundToInt(size.z / Voxel), 4, 48)); }

        static bool Set(Material m, string name, Vector4 value) { if (m.GetVector(name) == value) return false; m.SetVector(name, value); return true; }

        static double next; static int seenMark; static Bounds seen;
        static void Watch()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now < next || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || LumaAssets.Outdated) return;
            next = now + 1;
            var v = Find(); if (v == null) return;
            var m = Manager(v); var glow = Object.FindObjectOfType<LumaGlow>(); if (m == null || glow == null) return;
            // follows the rig when lights are added or moved, until somebody sets the bounds by hand
            if (glow.mark != seenMark || glow.volumeSize == Vector3.zero) { seenMark = glow.mark; if (Automatic(v, glow)) Place(v, glow); else if (glow.volumeSize == Vector3.zero) { glow.volumeSize = Vector3.one * -1; EditorUtility.SetDirty(glow); } }
            if (v.transform.rotation != Quaternion.identity) v.transform.rotation = Quaternion.identity; // the light is stored along the axes of the world
            var box = Now(v); bool moved = !Near(box.center, seen.center) || !Near(box.size, seen.size); seen = box;
            if (moved) Save(v);
            else if (GUIUtility.hotControl == 0 && v.Resolution != Points(box.size)) { v.Resolution = Points(box.size); Save(v); m.Editor.GenerateAtlas(); return; } // not while a handle is dragged
            if (m.LightVolumeAtlasBase == null || v.BoundsUvwMin0.w <= 0) return;
            // the atlas can be packed again at any time, by a bake for example. Then the blocks are somewhere else
            var maker = Maker; bool changed = Set(maker, "_At0", v.BoundsUvwMin0);
            changed |= Set(maker, "_At1", v.BoundsUvwMin1); changed |= Set(maker, "_At2", v.BoundsUvwMin2); changed |= Set(maker, "_Low", box.min); changed |= Set(maker, "_Size", box.size);
            if (changed) EditorUtility.SetDirty(maker);
            var target = Target();
            if (!m.Editor.ContainsPostProcessor(target)) m.Editor.RegisterPostProcessor(target);
            else if (m.LightVolumeAtlas == m.LightVolumeAtlasBase) m.Editor.RefreshPostProcessors();
        }
    }
}
#endif
