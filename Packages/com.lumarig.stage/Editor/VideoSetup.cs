using System.Collections.Generic;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;

namespace LumaRig.EditorTools
{
    /// <summary>Everything around lights that follow the video: the reader, the LED wall, and finding out whether a video player shares its picture.</summary>
    [InitializeOnLoad]
    public static class VideoSetup
    {
        static VideoSetup() { EditorApplication.update += Preview; }

        static Material Reader { get { return LumaAssets.Material("Hidden/LumaRig/Video Reader", "Luma Video Reader"); } }
        static Material Wall { get { return LumaAssets.Material("LumaRig/Video Wall", "Luma Video Wall"); } }

        static RenderTexture Colours
        {
            get
            {
                const string path = LumaAssets.Root + "/Video Colours.renderTexture";
                var t = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
                if (t != null) return t;
                LumaAssets.Folder(LumaAssets.Root);
                t = new RenderTexture(32, 32, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { useMipMap = true, autoGenerateMips = true, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                AssetDatabase.CreateAsset(t, path);
                return t;
            }
        }

        /// <summary>Adds the reader, spread over every light in the scene. One per world.</summary>
        public static LumaVideo Add(Transform parent = null)
        {
            var v = Object.FindObjectOfType<LumaVideo>();
            if (v == null)
            {
                var go = new GameObject("LumaRig Video Colours");
                Undo.RegisterCreatedObjectUndo(go, "Add video colours");
                if (parent != null) go.transform.SetParent(parent, false);
                v = go.AddUdonSharpComponent<LumaVideo>();
            }
            v.colours = Colours; v.reader = Reader;
            Fit(v);
            return v;
        }

        /// <summary>Spreads the picture over all lights. Keeps the direction the box faces.</summary>
        public static void Fit(LumaVideo v)
        {
            var t = v.transform; Vector3 low = Vector3.zero, high = Vector3.zero; bool any = false;
            foreach (var f in Object.FindObjectsOfType<LumaFixture>())
            {
                Vector3 p = f.transform.position, q = new Vector3(Vector3.Dot(p, t.right), Vector3.Dot(p, t.up), Vector3.Dot(p, t.forward));
                low = any ? Vector3.Min(low, q) : q; high = any ? Vector3.Max(high, q) : q; any = true;
            }
            Undo.RecordObject(t, "Fit video colours");
            Vector3 mid = (low + high) / 2;
            t.position = t.right * mid.x + t.up * mid.y + t.forward * mid.z;
            t.localScale = new Vector3(Mathf.Max(high.x - low.x, 1) + 0.6f, Mathf.Max(high.y - low.y, 1) + 0.6f, Mathf.Max(high.z - low.z, 0.5f));
            UdonSharpEditorUtility.CopyProxyToUdon(v); EditorUtility.SetDirty(v);
        }

        /// <summary>LED wall that faces -Z. pos is the middle of its picture.</summary>
        public static GameObject AddWall(Transform parent, Vector3 pos, Quaternion rot, float width, float height)
        {
            var go = new GameObject("LumaRig Video Wall");
            Undo.RegisterCreatedObjectUndo(go, "Add video wall");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot;
            var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
            back.name = "Cabinet"; back.transform.SetParent(go.transform, false);
            back.transform.localPosition = new Vector3(0, 0, 0.07f); back.transform.localScale = new Vector3(width + 0.08f, height + 0.08f, 0.12f);
            back.GetComponent<MeshRenderer>().sharedMaterial = LumaAssets.Dark;
            var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
            face.name = "Screen"; face.transform.SetParent(go.transform, false);
            face.transform.localScale = new Vector3(width, height, 1);
            Object.DestroyImmediate(face.GetComponent<Collider>());
            face.GetComponent<MeshRenderer>().sharedMaterial = Wall;
            return go;
        }

        // ---------------- video players ----------------
        public enum Player { None, VizVid, VideoTXL, ProTV, Other }
        static readonly Dictionary<string, Player> Known = new Dictionary<string, Player>
        {
            { "JLChnToZ.VRC.VVMW.Core", Player.VizVid }, { "Texel.ScreenManager", Player.VideoTXL },
            { "Yamadev.YamaStream.Controller", Player.Other }, { "UdonSharp.Video.USharpVideoPlayer", Player.Other }
        };

        public static Player Find(out UdonSharp.UdonSharpBehaviour found)
        {
            found = null; var kind = Player.None;
            foreach (var b in Object.FindObjectsOfType<UdonSharp.UdonSharpBehaviour>())
            {
                Player p;
                string type = b.GetType().FullName;
                if (type.StartsWith("ArchiTech.") && type.EndsWith(".TVManager")) p = Player.ProTV;
                else if (!Known.TryGetValue(type, out p)) continue;
                if (kind != Player.None && p == Player.Other) continue;
                found = b; kind = p;
            }
            return kind;
        }

        /// <summary>Null when the picture will reach the lights, as far as can be seen from here.</summary>
        public static string Problem(LumaVideo v, out bool fixable)
        {
            fixable = false;
            if (v.picture != null || v.screen != null) return null;
            UdonSharp.UdonSharpBehaviour player;
            var kind = Find(out player);
            if (kind == Player.None) return "No video player found, so the lights follow a test picture. VizVid is a good free one. After adding it, come back here.";
            if (kind == Player.VizVid)
            {
                var p = new SerializedObject(player).FindProperty("broadcastScreenTexture");
                if (p == null || p.boolValue) return null;
                fixable = true;
                return "VizVid does not share its picture yet.";
            }
            if (kind == Player.VideoTXL)
            {
                var p = new SerializedObject(player).FindProperty("renderOutGlobalTex");
                if (p != null) for (int i = 0; i < p.arraySize; i++) if (p.GetArrayElementAtIndex(i).boolValue) return null;
                return "On VideoTXL's Screen Manager, turn on 'Set Global VideoTex' for one of its render textures.";
            }
            if (kind == Player.ProTV) return "On ProTV's TVManager, turn on 'Global Video Texture' if you have not yet. This cannot be checked from here.";
            return "This player does not share its picture. Drag the object that shows the video into 'Screen' on the LumaRig Video Colours object.";
        }

        public static void ShareVizVid()
        {
            UdonSharp.UdonSharpBehaviour player;
            if (Find(out player) != Player.VizVid) return;
            var s = new SerializedObject(player);
            s.FindProperty("broadcastScreenTexture").boolValue = true;
            s.ApplyModifiedProperties();
            UdonSharpEditorUtility.CopyProxyToUdon(player); EditorUtility.SetDirty(player);
        }

        // ---------------- preview outside Play mode ----------------
        static double next, search;
        static LumaVideo live;
        static void Preview()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now < next || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            float passed = (float)(now - next) + 0.05f; next = now + 0.05;
            if (now > search) { search = now + 2; live = Object.FindObjectOfType<LumaVideo>(); }
            if (live == null || live.colours == null || live.reader == null) return;
            var active = RenderTexture.active;
            try { live.Tick(Mathf.Min(passed, 0.9f)); }
            catch (System.Exception e) { next = double.MaxValue; Debug.LogWarning("[LumaRig] The preview of the video colours stopped until scripts are compiled again: " + e.Message); } // once, not every frame
            RenderTexture.active = active;
        }
    }
}
