using UdonSharp;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using VRC.SDK3.Persistence;
using VRC.SDKBase;

/// <summary>
/// Personal settings: everything here only changes what the player who touches it sees. Nothing is synced.
/// VRChat remembers the values for that player's next visit. Use one per world.
/// </summary>
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
[AddComponentMenu("LumaRig/Settings Panel")]
public class LumaPanel : UdonSharpBehaviour
{
    [Header("What new visitors start with")]
    [Tooltip("0 all lights, 1 beams in the air, 2 light on surfaces, 3 lasers, 4 mirror ball dots, 5 glow of the fixtures, 6 bloom. All 0 to 1.")]
    public float[] levels = new float[] { 1, 1, 1, 1, 1, 1, 1 };
    [Range(0, 3), Tooltip("0 low, 1 medium, 2 high, 3 ultra. Sets how many samples every beam takes. Ultra is extremely heavy and only meant for recording.")] public int quality = 2;
    [Tooltip("Drifting smoke inside the beams.")] public bool hazeDetail = true;
    [Tooltip("Draw the lights in mirrors too.")] public bool mirrors = true;
    public bool reduceStrobe = false;
    [Tooltip("Softens lights that shine into the eyes, everywhere. On stage the desk does that by itself.")] public bool lessGlare = false;

    [Header("World")]
    [Tooltip("The bloom fader sets the weight of this volume.")] public PostProcessVolume bloomVolume;
    [Tooltip("Keep each player's settings for their next visit.")] public bool remember = true;

    private float[] startLevels;
    private int startQuality;
    private bool startHaze, startMirrors, startStrobe, startGlare, ready, restored;
    private Vector4[] user;
    private int idUser, idLocal, idPress;

    void Start() { Setup(); Push(); }

    private void Setup()
    {
        if (ready) return;
        user = new Vector4[3];
        idUser = VRCShader.PropertyToID("_UdonLRUser");
        idLocal = VRCShader.PropertyToID("_UdonLRLocal");
        idPress = VRCShader.PropertyToID("_UdonLRPress");
        startLevels = new float[levels.Length];
        for (int i = 0; i < levels.Length; i++) startLevels[i] = levels[i];
        startQuality = quality; startHaze = hazeDetail; startMirrors = mirrors; startStrobe = reduceStrobe; startGlare = lessGlare;
        ready = true;
    }

    private void Push()
    {
        float haze = 0, mirror = 0, calm = 0, low = 0, soft = 0;
        if (lessGlare) soft = 1;
        if (hazeDetail) haze = 1;
        if (mirrors) mirror = 1;
        if (reduceStrobe) calm = 1;
        if (quality == 0) low = 1;
        user[0] = new Vector4(1, levels[0], levels[1], levels[2]);
        user[1] = new Vector4(levels[3], levels[4], levels[5], quality);
        user[2] = new Vector4(haze, mirror, levels[6], soft);
        VRCShader.SetGlobalVectorArray(idUser, user);
        VRCShader.SetGlobalVector(idLocal, new Vector4(calm, low, 0, 0));
        if (bloomVolume != null) bloomVolume.weight = levels[6];
    }

    public void Press(string action, float value)
    {
        Setup();
        if (action == "Quality") quality = Mathf.Clamp(Mathf.RoundToInt(value), 0, 3);
        else if (action == "LowQuality") // the key on the console
        {
            if (quality > 0) quality = 0;
            else if (startQuality > 0) quality = startQuality;
            else quality = 2;
        }
        else if (action == "Mirrors") mirrors = !mirrors;
        else if (action == "HazeDetail") hazeDetail = !hazeDetail;
        else if (action == "ReduceStrobe") reduceStrobe = !reduceStrobe;
        else if (action == "LessGlare") lessGlare = !lessGlare;
        else if (action == "Reset")
        {
            for (int i = 0; i < levels.Length; i++) { levels[i] = startLevels[i]; SaveLevel(i); }
            quality = startQuality; hazeDetail = startHaze; mirrors = startMirrors; reduceStrobe = startStrobe; lessGlare = startGlare;
        }
        Push();
        SaveOptions();
    }

    public void Flash(int key)
    {
        Setup();
        VRCShader.SetGlobalVector(idPress, new Vector4(key, Time.timeSinceLevelLoad, 0, 0));
    }

    /// <summary>Panel faders are numbered from 20.</summary>
    public float GetFader(int index) { return Mathf.Clamp01(levels[index - 20]); }

    public void SetFader(int index, float value, bool released)
    {
        Setup();
        levels[index - 20] = value;
        Push();
        if (released) SaveLevel(index - 20);
    }

    // ---------- remembered by VRChat for this player ----------
    private void SaveLevel(int i)
    {
        if (remember && restored) PlayerData.SetFloat("LumaRig.Level" + i, levels[i]);
    }

    private void SaveOptions()
    {
        if (!remember || !restored) return;
        float packed = quality; // quality + 4 haze + 8 mirrors + 16 less strobe + 32 less glare
        if (hazeDetail) packed += 4;
        if (mirrors) packed += 8;
        if (reduceStrobe) packed += 16;
        if (lessGlare) packed += 32;
        PlayerData.SetFloat("LumaRig.Options", packed);
    }

    public override void OnPlayerRestored(VRCPlayerApi player)
    {
        if (!Utilities.IsValid(player) || !player.isLocal) return;
        Setup();
        restored = true;
        if (!remember) return;
        float value = 0;
        for (int i = 0; i < levels.Length; i++)
            if (PlayerData.TryGetFloat(player, "LumaRig.Level" + i, out value)) levels[i] = Mathf.Clamp01(value);
        if (PlayerData.TryGetFloat(player, "LumaRig.Options", out value))
        {
            int packed = Mathf.Clamp(Mathf.RoundToInt(value), 0, 63);
            quality = packed % 4;
            hazeDetail = packed / 4 % 2 == 1;
            mirrors = packed / 8 % 2 == 1;
            reduceStrobe = packed / 16 % 2 == 1;
            lessGlare = packed / 32 % 2 == 1;
        }
        Push();
    }
}
