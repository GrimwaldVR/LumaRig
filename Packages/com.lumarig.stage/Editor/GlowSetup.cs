using System.Collections.Generic;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;

namespace LumaRig.EditorTools
{
    /// <summary>Stage glow: trusses take the color of the lamps around them. Keeps the list of lamps up to date and shows it while editing.</summary>
    [InitializeOnLoad]
    public static class GlowSetup
    {
        const int Most = 128;
        static GlowSetup() { EditorApplication.update += Watch; }

        static RenderTexture Texture(string name, int width, int height, RenderTextureFormat format, FilterMode filter)
        {
            string path = LumaAssets.Root + "/" + name + ".renderTexture";
            var t = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
            if (t != null && t.width == width && t.height == height) return t;
            LumaAssets.Folder(LumaAssets.Root);
            t = new RenderTexture(width, height, 0, format, RenderTextureReadWrite.Linear) { wrapMode = TextureWrapMode.Clamp, filterMode = filter };
            AssetDatabase.CreateAsset(t, path);
            return t;
        }

        public static LumaGlow Add()
        {
            var g = Object.FindObjectOfType<LumaGlow>();
            if (g == null)
            {
                var go = new GameObject("LumaRig Stage Glow"); Undo.RegisterCreatedObjectUndo(go, "Add stage glow");
                g = go.AddUdonSharpComponent<LumaGlow>();
            }
            g.lamps = Texture("Glow Lamps", 128, 3, RenderTextureFormat.ARGBFloat, FilterMode.Point);
            g.grid = Texture("Glow Map", 48 * 5, 48 * 4 * 3, RenderTextureFormat.ARGBHalf, FilterMode.Bilinear); // same numbers as in LumaGlow.cginc
            g.maker = LumaAssets.Material("Hidden/LumaRig/Glow", "Luma Glow");
            Metal(true);
            Collect(g);
            return g;
        }

        public static void Remove()
        {
            foreach (var g in Object.FindObjectsOfType<LumaGlow>()) Undo.DestroyObjectImmediate(g.gameObject);
            Metal(false);
            Shader.SetGlobalVector("_UdonLRGlowMin", Vector4.zero);
            SceneView.RepaintAll();
        }

        /// <summary>All trusses share one material. It keeps its color.</summary>
        static void Metal(bool glow)
        {
            var m = LumaAssets.Truss; var s = Shader.Find(glow ? "LumaRig/Stage Surface" : "Standard");
            if (m == null || s == null || m.shader == s) return;
            Undo.RecordObject(m, "Truss material");
            var color = m.color; m.shader = s; m.color = color; m.enableInstancing = true;
            m.SetFloat("_Metallic", glow ? 0.85f : 0.75f); m.SetFloat("_Glossiness", glow ? 0.6f : 0.55f);
            EditorUtility.SetDirty(m);
        }

