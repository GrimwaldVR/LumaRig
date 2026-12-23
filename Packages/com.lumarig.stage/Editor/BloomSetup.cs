using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace LumaRig.EditorTools
{
    /// <summary>Finds out why bloom would not show in VRChat, and wires it up.</summary>
    public static class BloomSetup
    {
        static Camera WorldCamera()
        {
            var world = Object.FindObjectOfType<VRC.SDKBase.VRC_SceneDescriptor>();
            if (world != null && world.ReferenceCamera != null) return world.ReferenceCamera.GetComponent<Camera>();
            return Camera.main;
        }
        static Bloom BloomOf(PostProcessVolume v)
        {
            Bloom b;
            return v.sharedProfile != null && v.sharedProfile.TryGetSettings(out b) ? b : null;
        }
        static bool Works(PostProcessVolume v, PostProcessLayer layer)
        {
            var b = BloomOf(v);
            return v.enabled && v.gameObject.activeInHierarchy && v.isGlobal && b != null && b.active && b.enabled.value && b.intensity.value > 0 && (layer.volumeLayer.value & (1 << v.gameObject.layer)) != 0;
        }

        /// <summary>The volume that gives this world its bloom, or null.</summary>
        public static PostProcessVolume Volume()
        {
            var cam = WorldCamera(); var layer = cam == null ? null : cam.GetComponent<PostProcessLayer>();
            if (layer == null) return null;
            foreach (var v in Object.FindObjectsOfType<PostProcessVolume>()) if (Works(v, layer)) return v;
            return null;
        }

        /// <summary>Null when bloom works, otherwise what is missing.</summary>
        public static string Problem()
        {
            var cam = WorldCamera();
            if (cam == null) return "There is no camera set as Reference Camera on the VRCWorld object.";
            var world = Object.FindObjectOfType<VRC.SDKBase.VRC_SceneDescriptor>();
            if (world != null && world.ReferenceCamera == null) return "The VRCWorld object has no Reference Camera, so VRChat ignores the camera's effects.";
            if (!cam.allowHDR) return "HDR is off on the camera, so nothing is bright enough to bloom.";
            var layer = cam.GetComponent<PostProcessLayer>();
            if (layer == null || !layer.enabled) return "The camera has no Post-process Layer.";
            if (layer.volumeLayer.value == 0) return "The camera's Post-process Layer looks at no layer.";
            var good = Volume();
            if (good != null)
            {
                float t = BloomOf(good).threshold.value;
                return t > 1.5f ? "The bloom threshold is " + t.ToString("0.#") + ". Only the very brightest spots reach that; about 1 suits these lights." : null;
            }
            foreach (var v in Object.FindObjectsOfType<PostProcessVolume>())
                if (BloomOf(v) != null && (layer.volumeLayer.value & (1 << v.gameObject.layer)) == 0)
                    return "'" + v.name + "' is on the layer '" + LayerMask.LayerToName(v.gameObject.layer) + "', but the camera only looks for effects on another layer.";
            return "There is no global volume with bloom.";
        }

        public static void Fix()
        {
            var cam = WorldCamera();
            if (cam == null) { Debug.LogWarning("[LumaRig] Add a camera and set it as Reference Camera on the VRCWorld object first."); return; }
            var world = Object.FindObjectOfType<VRC.SDKBase.VRC_SceneDescriptor>();
            if (world != null && world.ReferenceCamera == null) { Undo.RecordObject(world, "Set up bloom"); world.ReferenceCamera = cam.gameObject; EditorUtility.SetDirty(world); }
            Undo.RecordObject(cam, "Set up bloom"); cam.allowHDR = true;

            var layer = cam.GetComponent<PostProcessLayer>();
            if (layer == null)
            {
                layer = Undo.AddComponent<PostProcessLayer>(cam.gameObject);
                foreach (var guid in AssetDatabase.FindAssets("t:PostProcessResources")) { layer.Init(AssetDatabase.LoadAssetAtPath<PostProcessResources>(AssetDatabase.GUIDToAssetPath(guid))); break; }
                layer.volumeTrigger = cam.transform;
            }
            Undo.RecordObject(layer, "Set up bloom");
            layer.enabled = true;
            int number = -1;
            for (int i = 0; i < 32 && number < 0; i++) if ((layer.volumeLayer.value & (1 << i)) != 0) number = i;
            if (number < 0) { number = EffectsLayer(); layer.volumeLayer = 1 << number; }
            EditorUtility.SetDirty(layer);

            PostProcessVolume volume = Volume();
            if (volume == null) foreach (var v in Object.FindObjectsOfType<PostProcessVolume>()) if (volume == null && BloomOf(v) != null) volume = v;
            if (volume == null)
            {
                var go = new GameObject("LumaRig Bloom");
                Undo.RegisterCreatedObjectUndo(go, "Set up bloom");
                volume = go.AddComponent<PostProcessVolume>();
                string path = LumaAssets.Root + "/Bloom.asset";
                var profile = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(path);
                if (profile == null)
                {
                    LumaAssets.Folder(LumaAssets.Root);
                    profile = ScriptableObject.CreateInstance<PostProcessProfile>();
                    AssetDatabase.CreateAsset(profile, path);
                    var made = profile.AddSettings<Bloom>();
                    made.enabled.Override(true); made.intensity.Override(1); made.threshold.Override(0.9f); made.softKnee.Override(0.5f); made.diffusion.Override(6.5f);
                    AssetDatabase.AddObjectToAsset(made, profile);
                    EditorUtility.SetDirty(profile); AssetDatabase.SaveAssets();
                }
                volume.sharedProfile = profile;
            }
            Undo.RecordObject(volume, "Set up bloom"); Undo.RecordObject(volume.gameObject, "Set up bloom");
            volume.enabled = true; volume.isGlobal = true; volume.weight = 1;
            volume.gameObject.SetActive(true); volume.gameObject.layer = number;
            EditorUtility.SetDirty(volume);
            var bloom = BloomOf(volume);
            Undo.RecordObject(bloom, "Set up bloom");
            bloom.active = true; bloom.enabled.Override(true);
            if (bloom.threshold.value > 1.5f || bloom.intensity.value <= 0) { bloom.threshold.Override(0.9f); bloom.intensity.Override(1); }
            EditorUtility.SetDirty(bloom);
            Connect();
            UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        }

        /// <summary>Links the settings panel to the bloom volume and to the console.</summary>
        public static void Connect()
        {
            var panel = Object.FindObjectOfType<LumaPanel>();
            if (panel != null)
            {
                var volume = Volume();
                if (panel.bloomVolume == null && volume != null) panel.bloomVolume = volume;
                UdonSharpEditor.UdonSharpEditorUtility.CopyProxyToUdon(panel); EditorUtility.SetDirty(panel);
            }
            foreach (var c in Object.FindObjectsOfType<LumaConsole>())
            {
                if (c.panel == panel) continue;
                c.panel = panel;
                UdonSharpEditor.UdonSharpEditorUtility.CopyProxyToUdon(c); EditorUtility.SetDirty(c);
            }
        }

        /// <summary>A layer named PostProcessing. VRChat keeps 0 to 21 for itself.</summary>
        static int EffectsLayer()
        {
            for (int i = 22; i < 32; i++) if (LayerMask.LayerToName(i).StartsWith("PostProcess")) return i;
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tags.FindProperty("layers");
            for (int i = 22; i < 32; i++)
            {
                var entry = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(entry.stringValue)) continue;
                entry.stringValue = "PostProcessing"; tags.ApplyModifiedProperties();
                return i;
            }
            return 22;
        }
    }
}
