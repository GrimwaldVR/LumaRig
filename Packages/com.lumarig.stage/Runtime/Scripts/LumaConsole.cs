using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.Persistence;
using VRC.SDKBase;
using VRC.Udon.Common;

/// <summary>
/// The lighting desk. Its state is synced, so everyone sees the same show, and late joiners catch up.
/// It only writes a few shader globals, whatever the number of fixtures. Use one per world.
/// </summary>
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
[AddComponentMenu("LumaRig/Console")]
public partial class LumaConsole : UdonSharpBehaviour
{
    [HideInInspector, Tooltip("New desk: a touch screen with pages in place of the rows of keys. Switch it in Tools > LumaRig > Setup.")] public bool touch = false;
    [HideInInspector, Tooltip("Big desk: a fader wing for sixteen groups. Switch it in Tools > LumaRig > Setup.")] public bool large = false;

    [Header("Who may use it")]
    [Tooltip("Only the instance owner and the names below.")] public bool restricted = false;
    [Tooltip("VRChat display names.")] public string[] operators = new string[0];

    [Header("Starting look")]
    [UdonSynced, Range(0, 2)] public float master = 1;
    [UdonSynced, Range(0, 3)] public float haze = 1;
    [UdonSynced, Range(0, 25)] public float strobe = 0;
    [UdonSynced] public bool blackout = false;
    [UdonSynced, Range(0, 60), Tooltip("Seconds between automatic cues. 0 = manual.")] public float autoCueSeconds = 0;

    [Header("Groups 0-15. The small desk shows 0-7, the big desk all of them")]
    [UdonSynced] public float[] groupLevel = new float[] { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 };
    [UdonSynced] public float[] groupSpeed = new float[] { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 };
    [UdonSynced, Tooltip("-1 keeps each fixture's own motion.")] public int[] groupMotion = new int[] { -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1 };
    [UdonSynced, Tooltip("0 keeps each fixture's own effect.")] public int[] groupPixels = new int[16];
    [UdonSynced, Tooltip("Palette entry, -1 to keep each fixture's own color, or 101 for the video screen.")] public int[] groupColor = new int[] { -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1 };

