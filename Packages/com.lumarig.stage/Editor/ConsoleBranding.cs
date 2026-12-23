using UnityEngine;
using UnityEngine.Rendering;
using F = LumaRig.EditorTools.Finish;

namespace LumaRig.EditorTools
{
    /// <summary>Side panels and back of the desk with the LumaRig logo.</summary>
    public static partial class ConsoleBuilder
    {
        /// <summary>One sign, lit by the logo shader. Seen from the side that normal points to.</summary>
        static void Sign(MeshKit m, Vector3 center, Vector3 normal, float width, float height)
        {
            Vector3 up = Vector3.up * height / 2, right = Vector3.Cross(Vector3.up, -normal) * width / 2;
            Vector3[] p = { center - right - up, center - right + up, center + right + up, center + right - up };
            Vector4[] uv = { new Vector4(0, 0, 0, 0), new Vector4(0, 1, 0, 0), new Vector4(1, 1, 0, 0), new Vector4(1, 0, 0, 0) };
            int first = m.verts.Count;
            for (int i = 0; i < 4; i++) m.Raw(p[i], uv[i], Vector4.zero, Vector4.zero, Vector4.zero);
            m.Tri(first, first + 1, first + 2); m.Tri(first, first + 2, first + 3);
        }

        static void ShowSigns(Job j, MeshKit m, string name, Material material)
        {
            var g = new GameObject(name);
            g.transform.SetParent(j.root, false);
            g.AddComponent<MeshFilter>().sharedMesh = LumaAssets.Mesh(name, () => m.ToMesh(name, null), true);
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = material; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        }

        static void Branding(Job j)
        {
            var m = j.m; var sides = new MeshKit(); var back = new MeshKit();
            F shell = new F(0.05f, 0.052f, 0.058f, 0, 0.4f), edge = new F(0.5f, 0.52f, 0.56f, 1, 0.28f);
            foreach (int s in new[] { -1, 1 })
            {
                // panel from the floor up to the cheek
                float at = s * (HalfWidth + 0.045f), face = s * (HalfWidth + 0.079f);
                m.tag = Vector4.zero; m.finish = shell;
                m.Plate(new Vector3(at, 0, 0), Vector3.forward, Vector3.up, 0.066f, 0.014f, new Vector2(-0.3f, 0.03f), new Vector2(0.56f, 0.03f), new Vector2(0.63f, 0.95f), new Vector2(-0.4f, 0.8f));
                m.finish = edge; m.RoundBox(new Vector3(at, 0.018f, 0.13f), new Vector3(0.12f, 0.036f, 0.98f), 0.012f);
                Sign(sides, new Vector3(face + s * 0.002f, 0.505f, 0.12f), Vector3.right * s, 0.74f, 0.74f / LumaAssets.LogoAspect);
                j.labels.Add("by Grimwald", new Vector3(face + s * 0.003f, 0.2f, 0.12f), Quaternion.LookRotation(Vector3.left * s, Vector3.up), 0.42f, 0.05f, new Color(0.75f, 0.8f, 0.9f));
            }
            // the back faces the stage and the crowd
            m.finish = shell; m.RoundBox(new Vector3(0, 1.1f, 0.612f), new Vector3(1.7f, 0.33f, 0.03f), 0.012f);
            Sign(back, new Vector3(0, 1.1f, 0.629f), Vector3.forward, 0.3f * LumaAssets.WideAspect, 0.3f);
            ShowSigns(j, sides, "Console Logo Sides", LumaAssets.Logo);
            ShowSigns(j, back, "Console Logo Back", LumaAssets.LogoWide);
        }
    }
}
