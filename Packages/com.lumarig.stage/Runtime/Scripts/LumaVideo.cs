using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

/// <summary>
/// Lets lights take their colours from the video screen. It shrinks the picture to 32 x 32 colours on the graphics card;
/// every light then reads the spot that matches where it hangs. This box marks the area the picture is spread over:
/// its left edge is the left of the picture, seen from the audience. Use one per world.
/// </summary>
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
[AddComponentMenu("LumaRig/Video Colours")]
public class LumaVideo : UdonSharpBehaviour
{
    [Header("Where the picture comes from")]
    [Tooltip("Leave empty for video players that share their picture, such as VizVid, VideoTXL and ProTV. Otherwise the Render Texture your player draws to.")] public Texture picture;
    [Tooltip("For players without a Render Texture: the screen object that shows the video.")] public Renderer screen;
    [Tooltip("Name of the picture in the screen's shader.")] public string screenProperty = "_MainTex";
    [Tooltip("Only for a picture or screen set above: tick it when colours look washed out and the picture is upside down (AVPro streams).")] public bool rawStream = false;
    [Tooltip("Moving test colours while no video plays. Off: lights show their own colour instead.")] public bool demoPicture = true;

    [Header("Look")]
    [Range(0, 2), Tooltip("Seconds until a light has followed a change in the picture.")] public float smoothing = 0.2f;
    [Range(1, 4), Tooltip("Higher values turn pale pictures into stronger light colours.")] public float vivid = 1.8f;
    [Range(0, 1), Tooltip("How much dark scenes dim the lights.")] public float followBrightness = 0.7f;
    [Range(0, 1), Tooltip("Black bars and dark corners of the video: lights there show the colour of the whole picture, this bright compared to it. 0 = they go dark.")] public float fillDark = 0.8f;
    [Range(0, 1), Tooltip("1 = every light reads its own small spot. 0 = all lights share the colour of the whole picture.")] public float detail = 0.75f;

    [HideInInspector] public RenderTexture colours;
    [HideInInspector] public Material reader;

    private MaterialPropertyBlock block;
    private Texture found;
    private float nextLook, lastTime, nextTime;
    private int idTex, idPicture, idState, idLook, idFill, idU, idV;
    // Unity keeps private values when scripts recompile, but VRChat then forgets the names registered below. So this must not be kept.
    [System.NonSerialized] private bool ready;

    void OnDisable() { if (ready) VRCShader.SetGlobalVector(idState, Vector4.zero); }

    void Update()
    {
        if (Time.time < nextTime) return; // 30 times a second is plenty for light
        nextTime = Time.time + 0.03f;
        Tick(Time.time - lastTime);
        lastTime = Time.time;
    }

    public void Tick(float passed)
    {
        if (colours == null || reader == null) return;
        if (!ready)
        {
            idTex = VRCShader.PropertyToID("_UdonLRVideoTex");
            idPicture = VRCShader.PropertyToID("_UdonLRPicture");
            idState = VRCShader.PropertyToID("_UdonLRVideo");
            idLook = VRCShader.PropertyToID("_UdonLRVideoLook");
            idFill = VRCShader.PropertyToID("_UdonLRVideoFill");
            idU = VRCShader.PropertyToID("_UdonLRVideoU");
            idV = VRCShader.PropertyToID("_UdonLRVideoV");
            ready = true;
            nextLook = 0;
        }
        nextLook -= passed;
        if (nextLook <= 0) { nextLook = 0.5f; Look(); }

        float blend = 1;
        if (passed < 1 && smoothing > 0.01f) blend = 1 - Mathf.Exp(-passed * 2.5f / smoothing);
        VRCShader.SetGlobalVector(idLook, new Vector4(blend, vivid, followBrightness, (1 - detail) * 5));
        VRCShader.SetGlobalFloat(idFill, fillDark);
        VRCGraphics.Blit(null, colours, reader);
    }

    // The player may swap its texture at any time, for example with every new video.
    private void Look()
    {
        found = picture;
        if (found == null && screen != null)
        {
            if (block == null) block = new MaterialPropertyBlock();
            screen.GetPropertyBlock(block);
            found = block.GetTexture(screenProperty);
            if (found == null && screen.sharedMaterial != null) found = screen.sharedMaterial.GetTexture(screenProperty);
        }
        float input = 0, raw = 0, demo = 0;
        if (picture != null || screen != null) input = 2; // set by hand, but nothing there yet
        if (found != null) { input = 1; VRCShader.SetGlobalTexture(idPicture, found); }
        if (rawStream) raw = 1;
        if (demoPicture) demo = 1;
        VRCShader.SetGlobalVector(idState, new Vector4(1, input, raw, demo));
        VRCShader.SetGlobalTexture(idTex, colours);

        Vector3 size = transform.lossyScale, at = transform.position;
        Vector3 u = transform.right / Mathf.Max(size.x, 0.01f), v = transform.up / Mathf.Max(size.y, 0.01f);
        VRCShader.SetGlobalVector(idU, new Vector4(u.x, u.y, u.z, 0.5f - Vector3.Dot(u, at)));
        VRCShader.SetGlobalVector(idV, new Vector4(v.x, v.y, v.z, 0.5f - Vector3.Dot(v, at)));
    }

#if !COMPILER_UDONSHARP && UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.1f, 0.8f, 1, 0.08f); Gizmos.DrawCube(Vector3.zero, Vector3.one);
        Gizmos.color = new Color(0.1f, 0.8f, 1, 0.9f); Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
    }
#endif
}
