using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace LumaRig.EditorTools
{
    /// <summary>Collects many small texts and bakes them into one mesh, so a hundred labels cost one draw call.</summary>
    public class Labels
    {
        readonly List<TextMeshPro> texts = new List<TextMeshPro>();
        readonly Transform parent;
        /// <summary>Texts are placed in the space of this object. It has to be below the parent.</summary>
        public Transform space;
        public Labels(Transform parent) { this.parent = space = parent; }

        /// <param name="facing">Rotation of the text; it is read looking along its forward axis.</param>
        public void Add(string text, Vector3 localPos, Quaternion facing, float width, float height, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var g = new GameObject("Label " + text);
            g.transform.SetParent(space, false);
            g.transform.localPosition = localPos; g.transform.localRotation = facing;
            var t = g.AddComponent<TextMeshPro>();
            t.rectTransform.sizeDelta = new Vector2(width, height);
            t.text = text; t.color = color; t.alignment = align;
            t.enableAutoSizing = true; t.fontSizeMin = 0.05f; t.fontSizeMax = height * 9;
            t.enableWordWrapping = text.Length > 12;
            texts.Add(t);
        }

        public void Bake(string assetName)
        {
            var parts = new List<CombineInstance>();
            Material material = null;
            foreach (var t in texts)
            {
                t.ForceMeshUpdate(true, true);
                if (t.mesh == null || t.mesh.vertexCount == 0) continue;
                material = t.fontSharedMaterial;
                parts.Add(new CombineInstance { mesh = Object.Instantiate(t.mesh), transform = parent.worldToLocalMatrix * t.transform.localToWorldMatrix });
            }
            if (material == null) return; // TextMeshPro is not set up yet: keep the separate texts
            var combined = new Mesh { name = assetName, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            combined.CombineMeshes(parts.ToArray(), true, true);
            combined.RecalculateBounds();
            var g = new GameObject("Labels");
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = LumaAssets.Mesh(assetName, () => combined, true);
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            foreach (var p in parts) Object.DestroyImmediate(p.mesh);
            foreach (var t in texts) Object.DestroyImmediate(t.gameObject);
        }
    }
}
