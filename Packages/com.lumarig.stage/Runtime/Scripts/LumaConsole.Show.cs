using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

// The Show page: looks that know what kind of light hangs in every group, color schemes that go with all of them, soft changes, and
// the autopilot that listens to the music and picks looks by itself.
public partial class LumaConsole
{
    /// <summary>Looks are cues from this number on: six for each mood, in the order calm, groove, build, drop.</summary>
    public const int FirstLook = 100, LooksPerMood = 6;
    public const int Wash = 0, Beams = 1, Lasers = 2, Strobes = 3, Pixels = 4, Faces = 5; // what hangs in a group. Faces: light on people, looks leave it alone

    [HideInInspector] public int[] groupRole = new int[0]; // filled in by the editor
    [HideInInspector] public UdonSharpBehaviour audioLink;  // AudioLink of this world, if there is one

    // Name; color scheme; then four numbers each for washes, moving beams, lasers, strobes and pixels:
    // brightness of the first, third... group of that kind, of the second, fourth... (percent), movement or pattern or effect (as on the desk), speed (percent)
    private string[] looks = new string[]
    {
        "Mist;0;60,30,-1,30;0,0,-1,30;0,0,0,30;0,0,0,0;40,40,2,30",
        "Candle;4;70,40,-1,30;30,0,2,20;0,0,0,30;0,0,0,0;25,0,3,20",
        "Deep sea;3;50,80,-1,30;40,40,1,20;0,0,0,30;0,0,0,0;50,50,2,25",
        "Lone star;0;20,20,-1,30;0,0,-1,30;55,40,0,25;0,0,0,0;0,15,3,30",
        "Afterglow;7;80,30,-1,30;35,0,4,20;0,0,0,30;0,0,0,0;30,30,4,20",
        "Breath;2;40,60,-1,30;0,0,-1,30;0,0,0,30;0,0,0,0;60,60,6,25",

        "Roller;2;70,50,-1,200;100,60,3,200;40,0,3,200;0,0,0,0;80,80,1,80",
        "Tide;3;60,40,-1,200;100,80,1,200;50,30,3,200;0,0,0,0;80,80,2,70",
        "Bounce;7;70,40,-1,200;100,100,8,200;0,0,0,200;0,0,0,0;90,60,4,90",
        "Circles;0;50,50,-1,200;100,100,3,200;60,0,0,200;0,0,0,0;70,70,6,60",
        "Jungle;5;60,60,-1,200;90,60,4,200;70,40,1,200;0,0,0,0;80,80,3,80",
        "Sunset;4;90,90,-1,200;80,80,2,200;0,0,0,200;0,0,0,0;60,60,2,50",

        "Rise;0;20,20,-1,300;60,60,2,300;0,0,0,300;0,0,0,0;100,100,5,120",
        "Tunnel;3;20,20,-1,300;30,0,1,300;90,90,2,300;0,0,0,0;60,60,4,120",
        "Charge;6;40,0,-1,300;80,80,7,300;30,0,1,300;0,0,0,0;100,100,1,180",
        "Tension;1;60,20,-1,300;50,50,1,300;0,0,0,300;20,0,0,0;90,90,6,140",
        "Countdown;8;0,0,-1,300;70,70,6,300;0,0,0,300;30,30,0,0;100,100,1,220",
        "Siren;6;30,30,-1,300;100,100,7,300;50,50,4,300;0,0,0,0;80,80,4,160",

        "Impact;8;80,80,-1,400;100,100,6,400;100,100,0,400;100,100,0,0;100,100,3,200",
        "Storm;0;70,100,-1,400;100,100,5,400;100,100,3,400;100,100,0,0;100,100,1,200",
        "Inferno;1;100,100,-1,400;100,100,5,400;80,80,1,400;100,60,0,0;100,100,2,200",
        "Acid;5;60,90,-1,400;100,100,8,400;100,100,6,400;100,100,0,0;100,100,6,200",
        "Supernova;2;90,90,-1,400;100,100,4,400;100,100,5,400;100,100,0,0;100,100,4,200",
        "Overload;9;80,80,-1,400;100,100,7,400;100,100,8,400;100,100,0,0;100,100,3,220",

        // the loud parts of an orchestra. Only the autopilot uses them
        "Overture;4;100,80,-1,30;90,70,1,30;0,0,0,30;0,0,0,0;70,70,2,20",
        "Cathedral;0;80,100,-1,25;100,60,2,20;0,0,0,30;0,0,0,0;60,80,2,15",
        "Aurora;3;90,90,-1,30;70,90,3,20;30,20,2,20;0,0,0,0;80,80,2,20",
        "Golden hall;4;100,100,-1,25;80,80,4,20;0,0,0,30;0,0,0,0;80,60,6,20",
        "Moonlight;3;60,100,-1,25;100,100,1,20;0,0,0,30;0,0,0,0;50,70,2,15",
        "Finale;2;100,100,-1,35;100,100,5,30;40,40,0,25;0,0,0,0;90,90,2,30"
    };
    // Name, then three colors: palette entries, or the special numbers of the color keys
    private string[] schemes = new string[] { "Ice;6;0;5", "Fire;2;1;1", "Neon;3;6;4", "Deep;5;4;6", "Gold;1;0;1", "Toxic;7;4;7", "Blood;2;0;2", "Candy;3;4;0", "White;0;0;0", "Rainbow;102;102;102" };

