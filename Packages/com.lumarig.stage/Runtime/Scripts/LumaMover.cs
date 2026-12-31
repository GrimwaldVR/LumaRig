using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

/// <summary>
/// Moves a truss up and down on its cables, with everything that hangs on it. The position depends only on the shared clock of
/// the instance, so all players see the same movement, also those who join late, and nothing has to be synced.
/// </summary>
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
[AddComponentMenu("LumaRig/Moving Truss")]
public class LumaMover : UdonSharpBehaviour
{
    [Header("Way")]
    [Range(0, 20), Tooltip("Meters below the place where the truss hangs in the scene. Stay well above people's heads.")] public float down = 3;
    [Range(0, 20), Tooltip("Meters above the place where the truss hangs in the scene.")] public float up = 1;
    [Range(0, 45), Tooltip("How far it leans, in degrees. 0 keeps it level.")] public float lean = 16;

    [Header("Show")]
    [Tooltip("Still: stays where it is. Wave: up and down all the time. Shapes: goes through a row of shapes together with its neighbors.")] public LumaMoverShow show = LumaMoverShow.Shapes;
    [Range(3, 60), Tooltip("Seconds one movement takes. Slow looks heavy, and heavy looks real.")] public float moveSeconds = 11;
    [Range(0, 120), Tooltip("Seconds it waits before the next shape.")] public float holdSeconds = 6;
    [Range(0, 1), Tooltip("Its place in the row, 0 left to 1 right. Decides its part in a shape.")] public float place = 0.5f;

    [Header("Truss console")]
    [Range(0, 8), Tooltip("Trusses with the same number move together, on one key of the truss console. 0: the console picks a number.")] public int deskGroup = 0;
    [Tooltip("Tilts the other way than the rest of its group, so a left and a right truss move like two wings.")] public bool mirror = false;

    // written by the editor, see MoverSetup
    [HideInInspector] public Transform[] cables;
    [HideInInspector] public Transform winches;
    [HideInInspector] public float roof = 4; // meters from the truss at its place in the scene to the winches

    // for the screen of the truss console
    [HideInInspector] public float half = 1;    // half its width in meters
    [HideInInspector] public bool round;
    [HideInInspector] public int group = -1;    // whose color it shows
    [HideInInspector] public float order = -1;  // place of its group among groups that move like wings, -1 = simply its own place

    private Transform me;
    private Vector3 homeWorld;
    private bool taken; // a truss console moves it
    private Vector3 winchSpot;
    private Quaternion homeTurn, winchTurn;
    private Vector3[] tops;
    private Vector3 now;       // height 0-1, lean to the audience, lean to the side
    private Vector3 shown = new Vector3(-100, 0, 0);
    private float clockOffset, nextClock;
    private bool ready;

    void Start() { Setup(); Clock(); }

    private void Setup()
    {
        if (ready) return;
        me = transform;
        homeTurn = me.localRotation; homeWorld = me.position;
        int count = 0;
        if (cables != null) count = cables.Length;
        tops = new Vector3[count];
        for (int i = 0; i < count; i++) tops[i] = cables[i].position + Vector3.up * roof;
        if (winches != null) { winchSpot = winches.position; winchTurn = winches.rotation; }
        now = RestPose();
        ready = true;
    }

    /// <summary>From now on somebody else calls Place(), such as the truss console.</summary>
    public void Take() { Setup(); taken = true; }

    /// <summary>Where it hangs in the scene.</summary>
    public Vector3 Home() { Setup(); return homeWorld; }

    private void Clock()
    {
        nextClock = Time.time + 10;
        int ms = Networking.GetServerTimeInMilliseconds() % 3600000;
        if (ms < 0) ms += 3600000;
        clockOffset = ms / 1000f - Time.timeSinceLevelLoad;
    }

