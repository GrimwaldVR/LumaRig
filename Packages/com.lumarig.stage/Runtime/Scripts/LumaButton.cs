using UdonSharp;
using UnityEngine;

/// <summary>A button in the world that sends one action to the console or the settings panel.</summary>
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
[AddComponentMenu("LumaRig/Console Button")]
public class LumaButton : UdonSharpBehaviour
{
    public LumaConsole console;
    [Tooltip("Set for buttons of the personal settings panel.")] public LumaPanel panel;
    [Tooltip("Master, Haze, Blackout, Strobe, Cue, AutoCue, Follow, Perform, Select, Toggle, Clear, Level, Speed, Color, Motion, Pixels, ReduceStrobe, LowQuality. Panel only: Quality, Mirrors, HazeDetail, Reset")]
    public string action = "Blackout";
    public float value = 0;
    [HideInInspector] public int keyId = -1;

    public override void Interact()
    {
        if (panel != null) { panel.Flash(keyId); panel.Press(action, value); return; }
        if (console == null) return;
        console.Flash(keyId);
        console.Press(action, value);
    }
}
