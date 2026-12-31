using System;
using System.Collections.Generic;
using UnityEngine;
using H = LumaRig.EditorTools.Housings;

namespace LumaRig.EditorTools
{
    public enum LightKind { Beam, Laser, MirrorBall, Dots }

    public class Emitter
    {
        public Vector3 pos, dir = Vector3.down, pivot;
        public float radius = 0.05f, part;
    }

    /// <summary>One entry of the library: housing, light sources and the settings a new fixture starts with.</summary>
    public class FixtureDef
    {
        public string id, name, category, hint;
        public LightKind kind = LightKind.Beam;
        public MeshKit body = new MeshKit();
        public List<Emitter> emitters = new List<Emitter>();

        public float angle = 10, length = 20, softness = 0.4f, haze = 1, intensity = 1;
        public Color color = Color.white, housing = new Color(0.16f, 0.16f, 0.165f);
        public float polish = 0;
        public Color accent = Color.black;
        public LumaMotion motion = LumaMotion.Still;
        public float speed = 0.1f, panSize = 45, tiltSize = 30, tilt = 0;
        public LumaPattern pattern = LumaPattern.Open;
        public LumaLaserPattern laser = LumaLaserPattern.Fan;
        public float spin = 0, strobe = 0, audio = 0.6f;
        public int beams = 12;
        public LumaPixelEffect pixels = LumaPixelEffect.None;
        public LumaBand band = LumaBand.Bass;
        public float drop = 0.35f; // how far the housing hangs, used to stand it on a floor

        // ----- building blocks -----
        /// <summary>Makes objects painted with LumaRig/Neon Paint glow.</summary>
        public bool blacklight;
        /// <summary>Flash panels in the housing: part 40 to 43 one panel each, 44 the light of all of them.</summary>
        public List<Emitter> flashes = new List<Emitter>();
        public Color flash = Color.black; public float flashLevel;
        /// <summary>Mirrors and beam paths of the Laser Star.</summary>
        public LaserWeb web;
        /// <summary>The Laser Bloom, whose arms the shader swings.</summary>
        public bool bloom;

        /// <summary>What sets this light apart, in numbers.</summary>
        public string Facts
        {
            get
            {
                string wide = angle.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "\u00b0";
                if (kind == LightKind.MirrorBall || kind == LightKind.Dots) return "Dots on every surface up to " + length.ToString("0") + " m";
                if (bloom) return "12 lasers, " + beams + " beams each, opens to 4.7 m";
                if (web != null) return beams + " beams over 104 mirrors, 4.3 m wide";
                if (kind == LightKind.Laser) return laser == LumaLaserPattern.Parallel ? beams + " parallel beams" : laser == LumaLaserPattern.Sheet || laser == LumaLaserPattern.TunnelSheet || laser == LumaLaserPattern.WaveSheet ? "Closed sheet, " + wide + " wide" : beams + " beams, " + wide + " spread";
                return (emitters.Count > 1 ? emitters.Count + " beams, " : "") + wide + " wide, " + (softness <= 0.15f ? "sharp edge" : softness < 0.5f ? "clean edge" : "soft edge") + ", reaches " + length.ToString("0") + " m";
            }
        }
        public void Move(float part, Vector3 pivot) { body.part = part; body.pivot = pivot; }

        /// <summary>Adds a light source and its lens to the current part.</summary>
        public void Emit(Vector3 pos, float radius, Vector3? dir = null, LensType? lens = LensType.Glass, float bulge = 0)
        {
            var e = new Emitter { pos = pos, radius = radius, part = body.part, pivot = body.pivot };
            if (dir.HasValue) e.dir = dir.Value.normalized;
            emitters.Add(e);
            if (lens.HasValue) lenses.Add(new PendingLens { emitter = e, type = lens.Value, bulge = bulge });
        }
        class PendingLens { public Emitter emitter; public LensType type; public float bulge; }
        readonly List<PendingLens> lenses = new List<PendingLens>();

        /// <summary>Lenses need their emitter index, which is only known once every emitter exists.</summary>
        public void Finish()
        {
            foreach (var p in lenses)
            {
                var e = p.emitter;
                Move(e.part, e.pivot);
                body.Lens(e.pos, e.dir, e.radius, Index(e), p.type, p.bulge, e.radius > 0.06f ? 28 : e.radius > 0.03f ? 16 : 10);
            }
            lenses.Clear();
        }
        public float Index(Emitter e) { return emitters.Count < 2 ? 0.5f : (float)emitters.IndexOf(e) / (emitters.Count - 1); }

