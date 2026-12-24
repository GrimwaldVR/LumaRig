using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LumaRig.EditorTools
{
    /// <summary>
    /// Demo venues modelled on how real ones are lit: a club, a long warehouse, an arena and a theatre. The audience looks along +Z.
    /// Signs in front of the stage carry a number that is also on the truss they talk about.
    /// </summary>
    public static partial class DemoBuilder
    {
        public class Venue { public string name, text; public System.Action make; public Vector3 spawn; }
        public static readonly Venue[] Venues =
        {
            new Venue { name = "Festival", make = Stage, spawn = new Vector3(0, 0.1f, -13), text = "Outdoor-style main stage with roof, towers and a crowd area. Shows most fixture types at once." },
            new Venue { name = "Club", make = Club, spawn = new Vector3(0, 0.1f, -7.6f), text = "Ring over the dance floor, angled trusses around it, light lines in the ceiling. Side lights take their colour from the screen." },
            new Venue { name = "Warehouse", make = Warehouse, spawn = new Vector3(0, 0.1f, -25), text = "Long dark hall with three kinds of light, repeated all the way. Shows how delay sends a beat through a room." },
            new Venue { name = "Arena", make = Arena, spawn = new Vector3(0, 0.1f, -20.5f), text = "Three arches, pods, a video wall and a runway to a second stage. Follow spots track whoever performs." },
            new Venue { name = "Theatre", make = Theatre, spawn = new Vector3(0, 0.1f, -9.6f), text = "Small stage where faces matter: warm and cool front light, back light, side light and a coloured backdrop." },
            new Venue { name = "Light showcase", make = Showcase, spawn = new Vector3(70, 0.1f, -5), text = "Every fixture in its own booth, with its name." }
        };

        public static void Build(Venue v, bool newScene)
        {
            if (newScene && !Fresh(v)) return;
            v.make();
            if (!newScene) return;
            BloomSetup.Fix();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            var view = SceneView.lastActiveSceneView;
            if (view != null) view.LookAt(v.spawn + new Vector3(0, 2.6f, 6), Quaternion.Euler(2, 0, 0), 5);
        }

        /// <summary>Empty dark world with VRChat's world object and a camera.</summary>
        static bool Fresh(Venue v)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // saved first, because the light blocking maps are named after the scene
            string folder = LumaAssets.Root + "/Demos"; LumaAssets.Folder(folder);
            EditorSceneManager.SaveScene(scene, AssetDatabase.GenerateUniqueAssetPath(folder + "/" + v.name + ".unity"));
            RenderSettings.skybox = null; RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.22f, 0.225f, 0.25f);
            var cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            cam.tag = "MainCamera"; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.allowHDR = true; cam.nearClipPlane = 0.05f; cam.farClipPlane = 300;
            cam.transform.position = v.spawn + Vector3.up * 1.7f;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VRCWorld.prefab");
            if (prefab == null) { Debug.LogWarning("[LumaRig] VRChat's VRCWorld prefab was not found. Add it to the scene before you upload."); return true; }
            var world = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            world.transform.position = v.spawn;
            var descriptor = world.GetComponent<VRC.SDKBase.VRC_SceneDescriptor>();
            if (descriptor != null) { descriptor.ReferenceCamera = cam.gameObject; EditorUtility.SetDirty(descriptor); }
            return true;
        }

        // ---------------- parts ----------------
        static readonly Color White = new Color(1, 0.97f, 0.93f), Red = new Color(1, 0.03f, 0.03f), Cool = new Color(0.62f, 0.78f, 1), Amber = new Color(1, 0.55f, 0.18f);
        static Material Pale { get { return LumaAssets.Plain("Backdrop", new Color(0.62f, 0.62f, 0.64f), 0.05f); } }
        static Material Seat { get { return LumaAssets.Plain("Seat", new Color(0.16f, 0.03f, 0.035f), 0.15f); } }

        /// <summary>For fixtures on the front of a truss: light toward the audience, long side across or upright.</summary>
        static readonly Quaternion Facing = Quaternion.LookRotation(Vector3.down, Vector3.forward), Upright = Quaternion.LookRotation(Vector3.right, Vector3.forward);

        static void Tune(IEnumerable<LumaFixture> row, System.Action<LumaFixture, int> change) { int i = 0; foreach (var f in row) { change(f, i++); LumaSpawner.Save(f); } }
        static List<LumaFixture> Row(LumaTruss t, string name, int count, int group, Color? color, float tilt, float intensity = 1)
        {
            var row = LumaSpawner.Hang(t, LumaSpawner.Find(name), count, group); Set(row, color, tilt, intensity);
            return row;
        }
        static void Box(Transform root, string name, float x, float y, float z, float w, float h, float d, Material m) { Block(root, name, new Vector3(x, y, z), new Vector3(w, h, d), m); }

        /// <summary>Floor, four walls and a ceiling. z0 is the back of the audience, z1 the wall behind the stage.</summary>
        static void Room(Transform root, float width, float height, float z0, float z1, bool ceiling = true)
        {
            float mid = (z0 + z1) / 2, length = z1 - z0;
            Box(root, "Floor", 0, -0.05f, mid, width, 0.1f, length, Floor);
            Box(root, "Back wall", 0, height / 2, z1 + 0.1f, width, height, 0.2f, Wall); Box(root, "Entrance wall", 0, height / 2, z0 - 0.1f, width, height, 0.2f, Wall);
            for (int s = -1; s <= 1; s += 2) Box(root, "Side wall", s * (width / 2 + 0.1f), height / 2, mid, 0.2f, height, length + 0.4f, Wall);
            if (ceiling) Box(root, "Ceiling", 0, height + 0.1f, mid, width, 0.2f, length, Deck);
        }

        /// <summary>Signs with an explanation each, in a row in front of the visitor, and the same numbers up at the lights.</summary>
        class Tour
        {
            readonly Transform root; readonly Labels labels; readonly Vector3 first; readonly float step; readonly string name; int count;
            public Tour(Transform root, string name, Vector3 middle, int signs, float step = 1.5f) { this.root = root; this.name = name; this.step = step; labels = new Labels(root); first = middle - Vector3.right * step * (signs - 1) / 2; }

            public void Sign(string title, string text, params Vector3[] markers)
            {
                var at = first + Vector3.right * step * count++; var tilt = Quaternion.Euler(38, 0, 0);
                var plate = Block(root, "Sign " + count, at + Vector3.up * 0.84f, new Vector3(step - 0.12f, 0.74f, 0.03f), Deck); plate.transform.localRotation = tilt; plate.layer = 1;
                Block(root, "Sign post", at + new Vector3(0, 0.38f, 0.05f), new Vector3(0.07f, 0.76f, 0.07f), LumaAssets.Dark).layer = 1;
                float w = step - 0.26f; Vector3 face = at + Vector3.up * 0.84f;
                labels.Add(count + "  " + title, face + tilt * new Vector3(0, 0.27f, -0.018f), tilt, w, 0.11f, new Color(0.35f, 0.8f, 1), TMPro.TextAlignmentOptions.Left);
                labels.Add(text, face + tilt * new Vector3(0, -0.06f, -0.018f), tilt, w, 0.5f, new Color(0.88f, 0.91f, 0.96f), TMPro.TextAlignmentOptions.Left);
                foreach (var m in markers)
                {
                    Block(root, "Marker " + count, m, new Vector3(0.42f, 0.42f, 0.03f), Deck).layer = 1;
                    labels.Add(count.ToString(), m + Vector3.back * 0.02f, Quaternion.identity, 0.36f, 0.36f, new Color(0.35f, 0.8f, 1));
                }
            }
            public void Done() { labels.Bake(name + " Signs"); }
        }

        static void Finish(Transform root)
        {
            VideoSetup.Add(root);
            LightBlocking.Measure(true);
            Selection.activeGameObject = root.gameObject;
        }
        static void Screenish(LumaFixture f) { f.colorSource = LumaColorSource.VideoWhereItHangs; }

        // ---------------- club ----------------
        static void Club()
        {
            var root = Root("LumaRig Club", Vector3.zero);
            if (root == null) return;
            Room(root, 20, 6.8f, -10, 9);
            // booth, screen, seating along the walls
            Box(root, "Booth riser", 0, 0.3f, 6.6f, 8, 0.6f, 3.6f, Deck); Box(root, "Booth edge light", 0, 0.55f, 4.785f, 8, 0.03f, 0.03f, Glow);
            Box(root, "Booth", 0, 1.1f, 5.7f, 3.2f, 1, 0.8f, LumaAssets.Dark); Box(root, "Booth light", 0, 1.52f, 5.285f, 3.2f, 0.03f, 0.03f, Glow);
            VideoSetup.AddWall(root, new Vector3(0, 3.05f, 8.75f), Quaternion.identity, 7.2f, 3.6f);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(root, "Speaker", s * 4.9f, 1.1f, 6.2f, 1.2f, 2.2f, 1, LumaAssets.Dark);
                Box(root, "Lounge step", s * 8.6f, 0.15f, -1, 2.8f, 0.3f, 13, Deck); Box(root, "Lounge step light", s * 7.185f, 0.27f, -1, 0.03f, 0.03f, 13, Glow);
                for (int i = 0; i < 3; i++) { Box(root, "Sofa", s * 9.3f, 0.55f, -5 + i * 4, 1, 0.5f, 3, Seat); Box(root, "Sofa back", s * 9.8f, 0.95f, -5 + i * 4, 0.3f, 1.1f, 3, Seat); }
            }

            // 1 ring with the mirror ball: the centrepiece
            var ring = Truss(root, LumaTrussShape.Circle, LumaTrussProfile.Triangle, new Vector3(0, 4.7f, -1), 5.6f, 4, 4);
            Tune(Row(ring, "Mini Head", 12, 0, Cyan, 28, 1.3f), (f, i) => { f.motion = LumaMotion.Nod; f.speed = 0.2f; f.tiltSize = 32; f.phase = i % 2 * 0.5f; f.audioAmount = 0.4f; f.length = 12; });
            One(root, "Mirror Ball", new Vector3(0, 5.15f, -1), Quaternion.identity, -1, null, 0);
            Box(root, "Ball rope", 0, 5.97f, -1, 0.03f, 1.62f, 0.03f, LumaAssets.Dark);
            // 2 short trusses at 45 degrees around the floor
            for (int s = -1; s <= 1; s += 2)
                for (int k = -1; k <= 1; k++)
                {
                    var t = Truss(root, LumaTrussShape.Straight, LumaTrussProfile.Triangle, new Vector3(s * 5.4f, 4.6f, -1.2f + k * 3.6f), 2.4f, 4, 4, s * 45);
                    Tune(Row(t, "Beam Head", 2, 1, Pink, 0), (f, i) => { f.motion = LumaMotion.FigureEight; f.speed = 0.12f; f.panSize = 60; f.tiltSize = 45; f.phase = (k + 1) * 0.2f + i * 0.08f + (s > 0 ? 0.5f : 0); f.audioDelay = (k + 1) * 0.1f; });
                }
            // 3 light on the DJ, and patterns past the booth
            var booth = Truss(root, LumaTrussShape.Straight, LumaTrussProfile.Square, new Vector3(0, 4.75f, 4.1f), 7.6f, 4, 4);
            Tune(Row(booth, "Spot Head", 4, 2, Violet, 20), (f, i) => { f.panSize = 40; f.tiltSize = 25; f.length = 12; });
            for (int s = -1; s <= 1; s += 2) Tune(new[] { One(booth.transform, "Fresnel", new Vector3(s * 1.5f, -0.18f, 0.145f), Quaternion.identity, 2, Warm, -38, 0.5f) }, (f, i) => f.angle = 30);
            // 4 beside the screen
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 3; i++) Tune(new[] { One(root, "Pixel Tube", new Vector3(s * (4.1f + i * 0.45f), 3.05f, 8.8f), Upright, 3, White, 0) }, (f, n) => { Screenish(f); f.pixelEffect = LumaPixelEffect.AudioRipple; f.audioDelay = i * 0.12f; f.haze = 0.2f; });
            // 5 lines in the ceiling
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 12; i++)
                    Tune(new[] { One(root, "Pixel Tube", new Vector3(s * 7.3f, 5.9f, 6 - i * 1.25f), Quaternion.Euler(0, 90, 0), 4, White, 0, 1.6f) }, (f, n) => { Screenish(f); f.pixelEffect = LumaPixelEffect.None; f.audioAmount = 0.55f; f.audioDelay = i * 0.05f; f.band = LumaBand.Bass; f.haze = 0.25f; });
            // 6 colour on the walls behind the sofas
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 4; i++) Tune(new[] { One(root, "Battery Uplight", new Vector3(s * 9.5f, 0.82f, -7 + i * 4), Quaternion.Euler(0, 0, 180), 5, White, 0, 4) }, (f, n) => { Screenish(f); f.angle = 60; f.tilt = 0; });
            // 7 strobes, and a laser sheet over everyone's heads
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 2; k++) Tune(new[] { One(root, "Slim Strobe", new Vector3(s * 3.3f, 6.7f, -4.6f + k * 7), Quaternion.identity, 6, null, 0, 0.8f) }, (f, n) => { f.audioAmount = 1; f.band = LumaBand.HighMid; });
            Tune(new[] { One(root, "Fan Laser", new Vector3(0, 5.05f, 8.55f), Facing, 7, null, -3) }, (f, n) => { f.angle = 90; f.length = 20; f.laserPattern = LumaLaserPattern.Wave; });

            LumaSpawner.Console(root, new Vector3(-6.1f, 0, -8.4f), Quaternion.identity, new[] { "Ring", "Angles", "Booth", "Screen", "Ceiling", "Walls", "Strobes", "Laser" });
            LumaSpawner.StageArea(root, new Vector3(0, 2.1f, 6.8f), new Vector3(8, 3, 3.2f));
            if (Object.FindObjectOfType<LumaPanel>() == null) LumaSpawner.Panel(root, new Vector3(6.4f, 0, -8.6f), Quaternion.Euler(0, 12, 0));

            var tour = new Tour(root, "Club", new Vector3(0, 0, -6), 7, 1.4f);
            tour.Sign("Centrepiece", "One strong shape above the floor. Every second head nods the other way, so the ring opens and closes like a flower.", new Vector3(0, 4.7f, -4.05f));
            tour.Sign("Angled trusses", "Turned 45 degrees, so beams cross over the crowd instead of running parallel. Each truss starts a little later than the last.", new Vector3(-5.4f, 5.1f, -4.8f), new Vector3(5.4f, 5.1f, -4.8f));
            tour.Sign("The DJ", "Two warm lights for the face, kept low. The spots behind them throw patterns past the booth.", new Vector3(0, 5.2f, 3.9f));
            tour.Sign("Beside the screen", "Upright tubes make the picture look wider. They take their colour from the spot of the screen next to them.", new Vector3(-5.6f, 4.5f, 8.7f));
            tour.Sign("Ceiling lines", "Tubes end to end show the length of the room. The bass runs along them from the booth to the door.", new Vector3(-7.3f, 5.45f, -3.4f));
            tour.Sign("Walls", "Dim colour behind the seats keeps the edges of the room visible while the floor stays dark.", new Vector3(9.9f, 3.2f, -5));
            tour.Sign("Strobes and laser", "Used for moments. They sit on their own groups, so one key on the desk keeps them back until the drop.", new Vector3(3.3f, 6.2f, -4.8f));
            tour.Done();
            Finish(root);
        }

        // ---------------- warehouse ----------------
        static void Warehouse()
        {
            var root = Root("LumaRig Warehouse", Vector3.zero);
            if (root == null) return;
            const float z0 = -28, z1 = 14;
            Room(root, 15, 10, z0, z1);
            Box(root, "Booth", 0, 1, 11, 8, 2, 4, Deck); Box(root, "Booth table", 0, 2.5f, 9.6f, 3.4f, 1, 0.8f, LumaAssets.Dark); Box(root, "Booth line", 0, 1.96f, 8.985f, 8, 0.03f, 0.03f, Glow);
            VideoSetup.AddWall(root, new Vector3(0, 5.9f, 13.75f), Quaternion.identity, 7, 7);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 8; i++) Box(root, "Column", s * 5.9f, 5, z0 + 3 + i * 4.6f, 0.5f, 10, 0.5f, Wall);
                Box(root, "Balcony", s * 6.9f, 4.1f, -9, 1.4f, 0.2f, 34, Deck); Box(root, "Balcony rail", s * 6.25f, 4.75f, -9, 0.05f, 1.1f, 34, LumaAssets.Dark);
                for (int k = 0; k < 5; k++) Box(root, "Speaker", s * 4.9f, 8 - k * 0.45f, 9.6f + k * k * 0.03f, 1.2f, 0.42f, 0.7f, LumaAssets.Dark);
                for (int k = 0; k < 2; k++) Box(root, "Subwoofer", s * (2.2f + k * 1.4f), 0.4f, 8.4f, 1.3f, 0.8f, 1, LumaAssets.Dark);
            }

            // 1 and 2: eight identical trusses down the hall. Everything on them is the same; only the timing differs.
            for (int i = 0; i < 8; i++)
            {
                float z = 6 - i * 4.2f, late = i / 8f, high = 7.4f - Mathf.Sin(i / 7f * Mathf.PI) * 1.1f;
                var t = Truss(root, LumaTrussShape.Straight, LumaTrussProfile.Square, new Vector3(0, high, z), 10.4f, 4, 4);
                Tune(Row(t, "Beam Head", 6, i % 2, White, 12), (f, n) => { f.motion = LumaMotion.Nod; f.speed = 0.14f; f.tiltSize = 38; f.phase = late; f.audioDelay = late * 0.8f; f.audioAmount = 0.7f; f.pan = (n - 2.5f) * 9; });
                for (int s = -1; s <= 1; s += 2)
                    Tune(new[] { One(t.transform, "Colour Strobe", new Vector3(s * 0.95f, -0.18f, -0.145f), Quaternion.identity, 2, null, 24, 0.35f) }, (f, n) => { f.strobe = 0; f.audioAmount = 1; f.audioDelay = late * 0.8f; f.accentColor = Red; f.accentIntensity = 0.5f; f.length = 10; });
            }
            // 3 upright bars on the columns
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 8; i++)
                    Tune(new[] { One(root, "Pixel Tube", new Vector3(s * 5.62f, 2.4f, z0 + 3 + i * 4.6f), Quaternion.LookRotation(Vector3.back * s, Vector3.right * s), 3, Red, 0, 2.2f) }, (f, n) => { f.length = 6; f.pixelEffect = LumaPixelEffect.LevelMeter; f.audioDelay = (7 - i) * 0.1f; f.audioAmount = 0.6f; });
            // 4 a roof of laser over the crowd
            for (int i = 0; i < 3; i++)
                Tune(new[] { One(root, "Fan Laser", new Vector3((i - 1) * 3.6f, 9.5f - (i == 1 ? 0 : 0.35f), 13.4f), Facing, 4, Red, 4) }, (f, n) => { f.angle = 38; f.length = 45; f.laserBeams = 12; f.audioAmount = 0.35f; });
            // 5 behind the DJ, against the crowd
            for (int i = 0; i < 4; i++) Tune(new[] { Stand(root, "Beam Head", new Vector3(-3.3f + i * 2.2f, 2, 12.6f), 5, White, 48) }, (f, n) => { f.motion = LumaMotion.Sweep; f.panSize = 24; f.phase = i * 0.25f; f.length = 45; });
            for (int s = -1; s <= 1; s += 2) One(root, "Blinder 4-Lite", new Vector3(s * 3.3f, 1.2f, 8.9f), Facing, 6, null, 0, 0.35f);

            LumaSpawner.Console(root, new Vector3(-3, 0, -26.2f), Quaternion.identity, new[] { "Odd rows", "Even rows", "Strobes", "Columns", "Laser roof", "Booth", "Blinders", "" });
            LumaSpawner.StageArea(root, new Vector3(0, 3.6f, 11), new Vector3(8, 3.2f, 4));
            if (Object.FindObjectOfType<LumaPanel>() == null) LumaSpawner.Panel(root, new Vector3(4, 0, -26.2f), Quaternion.Euler(0, 12, 0));

            var tour = new Tour(root, "Warehouse", new Vector3(0, 0, -23.4f), 5, 1.6f);
            tour.Sign("Repeat one idea", "Eight trusses, all the same, six beams each. The eye follows the pattern to the DJ and the hall looks endless.", new Vector3(0, 7.9f, -23.4f));
            tour.Sign("Strobes in depth", "Each pair fires a little later than the one before it, so the flash runs down the hall. That is Audio Delay on the fixture.", new Vector3(2.6f, 7.9f, -23.4f));
            tour.Sign("Light the building", "One tube per column shows how tall and long the room is. Without it, a dark hall has no walls.", new Vector3(-5.6f, 3.4f, -25.3f));
            tour.Sign("Laser roof", "Flat fans from high behind the DJ, well above eye level, make a ceiling of light.", new Vector3(0, 9.0f, 13.3f));
            tour.Sign("Two colours", "White and red, nothing else. Few types and few colours hit harder than many. Bring colour in with the desk, late in the night.", new Vector3(3.3f, 1.75f, 8.8f));
            tour.Done();
            Finish(root);
        }

        // ---------------- arena ----------------
        static void Arena()
        {
            var root = Root("LumaRig Arena", Vector3.zero);
            if (root == null) return;
            const float top = 1.5f;
            Room(root, 46, 16, -25, 15);
            Box(root, "Stage", 0, top / 2, 7, 22, top, 12, Deck); Box(root, "Runway", 0, top / 2, -3, 3, top, 8, Deck); Box(root, "Second stage", 0, top / 2, -9, 6, top, 4, Deck);
            Box(root, "Stage line", 0, top - 0.06f, 0.985f, 22, 0.03f, 0.03f, Glow); Box(root, "Second stage line", 0, top - 0.06f, -11.015f, 6, 0.03f, 0.03f, Glow);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(root, "Runway line", s * 1.515f, top - 0.06f, -3, 0.03f, 0.03f, 8, Glow);
                for (int k = 0; k < 7; k++) Box(root, "Speaker", s * 13.4f, 11 - k * 0.45f, 0.6f + k * k * 0.03f, 1.3f, 0.42f, 0.7f, LumaAssets.Dark);
                for (int k = 0; k < 5; k++) Box(root, "Seats", s * (15 + k * 1.6f), 0.4f + k * 0.4f, -8, 1.6f, 0.8f + k * 0.8f, 26, k % 2 == 0 ? Deck : Seat);
                Box(root, "Steps", s * 2.4f, 0.375f, 0.5f, 1.4f, 0.75f, 1, Deck);
            }
            VideoSetup.AddWall(root, new Vector3(0, top + 4.2f, 12.6f), Quaternion.identity, 13, 7.3f);

            // three arches, smaller toward the back: depth without a deep stage
            var one = Truss(root, LumaTrussShape.Goalpost, LumaTrussProfile.Square, new Vector3(0, top, 1.8f), 21, 10.6f, 4);
            var two = Truss(root, LumaTrussShape.Goalpost, LumaTrussProfile.Square, new Vector3(0, top, 6), 18.5f, 9.7f, 4);
            var three = Truss(root, LumaTrussShape.Goalpost, LumaTrussProfile.Square, new Vector3(0, top, 10.2f), 16, 8.8f, 4);
            // 1 blinders on the first
            for (int i = 0; i < 6; i++) One(one.transform, "Blinder 4-Lite", new Vector3(-8.5f + i * 3.4f, 10.6f - 0.18f, -0.145f), Quaternion.identity, 0, null, 58, 0.45f);
            for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 3; k++) Tune(new[] { One(one.transform, "Blinder 2-Lite", new Vector3(s * 10.5f, 2.4f + k * 2.7f, -0.2f), Upright, 0, null, 0, 0.4f) }, (f, n) => f.audioDelay = k * 0.1f);
            // 2 movers on the second
            Tune(Row(two, "Hybrid Head", 8, 1, Blue, 10), (f, i) => { f.panSize = 40; f.tiltSize = 28; f.speed = 0.08f; });
            for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 4; k++) Tune(new[] { One(two.transform, "Beam Head", new Vector3(s * 9.25f, 1.8f + k * 2.1f, -0.2f), Facing, 1, Cyan, 0) }, (f, n) => { f.motion = LumaMotion.Sweep; f.panSize = 0; f.tiltSize = 0; f.pan = 0; f.tilt = 6 + k * 6; f.phase = k * 0.12f; });
            // 3 wash and strobes on the third
            Tune(Row(three, "Wash Head", 6, 2, Violet, 22), (f, i) => { f.panSize = 12; f.length = 16; });
            for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 4; k++) Tune(new[] { One(three.transform, "Colour Strobe", new Vector3(s * 8, 1.6f + k * 2, -0.2f), Upright, 3, null, 0, 0.3f) }, (f, n) => { f.strobe = 0; f.audioAmount = 1; f.band = LumaBand.HighMid; f.audioDelay = k * 0.08f; Screenish(f); });
            // 4 round pods above the band
            for (int p = -1; p <= 1; p++)
            {
                var pod = Truss(root, LumaTrussShape.Circle, LumaTrussProfile.Triangle, new Vector3(p * 5.4f, top + 7.6f - (p == 0 ? 0 : 0.7f), 4), 2.6f, 4, 4);
                Tune(Row(pod, "Bee-Eye Head", 4, 4, White, 0), (f, i) => { Screenish(f); f.tiltSize = 22; f.length = 11; });
            }
            // 5 light from the floor behind the band
            for (int i = 0; i < 8; i++) Tune(new[] { Stand(root, "Beam Head", new Vector3(-7.7f + i * 2.2f, top, 11.6f), 5, Cyan, 34) }, (f, n) => { f.motion = LumaMotion.Nod; f.tiltSize = 20; f.speed = 0.1f; f.phase = Mathf.Abs(i - 3.5f) * 0.12f; f.pan = (i - 3.5f) * 7; });
            // 6 faces: key light and follow spots from the front truss
            var front = Truss(root, LumaTrussShape.Straight, LumaTrussProfile.Square, new Vector3(0, 11.6f, -12), 16, 4, 4);
            for (int i = 0; i < 4; i++) { var f = One(front.transform, "Profile Spot", new Vector3(-6 + i * 4, -0.18f, 0.145f), Quaternion.identity, 6, White, -60, 0.8f); f.length = 28; f.angle = 24; f.softness = 0.5f; f.haze = 0.3f; LumaSpawner.Save(f); }
            for (int i = -1; i <= 1; i++) { var f = One(front.transform, "Follow Spot", new Vector3(i * 7.3f, -0.18f, 0.145f), Quaternion.identity, 0, White, -58); f.group = i + 1; f.length = 34; LumaSpawner.Save(f); }
            // 7 the second stage has its own ring of light
            for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 2; k++) Tune(new[] { Stand(root, "Pixel Beam Bar", new Vector3(s * 2.85f, top, -10 + k * 2), 7, Pink, 0) }, (f, n) => { f.transform.localRotation = Quaternion.Euler(0, 90, 180); f.tilt = s * 12; f.length = 14; });
            // side light, for shape
            for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 2; k++) Tune(new[] { One(two.transform, "Wash Head", new Vector3(s * 9.05f, 2.8f + k * 2.1f, 0), Quaternion.LookRotation(Vector3.forward, Vector3.right * s), 2, Orange, 12, 0.6f) }, (f, n) => { f.motion = LumaMotion.Still; f.audioAmount = 0; f.length = 15; });

            LumaSpawner.Console(root, new Vector3(-3.2f, 0, -22.4f), Quaternion.identity, new[] { "Blinders", "Movers", "Wash", "Strobes", "Pods", "Floor", "Key light", "Stage 2" });
            LumaSpawner.StageArea(root, new Vector3(0, top + 1.6f, 7), new Vector3(22, 3.4f, 12)); LumaSpawner.StageArea(root, new Vector3(0, top + 1.6f, -5), new Vector3(6, 3.4f, 12));
            LumaSpawner.PerformerButton(root, new Vector3(-6, top, 1.9f), Quaternion.Euler(0, 180, 0));
            if (Object.FindObjectOfType<LumaPanel>() == null) LumaSpawner.Panel(root, new Vector3(4.2f, 0, -22.6f), Quaternion.Euler(0, 12, 0));

            var tour = new Tour(root, "Arena", new Vector3(0, 0, -18.6f), 7, 1.6f);
            tour.Sign("First arch: blinders", "Pointed at the crowd. They turn the audience into part of the show for the chorus, then go dark again.", new Vector3(-3.4f, top + 11.1f, 1.6f));
            tour.Sign("Second arch: movers", "Patterns from above, thin beams from the sides. The three arches get smaller toward the back, which makes the stage look deeper.", new Vector3(3.2f, top + 10.2f, 5.8f));
            tour.Sign("Third arch: wash and strobes", "Soft back light in one colour separates people from the screen. The strobes beside the screen take its colours.", new Vector3(-8.7f, top + 5, 9.9f));
            tour.Sign("Pods", "Round clusters above the band. They fill the gap between the people and the roof, and follow the screen too.", new Vector3(0, top + 8.1f, 2.6f));
            tour.Sign("Floor beams", "Light that comes up from behind the band gives it an outline. Festivals often let a band bring only this.", new Vector3(8.9f, top + 0.5f, 11.4f));
            tour.Sign("Key light", "The front truss lights faces from about 45 degrees. Three follow spots track whoever is on stage or on the runway: walk up and try it.", new Vector3(0, 12.1f, -12.2f));
            tour.Sign("Second stage", "A runway ends in a small stage with its own bars, so a quiet song can happen in the middle of the crowd.", new Vector3(2.4f, 0.75f, -11.1f));
            tour.Done();
            Finish(root);
        }

        // ---------------- theatre ----------------
        static void Theatre()
        {
            var root = Root("LumaRig Theatre", Vector3.zero);
            if (root == null) return;
            const float top = 0.9f;
            Room(root, 15, 7.4f, -12, 9);
            Box(root, "Stage", 0, top / 2, 4.5f, 11, top, 9, Deck);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(root, "Proscenium", s * 6.3f, 3.7f, 0.3f, 2.5f, 7.4f, 0.4f, Wall); // the frame around the stage
                for (int k = 0; k < 2; k++) Box(root, "Wing curtain", s * 5, 3.4f, 3.2f + k * 2.6f, 1.3f, 5, 0.12f, Seat);
                Box(root, "Steps", s * 3.6f, 0.225f, -0.4f, 1.6f, 0.45f, 0.8f, Deck);
            }
            Box(root, "Proscenium top", 0, 6.7f, 0.3f, 10.2f, 1.5f, 0.4f, Wall);
            Box(root, "Backdrop", 0, 3.6f, 8.6f, 10.6f, 5.6f, 0.1f, Pale);
            Box(root, "Table", 1.4f, top + 0.4f, 4.4f, 1.2f, 0.06f, 0.8f, Deck); Box(root, "Table leg", 1.4f, top + 0.2f, 4.4f, 0.1f, 0.4f, 0.1f, Deck);
            for (int k = 0; k < 3; k++) for (int s = -1; s <= 1; s += 2) { Box(root, "Seat row", s * 3.5f, 0.25f, -6.4f + k * 1.4f, 4.6f, 0.5f, 0.55f, Seat); Box(root, "Seat backs", s * 3.5f, 0.6f, -6.7f + k * 1.4f, 4.6f, 0.75f, 0.1f, Seat); }

            // 1 and 2: every part of the stage gets a warm light from one side and a cool one from the other
            var front = Truss(root, LumaTrussShape.Straight, LumaTrussProfile.Pipe, new Vector3(0, 6.1f, -3), 13, 4, 4);
            for (int a = -1; a <= 1; a++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float from = a * 2.6f + s * 3.2f, aim = a * 2.6f; var goal = new Vector3(aim, top + 1.4f, 2.6f); Vector3 at = new Vector3(from, 6.1f - Housings.ClampHeight, -3);
                    Vector3 d = goal - at;
                    var f = One(root, "Profile Spot", at, Quaternion.identity, s < 0 ? 0 : 1, s < 0 ? new Color(1, 0.74f, 0.46f) : Cool, 0, 1.3f);
                    f.pan = Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg; f.tilt = Mathf.Atan2(new Vector2(d.x, d.z).magnitude, -d.y) * Mathf.Rad2Deg; // aimed like a follow spot, but fixed
                    f.angle = 26; f.softness = 0.8f; f.haze = 0.25f; f.length = 14; LumaSpawner.Save(f);
                }
            // 3 back light
            var back = Truss(root, LumaTrussShape.Straight, LumaTrussProfile.Pipe, new Vector3(0, 6, 5.8f), 9.6f, 4, 4);
            Tune(Row(back, "Fresnel", 4, 2, new Color(0.5f, 0.6f, 1), 32, 0.9f), (f, i) => { f.audioDelay = 0; f.phase = 0; });
            // 4 side light from the wings
            for (int s = -1; s <= 1; s += 2)
            {
                var tower = Truss(root, LumaTrussShape.Tower, LumaTrussProfile.Pipe, new Vector3(s * 5.15f, top, 2), 4, 2.6f, 4);
                for (int k = 0; k < 2; k++) Tune(new[] { One(tower.transform, "Fresnel", new Vector3(-s * 0.03f, 0.8f + k * 1.5f, 0), Quaternion.LookRotation(Vector3.forward, Vector3.right * s), 3, s < 0 ? Amber : Blue, 0, 0.5f) }, (f, n) => { f.haze = 0.4f; f.length = 11; });
            }
            // 5 the backdrop, lit from above and below
            for (int i = 0; i < 4; i++) { Tune(new[] { One(root, "Cyc Light", new Vector3(-3.75f + i * 2.5f, 6.4f, 6.9f), Quaternion.identity, 4, Blue, -34, 1.1f), Stand(root, "Wall Washer Bar", new Vector3(-3.75f + i * 2.5f, top, 7.3f), 4, Orange, -38, 0.7f) }, (f, n) => { f.haze = 0.02f; if (n == 1) f.angle = 100; }); }
            // 6 a window on the floor
            Tune(new[] { One(root, "Hybrid Head", new Vector3(-3.4f, 6.1f, 4.4f), Quaternion.Euler(0, 90, 0), 5, new Color(1, 0.86f, 0.6f), 28, 0.9f) }, (f, n) => { f.motion = LumaMotion.Still; f.pattern = LumaPattern.Window; f.patternSpin = 0; f.audioAmount = 0; f.angle = 24; f.softness = 0.1f; f.haze = 0.7f; f.length = 12; });
            // 7 one follow spot, and house lights over the seats
            Tune(new[] { One(root, "Follow Spot", new Vector3(0, 6.6f, -10.6f), Quaternion.identity, 6, White, -71, 0.9f) }, (f, n) => { f.length = 24; f.angle = 6; });
            for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 2; k++) Tune(new[] { One(root, "Short PAR", new Vector3(s * 3.4f, 7.3f, -8.5f + k * 3.6f), Quaternion.identity, 7, Warm, 0, 2) }, (f, n) => { f.angle = 80; f.audioAmount = 0; f.haze = 0.03f; f.color = new Color(1, 0.84f, 0.66f); });

            LumaSpawner.Console(root, new Vector3(-3.4f, 0, -10.6f), Quaternion.identity, new[] { "Warm front", "Cool front", "Back light", "Side light", "Backdrop", "Window", "Follow", "House" });
            LumaSpawner.StageArea(root, new Vector3(0, top + 1.6f, 4.5f), new Vector3(10.4f, 3.4f, 8.6f));
            if (Object.FindObjectOfType<LumaPanel>() == null) LumaSpawner.Panel(root, new Vector3(5.6f, 0, -10.4f), Quaternion.Euler(0, 14, 0));

            var tour = new Tour(root, "Theatre", new Vector3(0, 0, -7.9f), 7, 1.4f);
            tour.Sign("Warm front light", "From the left, about 45 degrees up and to the side. That angle shows eyes and mouth without flat, shadowless faces.", new Vector3(-5.8f, 6.75f, -3.1f));
            tour.Sign("Cool front light", "The same from the right in pale blue. Warm on one cheek, cool on the other gives a face its shape. Change the balance and noon becomes evening.", new Vector3(5.8f, 6.75f, -3.1f));
            tour.Sign("Back light", "From behind and above. It draws a bright edge on hair and shoulders, so people stand out from the scenery.", new Vector3(0, 5.55f, 5.6f));
            tour.Sign("Side light", "From towers in the wings, at body height. Dance uses mostly this, because it shows movement.", new Vector3(-4.7f, top + 0.4f, 1.8f));
            tour.Sign("Backdrop", "Blue from above, orange from below: a sunset out of one white wall. Neither row of lights touches the actors.", new Vector3(4.4f, 5.7f, 8.5f));
            tour.Sign("Pattern", "A window that is not there. One spot with a pattern is often enough to say where a scene plays.", new Vector3(-3.4f, 5.6f, 4.0f));
            tour.Sign("No music", "These lights ignore AudioLink: Audio Amount is 0. The last group is the house light over the seats. Take it down before the show.", new Vector3(2.4f, 6.75f, -3.1f));
            tour.Done();
            Finish(root);
        }
    }
}