    [UdonSynced] private int scheme = -1;  // -1: every look has its own
    [UdonSynced] private bool pilot = false;
    private int idShow;

    // not saved in the scene, so a new version of LumaRig brings its new looks to old worlds as well
    public string[] Looks() { return looks; }
    public string[] Schemes() { return schemes; }

    private bool IsLook(int cue) { return cue >= FirstLook && cue < FirstLook + looks.Length; }
    private string LookName(int cue) { return looks[cue - FirstLook].Split(';')[0]; }
    private int Role(int group) { if (groupRole == null || group >= groupRole.Length) return Wash; return groupRole[group]; }

    private void LoadLook(int cue)
    {
        string[] part = looks[cue - FirstLook].Split(';');
        if (part.Length < 7) return;
        lastCue = cue; seenCue = cue; autoCueSeconds = 0; seenAuto = 0; TakeTempo(); driftFrom = -1;
        int[] nth = new int[6]; int lit = 0;
        for (int i = 0; i < Groups; i++)
        {
            int role = Role(i);
            if (role < 0 || role >= Faces) continue; // nothing hangs there, or light on faces: stays as it is
            string[] set = part[2 + role].Split(',');
            bool second = nth[role] % 2 == 1; nth[role]++;
            groupLevel[i] = Part(set, second ? 1 : 0) / 100f;
            if (groupLevel[i] > 0 && !groupOff[i]) lit++;
            int how = Part(set, 2);
            groupPixels[i] = role == Pixels ? how : 0;
            groupLaser[i] = role == Lasers ? how : 0;
            if (groupMotion[i] != Follow) groupMotion[i] = role == Beams ? how : -1; // never takes a light off the performer
            groupSpeed[i] = role == Strobes ? 1 : Part(set, 3) / 100f;
        }
        // a small rig may have none of the lights this look uses
        if (lit == 0) for (int i = 0; i < Groups; i++) if (Role(i) >= 0 && Role(i) < Faces) groupLevel[i] = Role(i) == Strobes ? 0.3f : 0.8f;
        strobe = 0;
        Paint();
    }