        // ----- meshes -----
        public Mesh BodyMesh() { return ToBody(" Body"); }
        /// <summary>The copy drawn from a distance: same shape and light, fewer triangles.</summary>
        public Mesh FarMesh() { return FixtureLibrary.Far(id).ToBody(" Body Far"); }
        Mesh ToBody(string suffix) { return body.ToMesh(id + suffix, new Bounds(new Vector3(0, -drop / 2, 0), Vector3.one * Mathf.Max(1.4f, drop * 2.5f))); }

        /// <summary>Furthest a light may reach; it sets the culling bounds because the shader moves the vertices.</summary>
        public const float MaxLength = 60;

        public Mesh LightMesh()
        {
            if (web != null) return web.LightMesh(id + " Light", new Bounds(Vector3.zero, Vector3.one * (Mathf.Min(MaxLength, length * 1.5f) * 2)));
            var m = new MeshKit();
            if (bloom) LaserBloom.BuildLight(m);
            else if (kind == LightKind.Laser) BuildLaser(m);
            else if (kind == LightKind.Dots) BuildVolume(m);
            else BuildCones(m);
            return m.ToMesh(id + " Light", new Bounds(Vector3.zero, Vector3.one * Mathf.Min(MaxLength, length * 1.5f) * 2));
        }

        public Mesh DotsMesh()
        {
            var m = new MeshKit();
            BuildVolume(m);
            return m.ToMesh(id + " Dots", new Bounds(Vector3.zero, Vector3.one * 40));
        }

        void BuildCones(MeshKit m)
        {
            var cones = Merge();
            // fewer sides when a fixture has many beams
            int sides = cones != null ? 20 : emitters.Count > 12 ? 8 : emitters.Count > 4 ? 12 : 20;
            float grow = 1f / Mathf.Cos(Mathf.PI / sides);
            if (cones != null)
                foreach (var c in cones) Cone(m, sides, grow, new Vector3(0, c.share, 0), new Vector4(c.at.x, c.at.y, c.at.z, c.from), new Vector4(c.lamp.dir.x, c.lamp.dir.y, c.lamp.dir.z, c.radius), new Vector4(c.lamp.pivot.x, c.lamp.pivot.y, c.lamp.pivot.z, c.lamp.part), c.count, c.to);
            foreach (var e in emitters)
            {
                var b = new Vector4(e.pos.x, e.pos.y, e.pos.z, Index(e));
                var c = new Vector4(e.dir.x, e.dir.y, e.dir.z, e.radius);
                var d = new Vector4(e.pivot.x, e.pivot.y, e.pivot.z, e.part);
                if (cones == null) Cone(m, sides, grow, Vector3.zero, b, c, d, 0, 0);
                Glow(m, b, c, d);
            }
            foreach (var e in flashes)
            {
                var b = new Vector4(e.pos.x, e.pos.y, e.pos.z, 0.5f);
                var c = new Vector4(e.dir.x, e.dir.y, e.dir.z, e.radius);
                var d = new Vector4(e.pivot.x, e.pivot.y, e.pivot.z, e.part);
                if (e.part > 43.5f) Cone(m, 20, 1f / Mathf.Cos(Mathf.PI / 20), Vector3.zero, b, c, d, 0, 0); else Glow(m, b, c, d);
            }
        }

        /// <summary>Glow of one lens, always facing the eye.</summary>
        static void Glow(MeshKit m, Vector4 b, Vector4 c, Vector4 d)
        {
            Vector4 glow = new Vector4(0, 1, 0, 0);
            int q = m.Raw(new Vector3(-1, 0, -1), glow, b, c, d);
            m.Raw(new Vector3(1, 0, -1), glow, b, c, d); m.Raw(new Vector3(1, 0, 1), glow, b, c, d); m.Raw(new Vector3(-1, 0, 1), glow, b, c, d);
            m.Tri(q, q + 2, q + 1); m.Tri(q, q + 3, q + 2); // faces away, because the shader draws back faces
        }