        /// <summary>Writes down every lamp and lays the map around the rig.</summary>
        static void Collect(LumaGlow g)
        {
            var list = new List<LumaFixture>();
            foreach (var f in Object.FindObjectsOfType<LumaFixture>()) if (f.renderers != null && f.renderers.Length > 1) list.Add(f);
            list.Sort((a, b) => a.GetInstanceID().CompareTo(b.GetInstanceID()));
            if (list.Count > Most) { Debug.LogWarning("[LumaRig] Stage glow knows up to " + Most + " lights. This scene has " + list.Count + ", so the weakest are left out."); list.Sort((a, b) => b.intensity.CompareTo(a.intensity)); list.RemoveRange(Most, list.Count - Most); }

            System.Func<Vector4[]> room = () => new Vector4[Most];
            g.colors = room(); g.beams = room(); g.moves = room(); g.aims = room(); g.audios = room(); g.effects = room(); g.spots = room(); g.rowX = room(); g.rowY = room(); g.rowZ = room();
            var riding = new List<Transform>(); var ridingAt = new List<int>(); var box = new Bounds(); bool any = false;
            var block = new MaterialPropertyBlock();
            for (int i = 0; i < list.Count; i++)
            {
                var f = list[i]; f.Apply(); f.renderers[1].GetPropertyBlock(block); // exactly what the light itself gets
                g.colors[i] = block.GetVector("_LRColor"); g.beams[i] = block.GetVector("_LRBeam"); g.moves[i] = block.GetVector("_LRMove"); g.aims[i] = block.GetVector("_LRAim");
                g.audios[i] = block.GetVector("_LRAudio"); g.effects[i] = block.GetVector("_LRFx"); g.spots[i] = block.GetVector("_LRBlockAt");
                var m = f.transform.localToWorldMatrix; g.rowX[i] = m.GetRow(0); g.rowY[i] = m.GetRow(1); g.rowZ[i] = m.GetRow(2);
                var mover = f.GetComponentInParent<LumaMover>();
                if (mover != null) { riding.Add(f.transform); ridingAt.Add(i); }
                Vector3 p = f.transform.position;
                if (!any) { box = new Bounds(p, Vector3.one); any = true; } else box.Encapsulate(p);
                if (mover != null) { box.Encapsulate(p + Vector3.up * mover.up); box.Encapsulate(p - Vector3.up * mover.down); }
            }
            foreach (var t in Object.FindObjectsOfType<LumaTruss>()) { var r = t.GetComponent<Renderer>(); if (r != null) { if (!any) { box = r.bounds; any = true; } else box.Encapsulate(r.bounds); } }
            box.Expand(3);
            g.low = box.min; g.size = box.size; g.count = list.Count; g.riding = riding.ToArray(); g.ridingAt = ridingAt.ToArray();
            g.Refresh();
            UdonSharpEditorUtility.CopyProxyToUdon(g); EditorUtility.SetDirty(g);
        }

        // Anything that changes a lamp or a truss changes this number.
        static int Mark()
        {
            int n = 17;
            foreach (var f in Object.FindObjectsOfType<LumaFixture>())
            {
                var m = f.transform.localToWorldMatrix;
                n = unchecked(n * 31 + m.GetHashCode()); n = unchecked(n * 31 + f.color.GetHashCode() + f.intensity.GetHashCode() * 3 + f.group * 7 + f.angle.GetHashCode() * 5 + f.length.GetHashCode() * 11);
                n = unchecked(n * 31 + (int)f.motion + f.pan.GetHashCode() * 3 + f.tilt.GetHashCode() * 5 + f.speed.GetHashCode() * 7 + f.phase.GetHashCode() * 11 + f.panSize.GetHashCode() * 13 + f.tiltSize.GetHashCode() * 17);
                n = unchecked(n * 31 + (int)f.band + (int)f.colorSource * 5 + (int)f.pixelEffect * 7 + f.audioAmount.GetHashCode() + f.audioDelay.GetHashCode() * 3 + f.strobe.GetHashCode() * 5 + (f.decoration ? 1 : 0) + (f.blocking != null ? 2 : 0));
            }
            foreach (var t in Object.FindObjectsOfType<LumaTruss>()) n = unchecked(n * 31 + t.transform.localToWorldMatrix.GetHashCode() + t.width.GetHashCode() * 3 + t.height.GetHashCode() * 5 + t.depth.GetHashCode() * 7);
            return n;
        }

        static double next, look; static LumaGlow live;
        static void Watch()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now < next || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || LumaAssets.Outdated) return;
            next = now + 0.05;
            if (now > look)
            {
                look = now + 1; live = Object.FindObjectOfType<LumaGlow>();
                if (live != null)
                {
                    int mark = Mark(); if (mark != live.mark) { live.mark = mark; Collect(live); }
                    live.Refresh(); // textures and lists can get lost when Unity saves or imports
                }
            }
            if (live == null) return;
            var active = RenderTexture.active;
            try { live.Tick(); }
            catch (System.Exception e) { next = double.MaxValue; Debug.LogWarning("[LumaRig] The preview of the stage glow stopped until scripts are compiled again: " + e.Message); }
            RenderTexture.active = active;
        }
    }
}
