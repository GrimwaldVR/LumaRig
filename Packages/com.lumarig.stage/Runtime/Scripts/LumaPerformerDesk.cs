using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.Persistence;
using VRC.SDKBase;

/// <summary>
/// The performer console, for backstage or the green room. Performers choose how the follow spots treat them, soften the lights
/// that shine into their own eyes, and send short signals to whoever works the lighting desk. Use one per world.
/// </summary>
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
[AddComponentMenu("LumaRig/Performer Console")]
public class LumaPerformerDesk : UdonSharpBehaviour
{
    [Tooltip("The lighting desk of this world. Filled in by Tools > LumaRig > Setup.")] public LumaConsole console;
    [Tooltip("On: only operators of the lighting desk and the names under Performers on it can use the spot keys and signals. The keys for yourself stay open to everyone.")] public bool restricted = false;
    [Tooltip("Signals to the lighting desk, up to four. Press Update models in Setup after changing them.")] public string[] signals = new string[] { "READY", "WAIT", "5 MINUTES", "HELP" };
    [Tooltip("Minutes that count down after a signal, 0 = none. The others show how long ago they were sent.")] public float[] signalMinutes = new float[] { 0, 0, 5, 0 };
    [Tooltip("Color of every signal, on its key and on the desk.")] public Color[] signalColors = new Color[] { new Color(0.2f, 1, 0.45f), new Color(1, 0.55f, 0.12f), new Color(0.15f, 0.7f, 1), new Color(1, 0.08f, 0.06f) };
    [HideInInspector] public Text clockText, youText, stageText, lightText, signalText;

    [UdonSynced] private int[] noSpot = new int[16]; // ids of players no light should follow. 0 = free place
    // signals, one for each of up to four performers. Times are server time in milliseconds
    private const int Slots = 4, None = 0, New = 1, Counting = 2, Noticed = 3, Over = 4;
    [UdonSynced] private int[] callWho = new int[Slots]; // player id, 0 = free
    [UdonSynced] private int[] callWhat = new int[Slots];
    [UdonSynced] private int[] callAt = new int[Slots];
    [UdonSynced] private bool[] callSeen = new bool[Slots];
    [UdonSynced] private int[] callSeenAt = new int[Slots];

    private bool ready, restored;
    private float soft = 1, nextShow;
    private string call = "";
    private int idState, idColor, idPress, idCall;

    void Start() { Setup(); Show(); }
    void OnDisable() { if (!ready) return; VRCShader.SetGlobalVector(idColor, Vector4.zero); VRCShader.SetGlobalVector(idCall, Vector4.zero); }
    public override void OnDeserialization() { Setup(); Show(); }

    private void Setup()
    {
        if (ready) return;
        ready = true;
        idState = VRCShader.PropertyToID("_UdonLRBackstage");
        idColor = VRCShader.PropertyToID("_UdonLRBackstageColor");
        idPress = VRCShader.PropertyToID("_UdonLRPress");
        idCall = VRCShader.PropertyToID("_UdonLRCall");
        if (console != null) soft = console.softenOnStage;
    }

    void Update()
    {
        if (Time.time < nextShow) return;
        nextShow = Time.time + 0.25f;
        Show();
    }

    // ---------- who wants no light ----------
    /// <summary>True for players who asked the follower lights to leave them alone.</summary>
    public bool NoSpot(int playerId)
    {
        for (int i = 0; i < noSpot.Length; i++) if (noSpot[i] == playerId) return true;
        return false;
    }

    private void SetNoSpot(int playerId, bool on)
    {
        int free = -1;
        for (int i = 0; i < noSpot.Length; i++)
        {
            if (noSpot[i] == playerId || noSpot[i] > 0 && !Utilities.IsValid(VRCPlayerApi.GetPlayerById(noSpot[i]))) noSpot[i] = 0; // people who left make room
            if (noSpot[i] == 0 && free < 0) free = i;
        }
        if (on && free >= 0) noSpot[free] = playerId;
    }

    public bool MayUse()
    {
        if (!restricted || console == null || console.MayOperate()) return true;
        VRCPlayerApi me = Networking.LocalPlayer;
        if (!Utilities.IsValid(me)) return false;
        for (int i = 0; i < console.performers.Length; i++) if (console.performers[i] == me.displayName) return true;
        return false;
    }

