using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LumaRig.EditorTools
{
    /// <summary>The two example scenes: a festival stage, and a hall that shows every fixture with its name.</summary>
    public static partial class DemoBuilder
    {
        static readonly Color Blue = new Color(0.06f, 0.18f, 1), Cyan = new Color(0, 0.8f, 1), Pink = new Color(1, 0.07f, 0.5f), Violet = new Color(0.45f, 0.1f, 1), Warm = new Color(1, 0.66f, 0.34f), Orange = new Color(1, 0.35f, 0.05f);

        /// <summary>Fresh root object. Asks first if an earlier one would be replaced.</summary>
        static Transform Root(string name, Vector3 pos)
        {
            var old = GameObject.Find(name);
            if (old != null)
            {
                if (!EditorUtility.DisplayDialog("LumaRig", "'" + name + "' is already in this scene. Replace it? Changes you made inside it are lost.", "Replace", "Cancel")) return null;
                Undo.DestroyObjectImmediate(old);
            }
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, name);
            go.transform.position = pos;
            if (!LumaSpawner.HasDepthLight()) LumaSpawner.AddDepthLight();
            return go.transform;
        }

        static GameObject Block(Transform parent, string name, Vector3 center, Vector3 size, Material material)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = center; g.transform.localScale = size;
            g.GetComponent<MeshRenderer>().sharedMaterial = material;
            GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return g;
        }
        /// <summary>Invisible walls around an open floor, so nobody walks off it.</summary>
        static void Fence(Transform root, Vector3 middle, float width, float length)
        {
            for (int i = 0; i < 4; i++)
            {
                bool side = i < 2; float s = i % 2 == 0 ? -1 : 1;
                var g = new GameObject("Fence", typeof(BoxCollider));
                g.transform.SetParent(root, false);
                g.transform.localPosition = middle + new Vector3(side ? s * (width / 2 + 0.3f) : 0, 10, side ? 0 : s * (length / 2 + 0.3f));
                g.GetComponent<BoxCollider>().size = side ? new Vector3(1, 21, length + 2) : new Vector3(width + 2, 21, 1);
            }
        }
        static Material Floor { get { return LumaAssets.Plain("Floor", new Color(0.2f, 0.2f, 0.21f), 0.72f); } }
        static Material Wall { get { return LumaAssets.Plain("Wall", new Color(0.24f, 0.24f, 0.26f), 0.2f); } }
        static Material Deck { get { return LumaAssets.Plain("Deck", new Color(0.11f, 0.11f, 0.12f), 0.45f); } }
        static Material Backlight { get { return LumaAssets.Plain("Backlight", new Color(0.1f, 0.1f, 0.12f), 0.1f, new Color(0.055f, 0.065f, 0.085f)); } }
        static Material Glow { get { return LumaAssets.Plain("Glow Line", new Color(0.02f, 0.02f, 0.02f), 0.5f, new Color(0.1f, 0.75f, 1.4f)); } }

        static LumaTruss Truss(Transform parent, LumaTrussShape shape, LumaTrussProfile profile, Vector3 pos, float w, float h, float d, float turn = 0, int bars = 1)
        {
            var t = LumaSpawner.Truss(shape, profile, parent, pos);
            t.transform.localRotation = Quaternion.Euler(0, turn, 0);
            t.width = w; t.height = h; t.depth = d; t.crossBars = bars;
            LumaSpawner.Rebuild(t, true);
            return t;
        }
        static void Set(IEnumerable<LumaFixture> row, Color? color, float tilt, float intensity = 1)
        {
            foreach (var f in row) { if (color.HasValue) f.color = color.Value; f.tilt = tilt; f.intensity *= intensity; LumaSpawner.Save(f); }
        }
        static LumaFixture One(Transform parent, string name, Vector3 pos, Quaternion rot, int group, Color? color, float tilt, float intensity = 1)
        {
            var f = LumaSpawner.Fixture(LumaSpawner.Find(name), parent, pos, rot);
            f.group = group; Set(new[] { f }, color, tilt, intensity);
            return f;
        }
        /// <summary>Standing on the floor, light going up. Positive tilt leans toward the audience.</summary>
        static LumaFixture Stand(Transform parent, string name, Vector3 pos, int group, Color? color, float tilt, float intensity = 1) { return One(parent, name, pos, Quaternion.Euler(0, 0, 180), group, color, tilt, intensity); }

        // ---------------- festival stage ----------------
        public static void Stage()
        {
            var root = Root("LumaRig Demo Stage", Vector3.zero);
            if (root == null) return;
            const float top = 1.2f;

            // building
            Block(root, "Floor", new Vector3(0, -0.05f, -4), new Vector3(44, 0.1f, 44), Floor);
            Fence(root, new Vector3(0, 0, -4), 44, 44);
            Block(root, "Back wall", new Vector3(0, 6, 12.2f), new Vector3(44, 12, 0.3f), Wall);
            Block(root, "Stage", new Vector3(0, top / 2, 5), new Vector3(17, top, 10), Deck);
            Block(root, "Stage edge light", new Vector3(0, top - 0.06f, -0.015f), new Vector3(17, 0.03f, 0.03f), Glow);
            for (int i = 0; i < 2; i++) { Block(root, "Riser", new Vector3(0, top + 0.25f + i * 0.25f, 7.2f + i * 1.2f), new Vector3(7 - i * 2, 0.5f + i * 0.5f, 2.4f - i * 1.2f), Deck); Block(root, "Riser light", new Vector3(0, top + 0.47f + i * 0.5f, 5.985f + i * 1.8f), new Vector3(7 - i * 2, 0.025f, 0.03f), Glow); }
            for (int s = -1; s <= 1; s += 2)
            {
                Block(root, "Runway", new Vector3(s * 10.4f, top / 2, 3.5f), new Vector3(3.6f, top, 3), Deck);
                for (int k = 0; k < 4; k++) Block(root, "Speaker", new Vector3(s * 7.6f, 7.7f - k * 0.42f, -0.7f + k * k * 0.03f), new Vector3(1.1f, 0.4f, 0.6f), LumaAssets.Dark);
                for (int k = 0; k < 3; k++) Block(root, "Subwoofer", new Vector3(s * (4 + k * 1.3f), 0.35f, -1.1f), new Vector3(1.25f, 0.7f, 0.8f), LumaAssets.Dark);
            }
            for (int i = -5; i <= 5; i++) Block(root, "Barrier", new Vector3(i * 1.5f, 0.55f, -2.6f), new Vector3(1.46f, 1.1f, 0.06f), LumaAssets.Dark);

            // steel
            var roof = Truss(root, LumaTrussShape.StageRoof, LumaTrussProfile.Square, new Vector3(0, 0, 5), 18.5f, 9, 11.5f, 0, 2);
            var front = Truss(root, LumaTrussShape.Straight, LumaTrussProfile.Square, new Vector3(0, 8, -2.4f), 16, 4, 6);
            var back = Truss(root, LumaTrussShape.Straight, LumaTrussProfile.Triangle, new Vector3(0, 7.2f, 10.2f), 15, 4, 6);
            var ring = Truss(root, LumaTrussShape.Circle, LumaTrussProfile.Triangle, new Vector3(0, 6.9f, 4.5f), 6, 4, 6);

            // group 0: front wash and warm key light
            Set(LumaSpawner.Hang(front, LumaSpawner.Find("Wash Head"), 7, 0), Blue, -38);
            foreach (float x in new[] { -5.2f, -1.9f, 1.9f, 5.2f }) One(front.transform, "Fresnel", new Vector3(x, -0.18f, 0.145f), Quaternion.identity, 0, Warm, -38, 0.7f);
            // group 1: needles from the back
            Set(LumaSpawner.Hang(back, LumaSpawner.Find("Beam Head"), 11, 1), Cyan, 32);
            // group 2: gobos from the roof
            Set(LumaSpawner.Hang(roof, LumaSpawner.Find("Spot Head"), 12, 2), Pink, 0);
            // group 3: bars on the stage floor
            for (int i = 0; i < 6; i++) Stand(root, "Pixel Beam Bar", new Vector3(-6.5f + i * 2.6f, top, 9.4f), 3, Orange, 10).phase = i / 6f;
            for (int s = -1; s <= 1; s += 2) Stand(root, "Tilting Beam Bar", new Vector3(s * 5.6f, top, 5.6f), 3, Violet, 15);
            // group 4: lasers
            Stand(root, "Fan Laser", new Vector3(0, top + 1.5f, 9.3f), 4, null, 52);
            for (int s = -1; s <= 1; s += 2) Stand(root, "Tunnel Laser", new Vector3(s * 7.6f, top, 8.6f), 4, new Color(1, 0.05f, 0.25f), 48);
            // group 5: blinders into the crowd
            for (int s = -1; s <= 1; s += 2) { One(front.transform, "Blinder 8-Lite", new Vector3(s * 3.55f, -0.18f, -0.145f), Quaternion.identity, 5, null, 62, 0.45f); One(front.transform, "Blinder 8-Lite", new Vector3(s * 6.9f, -0.18f, -0.145f), Quaternion.identity, 5, null, 62, 0.45f); }
            // group 6: strobes low on the stage
            for (int i = 0; i < 4; i++) { var f = Stand(root, "Color Strobe", new Vector3(-6 + i * 4, top, 1.1f), 6, null, 50, 0.3f); f.strobe = 0; f.audioAmount = 1; f.audioDelay = i * 0.08f; f.band = LumaBand.HighMid; LumaSpawner.Save(f); }
            // group 7: ring over the stage, honeycomb wall, light towers
            Set(LumaSpawner.Hang(ring, LumaSpawner.Find("Bee-Eye Head"), 8, 7), Violet, 0);
            string[] wall = { "Honeycomb Hex", "Honeycomb Octo", "Honeycomb Hex", "Honeycomb Octo", "Honeycomb Hex" };
            for (int i = 0; i < 5; i++)
            {
                var f = One(root, wall[i], new Vector3((i - 2) * 1.5f, 5.3f - Mathf.Abs(i - 2) * 0.35f, 9.6f), Quaternion.identity, 7, null, 84, 0.3f);
                f.audioDelay = Mathf.Abs(i - 2) * 0.12f; LumaSpawner.Save(f);
            }
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 2; k++)
                {
                    var tower = Truss(root, LumaTrussShape.Tower, LumaTrussProfile.Square, new Vector3(s * (10.6f + k * 2.6f), k == 0 ? top : 0, 3 - k * 3.4f), 4, 5.6f - k * 1.2f, 4);
                    for (int i = 0; i < 4 - k; i++)
                    {
                        var f = One(tower.transform, "Pixel Tube", new Vector3(0, 0.75f + i * 1.12f, -0.185f), Quaternion.Euler(-90, 0, 90), 7, s < 0 ? Cyan : Pink, 0);
                        f.audioDelay = i * 0.1f; f.phase = i * 0.25f; f.pixelEffect = LumaPixelEffect.Wave; LumaSpawner.Save(f);
                    }
                    One(tower.transform, k == 0 ? "Hybrid Head" : "Wash Head", new Vector3(0, 5.72f - k * 1.2f, 0), Quaternion.Euler(0, 0, 180), 2, k == 0 ? Cyan : Violet, 40);
                }
            // over the crowd: scanners and a mirror ball
            for (int s = -1; s <= 1; s += 2)
            {
                var side = Truss(root, LumaTrussShape.Straight, LumaTrussProfile.Triangle, new Vector3(s * 9, 7, -9), 8, 4, 6, 90);
                var scans = LumaSpawner.Hang(side, LumaSpawner.Find("Scanner"), 3, 2);
                foreach (var f in scans) f.transform.localRotation = Quaternion.Euler(0, s * -90 - 90, 0);
                Set(scans, s < 0 ? Cyan : Orange, 40);
            }
            One(root, "Mirror Ball", new Vector3(0, 7.6f, -8.5f), Quaternion.identity, -1, null, 0);

            // front of house
            Block(root, "Desk riser", new Vector3(0, 0.15f, -17), new Vector3(6, 0.3f, 4), Deck);
            Block(root, "Desk riser light", new Vector3(0, 0.27f, -14.985f), new Vector3(6, 0.025f, 0.03f), Glow);
            LumaSpawner.Console(root, new Vector3(0, 0.3f, -16.2f), Quaternion.identity);
            // performers: everyone on stage is followed, a button at the edge takes all the light for a solo,
            LumaSpawner.StageArea(root, new Vector3(0, top + 1.6f, 5), new Vector3(17, 3.4f, 10));
            // and two follow spots above the desk
            LumaSpawner.PerformerButton(root, new Vector3(-4, top, 0.7f), Quaternion.Euler(0, 180, 0));
            var spots = Truss(root, LumaTrussShape.Straight, LumaTrussProfile.Square, new Vector3(0, 7.5f, -12.5f), 7, 4, 6);
            foreach (var f in LumaSpawner.Hang(spots, LumaSpawner.Find("Follow Spot"), 2, 0)) { f.group = f.transform.localPosition.x < 0 ? 0 : 1; /* one spot each when two people perform */ f.transform.localRotation = Quaternion.Euler(0, 180, 0); f.tilt = 66; f.color = new Color(1, 0.9f, 0.78f); LumaSpawner.Save(f); }
            if (Object.FindObjectOfType<LumaPanel>() == null) LumaSpawner.Panel(root, new Vector3(4.1f, 0, -14.6f), Quaternion.Euler(0, 14, 0));
            ConsoleBuilder.CreditTile(root, new Vector3(6, 0, -14.9f), Quaternion.Euler(0, 24, 0), true);
            VideoSetup.Add(root); // for the Video key on the desk
            LightBlocking.Measure(true);
            Selection.activeGameObject = root.gameObject;
        }

        // ---------------- showcase ----------------
        public static void Showcase()
        {
            var root = Root("LumaRig Light Showcase", new Vector3(70, 0, 0));
            if (root == null) return;
            const float bay = 3, height = 3.4f, aisle = 9;
            var rows = new List<List<FixtureDef>>();
            foreach (var d in FixtureLibrary.All)
            {
                if (rows.Count == 0 || rows[rows.Count - 1][0].category != d.category || rows[rows.Count - 1].Count == 8) rows.Add(new List<FixtureDef>());
                rows[rows.Count - 1].Add(d);
            }
            const float width = bay * 8 + 2;
            float length = rows.Count * aisle;
            Block(root, "Floor", new Vector3(0, -0.05f, length / 2 - aisle / 2), new Vector3(width + 8, 0.1f, length + 6), Floor);
            Fence(root, new Vector3(0, 0, length / 2 - aisle / 2), width + 8, length + 6);
            var labels = new Labels(root);

            for (int r = 0; r < rows.Count; r++)
            {
                var row = rows[r];
                float z = r * aisle, w = row.Count * bay, left = -w / 2;
                var line = new GameObject(row[0].category + (r > 0 && rows[r - 1][0].category == row[0].category ? " 2" : "")).transform;
                line.SetParent(root, false); line.localPosition = new Vector3(0, 0, z);

                // booth: back wall, dividers, a strip of light along the top
                Block(line, "Wall", new Vector3(0, 2, 2.6f), new Vector3(w + 0.2f, 4, 0.16f), Wall);
                Block(line, "Wall light", new Vector3(0, 3.97f, 2.505f), new Vector3(w, 0.03f, 0.03f), Glow);
                for (int i = 0; i <= row.Count; i++) Block(line, "Divider", new Vector3(left + i * bay, 1.25f, 1.55f), new Vector3(0.08f, 2.5f, 1.95f), Deck);
                Truss(line, LumaTrussShape.Straight, LumaTrussProfile.Pipe, new Vector3(0, height, 0.7f), w, 4, 4);
                for (int i = 0; i < 2; i++) Truss(line, LumaTrussShape.Tower, LumaTrussProfile.Triangle, new Vector3((i == 0 ? -1 : 1) * (w / 2 + 0.2f), 0, 0.7f), 4, height + 0.15f, 4);
                labels.Add(line.name.TrimEnd(' ', '2').ToUpper(), new Vector3(0, 4.45f, z + 2.5f), Quaternion.identity, 9, 0.7f, new Color(0.8f, 0.9f, 1));

                var lights = new List<LumaFixture>(); var plates = new List<Vector3>(); var face = Quaternion.Euler(35, 0, 0);
                for (int i = 0; i < row.Count; i++)
                {
                    var d = row[i];
                    float x = left + (i + 0.5f) * bay;
                    var f = LumaSpawner.Fixture(d, line, new Vector3(x, height - Housings.ClampHeight, 0.7f), Quaternion.identity);
                    // keep each light inside its own booth, steady and calm enough to look at
                    f.group = -1; f.phase = i * 0.13f; f.audioAmount = 0; f.length = Mathf.Min(f.length, d.kind == LightKind.MirrorBall || d.kind == LightKind.Dots ? 4 : 6);
                    f.angle = Mathf.Min(f.angle, 60);
                    if (f.strobe > 0) f.strobe = 1;
                    if (d.bloom) { f.transform.localScale = Vector3.one * 0.38f; f.length = 7; }
                    else if (d.web != null) { f.transform.localScale = Vector3.one * 0.38f; f.length = 6; } // 4.3 m wide, the booth is half of that
                    else if (d.kind == LightKind.Laser) { f.angle = Mathf.Min(f.angle, 34); f.tilt = -18; f.length = 6; }
                    else if (d.category == "Blinders and Strobes") { f.tilt = 48; f.intensity *= 0.5f; f.haze *= 0.4f; } // look the visitor in the eye
                    else if (d.motion == LumaMotion.Still || d.motion == LumaMotion.FollowTarget) { f.tilt = -24; f.motion = LumaMotion.Still; }
                    if (d.category == "Moving Heads" && d.id.EndsWith(" Head")) f.pan = 38; // turned a little, so the side of the housing shows too
                    f.panSize = Mathf.Min(f.panSize, 30); f.tiltSize = d.bloom ? d.tiltSize : Mathf.Min(f.tiltSize, 16);
                    if (f.motion == LumaMotion.Snap && !d.bloom) f.speed = 0.4f;
                    // one color per row: what differs is the shape of the light. Visitors change the color with a key.
                    Color shared;
                    if (Colors.TryGetValue(d.category, out shared) && !d.blacklight && d.flashes.Count == 0) f.color = shared;
                    AtWork(line, d, f, x);
                    LumaSpawner.Save(f);

                    // the housing should be seen as well as its light
                    foreach (var part in f.renderers) if (part.name.StartsWith("Body")) part.sharedMaterial = LumaAssets.BodyShowcase;
                    Block(line, "Backlight", new Vector3(x, 2.45f, 2.5f), new Vector3(bay - 0.35f, 2.6f, 0.03f), d.blacklight ? Deck : d.category == "Spotlights" || d.category == "Floods" || d.id == "Water Projector" || d.id == "Moonflower" ? Canvas : Backlight);

                    // name plate
                    var plate = Block(line, "Plate", new Vector3(x, 0.95f, -0.62f), new Vector3(1.5f, 0.72f, 0.03f), Deck);
                    plate.transform.localRotation = Quaternion.Euler(35, 0, 0);
                    plate.layer = 1; // TransparentFX: does not block light
                    Block(line, "Plate post", new Vector3(x, 0.45f, -0.58f), new Vector3(0.06f, 0.9f, 0.06f), LumaAssets.Dark).layer = 1;
                    labels.Add(d.name, new Vector3(x, 0.95f, z - 0.62f) + face * new Vector3(0, 0.255f, -0.018f), face, 1.38f, 0.15f, Color.white);
                    labels.Add(d.hint, new Vector3(x, 0.95f, z - 0.62f) + face * new Vector3(0, 0.115f, -0.018f), face, 1.38f, 0.11f, new Color(0.88f, 0.91f, 0.96f));
                    labels.Add(d.Facts, new Vector3(x, 0.95f, z - 0.62f) + face * new Vector3(0, -0.01f, -0.018f), face, 1.38f, 0.075f, new Color(0.35f, 0.8f, 1));
                    lights.Add(f); plates.Add(new Vector3(x, 0.95f, -0.62f) + face * new Vector3(0, -0.225f, -0.016f));
                }
                ConsoleBuilder.BuildBooths(line, "Showcase Keys " + (r + 1), lights, plates, face, labels, 1000 + r * 24);
            }
            labels.Bake("Showcase Labels");
            if (Object.FindObjectOfType<LumaPanel>() == null) LumaSpawner.Panel(root, new Vector3(-14.5f, 0, -3), Quaternion.identity);
            ConsoleBuilder.CreditTile(root, new Vector3(-15.9f, 0, -3.5f), Quaternion.Euler(0, -24, 0), true);
            LightBlocking.Measure(true);
            Selection.activeGameObject = root.gameObject;
        }
        /// <summary>The scene has a showcase without a booth for every light, from an earlier version.</summary>
        public static bool ShowcaseIsOld
        {
            get
            {
                var go = GameObject.Find("LumaRig Light Showcase"); if (go == null) return false;
                var there = new HashSet<string>();
                foreach (var f in go.GetComponentsInChildren<LumaFixture>()) there.Add(f.gameObject.name);
                foreach (var d in FixtureLibrary.All) if (!there.Contains(d.name)) return true;
                return false;
            }
        }
        /// <summary>Builds the booths again. The world itself and everything outside the showcase stay.</summary>
        public static void UpdateShowcase()
        {
            var old = GameObject.Find("LumaRig Light Showcase");
            Showcase();
            if (GameObject.Find("LumaRig Light Showcase") != old) UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        }
        static readonly Dictionary<string, Color> Colors = new Dictionary<string, Color> { { "Moving Heads", Cyan }, { "Spotlights", new Color(1, 0.8f, 0.55f) }, { "Floods", Orange }, { "Bars and Pixels", Pink }, { "Effects and Spinners", Violet } };
        static Material Canvas { get { return LumaAssets.Plain("Canvas", new Color(0.5f, 0.5f, 0.52f), 0.05f, new Color(0.05f, 0.05f, 0.055f)); } }

        /// <summary>Shows a light doing what it is made for: at a wall, on a figure, over neon paint.</summary>
        static void AtWork(Transform line, FixtureDef d, LumaFixture f, float x)
        {
            var t = f.transform;
            switch (d.id)
            {
                case "PAR Can": case "Flat LED PAR": case "Fresnel": case "Profile Spot": case "PAR Bar": case "PAR Can Polished": case "Short PAR":
                case "LED Flood": case "City Flood": case "Cyc Light": case "Moonflower": case "Water Projector":
                    // onto the wall, where width and edge show side by side
                    f.tilt = -45; f.angle = Mathf.Min(d.angle, 80); f.pan = 0; f.haze *= 0.5f;
                    break;
                case "Wall Washer Bar": case "Battery Uplight":
                    t.localPosition = new Vector3(x, 0.01f, 1.95f); t.localRotation = Quaternion.Euler(0, 0, 180); f.tilt = -14; f.haze *= 0.5f;
                    break;
                case "Follow Spot":
                    f.tilt = -29; f.angle = 14;
                    var person = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    person.name = "Figure"; person.transform.SetParent(line, false);
                    person.transform.localPosition = new Vector3(x, 0.88f, 1.9f); person.transform.localScale = new Vector3(0.45f, 0.88f, 0.45f);
                    person.GetComponent<MeshRenderer>().sharedMaterial = Canvas;
                    break;
                case "Liquid Sky": case "Wave Sheet": case "Tunnel Sheet":
                    // level and toward the visitor: a sheet just above the head, the tunnel at eye height to look and walk into
                    bool tunnel = d.id == "Tunnel Sheet"; float y = tunnel ? 1.95f : 2.45f;
                    t.localPosition = new Vector3(x, y, 0.7f); f.tilt = 90; f.length = 7.5f; f.angle = tunnel ? 40 : 46;
                    Block(line, "Drop pipe", new Vector3(x, (y + Housings.ClampHeight + 3.4f) / 2, 0.7f), new Vector3(0.045f, 3.4f - y - Housings.ClampHeight, 0.045f), LumaAssets.Dark);
                    break;
                case "Pin Spot":
                    f.tilt = -26;
                    Block(line, "Pedestal", new Vector3(x, 0.5f, 1.9f), new Vector3(0.36f, 1, 0.36f), Canvas);
                    break;
                case "Blacklight Bar":
                    f.tilt = -45;
                    NeonArt(line, new Vector3(x, 1.4f, 2.47f));
                    break;
            }
        }

        /// <summary>Shapes in neon paint on the wall, dull until a blacklight hits them.</summary>
        static void NeonArt(Transform line, Vector3 at)
        {
            System.Action<string, Color, Vector2, System.Action<MeshKit>> paint = (name, color, place, draw) =>
            {
                var g = new GameObject("Neon " + name); g.transform.SetParent(line, false); g.transform.localPosition = at + (Vector3)place;
                g.AddComponent<MeshFilter>().sharedMesh = LumaAssets.Mesh("Neon " + name, () => { var m = new MeshKit(); draw(m); return m.ToMesh("Neon " + name, null); });
                g.AddComponent<MeshRenderer>().sharedMaterial = LumaAssets.Neon(name, color);
            };
            paint("Ring", new Color(1, 0.08f, 0.6f), new Vector2(-0.6f, 0.45f), m => { var p = new Vector3[40]; for (int i = 0; i < 40; i++) { float a = i * Mathf.PI / 20; p[i] = new Vector3(Mathf.Cos(a) * 0.34f, Mathf.Sin(a) * 0.34f, 0); } m.Sweep(p, 0.026f, 10, true); });
            paint("Star", new Color(0.95f, 1, 0.05f), new Vector2(0.55f, 0.4f), m =>
            {
                var p = new Vector3[11]; var t = new int[30]; p[10] = Vector3.zero;
                for (int i = 0; i < 10; i++) { float a = Mathf.PI / 2 + i * Mathf.PI / 5, l = i % 2 == 0 ? 0.4f : 0.16f; p[i] = new Vector3(Mathf.Cos(a) * l, Mathf.Sin(a) * l, 0); t[i * 3] = 10; t[i * 3 + 1] = i; t[i * 3 + 2] = (i + 1) % 10; }
                m.Flat(p, t, Vector3.back);
            });
            paint("Wave", new Color(0.1f, 1, 0.25f), new Vector2(0, -0.4f), m => { var p = new Vector3[60]; for (int i = 0; i < 60; i++) p[i] = new Vector3(-1.05f + i * 2.1f / 59, Mathf.Sin(i * 0.42f) * 0.14f, 0); m.Sweep(p, 0.024f, 10, false); });
            paint("Line", new Color(1, 0.4f, 0.02f), new Vector2(0, -0.72f), m => m.Tube(new Vector3(-1.05f, 0, 0), new Vector3(1.05f, 0, 0), 0.022f, 0.022f, 10));
        }
    }
}
