using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LumaRig.EditorTools
{
    public class LumaWindow : EditorWindow
    {
        int tab, count = 6, group;
        string search = "";
        float phaseSpread = 1, delaySpread = 0.3f, panSpread;
        bool onFloor;
        Vector2 scroll;
        LumaTrussProfile profile = LumaTrussProfile.Square;

        [MenuItem("Tools/LumaRig")]
        static void Open() { GetWindow<LumaWindow>("LumaRig").minSize = new Vector2(320, 380); }

        void OnEnable() { if (LumaAssets.Outdated) tab = 2; }
        void OnSelectionChange() { Repaint(); }

        Texture2D logo;
        void OnGUI()
        {
            if (logo == null) logo = LumaAssets.LogoTexture("LumaRig Wide");
            if (logo != null)
            {
                var bar = GUILayoutUtility.GetRect(10, 64, GUILayout.ExpandWidth(true));
                EditorGUI.DrawRect(bar, new Color(0.047f, 0.055f, 0.086f));
                float h = bar.height - 12, w = h * LumaAssets.WideAspect;
                GUI.DrawTexture(new Rect(bar.x + 10, bar.y + 6, w, h), logo, ScaleMode.StretchToFill, true);
            }
            tab = GUILayout.Toolbar(tab, new[] { "Fixtures", "Truss", "Setup" }, GUILayout.Height(26));
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (tab == 0) Fixtures(); else if (tab == 1) TrussTab(); else Setup();
            EditorGUILayout.EndScrollView();
        }

        static LumaTruss SelectedTruss { get { return Selection.activeGameObject == null ? null : Selection.activeGameObject.GetComponentInParent<LumaTruss>(); } }

        void Fixtures()
        {
            var truss = SelectedTruss;
            search = EditorGUILayout.TextField("Search", search);
            group = EditorGUILayout.IntSlider("Console group", group, 0, 7);
            if (truss != null)
            {
                count = EditorGUILayout.IntSlider("How many", count, 1, 40);
                EditorGUILayout.HelpBox("Click a fixture to hang " + count + " of them on " + truss.name + ".", MessageType.Info);
            }
            else
            {
                onFloor = EditorGUILayout.Toggle("Stand on floor, light up", onFloor);
                EditorGUILayout.HelpBox("Click a fixture to place one in front of the Scene view. Select a truss first to hang a row.", MessageType.Info);
            }

            string category = null;
            foreach (var d in FixtureLibrary.All)
            {
                if (search.Length > 0 && (d.name + " " + d.category + " " + d.hint).IndexOf(search, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (d.category != category) { category = d.category; EditorGUILayout.Space(4); EditorGUILayout.LabelField(category, EditorStyles.boldLabel); }
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button(d.name, GUILayout.Width(150))) Add(d, truss);
                EditorGUILayout.LabelField(d.hint, EditorStyles.miniLabel);
                EditorGUILayout.EndHorizontal();
            }

            var picked = Selection.gameObjects.Select(g => g.GetComponent<LumaFixture>()).Where(f => f != null).OrderBy(f => f.transform.GetSiblingIndex()).ToList();
            if (picked.Count < 2) return;
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Spread " + picked.Count + " selected fixtures", EditorStyles.boldLabel);
            phaseSpread = EditorGUILayout.Slider("Movement wave", phaseSpread, 0, 3);
            delaySpread = EditorGUILayout.Slider("Audio delay", delaySpread, 0, 1);
            panSpread = EditorGUILayout.Slider("Fan out (pan)", panSpread, -90, 90);
            if (GUILayout.Button("Apply spread")) LumaSpawner.Spread(picked, phaseSpread, delaySpread, panSpread);
        }

        void Add(FixtureDef d, LumaTruss truss)
        {
            if (truss != null)
            {
                var row = LumaSpawner.Hang(truss, d, count, group);
                if (row.Count == 0) Debug.LogWarning("[LumaRig] This truss has no horizontal piece to hang fixtures from.");
                else Selection.objects = row.Select(f => (Object)f.gameObject).ToArray();
                return;
            }
            LumaFixture one = onFloor ? LumaSpawner.Floor(null, d, ViewPoint(), group) : LumaSpawner.Fixture(d, null, ViewPoint(), Quaternion.identity);
            one.group = group;
            LumaSpawner.Save(one);
            Selection.activeGameObject = one.gameObject;
        }

        static Vector3 ViewPoint() { return SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero; }

        void TrussTab()
        {
            profile = (LumaTrussProfile)EditorGUILayout.EnumPopup("Section", profile);
            EditorGUILayout.HelpBox("Add a shape, then set its size in the Inspector. It rebuilds as you drag.", MessageType.Info);
            foreach (LumaTrussShape s in System.Enum.GetValues(typeof(LumaTrussShape)))
                if (GUILayout.Button(ObjectNames.NicifyVariableName(s.ToString()), GUILayout.Height(24)))
                {
                    var p = ViewPoint();
                    bool stands = s == LumaTrussShape.Tower || s == LumaTrussShape.Goalpost || s == LumaTrussShape.StageRoof || s == LumaTrussShape.Arch;
                    if (stands) p.y = 0;
                    Selection.activeGameObject = LumaSpawner.Truss(s, profile, null, p).gameObject;
                }
        }

        void Setup()
        {
            if (LumaAssets.Outdated) Step(false, "New models available", "Rebuilds the models, updates this scene and deletes old models nobody uses. Settings are kept.", "Update models", () => LumaSpawner.UpgradeScene());
            var suns = LumaSpawner.Suns(); bool own = LumaSpawner.DepthLight() != null;
            Step(own, "Depth light", own ? "Invisible, and lets beams stop at walls and light up avatars. Keep it in the scene." : suns.Count > 0 ? "Beams need one to stop at walls and avatars. '" + suns[0].name + "' does that job now, but its shadows cost far more than this invisible light." : "Beams need it to stop at walls and light up avatars.", "Generate depth light", LumaSpawner.AddDepthLight);
            if (own && suns.Count > 0) Step(false, "Sun shadows", "'" + suns[0].name + "' casts shadows, so every light and truss is drawn once more. A dark venue does not need them.", "Turn its shadows off", () => { foreach (var l in LumaSpawner.Suns()) { Undo.RecordObject(l, "Turn off sun shadows"); l.shadows = LightShadows.None; EditorUtility.SetDirty(l); } });
            int waiting = LightBlocking.Waiting;
            Step(waiting == 0, "Light blocking", waiting > 0 ? waiting + " fixtures do not know their surroundings yet, so their light passes through walls." : "Light stops at walls, floors and props. Fixtures you add or move are measured on their own; press the button after moving walls.", waiting > 0 ? "Measure now" : null, () => LightBlocking.Measure(true));
            if (waiting == 0 && GUILayout.Button("Measure walls again")) LightBlocking.Measure(true);
            LightBlocking.Auto = EditorGUILayout.ToggleLeft("Measure added and moved fixtures automatically", LightBlocking.Auto);
            Step(FindObjectOfType<LumaConsole>() != null, "Console", "Synced lighting desk. Optional: fixtures also run without it.", "Add", () => Selection.activeGameObject = LumaSpawner.Console(null, new Vector3(ViewPoint().x, 0, ViewPoint().z), Quaternion.identity).gameObject);
            if (FindObjectOfType<LumaConsole>() != null)
            {
                bool marked = FindObjectOfType<LumaStageArea>() != null;
                if (marked && !LumaSpawner.AreasConnected()) Step(false, "Stage area", "A stage area was added or removed.", "Connect", LumaSpawner.ConnectAreas);
                else Step(marked, "Stage area", "A box around your stage. Lights that follow aim at whoever is inside.", "Add", () => Selection.activeGameObject = LumaSpawner.StageArea(null, ViewPoint() + Vector3.up * 1.5f, new Vector3(8, 3.4f, 5)).gameObject);
                Step(LumaSpawner.HasPerformerButton(), "Performer button", "Optional. Takes every following light for one person, for a solo.", "Add", () => Selection.activeGameObject = LumaSpawner.PerformerButton(null, ViewPoint(), Quaternion.identity));
            }
            Step(FindObjectOfType<LumaPanel>() != null, "Settings panel", "Lets every visitor set brightness, quality and bloom for themselves.", "Add", () => Selection.activeGameObject = LumaSpawner.Panel(null, new Vector3(ViewPoint().x, 0, ViewPoint().z), Quaternion.identity).gameObject);
            string bloom = BloomSetup.Problem();
            Step(bloom == null, "Bloom", bloom ?? "The camera and the bloom volume find each other.", "Set up", BloomSetup.Fix);
            Step(GameObject.Find("AudioLink") != null, "AudioLink", "Optional. Install it with the Creator Companion and add its prefab. Until then fixtures pulse at 120 BPM.", null, null);
            EditorGUILayout.Space(8);
            if (GUILayout.Button("Build demo stage", GUILayout.Height(30))) DemoBuilder.Stage();
            if (GUILayout.Button("Build light showcase (every fixture, labelled)", GUILayout.Height(30))) DemoBuilder.Showcase();
            if (GUILayout.Button("Rebuild fixture models")) LumaSpawner.UpgradeScene();
            EditorGUILayout.Space(8);
            var all = FindObjectsOfType<LumaFixture>();
            EditorGUILayout.LabelField(all.Length + " fixtures in this scene", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Turn on 'Always Refresh' in the Scene view's effects menu to see movement outside Play mode.", MessageType.None);
        }

        static void Step(bool done, string title, string text, string button, System.Action act)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField((done ? "\u2713  " : "\u25CB  ") + title, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(text, EditorStyles.wordWrappedMiniLabel);
            if (!done && button != null && GUILayout.Button(button)) act();
            EditorGUILayout.EndVertical();
        }
    }

    [CustomEditor(typeof(LumaTruss)), CanEditMultipleObjects]
    public class LumaTrussEditor : Editor
    {
        bool dirty;
        public override void OnInspectorGUI()
        {
            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            if (EditorGUI.EndChangeCheck()) { dirty = true; foreach (LumaTruss t in targets) LumaSpawner.Rebuild(t, false); }
            // save the mesh once the slider is released, so dragging does not leave files behind
            if (dirty && GUIUtility.hotControl == 0 && Event.current.type == EventType.Repaint)
            {
                dirty = false;
                var list = targets;
                EditorApplication.delayCall += () => { foreach (LumaTruss t in list) if (t != null) LumaSpawner.Rebuild(t, true); };
            }
            if (GUILayout.Button("Hang fixtures...")) { EditorApplication.ExecuteMenuItem("Tools/LumaRig"); }
        }
        void OnDisable()
        {
            if (!dirty) return;
            foreach (LumaTruss t in targets) if (t != null) LumaSpawner.Rebuild(t, true);
        }
    }
}
