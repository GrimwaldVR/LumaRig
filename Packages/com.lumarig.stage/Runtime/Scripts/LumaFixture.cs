using UdonSharp;
using UnityEngine;
using VRC.SDK3.Rendering;
using VRC.SDKBase;

/// <summary>
/// One light. It hands its settings to the shaders once and then does nothing: movement, colour, AudioLink and
/// strobing all run on the GPU, so hundreds of fixtures cost no Udon time per frame.
/// </summary>
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
[SelectionBase] // a click in the Scene view picks the whole light, not its housing
[AddComponentMenu("LumaRig/Fixture")]
public class LumaFixture : UdonSharpBehaviour
{
    [Header("Light")]
    [ColorUsage(false)] public Color color = Color.white;
    [Range(0, 10)] public float intensity = 1;
    [Range(0.5f, 140), Tooltip("Full opening angle in degrees. For lasers: the spread of the pattern.")] public float angle = 10;
    [Range(1, 60), Tooltip("How far the light reaches in metres.")] public float length = 20;
    [Range(0, 1), Tooltip("0 = hard edge, 1 = fully soft.")] public float softness = 0.4f;
    [Range(0, 3), Tooltip("How visible the beam itself is in the air.")] public float haze = 1;
    [Range(0, 25), Tooltip("Flashes per second. 0 = steady.")] public float strobe = 0;

    [Header("Pattern")]
    public LumaPattern pattern = LumaPattern.Open;
    [Range(-1, 1), Tooltip("Turns per second.")] public float patternSpin = 0;
    [Tooltip("Lasers only.")] public LumaLaserPattern laserPattern = LumaLaserPattern.Fan;
    [Range(1, 32), Tooltip("Lasers only.")] public int laserBeams = 12;
    [Tooltip("How the separate beams of a multi-beam fixture play together.")] public LumaPixelEffect pixelEffect = LumaPixelEffect.None;

    [Header("Aim and movement")]
    [Range(-180, 180)] public float pan = 0;
    [Range(-135, 135)] public float tilt = 0;
    public LumaMotion motion = LumaMotion.Still;
    [Range(0, 4), Tooltip("Cycles per second.")] public float speed = 0.1f;
    [Range(0, 180)] public float panSize = 45;
    [Range(0, 120)] public float tiltSize = 30;
    [Range(0, 1), Tooltip("Offset inside the cycle. Give neighbours different values for waves.")] public float phase = 0;

    [Header("AudioLink")]
    public LumaBand band = LumaBand.Bass;
    [Range(0, 1), Tooltip("0 = ignore the music, 1 = only lit by the music.")] public float audioAmount = 0.6f;
    [Range(0, 1), Tooltip("Reacts later. Rising values along a truss send the beat across it.")] public float audioDelay = 0;
    public LumaColorSource colorSource = LumaColorSource.FixtureOrGroup;

    [Header("Housing")]
    [ColorUsage(false)] public Color housingColor = new Color(0.16f, 0.16f, 0.165f);
    [Range(0, 1), Tooltip("0 = painted, 1 = polished metal.")] public float housingPolish = 0;

    [ColorUsage(false), Tooltip("Second colour, for fixtures with a background glow such as the Honeycomb blinders. Stays on between flashes.")] public Color accentColor = Color.black;
    [Range(0, 4)] public float accentIntensity = 1;

    [Header("Show control")]
    [Range(-1, 15), Tooltip("Console group 0-15: 0 is the first one on the desk, 8-15 need the big desk. -1 = the console only controls the master level.")] public int group = 0;

    [HideInInspector] public Renderer[] renderers;
    [HideInInspector] public bool isLaser;
    // written by the editor: what surrounds this fixture, so its light stops at walls (see LightBlocking)
    [HideInInspector] public Texture blocking;
    [HideInInspector] public int blockSlot;
    [HideInInspector] public Vector3 blockOrigin, blockLocal;
    // on a moving truss: measured at several heights, blockStep metres apart, the lowest one first
    [HideInInspector] public int blockCount;
    [HideInInspector] public float blockStep;
    private MaterialPropertyBlock block;

    void Start()
    {
        Apply();
        // Beams need the depth picture to stop at objects. A depth light provides it; this covers worlds that lost theirs.
        VRCCameraSettings screen = VRCCameraSettings.ScreenCamera;
        if (screen != null && screen.DepthTextureMode == DepthTextureMode.None) screen.DepthTextureMode = DepthTextureMode.Depth;
    }

    /// <summary>Call after changing any field from another Udon script.</summary>
    public void Apply()
    {
        if (renderers == null) return;
        if (block == null) block = new MaterialPropertyBlock();
        // UdonSharp turns an enum into an int, but (float)(int)someEnum leaves an int in a float and stops the script in VRChat.
        // Going through int variables is what makes it a real float.
        int motionId = (int)motion, bandId = (int)band, sourceId = (int)colorSource, pixelId = (int)pixelEffect, shapeId = (int)pattern;
        float softOrCount = softness;
        if (isLaser) { shapeId = (int)laserPattern; softOrCount = laserBeams; }
        int slotId = 0;
        if (blocking != null && blockSlot > 0) slotId = blockSlot;
        block.SetVector("_LRColor", new Vector4(color.r, color.g, color.b, intensity));
        block.SetVector("_LRBeam", new Vector4(angle * 0.5f * Mathf.Deg2Rad, length, softOrCount, haze));
        block.SetVector("_LRMove", new Vector4(motionId, speed, panSize * Mathf.Deg2Rad, tiltSize * Mathf.Deg2Rad));
        block.SetVector("_LRAim", new Vector4(pan * Mathf.Deg2Rad, tilt * Mathf.Deg2Rad, phase, group));
        block.SetVector("_LRAudio", new Vector4(bandId, audioAmount, audioDelay, sourceId));
        block.SetVector("_LRFx", new Vector4(shapeId, patternSpin, strobe, pixelId));
        block.SetVector("_LRAccent", new Vector4(accentColor.r, accentColor.g, accentColor.b, accentIntensity));
        block.SetVector("_LRHousing", new Vector4(housingColor.r, housingColor.g, housingColor.b, housingPolish));
        block.SetVector("_LRBlock", new Vector4(blockOrigin.x, blockOrigin.y, blockOrigin.z, slotId));
        float heights = 0;
        if (blockCount > 1) heights = blockCount - 1 + Mathf.Clamp(blockStep, 0.01f, 31) / 32f;
        block.SetVector("_LRBlockAt", new Vector4(blockLocal.x, blockLocal.y, blockLocal.z, heights));
        if (slotId > 0) VRCShader.SetGlobalTexture(VRCShader.PropertyToID("_UdonLRBlock"), blocking); // one map set for the whole scene
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].SetPropertyBlock(block);
    }

#if !COMPILER_UDONSHARP && UNITY_EDITOR
    void OnValidate() { Apply(); } // live preview while editing
#endif
}
