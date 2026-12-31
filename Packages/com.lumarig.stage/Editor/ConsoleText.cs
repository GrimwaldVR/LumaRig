using UdonSharpEditor;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace LumaRig.EditorTools
{
    /// <summary>The texts on the desk that change while the world runs: group names, which are typed in VRChat, and who the lights follow.</summary>
    public static partial class ConsoleBuilder
    {
        const float Pixel = 0.001f; // meters per canvas unit

        static RectTransform Sheet(Job j, string name, Vector3 pos, Quaternion rot, float w, float h)
        {
            var g = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            g.transform.SetParent(j.root, false);
            g.transform.localPosition = pos; g.transform.localRotation = rot; g.transform.localScale = Vector3.one * Pixel;
            g.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var r = g.GetComponent<RectTransform>(); r.sizeDelta = new Vector2(w / Pixel, h / Pixel);
            return r;
        }

        /// <summary>VRChat's own material for texts and pictures. It is easier to read in VR, and the SDK asks for it when it is missing.</summary>
        static T Sharp<T>(T graphic) where T : Graphic
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.vrchat.worlds/Editor/VRCSDK/SDK3/VRCSuperSampledUIMaterial.mat");
            if (m != null) graphic.material = m;
            return graphic;
        }

        static RectTransform Area(Transform parent, string name, float x, float y, float w, float h)
        {
            var g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            var r = g.GetComponent<RectTransform>();
            r.anchoredPosition = new Vector2(x / Pixel, y / Pixel); r.sizeDelta = new Vector2(w / Pixel, h / Pixel);
            return r;
        }

        static Text Write(RectTransform area, string text, int size, Color color, FontStyle style = FontStyle.Normal)
        {
            var t = Sharp(area.gameObject.AddComponent<Text>());
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = text; t.color = color; t.fontStyle = style; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 10; t.resizeTextMaxSize = size; t.fontSize = size;
            return t;
        }

        /// <summary>Eight name fields above the faders. Clicking one opens VRChat's keyboard.</summary>
        static void NameFields(Job j, float left, float step, float v, int first)
        {
            Vector3 up = j.tilt * Vector3.forward, face = j.tilt * Vector3.down;
            var sheet = Sheet(j, "Group Names", j.At(left + step * 3.5f, v, 0.0095f), Quaternion.LookRotation(face, up), step * 8, 0.13f);
            sheet.gameObject.AddComponent<GraphicRaycaster>();
            sheet.gameObject.AddComponent<VRC.SDK3.Components.VRCUiShape>();
            var udon = UdonSharpEditorUtility.GetBackingUdonBehaviour(j.console);
            var fields = j.console.nameFields;
            for (int i = 0; i < 8; i++)
            {
                var box = Area(sheet, "Name " + (i + 1), (i - 3.5f) * step, 0, step * 0.88f, 0.11f);
                var back = Sharp(box.gameObject.AddComponent<Image>()); back.color = new Color(0, 0, 0, 0.35f);
                var field = box.gameObject.AddComponent<InputField>();
                field.targetGraphic = back; field.characterLimit = 16; field.lineType = InputField.LineType.SingleLine;
                field.navigation = new Navigation { mode = Navigation.Mode.None }; // walking must not move the selection
                field.textComponent = Write(Area(box, "Text", 0, 0, step * 0.82f, 0.09f), "", 46, Color.white, FontStyle.Bold);
                field.textComponent.supportRichText = false;
                field.placeholder = Write(Area(box, "Number", 0, 0, step * 0.82f, 0.09f), (first + i + 1).ToString(), 62, new Color(1, 1, 1, 0.8f), FontStyle.Bold);
                field.text = j.console.groupNames[first + i];
                UnityEventTools.AddStringPersistentListener(field.onEndEdit, udon.SendCustomEvent, "NamesEdited");
                fields[first + i] = field;
            }
        }

        /// <summary>The same names on the monitor that shows every group.</summary>
        static void NameHeads(Job j, Vector3 centre, Quaternion rot, float w, float h, int first)
        {
            var sheet = Sheet(j, "Group Names Monitor", centre, rot, w, h);
            for (int i = 0; i < 8; i++) j.console.nameTexts[first + i] = Write(Area(sheet, "Name " + (i + 1), (i - 3.5f) * w / 8, h * 0.44f, w / 8 * 0.86f, h * 0.075f), (first + i + 1).ToString(), 34, Color.white, FontStyle.Bold);
        }

        /// <summary>On the stage screen: which cue, blackout or strobe is on at the top, the group in use and the master levels at the bottom.</summary>
        static void StatusLine(Job j, Vector3 centre, Quaternion rot, float w, float h)
        {
            var sheet = Sheet(j, "Status", centre, rot, w, h);
            j.console.statusText = Write(Area(sheet, "On now", w * 0.07f, h * 0.425f, w * 0.8f, h * 0.09f), "", 52, new Color(1, 0.62f, 0.12f), FontStyle.Bold);
            j.console.levelsText = Write(Area(sheet, "Levels", 0, h * -0.45f, w * 0.96f, h * 0.062f), "", 34, new Color(0.62f, 0.75f, 0.88f));
        }

        /// <summary>
        /// Pressing the stage screen swaps its view. A panel button, not an Interact: VRChat paints everything that has an Interact
        /// blue while you point at it, and that would hide the whole screen.
        /// </summary>
        static void SwapButton(Job j, Vector3 centre, Quaternion rot, float w, float h)
        {
            var sheet = Sheet(j, "Swap View", centre, rot, w, h);
            sheet.gameObject.AddComponent<GraphicRaycaster>();
            sheet.gameObject.AddComponent<VRC.SDK3.Components.VRCUiShape>();
            var area = Area(sheet, "Press", 0, 0, w, h);
            var face = Sharp(area.gameObject.AddComponent<Image>()); face.color = Color.clear;
            var button = area.gameObject.AddComponent<Button>();
            button.targetGraphic = face; button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None }; // walking must not move the selection
            UnityEventTools.AddStringPersistentListener(button.onClick, UdonSharpEditorUtility.GetBackingUdonBehaviour(j.console).SendCustomEvent, "SwapView");
        }

        static void PersonField(Job j, float u, float v, float w, float h)
        {
            Vector3 up = j.tilt * Vector3.forward, face = j.tilt * Vector3.down;
            j.m.tag = Vector4.zero; j.m.finish = Finish.Seam; j.m.RoundBox(j.At(u, v, 0.003f), new Vector3(w, 0.006f, h), 0.002f, j.tilt);
            var sheet = Sheet(j, "Performer", j.At(u, v, 0.0085f), Quaternion.LookRotation(face, up), w, h);
            j.console.personText = Write(Area(sheet, "Name", 0, 0, w * 0.94f, h * 0.8f), "On stage: nobody", 40, new Color(0.85f, 0.7f, 1));
        }

        /// <summary>Where the picked groups point. Hold and move, like the color sheet.</summary>
        static void AimPad(Job j, float u, float v, float side)
        {
            Vector3 up = j.tilt * Vector3.forward, at = j.At(u, v, 0.0068f);
            Screen(j.m, 11, at, Vector3.right * side / 2, up * side / 2);
            var g = new GameObject("Aim Pad", typeof(BoxCollider)); g.transform.SetParent(j.root, false);
            g.transform.localPosition = at; g.transform.localRotation = Quaternion.LookRotation(j.tilt * Vector3.down, up);
            var box = g.GetComponent<BoxCollider>(); box.size = new Vector3(side, side, 0.02f); box.isTrigger = true;
            var pad = g.AddUdonSharpComponent<LumaColorPad>(); pad.console = j.console; pad.size = new Vector2(side, side); pad.aim = true;
            UdonSharpEditorUtility.CopyProxyToUdon(pad);
            Reach(pad, "Hold and move: where the lights point");
        }

        /// <summary>What you grab in the model of the stage. The shader draws it, this is only its collider.</summary>
        static void Ball(Job j)
        {
            var g = new GameObject("Model Ball", typeof(SphereCollider)); g.transform.SetParent(j.root, false); g.transform.localPosition = j.console.modelAt + Vector3.up * 0.1f;
            var ball = g.GetComponent<SphereCollider>(); ball.radius = 0.06f; ball.isTrigger = true;
            var pad = g.AddUdonSharpComponent<LumaColorPad>(); pad.console = j.console; pad.ball = true; UdonSharpEditorUtility.CopyProxyToUdon(pad);
            Reach(pad, "Hold and move the ball. Mouse wheel: back and front");
            j.console.modelBall = g; g.SetActive(false);
        }

        /// <summary>Color sheet with its collider.</summary>
        static void ColourSheet(Job j, float u, float v, float w, float h)
        {
            Vector3 up = j.tilt * Vector3.forward;
            Screen(j.m, 6, j.At(u, v, 0.006f), Vector3.right * w / 2, up * h / 2);
            // the last twelfth of the screen shows the color in use
            float sheet = w * 0.92f;
            var g = new GameObject("Color Sheet", typeof(BoxCollider));
            g.transform.SetParent(j.root, false);
            g.transform.localPosition = j.At(u - (w - sheet) / 2, v, 0.0072f); g.transform.localRotation = Quaternion.LookRotation(j.tilt * Vector3.down, up);
            var box = g.GetComponent<BoxCollider>(); box.size = new Vector3(sheet, h, 0.02f); box.isTrigger = true;
            var pad = g.AddUdonSharpComponent<LumaColorPad>();
            pad.console = j.console; pad.size = new Vector2(sheet, h);
            UdonSharpEditorUtility.CopyProxyToUdon(pad);
            Reach(pad, "Hold and pick a color");
        }

        // ---------------- performer button ----------------
        /// <summary>A stand for the stage. Whoever presses it takes all the following lights, for a solo.</summary>
        public static void BuildPerformer(Transform holder, LumaConsole console)
        {
            for (int i = holder.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(holder.GetChild(i).gameObject);
            var root = new GameObject("Stand");
            root.transform.SetParent(holder, false);
            var j = new Job { console = console, root = root.transform, keys = 300, origin = new Vector3(0, 0.93f, -0.1f), tilt = Quaternion.Euler(-38, 0, 0) };
            j.labels = new Labels(root.transform);
            var m = j.m; m.tag = Vector4.zero;
            Finish shell = new Finish(0.05f, 0.052f, 0.058f, 0, 0.4f), edge = new Finish(0.5f, 0.52f, 0.56f, 1, 0.28f);
            m.finish = shell; m.RoundBox(j.At(0, 0.13f, -0.025f), new Vector3(0.38f, 0.05f, 0.29f), 0.016f, j.tilt);
            m.finish = edge; m.RoundBox(new Vector3(0, 0.015f, 0.02f), new Vector3(0.36f, 0.03f, 0.34f), 0.01f); m.Tube(new Vector3(0, 0.02f, 0.02f), new Vector3(0, 0.98f, 0.02f), 0.028f, 0.024f, 20);
            Key(j, 0, 0.13f, 0.32f, 0.23f, "LIGHTS ON ME", 18, 0, Violet);
            var view = new GameObject("Stand Model");
            view.transform.SetParent(root.transform, false);
            view.AddComponent<MeshFilter>().sharedMesh = LumaAssets.Mesh("Performer Button", () => m.ToMesh("Performer Button", new Bounds(new Vector3(0, 0.6f, 0), new Vector3(0.6f, 1.4f, 0.6f))), true);
            view.AddComponent<MeshRenderer>().sharedMaterial = LumaAssets.Console;
            j.labels.Bake("Performer Labels");
            Solid(j, new Vector3(0, 0.5f, 0.02f), new Vector3(0.1f, 1, 0.1f), Quaternion.identity);
            Undo.RegisterCreatedObjectUndo(root, "Performer button");
        }
    }
}