    [UdonSynced, Tooltip("Lasers: 0 = own pattern, 1 fan, 2 tunnel, 3 wave, 4 cross, 5 burst, 6 web, 7 sheet, 8 all in turn.")] public int[] groupLaser = new int[16];
    // The sliders of the touch screen and the colors of second beams, rings and flash panels. Small numbers, because every move is sent to everyone.
    [HideInInspector, UdonSynced] public byte[] groupBand = new byte[0];  // AudioLink band + 1, 0 = own
    [HideInInspector, UdonSynced] public byte[] groupTune = new byte[0];  // eight per group, see TuneA and TuneB in LumaCore.cginc. 0-254, 127 = as the fixture is set
    [HideInInspector, UdonSynced] public byte[] groupAim = new byte[0];   // aim pad, three per group: across, up (0-254, 127 = middle), 1 = one spot
    [HideInInspector] public Vector3 aimMiddle, aimRight = new Vector3(8, 0, 0), aimAhead = new Vector3(0, 0, 8); // the square of the pad in the world
    [HideInInspector, UdonSynced] public short[] partColor = new short[0]; // three per group: second, rings, flash. Same numbers as groupColor
    [HideInInspector, UdonSynced] public byte[] partLevel = new byte[0];  // 0-254, 255 = together with the beams
    [HideInInspector, UdonSynced] public byte[] partRgb = new byte[0];    // picked colors
    [HideInInspector] public GameObject[] pages;
    [UdonSynced, Tooltip("Colors picked on the color sheet. Used by groups whose color is 100.")] public Color[] groupCustom = new Color[16];
    [UdonSynced, Tooltip("Names shown on the desk. Operators can change them in VRChat.")] public string[] groupNames = new string[] { "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "" };
    [UdonSynced, Tooltip("Groups switched off with their On key. The fader keeps its place.")] public bool[] groupOff = new bool[16];

    public Color[] palette = new Color[]
    {
        Color.white, new Color(1f, 0.6f, 0.25f), new Color(1f, 0.05f, 0.05f), new Color(1f, 0.1f, 0.6f),
        new Color(0.45f, 0.1f, 1f), new Color(0.05f, 0.2f, 1f), new Color(0f, 0.9f, 1f), new Color(0.1f, 1f, 0.2f)
    };

    [Header("Cues: even groups take color A, odd groups color B")]
    public string[] cueNames = new string[] { "Warm", "Ocean", "Fire", "Neon", "Drop", "Calm", "Screen" };
    [Tooltip("Palette entry, -1 for each fixture's own color, or 101 for the video screen.")] public int[] cueColorA = new int[] { 1, 5, 2, 3, 0, 4, 101 };
    public int[] cueColorB = new int[] { 0, 6, 1, 6, 0, 5, 101 };
    [Tooltip("-1 keeps each fixture's own motion.")] public int[] cueMotion = new int[] { -1, 3, 5, 4, 6, 1, -1 };
    public float[] cueSpeed = new float[] { 0.5f, 0.7f, 1.4f, 1.2f, 2f, 0.3f, 0.8f };
    public int[] cuePixels = new int[] { 0, 2, 1, 4, 3, 0, 0 };
    public float[] cueStrobe = new float[] { 0, 0, 0, 0, 0, 0, 0 };

    [Header("Follow")]
    [Tooltip("Boxes that mark the stage. Everyone inside is followed. Filled in by Tools > LumaRig > Setup.")] public Transform[] stageAreas = new Transform[0];
    [Tooltip("VRChat display names. When filled, only these people are followed on stage, so guests who jump up are ignored.")] public string[] performers = new string[0];
    [Tooltip("What following lights aim at while no performer is on stage, such as a DJ booth.")] public Transform followTarget;
    [Tooltip("Anyone may press the performer button on stage, also when the desk is restricted.")] public bool openPerformerButton = true;
    [Range(1, 30), Tooltip("How quickly lights catch up with the performer.")] public float followSpeed = 7;
    [Range(0.1f, 5), Tooltip("Seconds the lights take to glide to another person, or back to where they rest when nobody is left to follow.")] public float followGlide = 1.3f;
    [UdonSynced, Tooltip("Follower lights on or off. Off: follow spots go dark, and other lights stop tracking.")] public bool followers = true;
    [HideInInspector] public LumaPerformerDesk performerDesk;
    [HideInInspector] public bool[] spotGroups = new bool[0]; // groups with follow spots, for the performer console
    [HideInInspector] public Text clockText;
    private bool clock12; // this player likes 5:30 PM better than 17:30
    private float nextSecond;
    [HideInInspector] public Text callText; // the call sign above the screens
    private string call = ""; // signal from a performer
    [UdonSynced] private int performerId = -1; // who pressed the performer button: takes all the light

    [Header("This player only (never synced)")]
    [Range(0, 1), Tooltip("Whoever stands in the stage area, or has the performer button, sees lights that shine into their own eyes softened. The audience sees no difference. 0 = off.")] public float softenOnStage = 1;
    [Tooltip("Strobes become soft pulses that keep time with the desk, never three a second.")] public bool reduceStrobe = false;
    public bool lowQuality = false;
    [Tooltip("When set, the two keys above change the settings panel instead.")] public LumaPanel panel;

    [HideInInspector] public InputField[] nameFields;
    [HideInInspector] public Text[] nameTexts;
    [HideInInspector] public Text personText;
    [HideInInspector] public Text statusText;
    [HideInInspector] public Text levelsText;
    // the live stage view, prepared by the editor (see StageMap)
    [HideInInspector] public Transform stageScreen;
    [HideInInspector] public Vector4 stageView;
    [HideInInspector] public float stageFloor, stageSlant;
    [Tooltip("What the stage screen starts with. Off: a plain plan. On: soft beams like the real show. Pressing the screen swaps the two, for that player only.")] public bool stageShow = false;

    /// <summary>How many looks every player can keep.</summary>
    public const int PresetSlots = 5;
    private string[] presets = new string[PresetSlots]; // this player's own, "" = empty. Never synced: recalling one is
    private int activePreset = -1;
    private bool saving, restored;
    private float savingUntil, noteUntil;
    private string note = "";

    private const int Groups = 16;
    private const int Custom = 100, Video = 101, Rainbow = 102, Music = 103, Follow = 9; // color numbers of a picked color, the video screen, a rainbow and AudioLink's theme, motion number of following
    private int selected = -1; // group being edited, -1 = all. Of several picked ones the last. Local to whoever is operating.
    private bool[] picked = new bool[Groups]; // every group being edited, while selected is not -1
    private bool multi; // the MULTI key: Select adds and removes groups
    [UdonSynced] private bool[] wasOff = new bool[16]; // before ALL OFF, so a second press brings the same groups back, whoever presses it
    [UdonSynced] private int lastCue = -1;
    [UdonSynced] private int flash = 0; // held by the FLASH key: 0 nobody, 1 all groups, else two times the sum of the groups' bits
    [UdonSynced] private int flashBy = -1; // the player who holds it
    private bool flashing;
    [UdonSynced] private float strobeKey = 0; // flashes a second while the STROBE key is held
    [UdonSynced] private int strobeBy = -1;
    private bool strobing; private float strobeTime; private HandType strobeHand = HandType.RIGHT;
    private HandType useHand = HandType.RIGHT, flashHand = HandType.RIGHT;
    private float flashTime;
    private bool owed; // a fader moved and the others do not have its last value yet
    private int seenCue = -2; private float seenAuto = -1;
    private int shownFlash; // what the lights were told last
    private Vector4 flashState;
    private int page = 0, part = 0; // open page and edited part. Local, so two people can work on different pages
    private float clockOffset = -100000;
    private float nextCue, nextClock, nextSend;
    private VRCPlayerApi performer;
    private VRCPlayerApi[] everyone;
    private VRCPlayerApi[] onStage = new VRCPlayerApi[8]; // sorted by player id, so every client agrees on the order
    private int onStageCount;
    private float nextLook;
    private bool meOnStage;
    private float glare = -1;
    private Vector4 mainTarget;
    private Vector4[] targets; // w: 0 at rest to 1 on the person
    private int[] aimed; // who each group is on: player id, 0 the follow target, -1 nobody
    private Vector3[] aimFrom, aimAt;
    private float[] aimBlend;
    private bool ready;
    private Vector4[] turns, spots; // what the lights are shown: glides to groupAim
    private bool aiming, aimed0;
    private int idTurn, idSpot, idPad;
    private Vector4[] groupState, groupTint, groupDesk, groupBeams, tuneA, tuneB, partLevels, tintSecond, tintRing, tintFlash;
    private int idPicked, idTuneA, idTuneB, idPart, idSecond, idRing, idFlash, idScreen, idLaser, idMaster, idGroup, idTint, idTarget, idLocal, idClock, idConsole, idDesk, idPress, idTargets, idGlare;

    void Start() { Setup(); Push(); ShowStage(); ShowPage(); }
    void OnEnable() { if (ready) { Push(); ShowStage(); } }
    void OnDisable()
    {
        if (!ready) return;
        VRCShader.SetGlobalVector(idMaster, Vector4.zero);
        VRCShader.SetGlobalVector(VRCShader.PropertyToID("_UdonLRFlash"), Vector4.zero);
        shownFlash = 0; flashState = Vector4.zero;
        VRCShader.SetGlobalFloat(idGlare, 0); glare = -1;
        VRCShader.SetGlobalVector(VRCShader.PropertyToID("_UdonLRMapO"), Vector4.zero);
        VRCShader.SetGlobalVector(VRCShader.PropertyToID("_UdonLRHoloO"), Vector4.zero);
    }

    /// <summary>Tells every light where the stage screen is, so it can draw itself there.</summary>
    private void ShowStage()
    {
        Vector4 o = Vector4.zero;
        if (stageScreen != null && stageView.w > 0)
        {
            Vector3 p = stageScreen.position, x = stageScreen.right * (0.505f * stageScreen.lossyScale.x), y = stageScreen.up * (0.3f * stageScreen.lossyScale.y);
            o = new Vector4(p.x, p.y, p.z, stageShow ? 2 : 1);
            VRCShader.SetGlobalVector(VRCShader.PropertyToID("_UdonLRMapX"), new Vector4(x.x, x.y, x.z, stageView.w));
            VRCShader.SetGlobalVector(VRCShader.PropertyToID("_UdonLRMapY"), new Vector4(y.x, y.y, y.z, stageFloor));
            VRCShader.SetGlobalVector(VRCShader.PropertyToID("_UdonLRMapC"), new Vector4(stageView.x, stageView.y, stageView.z, stageSlant));
        }
        VRCShader.SetGlobalVector(VRCShader.PropertyToID("_UdonLRMapO"), o);
    }

    private void Setup()
    {
        if (ready) return;
        groupState = new Vector4[Groups];
        groupTint = new Vector4[Groups];
        groupDesk = new Vector4[Groups];
        groupBeams = new Vector4[Groups];
        tuneA = new Vector4[Groups]; tuneB = new Vector4[Groups]; partLevels = new Vector4[Groups];
        tintSecond = new Vector4[Groups]; tintRing = new Vector4[Groups]; tintFlash = new Vector4[Groups];
        Grow();
        targets = new Vector4[Groups]; aimed = new int[Groups]; aimFrom = new Vector3[Groups]; aimAt = new Vector3[Groups]; aimBlend = new float[Groups];
        for (int i = 0; i < Groups; i++) aimed[i] = -1;
        // VRChat only lets Udon write globals whose names start with _Udon.
        idMaster = VRCShader.PropertyToID("_UdonLRMaster");
        // The size of a global array stays for the whole session, also in the next world. Versions before 0.8.2 used eight entries,
        // so the arrays of sixteen have names of their own.
        idTargets = VRCShader.PropertyToID("_UdonLRGroupAim");
        idGroup = VRCShader.PropertyToID("_UdonLRGroups");
        idTint = VRCShader.PropertyToID("_UdonLRGroupTint");
        idTarget = VRCShader.PropertyToID("_UdonLRTarget");
        idLocal = VRCShader.PropertyToID("_UdonLRLocal");
        idClock = VRCShader.PropertyToID("_UdonLRClock");
        idConsole = VRCShader.PropertyToID("_UdonLRConsole");
        idDesk = VRCShader.PropertyToID("_UdonLRGroupDesk");
        idPicked = VRCShader.PropertyToID("_UdonLRPicked");
        idTuneA = VRCShader.PropertyToID("_UdonLRGroupTuneA"); idTuneB = VRCShader.PropertyToID("_UdonLRGroupTuneB"); idPart = VRCShader.PropertyToID("_UdonLRGroupPart");
        idSecond = VRCShader.PropertyToID("_UdonLRGroupSecond"); idRing = VRCShader.PropertyToID("_UdonLRGroupRing"); idFlash = VRCShader.PropertyToID("_UdonLRGroupFlash"); idScreen = VRCShader.PropertyToID("_UdonLRScreen");
        idLaser = VRCShader.PropertyToID("_UdonLRGroupLaser");
        idPress = VRCShader.PropertyToID("_UdonLRPress");
        idTurn = VRCShader.PropertyToID("_UdonLRGroupTurn"); idSpot = VRCShader.PropertyToID("_UdonLRGroupSpot"); idPad = VRCShader.PropertyToID("_UdonLRPad");
        turns = new Vector4[Groups]; spots = new Vector4[Groups];
        idGlare = VRCShader.PropertyToID("_UdonLRGlare");
        ready = true;
    }

    public override void OnDeserialization()
    {
        Setup();
        activePreset = -1; owed = false;
        // everyone counts along, so auto cue goes on in time when somebody else takes over the desk
        if (lastCue != seenCue || autoCueSeconds != seenAuto) { seenCue = lastCue; seenAuto = autoCueSeconds; nextCue = Time.time + autoCueSeconds; }
        Push();
    }

    /// <summary>Consoles saved with eight groups get the other eight.</summary>
    public void Grow()
    {
        if (groupLaser == null || groupLaser.Length < Groups) groupLaser = new int[Groups]; // consoles from before 0.8.5
        if (groupTune == null || groupTune.Length < Groups * 8 || partLevel == null || partLevel.Length < Groups * 3) // and from before 0.8.5
        {
            groupBand = new byte[Groups]; groupTune = new byte[Groups * 8];
            partColor = new short[Groups * 3]; partLevel = new byte[Groups * 3]; partRgb = new byte[Groups * 9];
            for (int i = 0; i < Groups; i++) ResetExtras(i);
        }
        if (groupAim == null || groupAim.Length < Groups * 3) // consoles from before 0.8.6
        {
            groupAim = new byte[Groups * 3];
            for (int i = 0; i < Groups; i++) ResetAim(i);
        }
        if (groupBall == null || groupBall.Length < Groups * 3)
        {
            groupBall = new byte[Groups * 3];
            for (int i = 0; i < Groups; i++) ResetBall(i);
        }
        int n = groupLevel.Length;
        if (n >= Groups && groupNames.Length >= Groups) return;
        float[] level = new float[Groups], rate = new float[Groups];
        int[] motion = new int[Groups], pixels = new int[Groups], colour = new int[Groups];
        Color[] custom = new Color[Groups];
        string[] names = new string[Groups];
        bool[] off = new bool[Groups];
        for (int i = 0; i < Groups; i++)
        {
            level[i] = i < n ? groupLevel[i] : 1;
            rate[i] = i < groupSpeed.Length ? groupSpeed[i] : 1;
            motion[i] = i < groupMotion.Length ? groupMotion[i] : -1;
            pixels[i] = i < groupPixels.Length ? groupPixels[i] : 0;
            colour[i] = i < groupColor.Length ? groupColor[i] : -1;
            custom[i] = i < groupCustom.Length ? groupCustom[i] : Color.black;
            names[i] = i < groupNames.Length ? groupNames[i] : "";
            off[i] = i < groupOff.Length && groupOff[i];
        }
        groupLevel = level; groupSpeed = rate; groupMotion = motion; groupPixels = pixels; groupColor = colour; groupCustom = custom; groupNames = names; groupOff = off;
    }

    // Everything on the touch screen that older desks did not have goes back to what the fixtures say.
    private void ResetAim(int group) { groupAim[group * 3] = 127; groupAim[group * 3 + 1] = 127; groupAim[group * 3 + 2] = 0; }

    private void ResetExtras(int group)
    {
        if (groupAim != null && groupAim.Length >= Groups * 3) ResetAim(group);
        groupBand[group] = 0;
        for (int k = 0; k < 8; k++) groupTune[group * 8 + k] = k == 5 || k == 7 ? (byte)0 : (byte)127;
        for (int k = 0; k < 3; k++) { partColor[group * 3 + k] = -1; partLevel[group * 3 + k] = k == 0 ? (byte)127 : (byte)255; }
    }

    private Vector4 Tint(int colour, Color custom)
    {
        if (colour == Custom) return new Vector4(custom.r, custom.g, custom.b, 1);
        if (colour == Video) return new Vector4(1, 1, 1, 2);
        if (colour == Rainbow) return new Vector4(1, 1, 1, 3);
        if (colour == Music) return new Vector4(1, 1, 1, 4);
        if (colour >= 0 && colour < palette.Length) return new Vector4(palette[colour].r, palette[colour].g, palette[colour].b, 1);
        return Vector4.zero;
    }

    private Color PartRgb(int at) { int r = partRgb[at * 3], g = partRgb[at * 3 + 1], b = partRgb[at * 3 + 2]; return new Color(r / 255f, g / 255f, b / 255f, 1); }
    private Vector4 PartTint(int at) { int colour = partColor[at]; return Tint(colour, PartRgb(at)); }
    private float PartLevel(int at) { int raw = partLevel[at]; if (raw > 254) return -1; return raw / 254f; }
    private float Tune(int group, int k) { int raw = groupTune[group * 8 + k]; return raw / 254f; }

    // Tells the lights when FLASH was pressed and let go. They fade by themselves from there.
    private void ShowFlash()
    {
        if (flash == shownFlash) return;
        float now = Mathf.Max(Time.timeSinceLevelLoad, 0.001f);
        if (flash > 0)
        {
            float left = 0; // still glowing from the last flash
            if (flashState.z > 0 && flashState.x == flash) { left = Mathf.Clamp01(1 - (now - flashState.z) / 0.22f); left *= left; }
            flashState = new Vector4(flash, now, 0, left);
        }
        else flashState = new Vector4(flashState.x, flashState.y, now, flashState.w);
        shownFlash = flash;
        VRCShader.SetGlobalVector(VRCShader.PropertyToID("_UdonLRFlash"), flashState);
    }

    private void ShowPage()
    {
        if (pages == null) return;
        for (int i = 0; i < pages.Length; i++) if (pages[i] != null) pages[i].SetActive(i == page);
    }

    // Page, part, and what the part of the selected group is set to, for the keys that light up.
    private void ShowScreen()
    {
        int pad = Lead() * 3; float across = groupAim[pad], high = groupAim[pad + 1], kind = groupAim[pad + 2];
        VRCShader.SetGlobalVector(idPad, new Vector4(across / 254f, high / 254f, kind, 0));
        int g = Lead(), colour = groupColor[g]; float level = Mathf.Clamp01(groupLevel[g]);
        if (part == 0) { if (level > 0.995f) level += 10; }
        else
        {
            int at = g * 3 + part - 1;
            colour = partColor[at]; level = PartLevel(at);
            if (level < 0) level = 10 + Mathf.Clamp01(groupLevel[g]);
            else if (part == 1 && partLevel[at] == 127) level += 10;
        }
        VRCShader.SetGlobalVector(idScreen, new Vector4(page, part, colour, level));
    }

    private void Push()
    {
        Grow();
        VRCShader.SetGlobalVector(idMaster, new Vector4(1, blackout ? 0 : master, haze, Mathf.Max(strobe, strobeKey)));
        if (panel == null) VRCShader.SetGlobalVector(idLocal, new Vector4(reduceStrobe ? 1 : 0, lowQuality ? 1 : 0, 0, 0));
        for (int i = 0; i < Groups; i++)
        {
            float level = groupOff[i] ? 0 : groupLevel[i];
            groupState[i] = new Vector4(level, groupMotion[i] + 1, groupSpeed[i], groupPixels[i]);
            groupDesk[i] = new Vector4(groupColor[i], groupMotion[i], groupPixels[i], groupSpeed[i]);
            groupBeams[i] = new Vector4(groupLaser[i], Role(i) == Faces ? 1 : 0, 0, 0); // light on faces never pulses
            groupTint[i] = Tint(groupColor[i], groupCustom[i]);
            tintSecond[i] = PartTint(i * 3); tintRing[i] = PartTint(i * 3 + 1); tintFlash[i] = PartTint(i * 3 + 2);
            tuneA[i] = new Vector4(Tune(i, 0), Tune(i, 1), Tune(i, 2), Tune(i, 3));
            tuneB[i] = new Vector4(Tune(i, 4), Tune(i, 5), Tune(i, 6), Tune(i, 7));
            int band = groupBand[i];
            partLevels[i] = new Vector4(band, PartLevel(i * 3), PartLevel(i * 3 + 1), PartLevel(i * 3 + 2));
        }
        VRCShader.SetGlobalVectorArray(idTuneA, tuneA); VRCShader.SetGlobalVectorArray(idTuneB, tuneB); VRCShader.SetGlobalVectorArray(idPart, partLevels);
        VRCShader.SetGlobalVectorArray(idSecond, tintSecond); VRCShader.SetGlobalVectorArray(idRing, tintRing); VRCShader.SetGlobalVectorArray(idFlash, tintFlash);
        VRCShader.SetGlobalVectorArray(idDesk, groupDesk);
        ShowGroups(); ShowShow(); ShowMusic(); ShowModel();
        ShowPresets();
        ShowScreen();
        ShowFlash();
        aiming = true;
        if (!aimed0) Glide(1); // the first time without a glide
        int bitsOn = 0;
        if (selected >= 0) bitsOn = PickedBits();
        bool allDark = true;
        for (int i = 0; i < Groups; i++) if (!groupOff[i]) allDark = false;
        VRCShader.SetGlobalVector(idPicked, new Vector4(bitsOn, multi ? 1 : 0, allDark ? 1 : 0, 0));
        FindPerformer();
        VRCShader.SetGlobalVector(idConsole, new Vector4(selected, lastCue, autoCueSeconds > 0 ? 1 : 0, Utilities.IsValid(performer) ? 1 : 0));
        ShowTexts();
    }

    // ---------- aim pad ----------
    // Moves what the lights show a step closer to where the pad stands. Others get a few updates a second, this makes them smooth.
    private void Glide(float share)
    {
        aimed0 = true;
        bool done = true;
        for (int i = 0; i < Groups; i++)
        {
            float x = groupAim[i * 3], y = groupAim[i * 3 + 1]; x = x / 127f - 1; y = y / 127f - 1;
            bool one = groupAim[i * 3 + 2] > 0;
            Vector4 turn = turns[i]; Vector4 to = new Vector4(x, y, 0, 0);
            if (one)
            {
                to = new Vector4(0, 0, 1, 0);
                Vector3 p = aimMiddle + aimRight * x + aimAhead * y; if (groupAim[i * 3 + 2] == BallMode) p = BallOf(i);
                Vector4 at = new Vector4(p.x, p.y, p.z, 0);
                if (turn.z < 0.01f) spots[i] = at; // starts there, only the share glides
                else { spots[i] = Vector4.Lerp(spots[i], at, share); if ((spots[i] - at).sqrMagnitude > 0.0001f) done = false; }
            }
            turn = Vector4.Lerp(turn, to, share);
            if ((turn - to).sqrMagnitude < 0.000004f) turn = to; else done = false;
            turns[i] = turn;
        }
        aiming = !done;
        Vector3 right = aimRight.normalized;
        VRCShader.SetGlobalVector(VRCShader.PropertyToID("_UdonLRPadRight"), new Vector4(right.x, right.y, right.z, 0));
        VRCShader.SetGlobalVectorArray(idTurn, turns); VRCShader.SetGlobalVectorArray(idSpot, spots);
    }

    public Vector2 GetAim() { float x = groupAim[Lead() * 3], y = groupAim[Lead() * 3 + 1]; return new Vector2(x / 254f, y / 254f); }

    /// <summary>Points the picked groups. 0 to 1 across the pad, 0.5 is the middle.</summary>
    public void SetAim(Vector2 at, bool released)
    {
        Setup();
        if (!MayOperate()) return;
        at.x = Mathf.Clamp01(at.x); at.y = Mathf.Clamp01(at.y);
        for (int i = 0; i < Groups; i++)
        {
            if (!Works(i)) continue;
            float x = at.x, y = at.y;
            if (groupAim[i * 3 + 2] == BallMode) groupAim[i * 3 + 2] = 1; // from the ball to the flat pad
            if (groupAim[i * 3 + 2] == 0) { if (Mathf.Abs(x - 0.5f) < 0.025f) x = 0.5f; if (Mathf.Abs(y - 0.5f) < 0.025f) y = 0.5f; } // the middle is easy to find again
            groupAim[i * 3] = (byte)Mathf.RoundToInt(x * 254); groupAim[i * 3 + 1] = (byte)Mathf.RoundToInt(y * 254);
        }
        SendSoon(released);
    }

    void Update()
    {
        if (aiming) Glide(1 - Mathf.Exp(-5 * Time.deltaTime));
        if (moreToFade) Fade();
        if (ModelWanted() ? modelGrown < 1 : modelGrown > 0) GrowModel();
        if (pilot || listening) Fly();
        if (clockText != null && Time.time >= nextSecond) { nextSecond = Time.time + 0.2f; string now = LocalTime(); if (clockText.text != now) clockText.text = now; }
        if (Time.time >= nextClock)
        {
            // _Time.y differs per player; this offset turns it into one shared clock, so movement matches.
            nextClock = Time.time + 10;
            int ms = Networking.GetServerTimeInMilliseconds() % 3600000;
            if (ms < 0) ms += 3600000;
            float offset = ms / 1000f - Time.timeSinceLevelLoad;
            // small differences are network noise: correcting them would make every light twitch
            if (Mathf.Abs(offset - clockOffset) > 0.15f) { clockOffset = offset; VRCShader.SetGlobalFloat(idClock, offset); }
            CheckBeat();
        }
        if (saving && Time.time > savingUntil) { saving = false; ShowPresets(); ShowTexts(); }
        if (noteUntil > 0 && Time.time > noteUntil) { noteUntil = 0; note = ""; ShowTexts(); }
        if (autoCueSeconds > 0 && Time.time >= nextCue && Networking.IsOwner(gameObject))
        {
            if (nextCue > 0) { LoadCue(lastCue + 1); Send(); }
            nextCue = Time.time + autoCueSeconds;
        }
        if (owed && Time.time >= nextSend) { nextSend = Time.time + 0.25f; Send(); }
        if (flash > 0 && !flashing && Networking.IsOwner(gameObject)) // whoever held FLASH is gone
        {
            VRCPlayerApi holder = VRCPlayerApi.GetPlayerById(flashBy);
            if (!Utilities.IsValid(holder) || holder.isLocal) { flash = 0; Send(); }
        }
        if (strobeKey > 0 && !strobing && Networking.IsOwner(gameObject)) // the same for STROBE
        {
            VRCPlayerApi holder = VRCPlayerApi.GetPlayerById(strobeBy);
            if (!Utilities.IsValid(holder) || holder.isLocal) { strobeKey = 0; Send(); }
        }
    }

    /// <summary>The time on the clock of this player's computer.</summary>
    public string LocalTime()
    {
        System.DateTime now = System.DateTime.Now;
        int hour = now.Hour; string end = "";
        if (clock12) { end = hour < 12 ? " AM" : " PM"; hour = hour % 12; if (hour == 0) hour = 12; }
        return (hour < 10 && !clock12 ? "0" : "") + hour + (now.Minute < 10 ? ":0" : ":") + now.Minute + (now.Second < 10 ? ":0" : ":") + now.Second + end;
    }

    // ---------- who the lights follow ----------
    private void FindPerformer()
    {
        performer = null;
        if (performerId >= 0) performer = VRCPlayerApi.GetPlayerById(performerId);
    }

    // Whoever pressed the button takes every light. Otherwise the groups share out the people on stage.
    private VRCPlayerApi StagePerson(int group)
    {
        if (Utilities.IsValid(performer)) return performer;
        if (onStageCount == 0) return null;
        return onStage[group % onStageCount];
    }

    private void LookAtStage()
    {
        meOnStage = false;
        if (stageAreas == null || stageAreas.Length == 0) return;
        if (Utilities.IsValid(Networking.LocalPlayer)) meOnStage = InArea(Networking.LocalPlayer); // also crew that no light follows
        int count = VRCPlayerApi.GetPlayerCount(), found = 0, before = onStageCount, sum = 0, sumBefore = 0;
        for (int i = 0; i < onStageCount; i++) if (Utilities.IsValid(onStage[i])) sumBefore += onStage[i].playerId * (i + 1);
        if (everyone == null || everyone.Length != count) everyone = new VRCPlayerApi[count];
        VRCPlayerApi.GetPlayers(everyone);
        for (int p = 0; p < everyone.Length; p++)
        {
            VRCPlayerApi player = everyone[p];
            if (found >= onStage.Length || !Utilities.IsValid(player) || !OnStage(player)) continue;
            if (performerDesk != null && performerDesk.NoSpot(player.playerId)) continue; // asked to be left alone
            int at = found; // keep the list sorted
            while (at > 0 && onStage[at - 1].playerId > player.playerId) { onStage[at] = onStage[at - 1]; at--; }
            onStage[at] = player;
            found++;
        }
        onStageCount = found;
        for (int i = 0; i < found; i++) sum += onStage[i].playerId * (i + 1);
        if (found != before || sum != sumBefore) ShowTexts();
    }

    // Eases in and out, so stepping onto the stage does not switch anything visibly.
    private void SoftenGlare()
    {
        float goal = 0;
        if (meOnStage || Utilities.IsValid(performer) && performer.isLocal) goal = softenOnStage;
        if (goal == glare) return;
        glare = Mathf.MoveTowards(Mathf.Max(glare, 0), goal, Time.deltaTime * 2);
        VRCShader.SetGlobalFloat(idGlare, glare);
    }

    private bool OnStage(VRCPlayerApi player)
    {
        if (!InArea(player)) return false;
        if (performers.Length == 0) return true;
        for (int i = 0; i < performers.Length; i++) if (performers[i] == player.displayName) return true;
        return false;
    }

    private bool InArea(VRCPlayerApi player)
    {
        Vector3 feet = player.GetPosition() + Vector3.up * 0.2f;
        bool inside = false;
        for (int i = 0; i < stageAreas.Length; i++)
        {
            if (stageAreas[i] == null) continue;
            Vector3 p = stageAreas[i].InverseTransformPoint(feet); // the box is one unit wide, scaled by its transform
            if (Mathf.Abs(p.x) <= 0.5f && Mathf.Abs(p.y) <= 0.5f && Mathf.Abs(p.z) <= 0.5f) inside = true;
        }
        return inside;
    }

    private Vector3 Chest(VRCPlayerApi player) { return player.GetPosition() + Vector3.up * (player.GetAvatarEyeHeightAsMeters() * 0.75f); }

    public override void PostLateUpdate()
    {
        if (!ready) return;
        float amount = 1 - Mathf.Exp(-followSpeed * Time.deltaTime);
        if (Time.time >= nextLook) { nextLook = Time.time + 0.25f; LookAtStage(); }
        SoftenGlare();
        if (!followers) // w = -1 tells the shaders that the follower lights are off
        {
            mainTarget = new Vector4(0, 0, 0, -1);
            for (int i = 0; i < Groups; i++) { targets[i] = mainTarget; aimed[i] = -1; }
            VRCShader.SetGlobalVector(idTarget, mainTarget);
            VRCShader.SetGlobalVectorArray(idTargets, targets);
            return;
        }
        float share = Time.deltaTime / Mathf.Max(followGlide, 0.1f);
        for (int i = 0; i < Groups; i++)
        {
            VRCPlayerApi person = StagePerson(i);
            Vector4 now = targets[i]; float held = Mathf.Max(now.w, 0);
            int who = -1; Vector3 goal = Vector3.zero;
            if (Utilities.IsValid(person)) { who = person.playerId; goal = Chest(person); }
            else if (followTarget != null) { who = 0; goal = followTarget.position; }
            if (who != aimed[i])
            {
                aimed[i] = who;
                if (who >= 0)
                {
                    aimAt[i] = goal; aimFrom[i] = new Vector3(now.x, now.y, now.z);
                    aimBlend[i] = held > 0.01f ? 0 : 1; // from rest the lights come straight to the person, w does the easing
                }
            }
            if (who < 0) { targets[i] = new Vector4(now.x, now.y, now.z, Mathf.MoveTowards(held, 0, share)); continue; } // lets go where it was, and glides home
            aimAt[i] = Vector3.Lerp(aimAt[i], goal, amount);
            aimBlend[i] = Mathf.MoveTowards(aimBlend[i], 1, share);
            Vector3 spot = Vector3.Lerp(aimFrom[i], aimAt[i], Mathf.SmoothStep(0, 1, aimBlend[i]));
            targets[i] = new Vector4(spot.x, spot.y, spot.z, Mathf.MoveTowards(held, 1, share));
        }
        mainTarget = targets[0];
        VRCShader.SetGlobalVector(idTarget, mainTarget);
        VRCShader.SetGlobalVectorArray(idTargets, targets);
    }

    public override void OnPlayerJoined(VRCPlayerApi player) { if (ready) Push(); }

    public override void OnPlayerLeft(VRCPlayerApi player)
    {
        if (!ready || !Utilities.IsValid(player)) return;
        int id = player.playerId;
        if (performerId == id) { performerId = -1; performer = null; }
        onStageCount = 0; nextLook = 0; // look again
        Push();
    }

    /// <summary>The performer button: every following light goes to whoever pressed it last. Pressing it again gives the light back.</summary>
    public void Perform()
    {
        Setup();
        if (!Utilities.IsValid(Networking.LocalPlayer) || !openPerformerButton && !MayOperate()) return;
        int me = Networking.LocalPlayer.playerId;
        if (performerId == me) performerId = -1;
        else performerId = me;
        Send();
    }

    // ---------- for the performer console, which decides who may use it ----------
    /// <summary>Id of the player who takes all follower lights, or -1.</summary>
    public int SoloPlayer() { return performerId; }

    /// <summary>Takes all follower lights for this player, or gives them back.</summary>
    public void Solo(bool on)
    {
        Setup();
        if (!Utilities.IsValid(Networking.LocalPlayer)) return;
        int me = Networking.LocalPlayer.playerId;
        if (on == (performerId == me)) return;
        performerId = on ? me : -1;
        Send();
    }

    private int SpotGroup() { for (int i = 0; i < spotGroups.Length; i++) if (spotGroups[i]) return i; return -1; }
    public float SpotLevel() { int g = SpotGroup(); if (g < 0) return 1; return Mathf.Clamp01(groupOff[g] ? 0 : groupLevel[g]); }
    /// <summary>Color number of the follow spots: palette entry, -1 their own, -2 there are none in a group.</summary>
    public int SpotColor() { int g = SpotGroup(); if (g < 0) return -2; return groupColor[g]; }

    public void SetSpotLevel(float value, bool released)
    {
        Setup();
        for (int i = 0; i < spotGroups.Length; i++) if (spotGroups[i]) { groupLevel[i] = value; if (value > 0) groupOff[i] = false; }
        SendSoon(released);
    }

    public void SetSpotColor(int color)
    {
        Setup();
        for (int i = 0; i < spotGroups.Length; i++) if (spotGroups[i]) groupColor[i] = color;
        Send();
    }

    /// <summary>Shows a signal from a performer on the desk. Empty takes it away.</summary>
    public void SetCall(string text)
    {
        call = text; Setup();
        if (callText != null) callText.text = text; else ShowTexts();
    }

    private int Lead() { return Mathf.Max(selected, 0); }

    // ---------- which groups the keys work on ----------
    private bool Works(int group) { return selected < 0 || picked[group]; }

    private int PickedCount()
    {
        int count = 0;
        if (selected >= 0) for (int i = 0; i < Groups; i++) if (picked[i]) count++;
        return count;
    }

    // On keys and faders of picked groups move together, but only once more than one is picked.
    private bool Together(int group) { return selected >= 0 && picked[group] && PickedCount() > 1; }

    private int PickedBits()
    {
        int bits = 0, bit = 1;
        for (int i = 0; i < Groups; i++) { if (picked[i]) bits += bit; bit *= 2; }
        return bits;
    }

    private void Pick(int group)
    {
        bool add = multi && selected >= 0 && group >= 0;
        if (!add) for (int i = 0; i < Groups; i++) picked[i] = false;
        if (group < 0) { selected = -1; return; }
        picked[group] = !picked[group];
        if (picked[group]) { selected = group; return; }
        if (selected != group) return;
        selected = -1; // the leading one was taken out: the next one leads. Nobody left: all groups
        for (int i = 0; i < Groups; i++) if (picked[i]) selected = i;
    }

    private void AllOff()
    {
        bool dark = true;
        for (int i = 0; i < Groups; i++) if (!groupOff[i]) dark = false;
        if (!dark)
        {
            for (int i = 0; i < Groups; i++) { wasOff[i] = groupOff[i]; groupOff[i] = true; }
            return;
        }
        for (int i = 0; i < Groups; i++) groupOff[i] = wasOff[i];
    }

    // ---------- names ----------
    private void ShowTexts()
    {
        if (personText != null)
        {
            if (!followers) personText.text = "Follower lights are off";
            else if (Utilities.IsValid(performer)) personText.text = "Solo: " + performer.displayName;
            else if (onStageCount == 0) personText.text = "On stage: nobody";
            else
            {
                string names = "";
                for (int i = 0; i < onStageCount; i++)
                {
                    if (!Utilities.IsValid(onStage[i])) continue;
                    if (names.Length > 0) names += ", ";
                    names += onStage[i].displayName;
                }
                personText.text = "On stage: " + names;
            }
        }
        if (statusText != null)
        {
            // everything that overrides the fixtures' own look, in plain words
            string status = "";
            if (saving) status = "SAVE TO WHICH NUMBER?";
            else if (note.Length > 0) status = note;
            else if (activePreset >= 0) status = "PRESET " + (activePreset + 1);
            if (call.Length > 0 && callText == null) status = call + (status.Length > 0 ? "   " : "") + status;
            if (blackout) status += (status.Length > 0 ? "   " : "") + "BLACKOUT";
            if (lastCue >= 0 && lastCue < cueNames.Length) status += (status.Length > 0 ? "   " : "") + "CUE: " + cueNames[lastCue].ToUpper();
            if (IsLook(lastCue)) status += (status.Length > 0 ? "   " : "") + "LOOK: " + LookName(lastCue).ToUpper();
            if (pilot) status += (status.Length > 0 ? "   " : "") + "AUTOPILOT  " + MusicName();
            if (autoCueSeconds > 0) status += (status.Length > 0 ? "   " : "") + "AUTO CUE";
            if (strobe > 0 || strobeKey > 0) status += (status.Length > 0 ? "   " : "") + "STROBE";
            statusText.text = status;
        }
        if (levelsText != null)
        {
            string who = "All groups";
            int count = PickedCount();
            if (count > 3) who = count + " groups";
            else if (count > 1)
            {
                who = "";
                for (int i = 0; i < Groups; i++)
                {
                    if (!picked[i]) continue;
                    if (who.Length > 0) who += " + ";
                    who += groupNames[i].Length > 0 ? groupNames[i] : "Group " + (i + 1);
                }
            }
            else if (selected >= 0 && selected < Groups) who = groupNames[selected].Length > 0 ? groupNames[selected] : "Group " + (selected + 1);
            levelsText.text = "Working on: " + who + "     Master " + Mathf.RoundToInt(master * 100) + "%     Haze " + Mathf.RoundToInt(haze * 100) + "%" + (strobe > 0 ? "     Strobe " + strobe.ToString("0.0") + " Hz" : "");
        }
        if (nameFields == null || nameTexts == null) return;
        for (int i = 0; i < Groups; i++)
        {
            if (i < nameFields.Length && nameFields[i] != null && !nameFields[i].isFocused && nameFields[i].text != groupNames[i]) nameFields[i].text = groupNames[i];
            if (i >= nameTexts.Length || nameTexts[i] == null) continue;
            if (groupNames[i].Length > 0) nameTexts[i].text = groupNames[i];
            else nameTexts[i].text = (i + 1).ToString();
        }
    }

    /// <summary>Called when the stage screen is pressed. Only this player sees the change.</summary>
    public void SwapView()
    {
        Setup();
        stageShow = !stageShow;
        ShowStage();
    }

    /// <summary>Called by the name fields when typing ends.</summary>
    public void NamesEdited()
    {
        Setup();
        bool allowed = MayOperate(), changed = false;
        for (int i = 0; i < nameFields.Length; i++)
        {
            if (nameFields[i] == null) continue;
            string text = nameFields[i].text.Trim();
            if (text == groupNames[i]) continue;
            if (allowed) { groupNames[i] = text; changed = true; }
            else nameFields[i].text = groupNames[i];
        }
        if (changed) Send();
    }

    // ---------- color sheet ----------
    public Color GetColor()
    {
        int c = groupColor[Lead()];
        Color custom = groupCustom[Lead()];
        if (part > 0) { c = partColor[Lead() * 3 + part - 1]; custom = PartRgb(Lead() * 3 + part - 1); }
        if (c == Custom) return custom;
        if (c >= 0 && c < palette.Length) return palette[c];
        return Color.white;
    }

    public void SetColor(Color color, bool released)
    {
        Setup();
        if (!MayOperate()) return;
        for (int i = 0; i < Groups; i++)
        {
            if (!Works(i)) continue;
            if (part == 0) { groupColor[i] = Custom; groupCustom[i] = color; continue; }
            int at = i * 3 + part - 1;
            partColor[at] = Custom;
            partRgb[at * 3] = (byte)Mathf.RoundToInt(Mathf.Clamp01(color.r) * 255); partRgb[at * 3 + 1] = (byte)Mathf.RoundToInt(Mathf.Clamp01(color.g) * 255); partRgb[at * 3 + 2] = (byte)Mathf.RoundToInt(Mathf.Clamp01(color.b) * 255);
        }
        SendSoon(released);
    }

    private void SendSoon(bool now)
    {
        if (now || Time.time >= nextSend) { nextSend = Time.time + 0.25f; Send(); }
        else { owed = true; Push(); }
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

    private void Send()
    {
        activePreset = -1; // whatever was changed, it is no longer the look that was saved
        owed = false;
        if (!pilot) tempo = 0;
        Networking.SetOwner(Networking.LocalPlayer, gameObject);
        RequestSerialization();
        Push();
    }

    private void LoadCue(int cue)
    {
        if (IsLook(cue)) { LoadLook(cue); blackout = false; return; }
        LeaveLook(); pilot = false;
        if (cueNames.Length == 0) return;
        cue = cue % cueNames.Length;
        lastCue = cue; seenCue = cue;
        nextCue = Time.time + autoCueSeconds; // a cue picked by hand gets its full time too
        for (int i = 0; i < Groups; i++)
        {
            groupColor[i] = i % 2 == 0 ? cueColorA[cue] : cueColorB[cue];
            if (groupMotion[i] != Follow) groupMotion[i] = cueMotion[cue]; // a cue never takes a light off the performer
            groupSpeed[i] = cueSpeed[cue];
            groupPixels[i] = cuePixels[cue];
        }
        strobe = cueStrobe[cue];
        blackout = false;
    }

    /// <summary>The cue that is on, or -1.</summary>
    public int ActiveCue() { return lastCue; }

    // Fixtures get their own look back. Faders stay, and lights on a performer stay on them.
    private void DropCue()
    {
        LeaveLook(); pilot = false;
        for (int i = 0; i < Groups; i++)
        {
            groupColor[i] = -1; groupSpeed[i] = 1; groupPixels[i] = 0;
            if (groupMotion[i] != Follow) groupMotion[i] = -1;
        }
        strobe = 0; lastCue = -1; autoCueSeconds = 0;
    }

    /// <summary>Every button ends up here. Also callable from your own Udon scripts.</summary>
    public void Press(string action, float value)
    {
        Setup();
        // personal settings: anyone may change these for themselves
        if (panel != null && (action == "ReduceStrobe" || action == "LowQuality")) { panel.Press(action, 0); return; }
        if (action == "ReduceStrobe") { reduceStrobe = !reduceStrobe; Push(); return; }
        if (action == "LowQuality") { lowQuality = !lowQuality; Push(); return; }
        if (action == "Perform") { Perform(); return; }
        int v = Mathf.RoundToInt(value);
        if (action == "Clock")
        {
            clock12 = !clock12; nextSecond = 0;
            if (restored) PlayerData.SetBool("LumaRig.Clock12", clock12);
            return;
        }
        if (action == "Model") { modelOpen = !modelOpen; Push(); return; } // so is the model
        if (action == "Page") { page = v; ShowPage(); ShowScreen(); return; } // looking is free for everyone
        if (!MayOperate()) return;
        if (action == "Part") { part = Mathf.Clamp(v, 0, 3); ShowScreen(); return; }
        if (action == "Flash") { Hold(); return; }
        if (action == "Strobe") { HoldStrobe(value); return; }
        if (action == "SavePreset") { saving = !saving; savingUntil = Time.time + 8; ShowPresets(); ShowTexts(); return; }
        if (action == "Preset") { if (saving) SavePreset(v); else LoadPreset(v); return; }
        if (action == "Select") { Pick(v); Push(); return; }
        if (action == "Multi") { multi = !multi; Push(); return; }
        if (action == "Seen") { if (performerDesk != null) performerDesk.Seen(); return; }
        if (action == "AllOff") { AllOff(); Send(); return; }

        if (action == "Master") master = Mathf.Clamp(master + value, 0, 2);
        else if (action == "Haze") haze = Mathf.Clamp(haze + value, 0, 3);
        else if (action == "Blackout") blackout = !blackout;
        else if (action == "Cue") { LoadCue(v); holdUntil = Time.time + 40; }
        else if (action == "Pilot") SetPilot(!pilot);
        else if (action == "Music") PickMusic(v);
        else if (action == "Rate") rate = Mathf.Clamp(v, 0, 2);
        else if (action == "Smooth") smooth = !smooth;
        else if (action == "Scheme") PickScheme(v);
        else if (action == "NextLook") { int now = 1; if (IsLook(lastCue)) now = (lastCue - FirstLook) / LooksPerMood; NextLook(now); holdUntil = Time.time + 40; }
        else if (action == "CueOff") DropCue();
        else if (action == "AutoCue") { pilot = false; if (IsLook(lastCue)) { LeaveLook(); lastCue = -1; } autoCueSeconds = autoCueSeconds > 0 ? 0 : value; seenAuto = autoCueSeconds; nextCue = Time.time + autoCueSeconds; }
        else if (action == "Toggle")
        {
            bool off = !groupOff[v];
            if (Together(v)) { for (int i = 0; i < Groups; i++) if (picked[i]) groupOff[i] = off; }
            else groupOff[v] = off;
        }
        else if (action == "Clear")
        {
            for (int i = 0; i < Groups; i++)
            {
                if (!Works(i)) continue;
                groupLevel[i] = 1; groupSpeed[i] = 1; groupMotion[i] = -1; groupPixels[i] = 0; groupColor[i] = -1; groupLaser[i] = 0; groupOff[i] = false;
                ResetExtras(i);
            }
            lastCue = -1; pilot = false;
        }
        else if (action == "Follow") followers = !followers;
        else
        {
            for (int i = 0; i < Groups; i++)
            {
                if (!Works(i)) continue;
                if (action == "Level") groupLevel[i] = Mathf.Clamp(groupLevel[i] + value, 0, 2);
                else if (action == "Speed") groupSpeed[i] = Mathf.Clamp(groupSpeed[i] + value, 0, 4);
                else if (action == "Color") { if (part == 0) groupColor[i] = v; else partColor[i * 3 + part - 1] = (short)v; }
                else if (action == "PartOwn") { if (part == 0) groupLevel[i] = 1; else partLevel[i * 3 + part - 1] = part == 1 ? (byte)127 : (byte)255; }
                else if (action == "Band") groupBand[i] = (byte)Mathf.Clamp(v, 0, 4);
                else if (action == "Motion") groupMotion[i] = v;
                else if (action == "Pixels") groupPixels[i] = v;
                else if (action == "Laser") groupLaser[i] = v;
                else if (action == "AimCenter") { ResetAim(i); ResetBall(i); }
                else if (action == "AimMode" && groupAim[i * 3 + 2] != v) { ResetAim(i); groupAim[i * 3 + 2] = (byte)Mathf.Clamp(v, 0, 1); }
            }
        }
        Send();
    }

    private void Hold()
    {
        VRCPlayerApi me = Networking.LocalPlayer;
        if (!Utilities.IsValid(me)) return;
        flash = selected < 0 ? 1 : PickedBits() * 2;
        flashBy = me.playerId; flashing = true; flashTime = Time.time; flashHand = useHand;
        Send();
    }

    // Strobes as long as the key is held. The strobe fader keeps its place.
    private void HoldStrobe(float speed)
    {
        VRCPlayerApi me = Networking.LocalPlayer;
        if (!Utilities.IsValid(me)) return;
        strobeKey = Mathf.Clamp(speed, 1, 25); strobeBy = me.playerId; strobing = true; strobeTime = Time.time; strobeHand = useHand;
        Send();
    }

    /// <summary>FLASH and STROBE last as long as their key is held.</summary>
    public override void InputUse(bool value, UdonInputEventArgs args)
    {
        if (value)
        {
            // the press can arrive just before or just after the key itself; either way it tells which hand it was
            useHand = args.handType;
            if (flashing && Time.time - flashTime < 0.1f) flashHand = useHand;
            if (strobing && Time.time - strobeTime < 0.1f) strobeHand = useHand;
            return;
        }
        VRCPlayerApi me = Networking.LocalPlayer;
        if (!Utilities.IsValid(me)) return;
        bool vr = me.IsUserInVR(), changed = false; // in VR each hand can hold another key
        if (flashing && !(vr && args.handType != flashHand))
        {
            flashing = false;
            if (flashBy == me.playerId) { flash = 0; changed = true; } // else somebody pressed it since, and lets go of it later
        }
        if (strobing && !(vr && args.handType != strobeHand))
        {
            strobing = false;
            if (strobeBy == me.playerId) { strobeKey = 0; changed = true; }
        }
        if (changed) Send();
    }

    // ---------- presets ----------
    /// <summary>Keeps the look of the whole desk under a number, 0 to 4. VRChat remembers it for this player's next visit.</summary>
    public void SavePreset(int slot)
    {
        Setup();
        if (slot < 0 || slot >= PresetSlots) return;
        // whole numbers only: a decimal point turns into a comma in some languages
        string text = "1;" + Whole(master) + ";" + Whole(haze) + ";" + Whole(strobe) + ";" + (followers ? 1 : 0);
        for (int i = 0; i < Groups; i++)
            text += ";" + Whole(groupLevel[i]) + ";" + Whole(groupSpeed[i]) + ";" + groupMotion[i] + ";" + groupPixels[i] + ";" + groupColor[i]
                + ";" + Whole(groupCustom[i].r) + ";" + Whole(groupCustom[i].g) + ";" + Whole(groupCustom[i].b) + ";" + (groupOff[i] ? 1 : 0);
        for (int i = 0; i < Groups; i++) text += ";" + groupLaser[i];
        for (int i = 0; i < Groups; i++) text += ";" + groupBand[i];
        for (int i = 0; i < Groups * 8; i++) text += ";" + groupTune[i];
        for (int i = 0; i < Groups * 3; i++) text += ";" + partColor[i] + ";" + partLevel[i] + ";" + partRgb[i * 3] + ";" + partRgb[i * 3 + 1] + ";" + partRgb[i * 3 + 2];
        for (int i = 0; i < Groups * 3; i++) text += ";" + groupAim[i];
        for (int i = 0; i < Groups * 3; i++) text += ";" + groupBall[i];
        presets[slot] = text;
        if (restored) PlayerData.SetString("LumaRig.Preset" + slot, text);
        saving = false; activePreset = slot;
        Say("SAVED AS PRESET " + (slot + 1));
    }

    /// <summary>Brings a saved look back, for everyone.</summary>
    public void LoadPreset(int slot)
    {
        Setup();
        if (!MayOperate() || slot < 0 || slot >= PresetSlots) return;
        string text = presets[slot];
        if (text == null || text.Length == 0) { Say("PRESET " + (slot + 1) + " IS EMPTY"); return; }
        string[] bits = text.Split(';');
        if (bits.Length < 5 + Groups * 9 || bits[0] != "1") { Say("PRESET " + (slot + 1) + " CANNOT BE READ"); return; }
        master = Mathf.Clamp(Part(bits, 1) / 1000f, 0, 2); haze = Mathf.Clamp(Part(bits, 2) / 1000f, 0, 3); strobe = Mathf.Clamp(Part(bits, 3) / 1000f, 0, 25);
        followers = Part(bits, 4) == 1;
        for (int i = 0; i < Groups; i++)
        {
            int at = 5 + i * 9;
            groupLevel[i] = Mathf.Clamp(Part(bits, at) / 1000f, 0, 2);
            groupSpeed[i] = Mathf.Clamp(Part(bits, at + 1) / 1000f, 0, 4);
            groupMotion[i] = Part(bits, at + 2);
            groupPixels[i] = Part(bits, at + 3);
            groupColor[i] = Part(bits, at + 4);
            groupCustom[i] = new Color(Part(bits, at + 5) / 1000f, Part(bits, at + 6) / 1000f, Part(bits, at + 7) / 1000f, 1);
            groupOff[i] = Part(bits, at + 8) == 1;
            groupLaser[i] = 0; // presets from before 0.8.5 end here
            if (bits.Length >= 5 + Groups * 10) groupLaser[i] = Part(bits, 5 + Groups * 9 + i);
            ResetExtras(i); // presets from before 0.8.5 end here
        }
        int next = 5 + Groups * 10;
        if (bits.Length >= next + Groups * 24)
        {
            for (int i = 0; i < Groups; i++) groupBand[i] = Small(bits, next + i);
            next += Groups;
            for (int i = 0; i < Groups * 8; i++) groupTune[i] = Small(bits, next + i);
            next += Groups * 8;
            for (int i = 0; i < Groups * 3; i++)
            {
                partColor[i] = (short)Mathf.Clamp(Part(bits, next + i * 5), -1, 1000); partLevel[i] = Small(bits, next + i * 5 + 1);
                for (int k = 0; k < 3; k++) partRgb[i * 3 + k] = Small(bits, next + i * 5 + 2 + k);
            }
        }
        next = 5 + Groups * 10 + Groups * 24;
        if (bits.Length >= next + Groups * 3) for (int i = 0; i < Groups * 3; i++) groupAim[i] = Small(bits, next + i);
        next += Groups * 3;
        if (bits.Length >= next + Groups * 3) for (int i = 0; i < Groups * 3; i++) groupBall[i] = Small(bits, next + i);
        // a cue or auto cue would paint over it
        lastCue = -1; autoCueSeconds = 0; blackout = false; pilot = false;
        Send();
        activePreset = slot;
        ShowPresets(); ShowTexts();
    }

    private int Whole(float value) { return Mathf.RoundToInt(value * 1000); }

    private byte Small(string[] bits, int index) { return (byte)Mathf.Clamp(Part(bits, index), 0, 255); }

    private int Part(string[] bits, int index)
    {
        int value = 0;
        if (!int.TryParse(bits[index], out value)) return 0;
        return value;
    }

    private void Say(string text)
    {
        note = text; noteUntil = Time.time + 3;
        ShowPresets(); ShowTexts();
    }

    private void ShowPresets()
    {
        int filled = 0, bit = 1;
        for (int i = 0; i < PresetSlots; i++)
        {
            if (presets[i] != null && presets[i].Length > 0) filled += bit;
            bit *= 2;
        }
        VRCShader.SetGlobalVector(VRCShader.PropertyToID("_UdonLRPreset"), new Vector4(filled, activePreset + 1, saving ? 1 : 0, 0));
    }

    public override void OnPlayerRestored(VRCPlayerApi player)
    {
        if (!Utilities.IsValid(player) || !player.isLocal) return;
        Setup();
        restored = true;
        bool twelve = false;
        if (PlayerData.TryGetBool(player, "LumaRig.Clock12", out twelve)) clock12 = twelve;
        string text = "";
        for (int i = 0; i < PresetSlots; i++)
        {
            if (presets[i] != null && presets[i].Length > 0) PlayerData.SetString("LumaRig.Preset" + i, presets[i]); // saved before VRChat was ready
            else if (PlayerData.TryGetString(player, "LumaRig.Preset" + i, out text)) presets[i] = text;
        }
        ShowPresets();
    }

    /// <summary>Lights up and dips the key that was just pressed, for this player.</summary>
    public void Flash(int key)
    {
        Setup();
        VRCShader.SetGlobalVector(idPress, new Vector4(key, Time.timeSinceLevelLoad, 0, 0));
    }

    /// <summary>Fader position 0-1. 0-7 groups, 8 master, 9 haze, 10 speed of the selected group, 11 strobe, 108-115 groups 8-15.
    /// 130-137 sliders of the touch screen (0.5 = as the fixture is set), 140 brightness of the part whose color is edited.</summary>
    public float GetFader(int index)
    {
        if (index == 140)
        {
            if (part == 0) return Mathf.Clamp01(groupLevel[Lead()]);
            float level = PartLevel(Lead() * 3 + part - 1);
            if (level < 0) return Mathf.Clamp01(groupLevel[Lead()]);
            return level;
        }
        if (index >= 130) return Tune(Lead(), index - 130);
        if (index >= 100) return Mathf.Clamp01(groupLevel[index - 100]);
        if (index < 8) return Mathf.Clamp01(groupLevel[index]);
        if (index == 8) return Mathf.Clamp01(master);
        if (index == 9) return Mathf.Clamp01(haze / 2);
        if (index == 10) return Mathf.Clamp01(groupSpeed[selected < 0 ? 0 : selected] / 3);
        return Mathf.Clamp01(strobe / 20);
    }

    /// <summary>Moves a fader. While it is being dragged others get about four updates a second, and the exact value on release.</summary>
    public void SetFader(int index, float value, bool released)
    {
        if (!MayOperate()) return;
        if (index >= 130)
        {
            if (index < 140 && index != 135 && index != 137 && Mathf.Abs(value - 0.5f) < 0.03f) value = 0.5f; // the middle is easy to find again
            for (int i = 0; i < Groups; i++)
            {
                if (!Works(i)) continue;
                if (index < 140) groupTune[i * 8 + index - 130] = (byte)Mathf.RoundToInt(value * 254);
                else if (part == 0) { groupLevel[i] = value; if (value > 0) groupOff[i] = false; }
                else partLevel[i * 3 + part - 1] = (byte)Mathf.RoundToInt(value * 254);
            }
        }
        else if (index < 8 || index >= 100) {
            int g = index % 100;
            bool together = Together(g);
            for (int i = 0; i < Groups; i++)
            {
                if (i != g && !(together && picked[i])) continue;
                groupLevel[i] = value;
                if (value > 0) groupOff[i] = false;
            }
        }
        else if (index == 8) { master = value; blackout = false; }
        else if (index == 9) haze = value * 2;
        else if (index == 10) { for (int i = 0; i < Groups; i++) if (Works(i)) groupSpeed[i] = value * 3; }
        else strobe = value < 0.03f ? 0 : value * 20;
        SendSoon(released);
    }

    public int GetSelectedGroup() { return selected; }
}
