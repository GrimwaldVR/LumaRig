using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.Persistence;
using VRC.SDKBase;

/// <summary>
/// The truss console: moves every truss that hangs on cables. What is synced is not where a truss is but its whole way, from
/// where and how fast it started to where it goes and when it arrives. Every player works out the same movement from that,
/// also someone who joins in the middle of it, and nothing has to be sent while a truss moves.
/// </summary>
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
[AddComponentMenu("LumaRig/Truss Console")]
public class LumaTrussDesk : UdonSharpBehaviour
{
    public const int Most = 8, PresetSlots = 5;
    private const int Stands = 0, Waves = 1, Loops = 2;
    private const int StoppedShape = -2, NoShape = -1, WaveShape = 2, AutoShape = 6;
    private const float Normal = 0.938f; // meters per second with the speed fader in the middle

    [Header("Who may use it")]
    [Tooltip("Only the instance owner and the names below.")] public bool restricted = false;
    [Tooltip("VRChat display names.")] public string[] operators = new string[0];

    [Tooltip("One truss of every group: the others of the group follow it. Filled in by Tools > LumaRig > Setup.")] public LumaMover[] trusses = new LumaMover[0];
    [HideInInspector] public LumaMover[] all; // every truss it moves
    [HideInInspector] public int[] groups;    // the group each of them belongs to, 0 to 7
    [HideInInspector] public int[] rows;      // which row each of them hangs in, 0 = the nearest. Trusses behind each other are drawn apart
    [HideInInspector] public Text statusText;
    [HideInInspector] public Text detailText;

    [UdonSynced] private int[] mode = new int[Most];
    [UdonSynced] private Vector3[] goal = new Vector3[Most];  // height 0-1, lean to the audience, tilt to the side. Used while it stands
    // where it was, how fast and how strongly accelerating when it set off
    [UdonSynced] private Vector3[] origin = new Vector3[Most];
    [UdonSynced] private Vector3[] fromSpeed = new Vector3[Most];
    [UdonSynced] private Vector3[] fromPull = new Vector3[Most];
    [UdonSynced] private int[] began = new int[Most];          // server time in milliseconds
    [UdonSynced] private float[] lasts = new float[Most];      // seconds until it arrives
    [UdonSynced] private float[] fades = new float[Most];      // seconds in which the movement it had before comes to rest
    [UdonSynced] private float speed = 0.5f;                   // fader
    [UdonSynced] private int shape = NoShape;                  // the key that is lit

    private int count, clock;
    private float hourOffset;
    private float[] started = new float[Most]; // began, on the clock of this player. Whole milliseconds would make the movement tremble
    private float nextClock, nextSend;
    private bool ready, received, clocked;
    private int selected = -1; // which truss the faders move, -1 all. Every operator has their own
    private bool[] busy = new bool[Most];
    private bool[] placed = new bool[Most];
    private Vector3[] pose = new Vector3[Most];
    // set by Look()
    private Vector3[] at = new Vector3[Most];
    private Vector3[] going = new Vector3[Most];
    private Vector3[] pull = new Vector3[Most];
    private int held = -1; // fader in the hand of this player
    private float heldValue;

    private Vector4[] screen = new Vector4[Most * 3]; // 0-7 where a group is, 8-15 where it goes
    public const int Drawn = 32; // trusses on the screen. More than that still move
    private Vector4[] parts = new Vector4[Drawn], kinds = new Vector4[Drawn], views = new Vector4[Drawn]; // lists of their own: Unity never lets a shader list grow, not even after an older LumaRig in another world
    private float floorY, scaleY;
    private float[] signs; // -1 tilts against the first truss of its group
    private int drawn;
    private int idTruss, idPart, idKind, idView, idParts, idDesk, idFader, idPreset, idPress;

    private string[] presets = new string[PresetSlots]; // this player's own
    private int activePreset = -1;
    private bool saving, restored;
    private float savingUntil, noteUntil;
    private string note = "";

    void Start() { Setup(); Texts(); }

