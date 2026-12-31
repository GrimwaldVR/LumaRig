using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LumaRig.EditorTools
{
    /// <summary>Creates the meshes and materials in Assets/LumaRig the first time they are needed, then reuses them.</summary>
    public static class LumaAssets
    {
        public const string Root = "Assets/LumaRig";
        const string Version = "0.8.6 i", VersionFile = Root + "/Meshes/version.txt";

        /// <summary>True when the generated meshes were made by an older LumaRig.</summary>
        public static bool Outdated { get { return AssetDatabase.IsValidFolder(Root + "/Meshes") && (!File.Exists(VersionFile) || File.ReadAllText(VersionFile) != Version); } }
        static void Stamp() { Folder(Root + "/Meshes"); File.WriteAllText(VersionFile, Version); AssetDatabase.ImportAsset(VersionFile); }

        public static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        public static Material Material(string shader, string file, System.Action<Material> setup = null)
        {
            string path = Root + "/Materials/" + file + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            var s = Shader.Find(shader);
            if (s == null) { Debug.LogError("[LumaRig] Shader '" + shader + "' was not found. Check the Console for shader errors."); return null; }
            Folder(Root + "/Materials");
            m = new Material(s) { enableInstancing = true };
            if (setup != null) setup(m);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
        public static Material Beam { get { return Material("LumaRig/Beam", "Luma Beam"); } }
        /// <summary>Second material of every beam: its light on objects.</summary>
        public static Material BeamSurface { get { return Material("LumaRig/Beam Surface", "Luma Beam Surface"); } }
        /// <summary>Takes the place of BeamSurface on blacklights: hardly any light, but neon paint glows in it.</summary>
        public static Material Blacklight { get { return Material("LumaRig/Blacklight Surface", "Luma Blacklight Surface"); } }
        public static Material Neon(string name, Color color) { return Material("LumaRig/Neon Paint", "Luma Neon " + name, m => m.color = color); }
        public static Material Laser { get { return Material("LumaRig/Laser", "Luma Laser"); } }
        public static Material LaserWeb { get { return Material("LumaRig/Laser Web", "Luma Laser Web"); } }
        public static Material LaserBloom { get { return Material("LumaRig/Laser Bloom", "Luma Laser Bloom"); } }
        public static Material Dots { get { return Material("LumaRig/Dots", "Luma Dots"); } }
        public static Material Body { get { return Material("LumaRig/Fixture Body", "Luma Body"); } }
        /// <summary>Same housings, better lit, for close-up display.</summary>
        public static Material BodyShowcase { get { return Material("LumaRig/Fixture Body", "Luma Body Showcase", m => m.SetFloat("_Fill", 2)); } }
        public static Material Console { get { return Material("LumaRig/Console", "Luma Console"); } }
        public const float WideAspect = 1024.000000f / 236;
        public static Texture2D LogoTexture(string name) { return AssetDatabase.LoadAssetAtPath<Texture2D>("Packages/com.lumarig.stage/Runtime/Textures/" + name + ".png"); }
        public static Material Truss { get { return Material("Standard", "Luma Truss", m => { m.color = new Color(0.62f, 0.63f, 0.65f); m.SetFloat("_Metallic", 0.75f); m.SetFloat("_Glossiness", 0.55f); }); } }
        public static Material Dark { get { return Material("Standard", "Luma Dark", m => { m.color = new Color(0.05f, 0.05f, 0.06f); m.SetFloat("_Glossiness", 0.35f); }); } }

        public static Material Plain(string name, Color color, float gloss, Color? glow = null)
        {
            return Material("Standard", "Luma " + name, m => { m.color = color; m.SetFloat("_Glossiness", gloss); if (glow.HasValue) { m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow.Value); } });
        }

        public static Mesh Mesh(string name, System.Func<Mesh> build, bool rebuild = false)
        {
            if (Outdated && !rebuild) RebuildAll(); // never mix old and new meshes
            string path = Root + "/Meshes/" + name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old != null && !rebuild) return old;
            var m = build();
            if (old != null) { Overwrite(old, m); Object.DestroyImmediate(m); return old; }
            if (!File.Exists(VersionFile)) Stamp();
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>
        /// Replaces the content of a mesh asset. EditorUtility.CopySerialized is not enough: it changes the file, but Unity keeps
        /// drawing the old shape from graphics memory until the project is reopened.
        /// </summary>
        static void Overwrite(Mesh old, Mesh m)
        {
            string name = old.name;
            old.Clear(false); // with true, UVs that the new shape does not have would stay behind as garbage
            old.indexFormat = m.indexFormat;
            old.vertices = m.vertices; old.normals = m.normals; old.tangents = m.tangents; old.colors32 = m.colors32;
            for (int i = 0; i < 4; i++) { var uv = new List<Vector4>(); m.GetUVs(i, uv); if (uv.Count > 0) old.SetUVs(i, uv); }
            old.subMeshCount = m.subMeshCount;
            for (int i = 0; i < m.subMeshCount; i++) old.SetTriangles(m.GetTriangles(i), i, false);
            old.bounds = m.bounds;
            old.UploadMeshData(false);
            old.name = name;
            EditorUtility.SetDirty(old);
        }

        /// <summary>
        /// Deletes generated meshes that no scene or prefab uses, such as sizes tried on the way or fixtures that no longer exist.
        /// They can always be generated again.
        /// </summary>
        public static int RemoveUnused()
        {
            var used = new HashSet<string>();
            foreach (var filter in Resources.FindObjectsOfTypeAll<MeshFilter>()) if (filter.sharedMesh != null) used.Add(AssetDatabase.GetAssetPath(filter.sharedMesh));
            foreach (var guid in AssetDatabase.FindAssets("t:Scene t:Prefab", new[] { "Assets" }))
                foreach (var path in AssetDatabase.GetDependencies(AssetDatabase.GUIDToAssetPath(guid), true)) used.Add(path);
            int count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Mesh", new[] { Root + "/Meshes" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith(".asset") && !used.Contains(path) && AssetDatabase.DeleteAsset(path)) count++;
            }
            return count;
        }

        /// <summary>Refreshes meshes already in the project, for use after updating the package.</summary>
        public static void RebuildAll()
        {
            Stamp();
            foreach (var d in FixtureLibrary.All)
            {
                if (AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Meshes/" + d.id + " Body.asset") == null) continue;
                var def = d;
                Mesh(d.id + " Body", def.BodyMesh, true); Mesh(d.id + " Body Far", def.FarMesh, true); Mesh(d.id + " Light", def.LightMesh, true);
                if (AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Meshes/" + d.id + " Map.asset") != null) Mesh(d.id + " Map", () => StageMap.Lamps(def), true);
                if (d.kind == LightKind.MirrorBall) Mesh(d.id + " Dots", def.DotsMesh, true);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