    // Colors of the look, or of the scheme that was picked for all looks.
    private void Paint()
    {
        if (!IsLook(lastCue)) return;
        int which = scheme;
        if (which < 0 || which >= schemes.Length) which = Part(looks[lastCue - FirstLook].Split(';'), 1);
        string[] colors = schemes[Mathf.Clamp(which, 0, schemes.Length - 1)].Split(';');
        int[] nth = new int[6];
        for (int i = 0; i < Groups; i++)
        {
            int role = Role(i);
            if (role < 0 || role >= Faces) continue;
            int at = nth[role] % 2; nth[role]++;
            if (role == Beams || role == Pixels) at = 1 - at; // against the walls, not the same as them
            if (role == Lasers) at = 2;
            groupColor[i] = role == Strobes ? -1 : Part(colors, 1 + at);
        }
    }

    // A look sets the faders. Whatever comes after it starts from full again.
    private void LeaveLook()
    {
        if (!IsLook(lastCue)) return;
        for (int i = 0; i < Groups; i++) if (Role(i) >= 0 && Role(i) < Faces) { groupLevel[i] = 1; groupLaser[i] = 0; }
    }

    private void PickScheme(int which)
    {
        scheme = scheme == which ? -1 : Mathf.Clamp(which, -1, schemes.Length - 1);
        if (IsLook(lastCue)) Paint();
        else LoadLook(FirstLook + LooksPerMood); // a scheme shows best on a look
        recolored = true;
    }

    /// <summary>Another look of the mood that is on.</summary>
    private void NextLook(int mood)
    {
        int count = Mathf.Min(LooksPerMood, looks.Length - mood * LooksPerMood), now = lastCue - FirstLook - mood * LooksPerMood;
        if (count < 1) return;
        int next = Random.Range(0, count);
        if (next == now) next = (next + 1) % count;
        LoadLook(FirstLook + mood * LooksPerMood + next);
    }

    private void ShowShow() { if (idShow == 0) idShow = VRCShader.PropertyToID("_UdonLRShow"); VRCShader.SetGlobalVector(idShow, new Vector4(scheme, pilot ? 1 : 0, mood, modelOpen ? 1 : 0)); }

    // ---------- soft changes ----------
    // Every player fades by themselves. A group that keeps its movement glides over. One that moves differently afterwards goes dark
    // in the middle, so nobody sees its lights jump.
    private Vector4[] fromState, fromTint, fromBeams, nowState, nowTint, nowBeams;
    private float fadeStart = -1, fadeTime; private bool jumped;
    private int fadedCue = -2;
    private bool recolored, moreToFade, rebeat;

    private void ShowGroups()
    {
        if (nowState == null)
        {
            nowState = new Vector4[Groups]; nowTint = new Vector4[Groups]; nowBeams = new Vector4[Groups];
            fromState = new Vector4[Groups]; fromTint = new Vector4[Groups]; fromBeams = new Vector4[Groups];
        }
        if (fadedCue == -2) fadedCue = lastCue; // whoever joins sees the look as it is
        else if (lastCue != fadedCue || recolored || BeatJumps())
        {
            int cue = lastCue; fadeTime = 0;
            if (IsLook(cue)) { int to = (cue - FirstLook) / LooksPerMood; fadeTime = to == 0 ? Beats(4, 3) : to == 4 ? 3.5f : to == 1 ? Beats(2, 1.4f) : to == 2 ? Beats(2, 1.2f) : 0; }
            if (lastCue == fadedCue) fadeTime = Beats(1, 0.8f);
            rebeat = BeatJumps();
            fadedCue = cue; recolored = false; jumped = false;
            for (int i = 0; i < Groups; i++) { fromState[i] = nowState[i]; fromTint[i] = nowTint[i]; fromBeams[i] = nowBeams[i]; }
            fadeStart = Time.time; moreToFade = fadeTime > 0;
        }
        Fade();
    }