    void Update()
    {
        if (taken) return;
        if (Time.time >= nextClock) Clock();
        Vector3 goal = PoseAt(Time.timeSinceLevelLoad + clockOffset);
        // A correction of the clock or a changed setting must never throw the truss: it has a top speed.
        float most = 0.35f * Time.deltaTime;
        if (shown.x < -10) now = goal;
        else now = new Vector3(Mathf.MoveTowards(now.x, goal.x, most), Mathf.MoveTowards(now.y, goal.y, most * 1.5f), Mathf.MoveTowards(now.z, goal.z, most * 1.5f));
        if (now != shown) Place(now);
    }

    /// <summary>Where it belongs at a moment of the shared clock: height 0-1, lean to the audience, lean to the side.</summary>
    public Vector3 PoseAt(float time)
    {
        int mode = (int)show;
        if (mode == 0) return RestPose();
        if (mode == 1) return WavePose(time);
        return LoopPose(time);
    }

    private float Turn() { if (order < 0) return place; return order; }

    /// <summary>One shape after the other.</summary>
    public Vector3 LoopPose(float time)
    {
        time = Mathf.Max(0, time - Turn() * 0.8f); // neighbors start a moment apart, like real motors
        float cycle = Mathf.Max(1, moveSeconds + holdSeconds);
        int step = Mathf.FloorToInt(time / cycle);
        float k = Mathf.Clamp01((time - step * cycle) / Mathf.Max(moveSeconds, 1));
        k = k * k * k * (k * (k * 6 - 15) + 10); // soft start and stop
        return Vector3.Lerp(ShapePose(step + 5, time), ShapePose(step, time), k);
    }

    public Vector3 RestPose()
    {
        float way = down + up;
        if (way < 0.01f) return Vector3.zero;
        return new Vector3(down / way, 0, 0);
    }

    public Vector3 WavePose(float time)
    {
        float a = (time / (moveSeconds * 1.6f) - Turn() * 0.3f) * Mathf.PI * 2;
        return new Vector3(0.5f + 0.5f * Mathf.Sin(a), 0.35f, 0.6f * Mathf.Cos(a));
    }

    /// <summary>0 high, 1 V, 2 wave, 3 roof, 4 stairs, 5 low.</summary>
    public Vector3 ShapePose(int step, float time)
    {
        float side = place * 2 - 1; // -1 left, 1 right
        int shape = step % 6;
        if (shape == 0) return new Vector3(1, 1, 0);                                       // high, facing the audience
        if (shape == 1) return new Vector3(Mathf.Abs(side), 0.2f, side);                   // V
        if (shape == 2) return WavePose(time);
        if (shape == 3) return new Vector3(1 - Mathf.Abs(side) * 0.85f, 0.4f, -side);      // roof
        if (shape == 4) return new Vector3(Turn(), 0.3f, 0.8f);                            // stairs
        return Vector3.zero;                                                               // low and level
    }

    /// <summary>Puts the truss, its cables and its winches in place. x is the height from 0 to 1.</summary>
    public void Place(Vector3 pose)
    {
        Setup();
        shown = pose;
        me.localRotation = homeTurn * Quaternion.Euler(pose.y * lean, 0, pose.z * lean);
        me.position = homeWorld + Vector3.up * (pose.x * (down + up) - down); // meters, whatever the scale of the truss
        for (int i = 0; i < tops.Length; i++)
        {
            Transform cable = cables[i];
            Vector3 way = tops[i] - cable.position;
            cable.rotation = Quaternion.FromToRotation(Vector3.up, way);
            cable.localScale = new Vector3(1, way.magnitude, 1);
        }
        if (winches != null) winches.SetPositionAndRotation(winchSpot, winchTurn);
    }

#if !COMPILER_UDONSHARP && UNITY_EDITOR
    /// <summary>Shows how far it travels.</summary>
    void OnDrawGizmosSelected()
    {
        if (Application.isPlaying) return;
        Renderer r = GetComponent<Renderer>();
        if (r == null) return;
        Bounds b = r.bounds;
        Gizmos.color = new Color(0.2f, 0.8f, 1);
        Gizmos.DrawWireCube(b.center + Vector3.up * up, b.size); Gizmos.DrawWireCube(b.center - Vector3.up * down, b.size);
    }
#endif
}