    private void Setup()
    {
        if (ready) return;
        ready = true;
        idTruss = VRCShader.PropertyToID("_UdonLRTruss");
        idPart = VRCShader.PropertyToID("_UdonLRTrussPart");
        idKind = VRCShader.PropertyToID("_UdonLRTrussKind");
        idView = VRCShader.PropertyToID("_UdonLRTrussSpot");
        idParts = VRCShader.PropertyToID("_UdonLRTrussParts");
        idDesk = VRCShader.PropertyToID("_UdonLRTrussDesk");
        idFader = VRCShader.PropertyToID("_UdonLRTrussFader");
        idPreset = VRCShader.PropertyToID("_UdonLRTrussPreset");
        idPress = VRCShader.PropertyToID("_UdonLRPress");
        count = Mathf.Min(trusses.Length, Most);
        if (all == null || all.Length == 0 || groups == null || groups.Length != all.Length)
        {
            // a console from before there were groups
            all = trusses; groups = new int[all.Length];
            for (int i = 0; i < groups.Length; i++) groups[i] = i;
        }
        signs = new float[all.Length];
        for (int i = 0; i < all.Length; i++)
        {
            signs[i] = 1;
            if (all[i] == null || groups[i] >= count || trusses[groups[i]] == null) continue;
            if (all[i].mirror != trusses[groups[i]].mirror) signs[i] = -1;
            all[i].Take();
        }
        Clock();
        bool loops = count > 0;
        for (int i = 0; i < count; i++)
        {
            busy[i] = true;
            if (trusses[i] == null) continue; // a number nobody uses
            int show = (int)trusses[i].show;
            if (show != Loops) loops = false;
            if (received) continue;
            mode[i] = show;
            goal[i] = trusses[i].RestPose();
        }
        if (!received && loops) shape = AutoShape;
        Plan();
    }

    void OnDisable() { VRCShader.SetGlobalVector(VRCShader.PropertyToID("_UdonLRTrussDesk"), Vector4.zero); }
    void OnEnable() { if (ready) Show(); }

    public override void OnDeserialization()
    {
        bool first = !received;
        received = true;
        Setup();
        for (int i = 0; i < count; i++) { busy[i] = true; Started(i); if (first) placed[i] = false; }
        activePreset = -1;
        Texts();
    }

    // ---------- time ----------
    private void Clock()
    {
        nextClock = Time.time + 10;
        int fresh = Networking.GetServerTimeInMilliseconds() - LocalTime();
        // small differences are network noise: correcting them would make every truss twitch
        if (Mathf.Abs(fresh - clock) <= 150 && clocked) return;
        clocked = true;
        clock = fresh;
        int ms = Now() % 3600000;
        if (ms < 0) ms += 3600000;
        hourOffset = ms / 1000f - Time.timeSinceLevelLoad;
        for (int i = 0; i < Most; i++) Started(i);
    }
    private void Started(int i) { started[i] = Time.timeSinceLevelLoad - (Now() - began[i]) / 1000f; }
    private int LocalTime() { return Mathf.FloorToInt(Time.timeSinceLevelLoad * 1000f); }
    private int Now() { return LocalTime() + clock; }
    private float Hour()
    {
        float t = Time.timeSinceLevelLoad + hourOffset;
        if (t >= 3600) t -= Mathf.Floor(t / 3600) * 3600;
        return t;
    }

    private float MetresPerSecond() { return 0.5f * Mathf.Pow(3.52f, speed); }
    private float Way(int i) { return Mathf.Max(0.05f, trusses[i].down + trusses[i].up); }

    // ---------- movement ----------
    private Vector3 Target(int i, float hour)
    {
        if (mode[i] == Waves) return trusses[i].WavePose(hour * MetresPerSecond() / Normal);
        if (mode[i] == Loops) return trusses[i].LoopPose(hour * MetresPerSecond() / Normal);
        return goal[i];
    }

    void Update()
    {
        if (Time.time >= nextClock) Clock();
        if (saving && Time.time > savingUntil) { saving = false; Show(); Texts(); }
        if (noteUntil > 0 && Time.time > noteUntil) { noteUntil = 0; note = ""; Texts(); }
        bool any = false;
        float hour = Hour(), time = Time.timeSinceLevelLoad;
        for (int i = 0; i < count; i++)
        {
            if (!busy[i] || trusses[i] == null) continue;
            any = true;
            float since = time - started[i]; bool there = since >= lasts[i];
            Vector3 p = Target(i, hour);
            if (!there) p = Vector3.LerpUnclamped(Coast(i, since), p, Soft(Mathf.Clamp01(since / lasts[i])));
            p.x = Mathf.Clamp01(p.x); // never below or above what the world creator allows
            if (placed[i])
            {
                // a correction of the clock must never throw a truss: it has a top speed
                float most = 3.5f / Way(i) * Time.deltaTime, turn = 2 * Time.deltaTime;
                p = new Vector3(Mathf.MoveTowards(pose[i].x, p.x, most), Mathf.MoveTowards(pose[i].y, p.y, turn), Mathf.MoveTowards(pose[i].z, p.z, turn));
            }
            if (there && mode[i] == Stands && p == pose[i] && placed[i]) busy[i] = false;
            pose[i] = p; placed[i] = true;
            for (int k = 0; k < all.Length; k++) if (groups[k] == i && all[k] != null) all[k].Place(new Vector3(p.x, p.y, p.z * signs[k]));
        }
        if (any) Show();
    }