        static void Cone(MeshKit m, int sides, float grow, Vector3 lift, Vector4 b, Vector4 c, Vector4 d, float count, float to)
        {
            Vector4 near = new Vector4(0, 0, count, to), far = new Vector4(1, 0, count, to);
            int first = m.verts.Count;
            m.Raw(lift, near, b, c, d); m.Raw(lift, far, b, c, d);
            for (int i = 0; i <= sides; i++)
            {
                float t = i * Mathf.PI * 2 / sides;
                var p = new Vector3(Mathf.Cos(t) * grow, 0, Mathf.Sin(t) * grow) + lift;
                m.Raw(p, near, b, c, d); m.Raw(p, far, b, c, d);
            }
            for (int i = 0; i < sides; i++)
            {
                int k = first + 2 + i * 2;
                m.Tri(k, k + 2, k + 1); m.Tri(k + 1, k + 2, k + 3);
                m.Tri(first, k + 2, k); m.Tri(first + 1, k + 1, k + 3);
            }
        }

        class Bundle { public Emitter lamp; public Vector3 at; public float radius, share, from, to; public int count; }

        /// <summary>
        /// Neighboring lamps of a blinder, panel or tube throw wide cones that overlap almost completely. One cone per 45 cm with
        /// their combined light looks the same and costs a fraction. Every lamp keeps its own lens and glow. Null when the beams must stay apart.
        /// </summary>
        List<Bundle> Merge()
        {
            if (kind != LightKind.Beam || emitters.Count < 2 || angle < 45) return null;
            var a = emitters[0]; Vector3 low = a.pos, high = a.pos;
            foreach (var e in emitters)
            {
                if (e.part != a.part || (e.pivot - a.pivot).magnitude > 0.001f || Vector3.Dot(e.dir, a.dir) < 0.99f) return null;
                low = Vector3.Min(low, e.pos); high = Vector3.Max(high, e.pos);
            }
            Vector3 size = high - low; bool byX = size.x >= size.z; float longest = byX ? size.x : size.z;
            int parts = Mathf.Max(1, Mathf.RoundToInt(longest / 0.45f));
            if (parts >= emitters.Count) return null;
            var list = new List<Bundle>();
            for (int k = 0; k < parts; k++)
            {
                var inside = new List<Emitter>();
                foreach (var e in emitters)
                {
                    float at = longest < 0.001f ? 0 : ((byX ? e.pos.x - low.x : e.pos.z - low.z) / longest);
                    if (Mathf.Min(parts - 1, (int)(at * parts * 0.9999f)) == k) inside.Add(e);
                }
                if (inside.Count == 0) continue;
                Vector3 sum = Vector3.zero; int first = emitters.Count, last = 0;
                foreach (var e in inside) { sum += e.pos; first = Mathf.Min(first, emitters.IndexOf(e)); last = Mathf.Max(last, emitters.IndexOf(e)); }
                var b = new Bundle { lamp = a, at = sum / inside.Count };
                float spread = 0; foreach (var e in inside) spread += (e.pos - b.at).sqrMagnitude;
                b.radius = a.radius + Mathf.Sqrt(spread / inside.Count);
                b.count = Mathf.Min(last - first + 1, 16); b.share = (float)inside.Count / b.count; // brightness of the lamps between first and last, sampled
                b.from = Index(emitters[first]); b.to = Index(emitters[last]);
                list.Add(b);
            }
            return list;
        }

        void BuildLaser(MeshKit m)
        {
            const int beamCount = 32, sheetSegments = 64;
            var e = emitters[0];
            var b = new Vector4(e.pos.x, e.pos.y, e.pos.z, 0);
            var d = new Vector4(e.pivot.x, e.pivot.y, e.pivot.z, e.part);
            for (int i = 0; i < beamCount; i++)
                for (int s = 0; s <= 8; s++) // split along the beam so brightness and width interpolate well
                {
                    float y = Mathf.Pow(s / 8f, 1.6f);
                    int k = m.Raw(Vector3.zero, new Vector4(0, y, -1, i), b, Vector4.zero, d);
                    m.Raw(Vector3.zero, new Vector4(0, y, 1, i), b, Vector4.zero, d);
                    if (s == 8) continue;
                    m.Tri(k, k + 2, k + 1); m.Tri(k + 1, k + 2, k + 3);
                }
            for (int i = 0; i <= sheetSegments; i++)
            {
                float t = (float)i / sheetSegments;
                int k = m.Raw(Vector3.zero, new Vector4(t, 0, 0, 0), b, Vector4.zero, d);
                m.Raw(Vector3.zero, new Vector4(t, 1, 0, 0), b, Vector4.zero, d);
                if (i < sheetSegments) { m.Tri(k, k + 1, k + 3); m.Tri(k, k + 3, k + 2); }
            }
        }

