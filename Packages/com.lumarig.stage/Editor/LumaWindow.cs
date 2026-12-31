using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LumaRig.EditorTools
{
    public class LumaWindow : EditorWindow
    {
        int tab, count = 6, group;
        bool decoration;
        string search = "", category = "All";
        float phaseSpread = 1, delaySpread = 0.3f, panSpread, tile = 116;
        bool onFloor;
        Vector2 scroll;
        LumaTrussProfile profile = LumaTrussProfile.Square;
        LumaTrussShape shape = LumaTrussShape.StageRoof;
        FixtureDef picked;

        [MenuItem("Tools/LumaRig")]
        static void Open() { GetWindow<LumaWindow>("LumaRig").minSize = new Vector2(360, 420); }

        void OnEnable() { wantsMouseMove = true; if (LumaAssets.Outdated) tab = 3; }
        void OnSelectionChange() { Repaint(); }

        Texture2D logo;
        Rect list = new Rect(0, 0, 10000, 10000); // where the scrolling part is
        static bool inside;                       // the mouse is over it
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
            tab = GUILayout.Toolbar(tab, new[] { "Fixtures", "Truss", "Demos", "Setup" }, GUILayout.Height(26));
            // the picture of what is picked stays in view, the list below it scrolls
            if (tab == 0) FixtureHead(); else if (tab == 1) TrussHead();
            inside = list.Contains(Event.current.mousePosition);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (tab == 0) FixtureGrid(); else if (tab == 1) TrussGrid(); else if (tab == 2) Demos(); else Setup();
            EditorGUILayout.EndScrollView();
            if (Event.current.type == EventType.Repaint) list = GUILayoutUtility.GetLastRect();
            if (Event.current.type == EventType.MouseMove || Event.current.type == EventType.Used) Repaint(); // for the pictures that change under the mouse
        }

        static LumaTruss SelectedTruss { get { return Selection.activeGameObject == null ? null : Selection.activeGameObject.GetComponentInParent<LumaTruss>(); } }

        // ---------------- pictures ----------------
        static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        static Texture2D Picture(string name)
        {
            Texture2D t;
            if (pictures.TryGetValue(name, out t) && t != null) return t;
            t = AssetDatabase.LoadAssetAtPath<Texture2D>("Packages/com.lumarig.stage/Editor/Previews/" + name + ".jpg");
            if (t == null) t = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/LumaRig Scenes/Previews/" + name + ".jpg"); // scenes of your own
            pictures[name] = t;
            return t;
        }

        static readonly Color Back = new Color(0.07f, 0.075f, 0.09f), Chosen = new Color(0.15f, 0.65f, 1);

        /// <summary>One tile. Returns 1 when clicked, 2 when double-clicked. The second picture shows while the mouse is over it.</summary>
        static int Tile(Rect r, string name, string picture, string second, bool chosen)
        {
            var e = Event.current; bool over = inside && r.Contains(e.mousePosition);
            if (chosen) EditorGUI.DrawRect(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), Chosen);
            EditorGUI.DrawRect(r, Back);
            var view = new Rect(r.x, r.y, r.width, r.height - 20);
            var t = over && second != null ? Picture(second) ?? Picture(picture) : Picture(picture);
            if (t != null) GUI.DrawTexture(view, t, ScaleMode.ScaleAndCrop, false);
            else GUI.Label(view, "No picture", Middle);
            if (over) EditorGUI.DrawRect(new Rect(r.x, r.yMax - 20, r.width, 20), new Color(1, 1, 1, 0.09f));
            GUI.Label(new Rect(r.x + 2, r.yMax - 19, r.width - 4, 18), name, Middle);
            if (!over || e.type != EventType.MouseDown || e.button != 0) return 0;
            e.Use(); GUI.changed = true;
            return e.clickCount > 1 ? 2 : 1;
        }
        static GUIStyle middle;
        static GUIStyle Middle { get { return middle ?? (middle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip, normal = { textColor = new Color(0.86f, 0.89f, 0.94f) } }); } }

        /// <summary>Lays tiles out in as many columns as fit. Calls draw with the place of each one.</summary>
        void Grid(int amount, System.Action<int, Rect> draw)
        {
            float room = position.width - 26, gap = 6;
            int columns = Mathf.Max(1, (int)((room + gap) / (tile + gap)));
            float w = (room - gap * (columns - 1)) / columns, h = w + 20;
            for (int i = 0; i < amount; i += columns)
            {
                var line = GUILayoutUtility.GetRect(room, h + gap);
                for (int k = 0; k < columns && i + k < amount; k++) draw(i + k, new Rect(line.x + 4 + k * (w + gap), line.y + 3, w, h));
            }
        }

        /// <summary>The pictures of what is picked, side by side.</summary>
        void Show(string first, string second)
        {
            float room = position.width - 12, h = Mathf.Clamp(room * (second == null ? 0.5f : 0.4f), 120, 230);
            var r = GUILayoutUtility.GetRect(room, h);
            EditorGUI.DrawRect(r, Back);
            if (second == null) { if (Picture(first) != null) GUI.DrawTexture(r, Picture(first), ScaleMode.ScaleToFit, false); return; }
            float w = Mathf.Min(h, r.width * 0.42f);
            if (Picture(first) != null) GUI.DrawTexture(new Rect(r.x, r.y, w, h), Picture(first), ScaleMode.ScaleAndCrop, false);
            if (Picture(second) != null) GUI.DrawTexture(new Rect(r.x + w + 2, r.y, r.width - w - 2, h), Picture(second), ScaleMode.ScaleAndCrop, false);
        }

        // ---------------- fixtures ----------------
        void FixtureHead()
        {
            var truss = SelectedTruss;
            if (picked == null) picked = FixtureLibrary.All[0];
            Show(picked.id, picked.id + " Light");
            EditorGUILayout.LabelField(picked.name, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(picked.hint + ". " + picked.emitters.Count + (picked.emitters.Count == 1 ? " beam, " : " beams, ") + picked.angle.ToString("0.#") + "\u00b0 wide, reaches " + picked.length.ToString("0") + " m.", EditorStyles.wordWrappedMiniLabel);
            decoration = EditorGUILayout.Toggle(new GUIContent("Decoration", "The desk does not control it and does not show it."), decoration);
            GUI.enabled = !decoration; group = EditorGUILayout.Popup("Group on the desk", group, GroupNames()); GUI.enabled = true;
            if (truss != null) count = EditorGUILayout.IntSlider("How many", count, 1, 40);
            else onFloor = EditorGUILayout.Toggle("Stand on floor, light up", onFloor);
            if (GUILayout.Button(truss != null ? "Hang " + count + " on " + truss.name : "Place in front of the Scene view", GUILayout.Height(28))) Add(picked, truss);
            if (truss == null) EditorGUILayout.LabelField("Select a truss first to hang a whole row at once.", EditorStyles.miniLabel);
            if (picked.blacklight)
            {
                EditorGUILayout.LabelField("Blacklights light up objects with a neon paint material.", EditorStyles.miniLabel);
                if (GUILayout.Button("Give the selected objects neon paint", EditorStyles.miniButton)) foreach (var g in Selection.gameObjects) Paint(g);
            }
            Spreads();
            EditorGUILayout.BeginHorizontal();
            search = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField);
            var names = new List<string> { "All" }; foreach (var d in FixtureLibrary.All) if (!names.Contains(d.category)) names.Add(d.category);
            category = names[EditorGUILayout.Popup(Mathf.Max(0, names.IndexOf(category)), names.ToArray(), GUILayout.Width(140))];
            tile = GUILayout.HorizontalSlider(tile, 80, 220, GUILayout.Width(60));
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>A neon material with the color and picture the object had.</summary>
        static void Paint(GameObject g)
        {
            var r = g.GetComponent<MeshRenderer>();
            if (r == null || r.sharedMaterial == null || r.sharedMaterial.shader.name == "LumaRig/Neon Paint" || g.GetComponentInParent<LumaFixture>() != null) return;
            var old = r.sharedMaterial; var m = new Material(Shader.Find("LumaRig/Neon Paint")) { enableInstancing = true };
            if (old.HasProperty("_Color")) m.color = old.color;
            if (old.HasProperty("_MainTex")) { m.mainTexture = old.mainTexture; m.mainTextureScale = old.mainTextureScale; m.mainTextureOffset = old.mainTextureOffset; }
            LumaAssets.Folder(LumaAssets.Root + "/Materials");
            AssetDatabase.CreateAsset(m, AssetDatabase.GenerateUniqueAssetPath(LumaAssets.Root + "/Materials/Neon " + old.name.Replace("/", " ") + ".mat"));
            Undo.RecordObject(r, "Neon paint"); r.sharedMaterial = m;
        }

        /// <summary>The sixteen groups with the names they have on the desk in this scene.</summary>
        static string[] GroupNames()
        {
            var desk = FindObjectOfType<LumaConsole>(); var list = new string[16];
            for (int i = 0; i < 16; i++)
            {
                list[i] = (i + 1).ToString();
                if (desk != null && i < desk.groupNames.Length && !string.IsNullOrEmpty(desk.groupNames[i])) list[i] += "  " + desk.groupNames[i].Replace("/", "-");
                else if (i > 7 && (desk == null || !desk.large)) list[i] += "  (big desk)";
            }
            return list;
        }

        void FixtureGrid()
        {
            var truss = SelectedTruss; FixtureDef place = null; bool any = false;
            foreach (var shelf in FixtureLibrary.All.GroupBy(d => d.category))
            {
                if (category != "All" && shelf.Key != category) continue;
                var list = shelf.Where(d => search.Length == 0 || (d.name + " " + d.category + " " + d.hint).IndexOf(search, System.StringComparison.OrdinalIgnoreCase) >= 0).ToList();
                if (list.Count == 0) continue;
                any = true;
                EditorGUILayout.LabelField(shelf.Key, EditorStyles.boldLabel);
                Grid(list.Count, (i, r) =>
                {
                    int hit = Tile(r, list[i].name, list[i].id, list[i].id + " Light", list[i] == picked);
                    if (hit > 0) picked = list[i];
                    if (hit > 1) place = list[i];
                });
            }
            if (!any) EditorGUILayout.LabelField("Nothing matches.", EditorStyles.miniLabel);
            else EditorGUILayout.LabelField("Hover to see the light. Double-click to place it.", EditorStyles.miniLabel);
            if (place != null) { Add(place, truss); GUIUtility.ExitGUI(); }
        }

        void Spreads()
        {
            var row = Selection.gameObjects.Select(g => g.GetComponent<LumaFixture>()).Where(f => f != null).OrderBy(f => f.transform.GetSiblingIndex()).ToList();
            EditorGUILayout.BeginHorizontal();
            GUI.enabled = row.Count > 0;
            if (GUILayout.Button(decoration ? "Make selected lights decoration" : "Move selected lights here", EditorStyles.miniButton)) foreach (var f in row) { Undo.RecordObject(f, "Change group"); f.decoration = decoration; if (!decoration) f.group = group; LumaSpawner.Save(f); }
            GUI.enabled = true;
            if (GUILayout.Button(decoration ? "Select all decoration" : "Select this group", EditorStyles.miniButton)) Selection.objects = FindObjectsOfType<LumaFixture>().Where(f => decoration ? f.decoration : f.group == group && !f.decoration).Select(f => (Object)f.gameObject).ToArray();
            EditorGUILayout.EndHorizontal();
            if (row.Count < 2) return;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Spread " + row.Count + " selected fixtures", EditorStyles.boldLabel);
            phaseSpread = EditorGUILayout.Slider("Movement wave", phaseSpread, 0, 3);
            delaySpread = EditorGUILayout.Slider("Audio delay", delaySpread, 0, 1);
            panSpread = EditorGUILayout.Slider("Fan out (pan)", panSpread, -90, 90);
            if (GUILayout.Button("Apply spread")) LumaSpawner.Spread(row, phaseSpread, delaySpread, panSpread);
            EditorGUILayout.EndVertical();
        }

        void Add(FixtureDef d, LumaTruss truss)
        {
            if (truss != null)
            {
                var row = LumaSpawner.Hang(truss, d, count, group);
                if (row.Count == 0) Debug.LogWarning("[LumaRig] This truss has no horizontal piece to hang fixtures from.");
                else
                {
                    if (decoration) foreach (var f in row) { f.decoration = true; LumaSpawner.Save(f); }
                    Selection.objects = row.Select(f => (Object)f.gameObject).ToArray();
                }
                return;
            }
            LumaFixture one = onFloor ? LumaSpawner.Floor(null, d, ViewPoint(), group) : LumaSpawner.Fixture(d, null, ViewPoint(), Quaternion.identity);
            one.group = group; one.decoration = decoration;
            LumaSpawner.Save(one);
            Selection.activeGameObject = one.gameObject;
        }

        static Vector3 ViewPoint() { return SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero; }

        // ---------------- truss ----------------
        static readonly string[] ShapeHints =
        {
            "A straight run. Hang it above a stage or a dance floor.", "One upright, for lights at the side of a stage.", "Two uprights and a crossbar. The simplest stage.", "Four legs, a frame and crossbars. Holds a whole stage.",
            "A flat frame, for a pod above the crowd.", "A ring, for a centerpiece.", "Half a ring, for the back of a DJ booth.", "A curved gate for entrances and tunnels."
        };
        static readonly string[] ProfileHints = { "Four tubes. The concert standard.", "Three tubes. Lighter, for bars and clubs.", "Two tubes. Flat, for low ceilings.", "One tube. For theaters and small rooms." };

        void TrussHead()
        {
            Show("Truss " + shape + " " + profile, null);
            EditorGUILayout.LabelField(ObjectNames.NicifyVariableName(shape.ToString()) + ", " + profile.ToString().ToLowerInvariant() + " section", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(ShapeHints[(int)shape] + " " + ProfileHints[(int)profile] + " Set its size in the Inspector afterwards; it rebuilds as you drag.", EditorStyles.wordWrappedMiniLabel);
            if (GUILayout.Button("Add this truss", GUILayout.Height(28))) AddTruss();
        }

        void TrussGrid()
        {
            bool place = false;
            EditorGUILayout.LabelField("Section", EditorStyles.boldLabel);
            Grid(4, (i, r) => { if (Tile(r, ((LumaTrussProfile)i).ToString(), "Section " + (LumaTrussProfile)i, null, (int)profile == i) > 0) profile = (LumaTrussProfile)i; });
            EditorGUILayout.LabelField("Shape", EditorStyles.boldLabel);
            Grid(8, (i, r) =>
            {
                var s = (LumaTrussShape)i; int hit = Tile(r, ObjectNames.NicifyVariableName(s.ToString()), "Truss " + s + " " + profile, null, shape == s);
                if (hit > 0) shape = s;
                if (hit > 1) place = true;
            });
            EditorGUILayout.LabelField("Double-click a shape to add it.", EditorStyles.miniLabel);
            if (place) { AddTruss(); GUIUtility.ExitGUI(); }
        }

        void AddTruss()
        {
            var p = ViewPoint();
            if (shape == LumaTrussShape.Tower || shape == LumaTrussShape.Goalpost || shape == LumaTrussShape.StageRoof || shape == LumaTrussShape.Arch) p.y = 0; // these stand
            Selection.activeGameObject = LumaSpawner.Truss(shape, profile, null, p).gameObject;
        }

        // ---------------- demos ----------------
        bool newScene = true;
        void Demos()
        {
            EditorGUILayout.HelpBox("Finished venues to walk through and take apart. Signs in front of the stage explain why every light hangs where it does.", MessageType.Info);
            newScene = EditorGUILayout.ToggleLeft("Build in a new scene, ready to upload", newScene);
            if (!newScene) EditorGUILayout.LabelField("Building into the open scene. A world should have only one lighting desk.", EditorStyles.wordWrappedMiniLabel);
            DemoBuilder.Venue build = null;
            foreach (var v in DemoBuilder.Venues)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                float room = position.width - 40;
                var r = GUILayoutUtility.GetRect(room, Mathf.Clamp(room * 0.42f, 90, 240));
                EditorGUI.DrawRect(r, Back);
                if (Picture("Demo " + v.name) != null) GUI.DrawTexture(r, Picture("Demo " + v.name), ScaleMode.ScaleAndCrop, false);
                EditorGUILayout.LabelField(v.name, EditorStyles.boldLabel);
                EditorGUILayout.LabelField(v.text, EditorStyles.wordWrappedMiniLabel);
                if (GUILayout.Button("Build " + v.name.ToLowerInvariant(), GUILayout.Height(26))) build = v;
                EditorGUILayout.EndVertical();
            }
            if (build != null) { DemoBuilder.Build(build, newScene); GUIUtility.ExitGUI(); }
        }

        float roomWidth = 20, roomDepth = 20, roomHeight = 8; bool roomFloor = true;
        void RoomStep()
        {
            bool there = DemoBuilder.FindRoom() != null;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField((there ? "\u2713  " : "\u25CB  ") + "Room", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(there ? "Building it again changes its size. It keeps its place and the materials you gave it." : "Optional. Walls, floor and ceiling that light stops at and trusses hang from. A plain cube does not work as a room: it is see-through from the inside.", EditorStyles.wordWrappedMiniLabel);
            roomWidth = EditorGUILayout.Slider("Width (m)", roomWidth, 4, 100); roomDepth = EditorGUILayout.Slider("Depth (m)", roomDepth, 4, 100); roomHeight = EditorGUILayout.Slider("Height (m)", roomHeight, 2.5f, 40);
            roomFloor = EditorGUILayout.ToggleLeft("With a floor (switch off when you have one)", roomFloor);
            bool press = GUILayout.Button(there ? "Build it again with this size" : "Add a room");
            EditorGUILayout.EndVertical();
            if (press) { DemoBuilder.AddRoom(roomWidth, roomDepth, roomHeight, roomFloor); GUIUtility.ExitGUI(); }
        }

        void Setup()
        {
            if (LumaAssets.Outdated) Step(false, "New models available", "Rebuilds the models, updates this scene and deletes old models nobody uses. Settings are kept.", "Update models", () => LumaSpawner.UpgradeScene());
            var glow = FindObjectOfType<LumaGlow>();
            Step(glow != null, "Stage glow (test)", glow != null ? "Trusses take the color of the lamps around them." : "Optional. Trusses take the color of the lamps around them, live and without real lights.", "Make trusses glow", () => GlowSetup.Add());
            if (glow != null && GUILayout.Button("Take the stage glow away", EditorStyles.miniButton)) { GlowSetup.Remove(); GUIUtility.ExitGUI(); }
#if LUMARIG_LIGHT_VOLUMES
            string volume = VolumeSetup.Problem(); bool hasVolume = VolumeSetup.Find() != null;
            Step(volume == null, "Light Volumes (test)", volume ?? "Avatars and materials with light volumes take the light of the show. How strong: Intensity on '" + VolumeSetup.Name + "'.", "Light up avatars", VolumeSetup.Add);
            if (hasVolume && glow != null && !VolumeSetup.Automatic(VolumeSetup.Find(), glow) && GUILayout.Button("Fit the light volume to the room again", EditorStyles.miniButton)) VolumeSetup.Fit();
            if (hasVolume && GUILayout.Button("Take the light volume away", EditorStyles.miniButton)) { VolumeSetup.Remove(); GUIUtility.ExitGUI(); }
#endif
            var suns = LumaSpawner.Suns(); bool own = LumaSpawner.DepthLight() != null;
            Step(own, "Depth light", own ? "Invisible, and lets beams stop at walls and light up avatars. Keep it in the scene." : suns.Count > 0 ? "Beams need one to stop at walls and avatars. '" + suns[0].name + "' does that job now, but its shadows cost far more than this invisible light." : "Beams need it to stop at walls and light up avatars.", "Generate depth light", LumaSpawner.AddDepthLight);
            if (own && suns.Count > 0) Step(false, "Sun shadows", "'" + suns[0].name + "' casts shadows, so every light and truss is drawn once more. A dark venue does not need them.", "Turn its shadows off", () => { foreach (var l in LumaSpawner.Suns()) { Undo.RecordObject(l, "Turn off sun shadows"); l.shadows = LightShadows.None; EditorUtility.SetDirty(l); } });
            if (FindObjectOfType<LumaFixture>() != null) Step(HazeSetup.Ready, "Fast haze", HazeSetup.Ready ? "Draws all beams together at a smaller size, so standing between the lights stays smooth. Keep it in the scene. It works in play mode and in VRChat." : "Without it every beam is drawn at full size, which is very slow for anyone who stands between the lights.", "Add", HazeSetup.Ensure);
            int waiting = LightBlocking.Waiting;
            Step(waiting == 0, "Light blocking", waiting > 0 ? waiting + " fixtures do not know their surroundings yet, so their light passes through walls." : "Light stops at walls, floors and props. Fixtures you add or move are measured on their own; press the button after moving walls.", waiting > 0 ? "Measure now" : null, () => LightBlocking.Measure(true));
            if (waiting == 0 && GUILayout.Button("Measure walls again")) LightBlocking.Measure(true);
            LightBlocking.Auto = EditorGUILayout.ToggleLeft("Measure added and moved fixtures automatically", LightBlocking.Auto);
            if (DemoBuilder.ArenaIsOld) Step(false, "Arena demo", "Brings it up to date: nine lasers, sixteen groups with the big desk, and number plates that match the groups. Only what is missing is added, and your own objects stay.", "Update this arena", DemoBuilder.UpdateArena);
            else if (DemoBuilder.ArenaPodsStill) Step(false, "Moving pods", "The three round trusses above the band hang on cables and move with their lights. A truss console next to the lighting desk controls them. Everything else stays as it is.", "Make the pods move", DemoBuilder.MovePods);
            if (DemoBuilder.ShowcaseIsOld) Step(false, "Light showcase", "There are lights without a booth. This builds all booths again. Your world settings and everything outside the showcase stay, changes you made inside it are lost.", "Update this showcase", DemoBuilder.UpdateShowcase);
            RoomStep();
            var desk = FindObjectOfType<LumaConsole>();
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField((desk != null ? "\u2713  " : "\u25CB  ") + "Lighting desk", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(desk == null ? "Synced. Optional: fixtures also run without it." : "Switching keeps names, cues and settings.", EditorStyles.wordWrappedMiniLabel);
            int size = GUILayout.Toolbar(desk == null ? -1 : desk.large ? 1 : 0, new[] { "Small, 8 groups (3.3 m)", "Big, 16 groups (4.9 m)" });
            int kind = desk == null ? -1 : GUILayout.Toolbar(desk.touch ? 1 : 0, new[] { "Classic, all keys in rows", "Pro Max, touch screen" });
            EditorGUILayout.EndVertical();
            if (kind >= 0 && desk.touch != (kind == 1)) { Undo.RecordObject(desk, "Desk type"); desk.touch = kind == 1; ConsoleBuilder.Build(desk); }
            if (size >= 0 && desk == null) Selection.activeGameObject = LumaSpawner.Console(null, new Vector3(ViewPoint().x, 0, ViewPoint().z), Quaternion.identity, null, size == 1, true).gameObject;
            else if (size >= 0 && desk.large != (size == 1)) { Undo.RecordObject(desk, "Desk size"); desk.large = size == 1; ConsoleBuilder.Build(desk); }
            if (FindObjectOfType<LumaConsole>() != null)
            {
                bool marked = FindObjectOfType<LumaStageArea>() != null;
                if (marked && !LumaSpawner.AreasConnected()) Step(false, "Stage area", "A stage area was added or removed.", "Connect", LumaSpawner.ConnectAreas);
                else Step(marked, "Stage area", "A box around your stage. Lights that follow aim at whoever is inside.", "Add", () => Selection.activeGameObject = LumaSpawner.StageArea(null, ViewPoint() + Vector3.up * 1.5f, new Vector3(8, 3.4f, 5)).gameObject);
                Step(LumaSpawner.HasPerformerButton(), "Performer button", "Optional. Takes every following light for one person, for a solo.", "Add", () => Selection.activeGameObject = LumaSpawner.PerformerButton(null, ViewPoint(), Quaternion.identity));
                var backstage = FindObjectOfType<LumaPerformerDesk>();
                if (backstage != null && !ConsoleBuilder.Connected(backstage)) Step(false, "Performer console", "Follow spots or the lighting desk have changed.", "Connect", () => ConsoleBuilder.Build(backstage));
                else Step(backstage != null, "Performer console", backstage != null ? "Performers set their spot, their glare and send signals to the lighting desk." : "Optional, for backstage or a green room. Performers choose how the spots follow them, soften the glare for their own eyes and send signals to the lighting desk.", "Add", () => { if (!DemoBuilder.AddArenaBackstage()) Selection.activeGameObject = LumaSpawner.PerformerDesk(null, new Vector3(ViewPoint().x, 0, ViewPoint().z), Quaternion.identity).gameObject; });
            }
            var twice = LumaSpawner.Doubled();
            if (twice.Count > 0) Step(false, "Doubled lights", twice.Count + (twice.Count == 1 ? " object stands" : " objects stand") + " exactly inside another one of the same kind. That costs performance, and settings only seem to work on one of the two.", "Remove", () => LumaSpawner.RemoveDoubled());
            if (FindObjectOfType<LumaMover>() != null)
            {
                var trussDesk = FindObjectOfType<LumaTrussDesk>();
                if (trussDesk != null && !ConsoleBuilder.Connected(trussDesk)) Step(false, "Truss console", "A moving truss was added, removed, moved to another place or put in another group.", "Connect", () => ConsoleBuilder.Build(trussDesk));
                else Step(trussDesk != null, "Truss console", trussDesk != null ? "Moves the trusses that hang on cables, in up to eight groups. Select a truss to choose its group." : "A console of its own for the trusses on cables: shapes, height, lean and speed. Without it they move by themselves.", "Add", () => { if (!DemoBuilder.AddArenaTrussDesk()) Selection.activeGameObject = LumaSpawner.TrussDesk(null, new Vector3(ViewPoint().x, 0, ViewPoint().z), Quaternion.identity).gameObject; });
            }
            Step(FindObjectOfType<LumaPanel>() != null, "Settings panel", "Lets every visitor set brightness, quality and bloom for themselves.", "Add", () => Selection.activeGameObject = LumaSpawner.Panel(null, new Vector3(ViewPoint().x, 0, ViewPoint().z), Quaternion.identity).gameObject);
            var video = FindObjectOfType<LumaVideo>();
            if (video == null) Step(false, "Video colors", "Optional. Lights take their colors from the video screen.", "Add", () => Selection.activeGameObject = VideoSetup.Add().gameObject);
            else
            {
                bool fixable; string trouble = VideoSetup.Problem(video, out fixable);
                Step(trouble == null, "Video colors", trouble ?? "Set a light's Color Source to Video, or press Video on the desk.", fixable ? "Share the picture" : null, VideoSetup.ShareVizVid);
                if (GUILayout.Button("Spread the picture over all lights")) VideoSetup.Fit(video);
            }
            if (GUILayout.Button("Add LED video wall")) Selection.activeGameObject = VideoSetup.AddWall(null, ViewPoint() + Vector3.up * 2.5f, Quaternion.identity, 8, 4.5f);
            Step(ConsoleBuilder.HasCredit, "Credit tile", ConsoleBuilder.HasCredit ? "Thank you for the credit." : "Public worlds have to credit LumaRig. The desk does that already; this tile also leads to the project page. Look at a wall in the Scene view to hang it there.", "Add credit tile", ConsoleBuilder.AddCredit);
            string bloom = BloomSetup.Problem();
            Step(bloom == null, "Bloom", bloom ?? "The camera and the bloom volume find each other.", "Set up", BloomSetup.Fix);
            var sound = AudioLevel.Find();
            if (sound == null) Step(GameObject.Find("AudioLink") != null, "AudioLink", "Optional. Install it with the Creator Companion and add its prefab. Until then fixtures pulse at 120 BPM.", null, null);
            else Step(AudioLevel.Good(sound), "Automatic sound level", AudioLevel.Good(sound) ? "Quiet and loud videos drive the lights equally. Nobody has to touch AudioLink's gain." : "AudioLink gives up on quiet videos, so the lights stay dark until someone turns its gain up. This lets it follow down to about 1% volume.", "Level the sound", () => AudioLevel.Set(sound));
            EditorGUILayout.Space(8);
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
            bool scaled = false;
            foreach (LumaTruss t in targets) scaled |= (t.transform.lossyScale - Vector3.one).sqrMagnitude > 0.0001f;
            if (scaled) EditorGUILayout.HelpBox("This truss is resized with the Scale tool. That works, but its tubes and the lights on it shrink or grow too. For a real-looking truss keep the scale at 1 and set Width above.", MessageType.Info);
            bool fits = false, moves = false;
            foreach (LumaTruss t in targets) { fits |= MoverSetup.Fits(t); moves |= t.GetComponent<LumaMover>() != null; }
            if (fits && !moves && GUILayout.Button("Hang on cables, so it can move"))
            {
                foreach (LumaTruss t in targets) if (MoverSetup.Fits(t)) MoverSetup.Add(t);
                LightBlocking.Measure(false); StageMap.Refresh(); GUIUtility.ExitGUI();
            }
            if (moves && GUILayout.Button("Stop moving, take the cables away")) { foreach (LumaTruss t in targets) MoverSetup.Remove(t); GUIUtility.ExitGUI(); }
        }
        void OnDisable()
        {
            if (!dirty) return;
            foreach (LumaTruss t in targets) if (t != null) LumaSpawner.Rebuild(t, true);
        }
    }
}