    private void Fade()
    {
        float k = 1;
        if (moreToFade) k = Mathf.Clamp01((Time.time - fadeStart) / fadeTime);
        if (k >= 1) moreToFade = false;
        if (!rebeat || k >= 0.45f) { ShowBeat(); rebeat = false; } // the lights are dark in the middle of the change
        bool jumps = rebeat || (jumped && k < 1); jumped = jumps;
        for (int i = 0; i < Groups; i++)
        {
            Vector4 to = groupState[i], from = fromState[i], tint = groupTint[i], old = fromTint[i];
            nowBeams[i] = groupBeams[i];
            if (k < 1)
            {
                bool same = !jumps && from.y == to.y && from.z == to.z && from.w == to.w && fromBeams[i].x == groupBeams[i].x && old.w == tint.w;
                if (same || from.x < 0.004f || to.x < 0.004f) // one of the two is dark anyway
                {
                    float soft = k * k * (3 - 2 * k), level = Mathf.Lerp(from.x, to.x, soft);
                    if (!same && to.x < 0.004f) { to = from; tint = old; nowBeams[i] = fromBeams[i]; }
                    else if (same) tint = Vector4.Lerp(old, tint, soft);
                    to.x = level;
                }
                else if (k < 0.45f) { to = from; tint = old; nowBeams[i] = fromBeams[i]; to.x = from.x * (1 - k / 0.45f); }
                else to.x = to.x * ((k - 0.45f) / 0.55f);
            }
            nowState[i] = to; nowTint[i] = tint;
        }
        VRCShader.SetGlobalVectorArray(idGroup, nowState);
        VRCShader.SetGlobalVectorArray(idTint, nowTint);
        VRCShader.SetGlobalVectorArray(idLaser, nowBeams);
    }

    // ---------- autopilot ----------
    // Only the owner of the desk listens and decides, the others get the look like from any key.
    private const float Every = 0.05f, LeastBass = 0.45f; // less bass than that on average is never a full beat, AudioLink evens out the volume
    private int mood = 1;           // 0 calm, 1 groove, 2 build, 3 drop
    private float nextListen, moodSince, lookSince, holdUntil, quietFor, silentFor;
    private float bass, bassTop = LeastBass, whole, wholeTop, high, highSlow, kick, beatAt, heardAt;
    private Color[] sound; private bool wasMine;
    private bool listening, waiting;

    private void SetPilot(bool on)
    {
        pilot = on; autoCueSeconds = 0; seenAuto = 0;
        if (!on) return;
        quietFor = 0; silentFor = 0; mood = 1; moodSince = Time.time; holdUntil = 0; bass = 0; bassTop = LeastBass; kick = 0; waiting = false;
        NextLook(mood); lookSince = Time.time;
    }

    // Every frame while the autopilot is on, for everyone.
    private void Fly()
    {
        if (pilot != listening) Listen(pilot);
        float time = Time.time, step = Mathf.Clamp(time - heardAt, 0.001f, 0.1f); heardAt = time;
        sound = null; if (audioLink != null && pilot) sound = (Color[])audioLink.GetProgramVariable("audioData");
        bool ears = sound != null && sound.Length > Volume, hit = false, mine = pilot && Networking.IsOwner(gameObject);
        if (mine && !wasMine && tempo > 0 && beatsPerSecond <= 0) { beatsPerSecond = tempo / 60; beatPos = LightBeat(); beatTime = time; } // takes over from whoever had the desk
        wasMine = mine;
        if (ears) hit = HearBass(sound, time, step, mine);
        if (hit && mine) HitTheBeat(time);
        ShowHits(hit, time, step);
        if (!mine || time < nextListen) return;
        nextListen = Time.time + Every;
        int next = Suit(Hear());
        float now = Time.time;
        if (now < holdUntil) { mood = next; waiting = false; return; } // somebody picked a look by hand: it gets its time
        if (next != mood) { mood = next; moodSince = now; waiting = true; if (next == 3) { ChangeLook(); return; } }
        if (!waiting && now - lookSince > LookLength()) waiting = true;
        // the change itself waits for the next beat, unless there is none
        if (waiting && now - lookSince > 2 && OnBeat(now)) ChangeLook();
    }
    // Something new every 16 beats of a drop and every 32 of anything else. Half a beat less, because the change itself waits for the beat.
    private float LookLength() { return mood == 3 ? Beats(15.5f, 8) : mood == 4 ? 30 : Beats(31.5f, mood == 0 ? 30 : 24); }
    // Looks change right on the beat. Before the tempo is known on a bass hit, or at once when there is none.
    private bool OnBeat(float now)
    {
        if (beatsPerSecond <= 0) return now - beatAt < Every * 1.5f || now - beatAt > 2;
        return Mathf.Repeat(BeatNow(now) + 0.04f * beatsPerSecond, 1) < Every * 1.6f * beatsPerSecond;
    }
    private void ChangeLook() { waiting = false; NextLook(mood); lookSince = Time.time; Send(); }