    private void Send()
    {
        Networking.SetOwner(Networking.LocalPlayer, gameObject);
        RequestSerialization();
    }

    // ---------- keys ----------
    /// <summary>MySpot (0 follow me, 1 only me, 2 leave me alone), SpotColor (palette entry, -1 own), Signal (0-3), ReduceStrobe.</summary>
    public void Press(string action, float value)
    {
        Setup();
        VRCPlayerApi me = Networking.LocalPlayer;
        if (console == null || !Utilities.IsValid(me)) return;
        int v = Mathf.RoundToInt(value);
        if (action == "ReduceStrobe") { console.Press(action, 0); return; }
        if (!MayUse()) return;
        if (action == "MySpot")
        {
            SetNoSpot(me.playerId, v == 2);
            Send();
            console.Solo(v == 1);
        }
        else if (action == "SpotColor") console.SetSpotColor(v);
        else if (action == "Signal")
        {
            int at = MySlot(me.playerId), state = None;
            if (at >= 0) state = State(at);
            if (state != None && state != Noticed && state != Over && callWhat[at] == v) callWho[at] = 0; // a second press takes it back
            else
            {
                if (at < 0) at = FreeSlot();
                callWho[at] = me.playerId; callWhat[at] = v; callAt[at] = Networking.GetServerTimeInMilliseconds(); callSeen[at] = false;
            }
            Send();
        }
        Show();
    }

    public void Flash(int key)
    {
        Setup();
        VRCShader.SetGlobalVector(idPress, new Vector4(key, Time.timeSinceLevelLoad, 0, 0));
    }

    // ---------- faders: 40 how much glare is softened, for this player; 41 brightness of the follow spots ----------
    public float GetFader(int index)
    {
        Setup();
        if (index == 40) return soft;
        if (console == null) return 1;
        return console.SpotLevel();
    }

    public void SetFader(int index, float value, bool released)
    {
        Setup();
        if (console == null) return;
        if (index == 40)
        {
            soft = value; console.softenOnStage = value;
            if (released && restored) PlayerData.SetFloat("LumaRig.StageSoft", value);
        }
        else if (MayUse()) console.SetSpotLevel(value, released);
        Show();
    }

    public override void OnPlayerRestored(VRCPlayerApi player)
    {
        if (!Utilities.IsValid(player) || !player.isLocal) return;
        Setup();
        restored = true;
        float value = 0;
        if (console != null && PlayerData.TryGetFloat(player, "LumaRig.StageSoft", out value)) { soft = Mathf.Clamp01(value); console.softenOnStage = soft; }
        Show();
    }

    // ---------- what everyone sees ----------
    private float Since(int time) { return (Networking.GetServerTimeInMilliseconds() - time) / 1000f; }
    private float Minutes(int what) { if (what < 0 || what >= signalMinutes.Length) return 0; return signalMinutes[what]; }

    private int MySlot(int playerId)
    {
        for (int i = 0; i < Slots; i++) if (callWho[i] == playerId) return i;
        return -1;
    }

    private int FreeSlot()
    {
        int oldest = 0;
        for (int i = 0; i < Slots; i++)
        {
            if (State(i) == None) return i;
            if (callAt[i] - callAt[oldest] < 0) oldest = i;
        }
        return oldest;
    }

    // New: flashes on the desk until somebody there presses it. Counting: noticed, still counting down.
    // Noticed: only the performer is told, for a few seconds. Over: the time is up, flashes for a while.
    private int State(int i)
    {
        if (callWho[i] <= 0 || callWhat[i] < 0 || callWhat[i] >= signals.Length) return None;
        if (!Utilities.IsValid(VRCPlayerApi.GetPlayerById(callWho[i]))) return None; // has left
        float left = Minutes(callWhat[i]) * 60;
        if (left > 0)
        {
            left -= Since(callAt[i]);
            if (left < -20) return None;
            if (left <= 0) return Over;
            return callSeen[i] ? Counting : New;
        }
        if (!callSeen[i]) return New;
        return Since(callSeenAt[i]) < 8 ? Noticed : None;
    }

