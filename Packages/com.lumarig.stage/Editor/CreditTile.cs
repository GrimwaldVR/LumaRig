using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using F = LumaRig.EditorTools.Finish;

namespace LumaRig.EditorTools
{
    /// <summary>
    /// A tile that credits LumaRig and leads to its page: a code to scan, and the address in a field that can be clicked and copied.
    /// VRChat does not let worlds open web pages, so this is as close as it gets.
    /// </summary>
    public static partial class ConsoleBuilder
    {
        const string CreditName = "LumaRig Credit", Address = "https://github.com/GrimwaldVR/LumaRig";

        // the address as a QR code, one row of modules per number
        static readonly uint[] Code = { 0x1fcdc47f, 0x105fd141, 0x175f605d, 0x17547b5d, 0x174d135d, 0x10430841, 0x1fd5557f, 0x00132200, 0x105d39ce, 0x1288c6b6, 0x04e3f510, 0x14928388, 0x04ccb361, 0x03a03d73, 0x15d7319c, 0x093a0635, 0x1ee40aac, 0x1423f677, 0x18612a19, 0x16099540, 0x14e673f7, 0x00146118, 0x1fc92b5c, 0x10405712, 0x174fdbf9, 0x174f538d, 0x17403ffe, 0x1044646d, 0x1fd6ce74 };

        /// <summary>Hangs on a wall with its back at pos, or stands on the floor. It is read looking along its forward axis.</summary>
        public static GameObject CreditTile(Transform parent, Vector3 pos, Quaternion rot, bool stand)
        {
            var go = new GameObject(CreditName);
            Undo.RegisterCreatedObjectUndo(go, "Add credit tile");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot;
            BuildCredit(go.transform, stand);
            return go;
        }

        /// <summary>Makes the tiles in the scene anew, after an update.</summary>
        public static void RefreshCredits()
        {
            foreach (var t in Object.FindObjectsOfType<Transform>())
                if (t != null && t.name == CreditName && (t.Find("Tile") != null || t.Find("Tile on feet") != null)) BuildCredit(t, t.Find("Tile on feet") != null);
        }

