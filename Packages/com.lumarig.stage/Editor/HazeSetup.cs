using UdonSharpEditor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LumaRig.EditorTools
{
    /// <summary>Puts the object into the scene that draws all beams together at a smaller size.</summary>
    [InitializeOnLoad]
    public static class HazeSetup
    {
        const string Name = "LumaRig Fast Haze (keep)";

        // It only works while the world runs. After play mode the Scene view goes back to drawing beams one by one.
        static HazeSetup()
        {
            EditorApplication.playModeStateChanged += state => { if (state == PlayModeStateChange.EnteredEditMode) Shader.SetGlobalFloat("_UdonLRHaze", 0); };
        }

        public static bool Ready
        {
            get
            {
                var h = Object.FindObjectOfType<LumaHaze>();
                var r = h == null ? null : h.GetComponent<MeshRenderer>();
                return r != null && r.enabled && r.sharedMaterials.Length == 2 && r.sharedMaterials[0] != null && r.sharedMaterials[1] != null;
            }
        }

        /// <summary>Adds the object, or repairs it. Does nothing in a scene that has it.</summary>
        public static void Ensure()
        {
            if (Ready) return;
            var h = Object.FindObjectOfType<LumaHaze>();
            if (h == null)
            {
                var go = new GameObject(Name, typeof(MeshFilter), typeof(MeshRenderer));
                Undo.RegisterCreatedObjectUndo(go, "Add fast haze");
                h = go.AddUdonSharpComponent<LumaHaze>();
            }
            // a square that the shaders stretch over the view; the bounds keep it from ever being culled
            h.GetComponent<MeshFilter>().sharedMesh = LumaAssets.Mesh("Fast Haze", () =>
            {
                var m = new Mesh { name = "Fast Haze" };
                m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) };
                m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                m.bounds = new Bounds(Vector3.zero, Vector3.one * 20000);
                return m;
            });
            var r = h.GetComponent<MeshRenderer>();
            r.enabled = true;
            r.sharedMaterials = new[] { LumaAssets.Material("Hidden/LumaRig/Haze Start", "Luma Haze Start"), LumaAssets.Material("Hidden/LumaRig/Haze End", "Luma Haze End") };
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.allowOcclusionWhenDynamic = false;
            UdonSharpEditorUtility.CopyProxyToUdon(h);
            EditorUtility.SetDirty(r);
        }
    }
}