    // A truss that gets a new goal first rolls out of the movement it was in, and is blended over to the new one meanwhile.
    // Both stay between its lowest and highest point, so the blend does too.
    private Vector3 Coast(int i, float since)
    {
        float all = Mathf.Max(fades[i], 0.01f), k = Mathf.Clamp01(since / all);
        Vector3 b = fromSpeed[i] * all, c = fromPull[i] * (all * all * 0.5f);
        return origin[i] + k * (b + k * (c + k * ((b * -2 - c * 3) + k * ((b * 2 + c * 3) + k * (b * -0.6f - c)))));
    }
    private float Soft(float k) { return k * k * k * (10 + k * (k * 6 - 15)); }

    // Notes where every truss is and how it moves right now, before something changes.
    private void Look()
    {
        float hour = Hour(), time = Time.timeSinceLevelLoad; const float h = 0.2f;
        for (int i = 0; i < count; i++)
        {
            at[i] = pose[i]; going[i] = Vector3.zero; pull[i] = Vector3.zero;
            if (trusses[i] == null || !busy[i]) continue;
            at[i] = Target(i, hour);
            if (mode[i] != Stands)
            {
                Vector3 before = Target(i, hour - h), after = Target(i, hour + h);
                going[i] = (after - before) / (2 * h); pull[i] = (after + before - at[i] * 2) / (h * h);
            }
            float all = lasts[i], since = Mathf.Max(0, time - started[i]);
            if (since >= all || all < 0.01f) continue;
            // the old movement
            Vector3 old = Coast(i, since), oldSpeed = Vector3.zero, oldPull = Vector3.zero;
            float f = Mathf.Max(fades[i], 0.01f), k = since / f;
            if (k < 1)
            {
                Vector3 b = fromSpeed[i] * f, c = fromPull[i] * (f * f * 0.5f), d = b * -2 - c * 3, e = b * 2 + c * 3, g = b * -0.6f - c;
                oldSpeed = (b + k * (c * 2 + k * (d * 3 + k * (e * 4 + k * 5 * g)))) / f;
                oldPull = (c * 2 + k * (d * 6 + k * (e * 12 + k * 20 * g))) / (f * f);
            }
            k = since / all; float l = 1 - k, s0 = Soft(k), s1 = 30 * k * k * l * l / all, s2 = 60 * k * l * (1 - 2 * k) / (all * all);
            Vector3 way = at[i] - old, waySpeed = going[i] - oldSpeed, wayPull = pull[i] - oldPull;
            at[i] = old + way * s0;
            going[i] = oldSpeed + way * s1 + waySpeed * s0;
            pull[i] = oldPull + way * s2 + waySpeed * (2 * s1) + wayPull * s0;
        }
    }

    /// Seconds a truss needs to its new goal without hurry.
    private float Needs(int i)
    {
        Vector3 d = Target(i, Hour()) - at[i];
        float rate = MetresPerSecond(), metres = Mathf.Abs(d.x) * Way(i), degrees = Mathf.Max(Mathf.Abs(d.y), Mathf.Abs(d.z)) * trusses[i].lean;
        float least = 3;
        if (mode[i] != Stands) least = 6; // the goal moves as well
        return Mathf.Clamp(Mathf.Max(least * Normal / rate, Mathf.Max(metres / rate, degrees / (rate * 7.5f)) * 1.875f), 1.5f, 90);
    }

    // Sends a truss on its way. Look() comes first, then the new goal, then this.
    private void Go(int i, float seconds)
    {
        origin[i] = at[i]; fromSpeed[i] = going[i]; fromPull[i] = pull[i];
        began[i] = Now(); started[i] = Time.timeSinceLevelLoad;
        fades[i] = Rest(i); lasts[i] = Mathf.Max(seconds, fades[i]);
        busy[i] = true;
    }

    // Seconds it takes to come to rest before the end of its way. It rolls 0.4 times its speed times this.
    private float Rest(int i)
    {
        float v = going[i].x, room = at[i].x;
        if (v > 0) room = 1 - room;
        if (Mathf.Abs(v) < 0.001f) return 2.5f;
        return Mathf.Clamp(room / (0.4f * Mathf.Abs(v)), 0.4f, 2.5f);
    }