    private string Clock(float seconds)
    {
        int s = Mathf.Max(Mathf.FloorToInt(seconds), 0), rest = s % 60;
        return s / 60 + (rest < 10 ? ":0" : ":") + rest;
    }

    // What a signal says right now, without the name.
    private string Says(int i, int state)
    {
        string text = signals[callWhat[i]]; float minutes = Minutes(callWhat[i]);
        if (state == Over) return text + " - TIME IS UP";
        if (minutes > 0) return text + " - " + Clock(minutes * 60 - Since(callAt[i]) + 0.99f) + " left";
        return text + " (" + Clock(Since(callAt[i])) + " ago)";
    }

    /// <summary>The operator has pressed the call sign: it stops flashing, and the performer is told.</summary>
    public void Seen()
    {
        Setup();
        bool any = false;
        for (int i = 0; i < Slots; i++)
        {
            int state = State(i);
            if (state == New) { callSeen[i] = true; callSeenAt[i] = Networking.GetServerTimeInMilliseconds(); any = true; }
            else if (state == Over) { callWho[i] = 0; any = true; }
        }
        if (any) Send();
        nextShow = 0; // Update shows it. The desk is still busy with the key right now
    }

    private void Show()
    {
        if (!ready || console == null) return;
        VRCPlayerApi me = Networking.LocalPlayer;
        int mode = 0, id = -1;
        if (Utilities.IsValid(me)) id = me.playerId;
        if (NoSpot(id)) mode = 2;
        else if (id >= 0 && console.SoloPlayer() == id) mode = 1;

        string text = "", mine = ""; int lit = 0, sign = 0; Color tone = Color.black; int newest = 0;
        for (int i = 0; i < Slots; i++)
        {
            int state = State(i);
            if (state == None) continue;
            bool own = callWho[i] == id;
            if (own)
            {
                if (state == Noticed) mine = "The lighting desk has seen: " + signals[callWhat[i]];
                else { mine = Says(i, state); if (state == Counting) mine += ", the desk knows"; else if (state == New) mine = "Sent: " + mine; lit = callWhat[i] + 1; }
            }
            if (state == Noticed) continue;
            VRCPlayerApi who = VRCPlayerApi.GetPlayerById(callWho[i]);
            if (text.Length > 0) text += "   |   ";
            text += who.displayName.ToUpper() + ": " + Says(i, state);
            // the sign takes the color of the newest one, and those that flash go first
            int urgent = state == Counting ? 1 : 2;
            if (urgent > sign || urgent == sign && callAt[i] - newest > 0)
            {
                sign = urgent; newest = callAt[i];
                tone = callWhat[i] < signalColors.Length ? signalColors[callWhat[i]] : Color.white;
            }
        }
        VRCShader.SetGlobalVector(idState, new Vector4(mode, lit, soft, console.SpotLevel()));
        VRCShader.SetGlobalVector(idColor, new Vector4(console.SpotColor(), 1, 0, 0));
        VRCShader.SetGlobalVector(idCall, new Vector4(tone.r, tone.g, tone.b, sign));
        if (text != call) { call = text; console.SetCall(text); }

        if (clockText != null) { string time = console.LocalTime(); if (clockText.text != time) clockText.text = time; }
        if (youText != null)
        {
            string you = "The spots follow you on stage";
            if (mode == 1) you = "All follower lights are on you";
            else if (mode == 2) you = "No spot follows you";
            else if (!console.followers) you = "Follower lights are off";
            if (youText.text != you) youText.text = you;
        }
        if (stageText != null && console.personText != null && stageText.text != console.personText.text) stageText.text = console.personText.text;
        if (lightText != null)
        {
            int cue = console.ActiveCue(); string now = "Cue: none";
            if (cue >= 0 && cue < console.cueNames.Length) now = "Cue: " + console.cueNames[cue];
            if (console.blackout) now += "   BLACKOUT";
            if (lightText.text != now) lightText.text = now;
        }
        if (signalText != null)
        {
            string sent = "No signal sent";
            if (mine.Length > 0) sent = mine;
            else if (text.Length > 0) sent = text;
            if (signalText.text != sent) signalText.text = sent;
        }
    }
}
