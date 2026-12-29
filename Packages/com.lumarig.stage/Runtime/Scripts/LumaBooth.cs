using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

/// <summary>
/// Lets visitors try one light: brightness and color, on keys next to it. Everyone sees the same.
/// It only runs when a key is pressed. For lights that are not in a group of the desk.
/// </summary>
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
[AddComponentMenu("LumaRig/Try-out Booth")]
public class LumaBooth : UdonSharpBehaviour
{
    public LumaFixture fixture;
    [Tooltip("The Color key steps through these, then back to the light's own color.")] public Color[] colours = new Color[]
    {
        Color.white, new Color(1f, 0.6f, 0.25f), new Color(1f, 0.05f, 0.05f), new Color(1f, 0.1f, 0.6f),
        new Color(0.45f, 0.1f, 1f), new Color(0.05f, 0.2f, 1f), new Color(0f, 0.9f, 1f), new Color(0.1f, 1f, 0.2f)
    };
    [Tooltip("Brightness steps, compared to the light's own setting.")] public float[] levels = new float[] { 0, 0.25f, 0.5f, 1, 1.5f, 2, 3 };
    [UdonSynced, Tooltip("Step it starts with.")] public int level = 3;

    [UdonSynced] private int colour = -1; // -1: the light's own
    private bool ready;
    private Color ownColour;
    private float ownIntensity;

    void Start() { Setup(); Show(); }
    public override void OnDeserialization() { Setup(); Show(); }

    private void Setup()
    {
        if (ready || fixture == null) return;
        ownColour = fixture.color; ownIntensity = fixture.intensity;
        ready = true;
    }

    private void Show()
    {
        if (!ready) return;
        Color c = ownColour;
        if (colour >= 0 && colour < colours.Length) c = colours[colour];
        float bright = ownIntensity * levels[Mathf.Clamp(level, 0, levels.Length - 1)];
        fixture.color = c; fixture.intensity = bright;
        fixture.Apply();
    }

    /// <summary>Dimmer, Brighter or Color.</summary>
    public void Press(string action, int key)
    {
        Setup();
        if (!ready) return;
        VRCShader.SetGlobalVector(VRCShader.PropertyToID("_UdonLRPress"), new Vector4(key, Time.timeSinceLevelLoad, 0, 0)); // the key dips, for this player
        if (action == "Dimmer") level = Mathf.Max(level - 1, 0);
        else if (action == "Brighter") level = Mathf.Min(level + 1, levels.Length - 1);
        else if (action == "Color" || action == "Colour") { colour++; if (colour >= colours.Length) colour = -1; }
        Networking.SetOwner(Networking.LocalPlayer, gameObject);
        RequestSerialization();
        Show();
    }
}