        void BuildVolume(MeshKit m)
        {
            m.Box(Vector3.zero, Vector3.one * 2);
            var e = emitters[0].pos;
            for (int i = 0; i < m.uv1.Count; i++) m.uv1[i] = new Vector4(e.x, e.y, e.z, 0);
        }
    }

    /// <summary>
    /// The fixture catalogue. To add a fixture, write one more entry: a housing from Housings.cs (or your own), one Emit per lens.
    /// Origin is the clamp, light leaves toward -Y.
    /// </summary>
    public static class FixtureLibrary
    {
        static List<FixtureDef> all;
        public static List<FixtureDef> All { get { return all ?? (all = Build()); } }

        static List<FixtureDef> far;
        public static FixtureDef Far(string id)
        {
            if (far == null) { MeshKit.Detail = 0.42f; try { far = Build(); } finally { MeshKit.Detail = 1; } }
            return far.Find(d => d.id == id);
        }

        static List<FixtureDef> Build()
        {
            var list = new List<FixtureDef>();
            Action<string, string, string, Action<FixtureDef>> add = (category, name, hint, make) =>
            {
                var d = new FixtureDef { category = category, name = name, hint = hint, id = name };
                make(d); d.Finish(); Engraving.Mark(d); list.Add(d);
            };

            // ---------------- moving heads ----------------
            add("Moving Heads", "Beam Head", "Needle beam for aerial looks", d => {
                H.Head(d, 0.085f, 0.36f, HeadStyle.Beam); d.angle = 3; d.length = 40; d.softness = 0.25f; d.intensity = 1.1f; d.motion = LumaMotion.Circle; });
            add("Moving Heads", "Spot Head", "Gobo projector with a crisp edge", d => {
                H.Head(d, 0.1f, 0.44f, HeadStyle.Spot); d.angle = 16; d.length = 25; d.softness = 0.12f; d.pattern = LumaPattern.Breakup; d.spin = 0.05f; d.motion = LumaMotion.FigureEight; d.intensity = 2; });
            add("Moving Heads", "Wash Head", "Wide soft color with a 19-lens face", d => {
                H.Head(d, 0.165f, 0.25f, HeadStyle.Wash); d.angle = 38; d.length = 18; d.softness = 0.95f; d.intensity = 3; d.motion = LumaMotion.Sweep; });
            add("Moving Heads", "Bee-Eye Head", "19 separate pixel beams from one head", d => {
                H.Head(d, 0.175f, 0.25f, HeadStyle.Pixel); d.angle = 5; d.length = 22; d.intensity = 0.45f; d.pixels = LumaPixelEffect.Wave; d.motion = LumaMotion.Ballyhoo; });
            add("Moving Heads", "Mini Head", "Small and quick, jumps from spot to spot", d => {
                H.Head(d, 0.058f, 0.22f, HeadStyle.Beam); d.angle = 8; d.length = 14; d.motion = LumaMotion.Snap; d.speed = 0.5f; });
            add("Moving Heads", "Hybrid Head", "Mid-size spot with a flower gobo", d => {
                H.Head(d, 0.12f, 0.48f, HeadStyle.Spot); d.angle = 22; d.length = 28; d.pattern = LumaPattern.Flower; d.spin = 0.12f; d.softness = 0.15f; d.intensity = 2.4f; d.motion = LumaMotion.Ballyhoo; });
            add("Moving Heads", "Tilting Beam Bar", "Eight beams on a motorised bar", d => {
                H.TiltBar(d, 1, 8, 1.0f); d.angle = 3.5f; d.length = 25; d.intensity = 0.7f; d.motion = LumaMotion.Nod; d.pixels = LumaPixelEffect.Chase; });
            add("Moving Heads", "Spider", "Two bars that open and close against each other", d => {
                H.TiltBar(d, 2, 4, 0.55f); d.angle = 4; d.length = 20; d.intensity = 0.8f; d.motion = LumaMotion.Nod; d.speed = 0.2f; d.tiltSize = 50; });
            add("Moving Heads", "Duo Beam Bar", "Five heads that shine out of both ends", d => {
                H.DuoBar(d); d.angle = 4.5f; d.length = 25; d.softness = 0.35f; d.intensity = 0.9f; d.color = new Color(0.75f, 0.1f, 1); d.motion = LumaMotion.Spin; d.speed = 0.06f; d.tiltSize = 70; d.audio = 0.3f; });
            add("Moving Heads", "Scanner", "Fast mirror under an angular hood", d => {
                H.Scanner(d); d.angle = 9; d.length = 22; d.softness = 0.15f; d.pattern = LumaPattern.Dots; d.spin = 0.2f; d.intensity = 1.6f; d.motion = LumaMotion.Snap; d.speed = 1; d.tilt = 35; });
            add("Moving Heads", "Roller Scanner", "Six-sided body with a rolling mirror drum", d => {
                H.RollerScanner(d); d.angle = 14; d.length = 22; d.softness = 0.15f; d.pattern = LumaPattern.Star; d.spin = 0.25f; d.intensity = 2; d.motion = LumaMotion.Nod; d.tiltSize = 65; d.speed = 0.25f; });
            add("Moving Heads", "Scanner Bar", "Three mirrors on one bar, the middle one swings opposite", d => {
                H.ScannerBar(d); d.angle = 8; d.length = 18; d.softness = 0.15f; d.pattern = LumaPattern.Flower; d.spin = 0.15f; d.intensity = 1.3f; d.motion = LumaMotion.FigureEight; d.speed = 0.2f; d.panSize = 50; d.tilt = 25; d.tiltSize = 25; });

            // ---------------- spotlights ----------------
            add("Spotlights", "PAR Can", "Long can, soft round pool of light", d => { H.ParCan(d, 0.1f, 0.36f); d.angle = 24; d.length = 14; d.softness = 0.7f; d.intensity = 2.4f; });
            add("Spotlights", "Flat LED PAR", "Slim LED version, a little wider", d => { H.FlatPar(d, 0.125f); d.angle = 30; d.length = 12; d.softness = 0.8f; d.intensity = 2.4f; });
            add("Spotlights", "Fresnel", "Wide pool without a visible edge, with barn doors", d => { H.Fresnel(d); d.angle = 42; d.length = 12; d.softness = 1; d.intensity = 3; d.audio = 0; d.color = new Color(1, 0.82f, 0.6f); });
            add("Spotlights", "Profile Spot", "Sharp round edge, for faces and signs", d => { H.Profile(d); d.angle = 19; d.length = 18; d.softness = 0.05f; d.intensity = 2; d.audio = 0; d.color = new Color(1, 0.9f, 0.76f); });
            add("Spotlights", "Follow Spot", "Tracks a player or an object", d => { H.FollowSpot(d); d.angle = 7; d.length = 40; d.softness = 0.08f; d.intensity = 1.6f; d.audio = 0; d.motion = LumaMotion.FollowTarget; });
            add("Spotlights", "Pin Spot", "Tiny beam for mirror balls and tables", d => { H.PinSpot(d); d.angle = 4; d.length = 12; d.softness = 0.3f; d.intensity = 0.8f; d.audio = 0; });
            add("Spotlights", "PAR Bar", "Four PARs on one bar", d => {
                H.ParBar(d); d.angle = 26; d.length = 12; d.softness = 0.8f; d.intensity = 1.6f; d.pixels = LumaPixelEffect.Chase; });
            add("Spotlights", "PAR Can Polished", "The long can in chrome, a housing that shows", d => { H.ParCan(d, 0.1f, 0.36f); d.polish = 1; d.housing = new Color(0.8f, 0.8f, 0.82f); d.angle = 24; d.length = 14; d.softness = 0.7f; d.intensity = 2.4f; });
            add("Spotlights", "Short PAR", "Compact can for low ceilings", d => { H.ParCan(d, 0.085f, 0.2f); d.angle = 32; d.length = 10; d.softness = 0.8f; d.intensity = 2; });
            add("Spotlights", "Battery Uplight", "Wireless box for walls and tables", d => { H.Uplight(d); d.angle = 34; d.length = 7; d.softness = 1; d.haze = 0.5f; d.intensity = 2; d.audio = 0; });

            // ---------------- floods and washes ----------------
            add("Floods", "LED Flood", "Wide and close, for walls and crowds", d => { H.Flood(d, 0.36f, 0.27f, 0.075f); d.angle = 80; d.length = 14; d.softness = 1; d.haze = 0.5f; d.intensity = 5; });
            add("Floods", "City Flood", "Narrower but far stronger, for buildings", d => {
                H.CityFlood(d); d.angle = 60; d.length = 30; d.softness = 1; d.haze = 0.8f; d.intensity = 7; });
            add("Floods", "Cyc Light", "Hangs above a backdrop and lights it evenly", d => { H.CycLight(d); d.angle = 95; d.length = 9; d.softness = 1; d.haze = 0.25f; d.intensity = 5; d.audio = 0; d.tilt = 35; });
            add("Floods", "Wall Washer Bar", "Stands at a wall and paints it from below", d => { H.Bar(d, 1, 12, 0.03f, 0.09f); d.angle = 50; d.length = 7; d.softness = 1; d.haze = 0.5f; d.intensity = 0.5f; d.audio = 0; });
            add("Floods", "Blacklight Bar", "Hardly visible itself, makes neon paint glow", d => { H.Bar(d, 1, 6, 0.036f, 0.09f); d.angle = 65; d.length = 7; d.softness = 1; d.haze = 0.08f; d.intensity = 1.1f; d.audio = 0; d.color = new Color(0.3f, 0.05f, 1); d.blacklight = true; });

            // ---------------- bars and pixels ----------------
            add("Bars and Pixels", "Pixel Beam Bar", "Ten needles, each a pixel", d => { H.Bar(d, 1, 10, 0.036f, 0.12f, true); d.angle = 3; d.length = 18; d.softness = 0.3f; d.intensity = 0.6f; d.pixels = LumaPixelEffect.CenterOut; });
            add("Bars and Pixels", "Pixel Wash Bar", "Twelve soft pixels", d => { H.Bar(d, 1, 12, 0.032f, 0.09f); d.angle = 22; d.length = 8; d.softness = 0.9f; d.intensity = 0.6f; d.pixels = LumaPixelEffect.AudioRipple; });
            add("Bars and Pixels", "Pixel Tube", "Glowing tube, hang it any way you like", d => {
                H.PixelTube(d); d.angle = 75; d.length = 3.5f; d.softness = 1; d.haze = 0.4f; d.intensity = 0.5f; d.pixels = LumaPixelEffect.Wave; });
            add("Bars and Pixels", "Lamp Strip", "Ten warm reflector lamps in a row", d => {
                H.LampStrip(d); d.angle = 28; d.length = 7; d.softness = 0.8f; d.haze = 0.7f; d.intensity = 0.6f; d.pixels = LumaPixelEffect.Chase; d.color = new Color(1, 0.66f, 0.32f); });
            add("Bars and Pixels", "Pixel Panel", "5 x 5 matrix", d => {
                H.Matrix(d); d.angle = 12; d.length = 9; d.softness = 0.6f; d.intensity = 0.45f; d.pixels = LumaPixelEffect.Sparkle; });

            // ---------------- blinders and strobes ----------------
            add("Blinders and Strobes", "Blinder 2-Lite", "Two warm lamps", d => { H.Blinder(d, 2, 1); d.angle = 60; d.length = 14; d.intensity = 2; });
            add("Blinders and Strobes", "Blinder 4-Lite", "Two by two", d => { H.Blinder(d, 2, 2); d.angle = 60; d.length = 16; d.intensity = 1.8f; });
            add("Blinders and Strobes", "Blinder 8-Lite", "Audience blinder", d => { H.Blinder(d, 4, 2); d.angle = 65; d.length = 20; d.intensity = 1.5f; });
            add("Blinders and Strobes", "LED Strobe", "Wide LED panel in four segments", d => {
                H.LedStrobe(d); d.angle = 95; d.length = 16; d.softness = 1; d.haze = 0.5f; d.intensity = 1.6f; d.strobe = 8; });
            add("Blinders and Strobes", "Color Strobe", "White flash lines over a glowing color reflector", d => {
                H.ColorStrobe(d); d.angle = 90; d.length = 16; d.softness = 1; d.haze = 0.35f; d.intensity = 4; d.strobe = 6; d.accent = new Color(0.1f, 0.35f, 1); });
            add("Blinders and Strobes", "Slim Strobe", "Half-meter strip, stacks into rows", d => {
                H.SlimStrobe(d); d.angle = 85; d.length = 12; d.softness = 1; d.haze = 0.4f; d.intensity = 1.6f; d.pixels = LumaPixelEffect.Sparkle; });
            add("Blinders and Strobes", "Cap Strobe", "Small flash cap for trusses and ceilings", d => {
                H.CapStrobe(d); d.angle = 110; d.length = 8; d.softness = 1; d.haze = 0.35f; d.intensity = 2.5f; d.strobe = 3; d.audio = 0; });
            add("Blinders and Strobes", "Retro Lamp", "Big show lamp with a glowing bowl", d => {
                H.RetroLamp(d); d.angle = 48; d.length = 10; d.softness = 1; d.haze = 0.6f; d.intensity = 2; d.color = new Color(1, 0.6f, 0.25f); });

            add("Blinders and Strobes", "Honeycomb Octo", "Octagon with a colored honeycomb glow and a warm cross", d => { H.HoneycombBlinder(d, 8, 0.21f, 4); d.angle = 70; d.length = 15; d.intensity = 3.2f; });
            add("Blinders and Strobes", "Honeycomb Tri", "Triangle version", d => { H.HoneycombBlinder(d, 3, 0.27f, -3); d.angle = 70; d.length = 14; d.intensity = 2.8f; });
            add("Blinders and Strobes", "Honeycomb Hex", "Hexagon with a six-ray star, builds walls", d => { H.HoneycombBlinder(d, 6, 0.2f, 6); d.angle = 70; d.length = 14; d.intensity = 2.8f; });
            add("Blinders and Strobes", "Honeycomb Square", "Square tile, builds walls", d => { H.HoneycombBlinder(d, 4, 0.25f, -4); d.angle = 70; d.length = 14; d.intensity = 2.8f; });
            add("Blinders and Strobes", "Honeycomb Mini", "Small octagon for tables and booths", d => { H.HoneycombBlinder(d, 8, 0.11f, 4); d.angle = 70; d.length = 9; d.intensity = 1.4f; });

            // ---------------- effects and spinners ----------------
            add("Effects and Spinners", "Mirror Ball", "Turning ball with dots on every surface", d => {
                H.MirrorBall(d); d.kind = LightKind.MirrorBall; d.angle = 1; d.length = 14; d.haze = 0.5f; d.intensity = 0.35f; d.audio = 0; d.motion = LumaMotion.Spin; d.speed = 0.03f; });
            add("Effects and Spinners", "Derby", "Rotating fan of colored fingers", d => {
                H.Derby(d); d.angle = 3; d.length = 12; d.intensity = 0.6f; d.motion = LumaMotion.Spin; d.speed = 0.08f; d.pixels = LumaPixelEffect.Sparkle; });
            add("Effects and Spinners", "Spinner", "Two rings of beams, always turning", d => {
                H.Spinner(d); d.angle = 4; d.length = 16; d.intensity = 0.7f; d.motion = LumaMotion.Spin; d.speed = 0.15f; });
            add("Effects and Spinners", "Beacon", "Rotating warning light", d => {
                H.Beacon(d); d.angle = 26; d.length = 10; d.softness = 0.8f; d.intensity = 2; d.audio = 0; d.motion = LumaMotion.Spin; d.speed = 0.8f; d.color = new Color(1, 0.3f, 0); });
            add("Effects and Spinners", "Moonflower", "Kaleidoscope projector", d => { H.Projector(d, 0.22f); d.angle = 70; d.length = 12; d.pattern = LumaPattern.Flower; d.spin = 0.1f; d.softness = 0.1f; d.intensity = 4; });
            add("Effects and Spinners", "Water Projector", "Moving caustics for walls and floors", d => { H.Projector(d, 0.3f); d.angle = 65; d.length = 12; d.pattern = LumaPattern.Water; d.softness = 0.9f; d.haze = 0.4f; d.intensity = 4; d.audio = 0; d.color = new Color(0.2f, 0.7f, 1); });
            add("Effects and Spinners", "Star Projector", "Slow star field across the room", d => {
                H.StarProjector(d); d.kind = LightKind.Dots; d.length = 20; d.audio = 0; d.motion = LumaMotion.Spin; d.speed = 0.01f; });

            // ---------------- lasers ----------------
            add("Lasers", "Fan Laser", "Flat fan of beams", d => { H.LaserBox(d); LaserCommon(d); d.laser = LumaLaserPattern.Fan; d.angle = 80; d.beams = 16; });
            add("Lasers", "Tunnel Laser", "Turning cone of beams", d => { H.LaserBox(d); LaserCommon(d); d.laser = LumaLaserPattern.Tunnel; d.angle = 40; d.beams = 24; d.spin = 0.08f; });
            add("Lasers", "Wave Laser", "Fan that ripples", d => { H.LaserBox(d); LaserCommon(d); d.laser = LumaLaserPattern.Wave; d.angle = 90; d.beams = 28; });
            add("Lasers", "Burst Laser", "Random beams on every step", d => { H.LaserBox(d); LaserCommon(d); d.laser = LumaLaserPattern.Burst; d.angle = 70; d.beams = 20; });
            add("Lasers", "Cross Laser", "Two crossed, rotating fans", d => { H.LaserBox(d); LaserCommon(d); d.laser = LumaLaserPattern.Cross; d.angle = 70; d.beams = 24; d.spin = 0.1f; });
            add("Lasers", "Grid Laser", "Square lattice", d => { H.LaserBox(d); LaserCommon(d); d.laser = LumaLaserPattern.Grid; d.angle = 50; d.beams = 25; d.spin = 0.03f; });
            add("Lasers", "Scissor Laser", "Two fans that cut through each other", d => { H.LaserBox(d); LaserCommon(d); d.laser = LumaLaserPattern.Scissor; d.angle = 90; d.beams = 24; });
            add("Lasers", "Laser Bar", "Eight parallel beams", d => {
                H.LaserBar(d); LaserCommon(d); d.laser = LumaLaserPattern.Parallel; d.beams = 8; d.motion = LumaMotion.Nod; });
            add("Lasers", "Liquid Sky", "Flat sheet of light with swirling haze", d => { H.LaserBox(d); LaserCommon(d); d.laser = LumaLaserPattern.Sheet; d.angle = 100; });
            add("Lasers", "Tunnel Sheet", "Solid cone you can stand inside", d => { H.LaserBox(d); LaserCommon(d); d.laser = LumaLaserPattern.TunnelSheet; d.angle = 50; });
            add("Lasers", "Wave Sheet", "Rippling liquid sky", d => { H.LaserBox(d); LaserCommon(d); d.laser = LumaLaserPattern.WaveSheet; d.angle = 100; });
            add("Lasers", "Laser Star", "Beams that jump between mirrors on turning arms", d => {
                LaserWeb.Build(d); LaserCommon(d); d.laser = LumaLaserPattern.StarAllPatterns; d.beams = 24; d.length = 22; d.color = new Color(1, 0.03f, 0.08f); d.accent = new Color(0.75f, 0.9f, 1); d.audio = 0.3f;
                d.motion = LumaMotion.Spin; d.speed = 0.03f; });
            add("Lasers", "Laser Bloom", "Twelve lasers on swinging arms", d => {
                LaserBloom.Build(d); LaserCommon(d); d.laser = LumaLaserPattern.BloomAllPatterns; d.angle = 50; d.beams = 6; d.length = 24; d.color = new Color(1, 0.02f, 0.06f); d.accent = new Color(0.72f, 0.92f, 1); d.audio = 0.25f;
                d.motion = LumaMotion.Snap; d.speed = 0.14f; d.tiltSize = 80; });
            return list;
        }

        static void LaserCommon(FixtureDef d)
        {
            d.kind = LightKind.Laser;
            d.length = 30; d.color = new Color(0.1f, 1, 0.25f); d.audio = 0.5f; d.band = LumaBand.HighMid;
        }
    }
}