    // All of them set off and arrive together, whoever has the longest way.
    private void GoAll()
    {
        float seconds = 0;
        for (int i = 0; i < count; i++) if (trusses[i] != null) seconds = Mathf.Max(seconds, Needs(i));
        for (int i = 0; i < count; i++) if (trusses[i] != null) Go(i, seconds);
    }

    private void Send()
    {
        activePreset = -1; // whatever was changed, it is no longer what was saved
        received = true;
        Networking.SetOwner(Networking.LocalPlayer, gameObject);
        RequestSerialization();
        Show(); Texts();
    }

    public bool MayOperate()
    {
        if (!restricted) return true;
        VRCPlayerApi me = Networking.LocalPlayer;
        if (!Utilities.IsValid(me)) return false;
        if (me.isInstanceOwner) return true;
        for (int i = 0; i < operators.Length; i++) if (operators[i] == me.displayName) return true;
        return false;
    }

    // ---------- keys ----------
    /// <summary>Every key ends up here. Also callable from your own Udon scripts: Shape (0 high, 1 V, 2 wave, 3 roof, 4 stairs, 5 low, 6 auto), Truss (-1 all, 0-7), TrussStop, TrussSave, TrussPreset (0-4).</summary>
    public void Press(string action, float value)
    {
        Setup();
        if (!MayOperate()) return;
        int v = Mathf.RoundToInt(value);
        if (action == "Truss") { selected = v; Show(); Texts(); }
        else if (action == "Shape") SetShape(v);
        else if (action == "TrussStop") Stop();
        else if (action == "TrussSave") { saving = !saving; savingUntil = Time.time + 8; Show(); Texts(); }
        else if (action == "TrussPreset") { if (saving) SavePreset(v); else LoadPreset(v); }
    }

    public void SetShape(int which)
    {
        Setup();
        Look();
        for (int i = 0; i < count; i++)
        {
            if (trusses[i] == null) continue;
            if (which == AutoShape) mode[i] = Loops;
            else if (which == WaveShape) mode[i] = Waves;
            else { mode[i] = Stands; goal[i] = trusses[i].ShapePose(which, 0); }
        }
        GoAll();
        shape = which;
        Send();
    }

    /// <summary>Everything slows down and stays where it is.</summary>
    public void Stop()
    {
        Setup();
        Look();
        for (int i = 0; i < count; i++)
        {
            if (trusses[i] == null) continue;
            mode[i] = Stands;
            Vector3 rest = at[i] + going[i] * (0.4f * Rest(i));
            rest.x = Mathf.Clamp01(rest.x);
            goal[i] = rest;
            Go(i, 0);
        }
        shape = StoppedShape;
        Send();
    }

    public void Flash(int key)
    {
        Setup();
        VRCShader.SetGlobalVector(idPress, new Vector4(key, Time.timeSinceLevelLoad, 0, 0));
    }

    // ---------- faders: 30 height, 31 lean, 32 tilt, 33 speed ----------
    public float GetFader(int index)
    {
        Setup();
        if (index == held) return heldValue;
        if (index == 33) return speed;
        Vector3 sum = Vector3.zero; int n = 0;
        for (int i = 0; i < count; i++)
        {
            if (trusses[i] == null || (selected >= 0 && selected != i)) continue;
            if (mode[i] == Stands) sum += goal[i]; else sum += pose[i]; // where it goes, or where it is while it moves by itself
            n++;
        }
        if (n == 0) return 0.5f;
        sum = sum / (float)n;
        if (index == 30) return Mathf.Clamp01(sum.x);
        if (index == 31) return Mathf.Clamp01(sum.y * 0.5f + 0.5f);
        return Mathf.Clamp01(sum.z * 0.5f + 0.5f);
    }