        static void BuildCredit(Transform holder, bool stand)
        {
            for (int i = holder.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(holder.GetChild(i).gameObject);
            var root = new GameObject(stand ? "Tile on feet" : "Tile");
            root.transform.SetParent(holder, false);
            float up = stand ? 1.45f : 0;
            var j = new Job { root = root.transform, labels = new Labels(root.transform) };
            var m = j.m; Vector3 mid = new Vector3(0, up, -0.034f); // middle of the front
            F shell = new F(0.05f, 0.052f, 0.058f, 0, 0.4f), plate = new F(0.036f, 0.038f, 0.044f, 0, 0.34f), edge = new F(0.5f, 0.52f, 0.56f, 1, 0.28f);
            m.tag = Vector4.zero;
            m.finish = shell; m.RoundBox(mid + new Vector3(0, 0, 0.022f), new Vector3(1.55f, 0.85f, 0.024f), 0.01f);
            foreach (int s in new[] { -1, 1 })
            {
                m.finish = edge; m.RoundBox(mid + new Vector3(s * 0.768f, 0, 0.009f), new Vector3(0.012f, 0.8f, 0.018f), 0.004f);
                Strip(m, s, new[] { mid + new Vector3(-0.72f, s * 0.411f, 0.0085f), mid + new Vector3(0.72f, s * 0.411f, 0.0085f) }, Vector3.back, 0.012f);
                m.tag = Vector4.zero;
                if (!stand) continue;
                m.finish = shell; m.Plate(new Vector3(s * 0.52f, 0, 0), Vector3.forward, Vector3.up, 0.05f, 0.012f, new Vector2(-0.012f, 0.02f), new Vector2(0.06f, 0.02f), new Vector2(0.045f, up + 0.3f), new Vector2(0, up + 0.3f));
                m.finish = edge; m.RoundBox(new Vector3(s * 0.52f, 0.014f, 0.02f), new Vector3(0.13f, 0.028f, 0.5f), 0.01f);
            }
            Engrave(m, ConsoleLettering.Tile, mid, Vector3.back, 0.01f, 0.007f, plate, 1.1f);

            // the code: lit white, so it can be scanned in the dark too
            const float size = 0.46f; int n = Code.Length; float cell = size / (n + 6); Vector3 at = mid + new Vector3(0.41f, 0.085f, -0.0015f); // three modules of white around it
            System.Action<float, float, float, float, float> tile = (x0, y0, x1, y1, front) => m.Flat(new[] { at + new Vector3(x0, y0, -front), at + new Vector3(x1, y0, -front), at + new Vector3(x1, y1, -front), at + new Vector3(x0, y1, -front) }, new[] { 0, 1, 2, 0, 2, 3 }, Vector3.back);
            m.finish = new F(0.93f, 0.95f, 1, 0, 0.5f); m.tag = new Vector4(8, 0, 1.15f, 0); m.local = p => new Vector2(0, 1);
            tile(-size / 2, -size / 2, size / 2, size / 2, 0);
            m.local = null; m.tag = Vector4.zero; m.finish = new F(0.004f, 0.004f, 0.006f, 0, 0.6f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int from = x; while (x < n && (Code[y] >> (n - 1 - x) & 1) == 1) x++;
                    if (x > from) tile((from - n / 2f) * cell, (n / 2f - y - 1) * cell, (x - n / 2f) * cell, (n / 2f - y) * cell, 0.0012f);
                }

            // the address
            m.finish = F.Seam; m.RoundBox(mid + new Vector3(0, -0.305f, -0.002f), new Vector3(1.36f, 0.1f, 0.006f), 0.002f);
            j.labels.Add("Scan the code, or click the address to copy it", mid + new Vector3(0, -0.236f, -0.0035f), Quaternion.identity, 1.3f, 0.03f, new Color(0.7f, 0.78f, 0.9f));
            var sheet = Sheet(j, "Address", mid + new Vector3(0, -0.305f, -0.0075f), Quaternion.identity, 1.36f, 0.1f);
            sheet.gameObject.AddComponent<GraphicRaycaster>(); sheet.gameObject.AddComponent<VRC.SDK3.Components.VRCUiShape>();
            var box = Area(sheet, "Field", 0, 0, 1.34f, 0.09f);
            var back = Sharp(box.gameObject.AddComponent<Image>()); back.color = new Color(0, 0, 0, 0.35f);
            var field = box.gameObject.AddComponent<InputField>();
            field.targetGraphic = back; field.lineType = InputField.LineType.SingleLine; field.navigation = new Navigation { mode = Navigation.Mode.None };
            field.textComponent = Write(Area(box, "Text", 0, 0, 1.3f, 0.075f), Address, 58, new Color(0.35f, 0.8f, 1), FontStyle.Bold);
            field.textComponent.supportRichText = false; field.text = Address;
            // whatever someone types, the address comes back
            var set = (UnityAction<string>)System.Delegate.CreateDelegate(typeof(UnityAction<string>), field, typeof(InputField).GetProperty("text").GetSetMethod());
            UnityEventTools.AddStringPersistentListener(field.onEndEdit, set, Address);

            var view = new GameObject("Tile Model"); view.transform.SetParent(root.transform, false);
            string mesh = stand ? "Credit Tile Standing" : "Credit Tile";
            view.AddComponent<MeshFilter>().sharedMesh = LumaAssets.Mesh(mesh, () => m.ToMesh(mesh, null), true);
            view.AddComponent<MeshRenderer>().sharedMaterial = LumaAssets.Console;
            j.labels.Bake(mesh + " Labels");
            Solid(j, new Vector3(0, up, 0.006f), new Vector3(1.55f, 0.85f, 0.03f), Quaternion.identity);
            if (stand) Solid(j, new Vector3(0, up / 2, 0.03f), new Vector3(1.1f, up, 0.05f), Quaternion.identity);
            Undo.RegisterCreatedObjectUndo(root, "Credit tile");
        }

        public static bool HasCredit { get { return GameObject.Find(CreditName) != null; } }

        /// <summary>On the wall in the middle of the Scene view, or on feet when there is none.</summary>
        public static void AddCredit()
        {
            var view = SceneView.lastActiveSceneView; RaycastHit hit;
            if (view != null && view.camera != null && Physics.Raycast(view.camera.transform.position, view.camera.transform.forward, out hit, 40) && Mathf.Abs(hit.normal.y) < 0.3f)
                Selection.activeGameObject = CreditTile(null, hit.point + hit.normal * 0.002f, Quaternion.LookRotation(-new Vector3(hit.normal.x, 0, hit.normal.z)), false);
            else
            {
                Vector3 p = view != null ? view.pivot : Vector3.zero; p.y = Physics.Raycast(p + Vector3.up * 2, Vector3.down, out hit, 20) ? hit.point.y : 0;
                Vector3 look = view != null && view.camera != null ? view.camera.transform.forward : Vector3.forward; look.y = 0;
                Selection.activeGameObject = CreditTile(null, p, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity, true);
            }
        }
    }
}
