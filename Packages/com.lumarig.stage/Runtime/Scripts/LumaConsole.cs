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
public class LumaConsole : UdonSharpBehaviour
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
    [UdonSynced, Tooltip("Follower lights on or off. Off: follow spots go dark, and other lights stop tracking.")] public bool followers = true;
    [UdonSynced] private int performerId = -1; // who pressed the performer button: takes all the light

    [Header("This player only (never synced)")]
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
    private bool[] wasOff; // before ALL OFF, so a second press brings the same groups back
    [UdonSynced] private int lastCue = -1;
    [UdonSynced] private int flash = 0; // held by the FLASH key: 0 nobody, 1 all groups, else two times the sum of the groups' bits
    private bool flashing;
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
    private Vector4 mainTarget;
    private Vector4[] targets;
    private bool ready;
    private Vector4[] groupState, groupTint, groupDesk, groupBeams, tuneA, tuneB, partLevels, tintSecond, tintRing, tintFlash;
    private int idPicked, idTuneA, idTuneB, idPart, idSecond, idRing, idFlash, idScreen, idLaser, idMaster, idGroup, idTint, idTarget, idLocal, idClock, idConsole, idDesk, idPress, idTargets;

    void Start() { Setup(); Push(); ShowStage(); ShowPage(); }
    void OnEnable() { if (ready) { Push(); ShowStage(); } }
    void OnDisable()
    {
        if (!ready) return;
        VRCShader.SetGlobalVector(idMaster, Vector4.zero);
        VRCShader.SetGlobalVector(VRCShader.PropertyToID("_UdonLRFlash"), Vector4.zero);
        shownFlash = 0; flashState = Vector4.zero;
        VRCShader.SetGlobalVector(VRCShader.PropertyToID("_UdonLRMapO"), Vector4.zero);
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
        targets = new Vector4[Groups];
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
        ready = true;
    }

    public override void OnDeserialization() { Setup(); activePreset = -1; Push(); }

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
    private void ResetExtras(int group)
    {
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
        VRCShader.SetGlobalVector(idMaster, new Vector4(1, blackout ? 0 : master, haze, strobe));
        if (panel == null) VRCShader.SetGlobalVector(idLocal, new Vector4(reduceStrobe ? 1 : 0, lowQuality ? 1 : 0, 0, 0));
        for (int i = 0; i < Groups; i++)
        {
            float level = groupOff[i] ? 0 : groupLevel[i];
            groupState[i] = new Vector4(level, groupMotion[i] + 1, groupSpeed[i], groupPixels[i]);
            groupDesk[i] = new Vector4(groupColor[i], groupMotion[i], groupPixels[i], groupSpeed[i]);
            groupBeams[i] = new Vector4(groupLaser[i], 0, 0, 0);
            groupTint[i] = Tint(groupColor[i], groupCustom[i]);
            tintSecond[i] = PartTint(i * 3); tintRing[i] = PartTint(i * 3 + 1); tintFlash[i] = PartTint(i * 3 + 2);
            tuneA[i] = new Vector4(Tune(i, 0), Tune(i, 1), Tune(i, 2), Tune(i, 3));
            tuneB[i] = new Vector4(Tune(i, 4), Tune(i, 5), Tune(i, 6), Tune(i, 7));
            int band = groupBand[i];
            partLevels[i] = new Vector4(band, PartLevel(i * 3), PartLevel(i * 3 + 1), PartLevel(i * 3 + 2));
        }
        VRCShader.SetGlobalVectorArray(idTuneA, tuneA); VRCShader.SetGlobalVectorArray(idTuneB, tuneB); VRCShader.SetGlobalVectorArray(idPart, partLevels);
        VRCShader.SetGlobalVectorArray(idSecond, tintSecond); VRCShader.SetGlobalVectorArray(idRing, tintRing); VRCShader.SetGlobalVectorArray(idFlash, tintFlash);
        VRCShader.SetGlobalVectorArray(idGroup, groupState);
        VRCShader.SetGlobalVectorArray(idTint, groupTint);
        VRCShader.SetGlobalVectorArray(idDesk, groupDesk);
        VRCShader.SetGlobalVectorArray(idLaser, groupBeams);
        ShowPresets();
        ShowScreen();
        ShowFlash();
        int bitsOn = 0;
        if (selected >= 0) bitsOn = PickedBits();
        bool allDark = true;
        for (int i = 0; i < Groups; i++) if (!groupOff[i]) allDark = false;
        VRCShader.SetGlobalVector(idPicked, new Vector4(bitsOn, multi ? 1 : 0, allDark ? 1 : 0, 0));
        VRCShader.SetGlobalVector(idConsole, new Vector4(selected, lastCue, autoCueSeconds > 0 ? 1 : 0, performerId >= 0 ? 1 : 0));
        FindPerformer();
        ShowTexts();
    }

    void Update()
    {
        if (Time.time >= nextClock)
        {
            // _Time.y differs per player; this offset turns it into one shared clock, so movement matches.
            nextClock = Time.time + 10;
            int ms = Networking.GetServerTimeInMilliseconds() % 3600000;
            if (ms < 0) ms += 3600000;
            float offset = ms / 1000f - Time.timeSinceLevelLoad;
            // small differences are network noise: correcting them would make every light twitch
            if (Mathf.Abs(offset - clockOffset) > 0.15f) { clockOffset = offset; VRCShader.SetGlobalFloat(idClock, offset); }
        }
        if (saving && Time.time > savingUntil) { saving = false; ShowPresets(); ShowTexts(); }
        if (noteUntil > 0 && Time.time > noteUntil) { noteUntil = 0; note = ""; ShowTexts(); }
        if (autoCueSeconds > 0 && Time.time >= nextCue && Networking.IsOwner(gameObject))
        {
            if (nextCue > 0) { LoadCue(lastCue + 1); Send(); }
            nextCue = Time.time + autoCueSeconds;
        }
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
        if (stageAreas == null || stageAreas.Length == 0) return;
        int count = VRCPlayerApi.GetPlayerCount(), found = 0, before = onStageCount, sum = 0, sumBefore = 0;
        for (int i = 0; i < onStageCount; i++) if (Utilities.IsValid(onStage[i])) sumBefore += onStage[i].playerId * (i + 1);
        if (everyone == null || everyone.Length != count) everyone = new VRCPlayerApi[count];
        VRCPlayerApi.GetPlayers(everyone);
        for (int p = 0; p < everyone.Length; p++)
        {
            VRCPlayerApi player = everyone[p];
            if (found >= onStage.Length || !Utilities.IsValid(player) || !OnStage(player)) continue;
            int at = found; // keep the list sorted
            while (at > 0 && onStage[at - 1].playerId > player.playerId) { onStage[at] = onStage[at - 1]; at--; }
            onStage[at] = player;
            found++;
        }
        onStageCount = found;
        for (int i = 0; i < found; i++) sum += onStage[i].playerId * (i + 1);
        if (found != before || sum != sumBefore) ShowTexts();
    }

    private bool OnStage(VRCPlayerApi player)
    {
        Vector3 feet = player.GetPosition() + Vector3.up * 0.2f;
        bool inside = false;
        for (int i = 0; i < stageAreas.Length; i++)
        {
            if (stageAreas[i] == null) continue;
            Vector3 p = stageAreas[i].InverseTransformPoint(feet); // the box is one unit wide, scaled by its transform
            if (Mathf.Abs(p.x) <= 0.5f && Mathf.Abs(p.y) <= 0.5f && Mathf.Abs(p.z) <= 0.5f) inside = true;
        }
        if (!inside || performers.Length == 0) return inside;
        for (int i = 0; i < performers.Length; i++) if (performers[i] == player.displayName) return true;
        return false;
    }

    private Vector3 Chest(VRCPlayerApi player) { return player.GetPosition() + Vector3.up * (player.GetAvatarEyeHeightAsMeters() * 0.75f); }

    // Glides to a new target, so lights sweep over instead of jumping. w = 1 when there is someone to follow.
    private Vector4 Glide(Vector4 from, Vector3 to, float amount)
    {
        Vector4 goal = new Vector4(to.x, to.y, to.z, 1);
        if (from.w < 0.5f) return goal;
        return Vector4.Lerp(from, goal, amount);
    }

    public override void PostLateUpdate()
    {
        if (!ready) return;
        float amount = 1 - Mathf.Exp(-followSpeed * Time.deltaTime);
        if (Time.time >= nextLook) { nextLook = Time.time + 0.25f; LookAtStage(); }
        if (!followers) // w = -1 tells the shaders that the follower lights are off
        {
            mainTarget = new Vector4(0, 0, 0, -1);
            for (int i = 0; i < Groups; i++) targets[i] = mainTarget;
            VRCShader.SetGlobalVector(idTarget, mainTarget);
            VRCShader.SetGlobalVectorArray(idTargets, targets);
            return;
        }
        VRCPlayerApi lead = StagePerson(0);
        if (Utilities.IsValid(lead)) mainTarget = Glide(mainTarget, Chest(lead), amount);
        else if (followTarget != null) mainTarget = Glide(mainTarget, followTarget.position, amount);
        else mainTarget = Vector4.zero;
        for (int i = 0; i < Groups; i++)
        {
            VRCPlayerApi person = StagePerson(i);
            if (Utilities.IsValid(person)) targets[i] = Glide(targets[i], Chest(person), amount);
            else if (mainTarget.w > 0.5f) targets[i] = Glide(targets[i], new Vector3(mainTarget.x, mainTarget.y, mainTarget.z), amount);
            else targets[i] = Vector4.zero;
        }
        VRCShader.SetGlobalVector(idTarget, mainTarget);
        VRCShader.SetGlobalVectorArray(idTargets, targets);
    }

    public override void OnPlayerJoined(VRCPlayerApi player) { if (ready) { FindPerformer(); ShowTexts(); } }

    public override void OnPlayerLeft(VRCPlayerApi player)
    {
        if (!ready || !Utilities.IsValid(player)) return;
        int id = player.playerId;
        if (performerId == id) { performerId = -1; performer = null; }
        onStageCount = 0; nextLook = 0; // look again
        if (flash > 0 && !flashing && Networking.IsOwner(gameObject)) { flash = 0; Send(); } // whoever held FLASH is gone
        ShowTexts();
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
            wasOff = new bool[Groups];
            for (int i = 0; i < Groups; i++) { wasOff[i] = groupOff[i]; groupOff[i] = true; }
            return;
        }
        for (int i = 0; i < Groups; i++) groupOff[i] = wasOff != null && wasOff[i];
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
            if (blackout) status += (status.Length > 0 ? "   " : "") + "BLACKOUT";
            if (lastCue >= 0 && lastCue < cueNames.Length) status += (status.Length > 0 ? "   " : "") + "CUE: " + cueNames[lastCue].ToUpper();
            if (autoCueSeconds > 0) status += (status.Length > 0 ? "   " : "") + "AUTO CUE";
            if (strobe > 0) status += (status.Length > 0 ? "   " : "") + "STROBE";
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
        if (now || Time.time >= nextSend) { nextSend = Time.time + 0.2f; Send(); }
        else Push();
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
        Networking.SetOwner(Networking.LocalPlayer, gameObject);
        RequestSerialization();
        Push();
    }

    private void LoadCue(int cue)
    {
        if (cueNames.Length == 0) return;
        cue = cue % cueNames.Length;
        lastCue = cue;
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
        if (action == "Page") { page = v; ShowPage(); ShowScreen(); return; } // looking is free for everyone
        if (!MayOperate()) return;
        if (action == "Part") { part = Mathf.Clamp(v, 0, 3); ShowScreen(); return; }
        if (action == "Flash") { flash = selected < 0 ? 1 : PickedBits() * 2; flashing = true; Send(); return; }
        if (action == "SavePreset") { saving = !saving; savingUntil = Time.time + 8; ShowPresets(); ShowTexts(); return; }
        if (action == "Preset") { if (saving) SavePreset(v); else LoadPreset(v); return; }
        if (action == "Select") { Pick(v); Push(); return; }
        if (action == "Multi") { multi = !multi; Push(); return; }
        if (action == "AllOff") { AllOff(); Send(); return; }

        if (action == "Master") master = Mathf.Clamp(master + value, 0, 2);
        else if (action == "Haze") haze = Mathf.Clamp(haze + value, 0, 3);
        else if (action == "Blackout") blackout = !blackout;
        else if (action == "Strobe") strobe = strobe > 0 ? 0 : value;
        else if (action == "Cue") LoadCue(v);
        else if (action == "CueOff") DropCue();
        else if (action == "AutoCue") { autoCueSeconds = autoCueSeconds > 0 ? 0 : value; nextCue = 0; }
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
            lastCue = -1;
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
            }
        }
        Send();
    }

    /// <summary>FLASH lasts as long as the key is held.</summary>
    public override void InputUse(bool value, UdonInputEventArgs args)
    {
        if (value || !flashing) return;
        flashing = false; flash = 0;
        Send();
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
        // a cue or auto cue would paint over it
        lastCue = -1; autoCueSeconds = 0; blackout = false;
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

    /// <summary>Moves a fader. While it is being dragged others get about five updates a second, and the exact value on release.</summary>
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