    public void SetFader(int index, float value, bool released)
    {
        Setup();
        if (!MayOperate()) { held = -1; return; }
        held = index; heldValue = value;
        if (!released && (index == 33 || Time.time < nextSend)) { Show(); return; }
        nextSend = Time.time + 0.25f;
        if (released) held = -1;
        Look();
        if (index == 33)
        {
            speed = value;
            // what stands still or is on its way keeps its plan, the new speed counts from the next move on
            for (int i = 0; i < count; i++) if (trusses[i] != null && mode[i] != Stands) Go(i, Needs(i));
        }
        else
        {
            for (int i = 0; i < count; i++)
            {
                if (trusses[i] == null || (selected >= 0 && selected != i)) continue;
                Vector3 to = goal[i];
                if (mode[i] != Stands) to = at[i];
                float side = value * 2 - 1;
                if (Mathf.Abs(side) < 0.06f) side = 0; // the middle is easy to hit
                if (index == 30) to.x = value; else if (index == 31) to.y = side; else to.z = side;
                to.x = Mathf.Clamp01(to.x);
                mode[i] = Stands; goal[i] = to;
                Go(i, Needs(i));
            }
            shape = NoShape;
        }
        Send();
    }

    // ---------- presets ----------
    /// <summary>Keeps the place of every truss under a number, 0 to 4. VRChat remembers it for this player's next visit.</summary>
    public void SavePreset(int slot)
    {
        Setup();
        if (slot < 0 || slot >= PresetSlots) return;
        string text = "1;" + Whole(speed) + ";" + shape + ";" + count;
        for (int i = 0; i < count; i++) text += ";" + mode[i] + ";" + Whole(goal[i].x) + ";" + Whole(goal[i].y) + ";" + Whole(goal[i].z);
        presets[slot] = text;
        if (restored) PlayerData.SetString("LumaRig.Truss" + slot, text);
        saving = false; activePreset = slot;
        Say("SAVED AS " + (slot + 1));
    }

    /// <summary>Moves every truss to where it was saved, for everyone.</summary>
    public void LoadPreset(int slot)
    {
        Setup();
        if (!MayOperate() || slot < 0 || slot >= PresetSlots) return;
        string text = presets[slot];
        if (text == null || text.Length == 0) { Say((slot + 1) + " IS EMPTY"); return; }
        string[] part = text.Split(';');
        if (part.Length < 4 || part[0] != "1" || part.Length < 4 + Part(part, 3) * 4) { Say((slot + 1) + " CANNOT BE READ"); return; }
        int known = Mathf.Min(count, Part(part, 3)); // the world may have changed since
        Look();
        speed = Mathf.Clamp01(Part(part, 1) / 1000f);
        for (int i = 0; i < known; i++)
        {
            int n = 4 + i * 4;
            mode[i] = Mathf.Clamp(Part(part, n), 0, 2);
            goal[i] = new Vector3(Mathf.Clamp01(Part(part, n + 1) / 1000f), Mathf.Clamp(Part(part, n + 2) / 1000f, -1, 1), Mathf.Clamp(Part(part, n + 3) / 1000f, -1, 1));
        }
        GoAll();
        shape = Mathf.Clamp(Part(part, 2), StoppedShape, AutoShape);
        Send();
        activePreset = slot;
        Show(); Texts();
    }

    private int Whole(float value) { return Mathf.RoundToInt(value * 1000); }
    private int Part(string[] part, int index)
    {
        int value = 0;
        if (!int.TryParse(part[index], out value)) return 0;
        return value;
    }
    private void Say(string text) { note = text; noteUntil = Time.time + 3; Show(); Texts(); }

    public override void OnPlayerRestored(VRCPlayerApi player)
    {
        if (!Utilities.IsValid(player) || !player.isLocal) return;
        Setup();
        restored = true;
        string text = "";
        for (int i = 0; i < PresetSlots; i++)
        {
            if (presets[i] != null && presets[i].Length > 0) PlayerData.SetString("LumaRig.Truss" + i, presets[i]); // saved before VRChat was ready
            else if (PlayerData.TryGetString(player, "LumaRig.Truss" + i, out text)) presets[i] = text;
        }
        Show();
    }

