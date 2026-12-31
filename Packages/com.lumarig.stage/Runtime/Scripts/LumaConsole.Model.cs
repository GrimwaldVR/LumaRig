using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

// The see-through model of the stage above the desk. Lights and trusses draw themselves there, see LumaStageMap.shader. The ball in it
// is a place in the world: the picked groups point at it. Opening the model is up to each player, where the ball is goes to everyone.
public partial class LumaConsole
{
    [HideInInspector] public Vector3 modelFocus, modelHalf = new Vector3(5, 5, 5); // middle of the floor, and half width, height, half depth of what it shows. Filled in by the editor, see StageMap
    [System.NonSerialized] public Vector3 modelAt = new Vector3(0.662f, 1.235f, -0.170f), modelPanel = new Vector3(0.662f, 1.015f, -0.210f);      // where its floor hovers and the middle of the aim pad it comes from, as seen from the desk
    [HideInInspector] public GameObject modelBall;
    [HideInInspector, UdonSynced] public byte[] groupBall = new byte[0]; // three per group: across, up, ahead, 0-254 through the model
    private bool modelOpen;
    private float modelGrown; // 0 closed to 1 built up
    private int idModelO, idModelF, idModelE, idModelB, idModelP;
    private const int BallMode = 2; // of the aim pad: 0 turn, 1 spot, 2 the ball

    /// <summary>Largest size that fits above the aim pad.</summary>
    private float ModelScale() { return Mathf.Min(0.3f / modelHalf.x, Mathf.Min(0.42f / Mathf.Max(modelHalf.y, 1), 0.3f / modelHalf.z)) * transform.lossyScale.x; }

    private void ShowModel()
    {
        if (idModelO == 0)
        {
            idModelO = VRCShader.PropertyToID("_UdonLRHoloO"); idModelF = VRCShader.PropertyToID("_UdonLRHoloF");
            idModelE = VRCShader.PropertyToID("_UdonLRHoloE"); idModelB = VRCShader.PropertyToID("_UdonLRHoloB"); idModelP = VRCShader.PropertyToID("_UdonLRHoloP");
        }
        bool grab = ModelWanted() && modelGrown >= 1;
        if (modelBall != null && modelBall.activeSelf != grab) modelBall.SetActive(grab);
        if (modelGrown <= 0) { VRCShader.SetGlobalVector(idModelO, Vector4.zero); return; }
        Vector3 at = transform.TransformPoint(modelAt), ball = Ball(), panel = transform.TransformPoint(modelPanel);
        VRCShader.SetGlobalVector(idModelP, new Vector4(panel.x, panel.y, panel.z, transform.lossyScale.x));
        VRCShader.SetGlobalVector(idModelO, new Vector4(at.x, at.y, at.z, ModelScale()));
        VRCShader.SetGlobalVector(idModelF, new Vector4(modelFocus.x, modelFocus.y, modelFocus.z, 0));
        VRCShader.SetGlobalVector(idModelE, new Vector4(modelHalf.x, modelHalf.y, modelHalf.z, modelGrown * modelGrown * (3 - 2 * modelGrown)));
        VRCShader.SetGlobalVector(idModelB, new Vector4(ball.x, ball.y, ball.z, groupAim[Lead() * 3 + 2] > 0 ? 1 : 0));
    }

    // It rises from the aim pad, so it is only there while the Move page is.
    private bool ModelWanted() { return modelOpen && page == 2; }

    // Builds up from the floor when it opens, and sinks back into the panel a little faster.
    private void GrowModel()
    {
        modelGrown = Mathf.MoveTowards(modelGrown, ModelWanted() ? 1 : 0, Time.deltaTime / (ModelWanted() ? 1.1f : 0.3f));
        ShowModel();
    }

    private Vector3 BallOf(int group)
    {
        Vector3 right = aimRight.normalized, ahead = aimAhead.normalized; int at = group * 3;
        float x = groupBall[at], y = groupBall[at + 1], z = groupBall[at + 2];
        return modelFocus + right * ((x / 127f - 1) * modelHalf.x) + Vector3.up * (y / 254f * modelHalf.y) + ahead * ((z / 127f - 1) * modelHalf.z);
    }

    /// <summary>The place the picked group points at, or where the ball waits while it points nowhere special.</summary>
    public Vector3 Ball()
    {
        int g = Lead();
        if (groupAim[g * 3 + 2] == 1) { float x = groupAim[g * 3], y = groupAim[g * 3 + 1]; return aimMiddle + aimRight * (x / 127f - 1) + aimAhead * (y / 127f - 1); }
        return BallOf(g);
    }

    /// <summary>Where that is in the model.</summary>
    public Vector3 BallInModel() { return transform.TransformPoint(modelAt) + (Ball() - modelFocus) * ModelScale(); }

    /// <summary>Points the picked groups at a place in the model.</summary>
    public void SetBall(Vector3 inModel, bool released)
    {
        Setup();
        if (!MayOperate()) return;
        Vector3 p = (inModel - transform.TransformPoint(modelAt)) / ModelScale();
        float x = Vector3.Dot(p, aimRight.normalized) / modelHalf.x, y = p.y / modelHalf.y, z = Vector3.Dot(p, aimAhead.normalized) / modelHalf.z;
        byte across = (byte)Mathf.RoundToInt(Mathf.Clamp01(x * 0.5f + 0.5f) * 254), high = (byte)Mathf.RoundToInt(Mathf.Clamp01(y) * 254), deep = (byte)Mathf.RoundToInt(Mathf.Clamp01(z * 0.5f + 0.5f) * 254);
        for (int i = 0; i < Groups; i++)
        {
            if (!Works(i)) continue;
            groupBall[i * 3] = across; groupBall[i * 3 + 1] = high; groupBall[i * 3 + 2] = deep;
            groupAim[i * 3] = 127; groupAim[i * 3 + 1] = 127; groupAim[i * 3 + 2] = BallMode;
        }
        SendSoon(released);
    }

    // The ball waits above the middle of the stage.
    private void ResetBall(int group)
    {
        Vector3 p = aimMiddle - modelFocus;
        float x = Vector3.Dot(p, aimRight.normalized) / modelHalf.x, y = (p.y + 0.4f) / modelHalf.y, z = Vector3.Dot(p, aimAhead.normalized) / modelHalf.z;
        groupBall[group * 3] = (byte)Mathf.RoundToInt(Mathf.Clamp01(x * 0.5f + 0.5f) * 254); groupBall[group * 3 + 1] = (byte)Mathf.RoundToInt(Mathf.Clamp01(y) * 254); groupBall[group * 3 + 2] = (byte)Mathf.RoundToInt(Mathf.Clamp01(z * 0.5f + 0.5f) * 254);
    }
}