    // Only club music has build-ups and drops. A band gets steady looks, an orchestra goes from soft to grand and back.
    private float softFor;
    private int Suit(int heard)
    {
        int style = Style(); float share = loudTop > 0 ? loud / loudTop : 1;
        if (style == Open)
        {
            if (mood != 0 && mood != 4) return 0;
            if (Time.time - moodSince < 8) return mood;
            return share > 0.62f ? 4 : share < 0.45f ? 0 : mood;
        }
        if (style == Band)
        {
            softFor = share < 0.5f ? softFor + Every : 0;
            if (heard == 0 || softFor > 3) return 0;
            return 1;
        }
        // not known yet, so careful: a piano piece can sound like a build-up for a moment
        if (style == Unknown && heard == 2) return 0;
        if (style == Unknown && heard == 3 && mood != 3 && kick < 0.9f * shineNow) return 1;
        return heard;
    }


    private void Listen(bool on)
    {
        listening = on;
        if (on) OpenEars();
        if (audioLink == null) return;
        // reading the music back from the graphics card costs a little, so only while and where it is needed
        if (on) audioLink.SendCustomEvent("EnableReadback"); else if (!keepReading) audioLink.SendCustomEvent("DisableReadback");
    }
    [HideInInspector] public bool keepReading; // something else in this world reads AudioLink as well

    // Which mood the music is in.
    private int Hear()
    {
        float b = sound == null ? 0 : low;
        if (sound == null || low + shine < 0.02f) silentFor += Every; else silentFor = 0;
        if (silentFor > 6) // no music, or no AudioLink: goes round slowly
        {
            float since = Time.time - moodSince;
            if (since < 40) return mood >= 2 ? 1 : mood;
            return mood == 0 ? 1 : 0;
        }
        beatAt = hitAt;
        // averages, and the loudest these averages have been lately
        bass = Mathf.Lerp(bass, b, Every / 1.2f); kick = Mathf.Lerp(kick, b, Every / 0.3f);
        whole = loud; wholeTop = loudTop;
        high = Mathf.Lerp(high, treble, Every / 2); highSlow = Mathf.Lerp(highSlow, treble, Every / 15);
        bool quiet = bass < 0.45f * bassTop;
        float fall = quiet ? 0 : Every / 90; // a long break must not become the new normal
        bassTop = Mathf.Max(bassTop * (1 - fall), Mathf.Max(bass, LeastBass));

        float before = quietFor, inMood = Time.time - moodSince;
        if (quiet) quietFor += Every;
        // bass is back after a break: the drop. Kick reacts faster than the average
        if (before > 3 && kick > 0.6f * bassTop) { quietFor = 0; bass = Mathf.Max(bass, 0.6f * bassTop); return 3; }
        if (!quiet) quietFor = 0;
        if (mood == 3 && inMood < 30 && quietFor < 1.5f) return 3;
        if (quietFor > 1.5f)
        {
            if (mood == 2 && whole > 0.25f * wholeTop) return 2; // once it builds, it builds until the bass comes back
            if (whole > 0.3f * wholeTop && high > highSlow * 1.12f) return 2; // no bass, but the rest grows
            if (mood == 0 || inMood > 3) return 0;
            return mood;
        }
        if (inMood < 3 && mood != 0) return mood;
        return 1;
    }
}