    // ---------- what the console shows ----------
    // Fits all trusses on the screen, seen from the console. Sizes are in half heights of the screen.
    private void Plan()
    {
        Vector3 right = transform.right;
        float left = 1e6f, far = -1e6f, low = 1e6f, high = -1e6f, ring = 0;
        drawn = Mathf.Min(all.Length, Drawn);
        int lines = 1;
        bool split = rows != null && rows.Length == all.Length;
        for (int i = 0; i < drawn; i++)
        {
            if (all[i] == null) continue;
            Vector3 home = all[i].Home(); float x = Vector3.Dot(home, right), half = all[i].half;
            left = Mathf.Min(left, x - half); far = Mathf.Max(far, x + half);
            low = Mathf.Min(low, home.y - all[i].down); high = Mathf.Max(high, home.y + all[i].up);
            if (all[i].round) ring = Mathf.Max(ring, half * 0.3f);
            if (split) lines = Mathf.Max(lines, rows[i] + 1);
        }
        if (left > far) return;
        // one row fills the screen. More rows get a view each, the nearest at the bottom left
        int across = 1, up = 1;
        while (across * up < lines) { if (across <= up) across++; else up++; }
        floorY = low - 3.4f;
        float top = high + 1.2f, wide = 2.9f / across, tall = 1.6f / up, spare = 0.15f;
        // room for the numbers above the highest place, whatever the scale
        if (lines > 1) { spare = 0.19f; top = high + ring; if (up > 1) floorY = low - 1.4f; }
        scaleY = Mathf.Min((tall - spare) / Mathf.Max(top - floorY, 1), wide * (lines > 1 ? 0.9f : 1) / Mathf.Max(far - left, 1));
        for (int i = 0; i < drawn; i++)
        {
            views[i] = Vector4.zero; parts[i] = Vector4.zero; kinds[i] = new Vector4(-1, 0, 1, 99);
            if (all[i] == null) continue;
            Vector3 home = all[i].Home(); float round = 0;
            if (all[i].round) round = 1;
            int line = 0; if (lines > 1) line = rows[i];
            parts[i] = new Vector4((Vector3.Dot(home, right) - (left + far) / 2) * scaleY, all[i].half * scaleY, (home.y - all[i].down - floorY) * scaleY, (home.y + all[i].up - floorY) * scaleY);
            if (lines > 1) views[i] = new Vector4(((line % across) - (across - 1) * 0.5f) * wide, (line / across) * (tall + 0.04f), wide * 0.48f, tall);
            // a group carries its number once in every view, above its middle
            float sum = 0; int n = 0; bool first = true;
            for (int k = 0; k < drawn; k++)
            {
                if (all[k] == null || groups[k] != groups[i] || (lines > 1 && rows[k] != line)) continue;
                if (k < i) first = false;
                sum += Vector3.Dot(all[k].Home() - home, right); n++;
            }
            float label = 99; if (first) label = sum / n * scaleY;
            kinds[i] = new Vector4(groups[i], all[i].group + round * 100, signs[i], label);
        }
    }

    private void Show()
    {
        if (!ready) return;
        float moves = 0;
        for (int i = 0; i < count; i++)
        {
            if (trusses[i] == null) continue;
            float turn = trusses[i].lean * Mathf.Deg2Rad;
            Vector3 p = pose[i], g = goal[i];
            if (mode[i] != Stands) g = p;
            else if (busy[i]) moves = 1;
            screen[i] = new Vector4(0, p.x, p.y * turn, p.z * turn);
            screen[Most + i] = new Vector4(g.x, g.y * turn, g.z * turn, (g - p).magnitude);
        }
        VRCShader.SetGlobalVectorArray(idTruss, screen);
        VRCShader.SetGlobalVectorArray(idPart, parts); VRCShader.SetGlobalVectorArray(idKind, kinds); VRCShader.SetGlobalVectorArray(idView, views);
        VRCShader.SetGlobalFloat(idParts, drawn);
        VRCShader.SetGlobalVector(idDesk, new Vector4(count, selected, shape, moves));
        VRCShader.SetGlobalVector(idFader, new Vector4(GetFader(30), GetFader(31), GetFader(32), GetFader(33)));
        int filled = 0, bit = 1;
        for (int i = 0; i < PresetSlots; i++)
        {
            if (presets[i] != null && presets[i].Length > 0) filled += bit;
            bit *= 2;
        }
        VRCShader.SetGlobalVector(idPreset, new Vector4(filled, activePreset + 1, saving ? 1 : 0, 0));
    }

    private void Texts()
    {
        if (statusText != null)
        {
            string text = "";
            if (saving) text = "SAVE TO WHICH NUMBER?";
            else if (note.Length > 0) text = note;
            else if (activePreset >= 0) text = "PRESET " + (activePreset + 1);
            else if (shape == StoppedShape) text = "STOPPED";
            else if (shape == 0) text = "HIGH";
            else if (shape == 1) text = "V";
            else if (shape == 2) text = "WAVE";
            else if (shape == 3) text = "ROOF";
            else if (shape == 4) text = "STAIRS";
            else if (shape == 5) text = "LOW";
            else if (shape == 6) text = "AUTO";
            statusText.text = text;
        }
        if (detailText != null) detailText.text = "Faders move: " + (selected < 0 ? "all groups" : "group " + (selected + 1));
    }
}
