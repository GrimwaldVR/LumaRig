using UdonSharp;
using UnityEngine;

/// <summary>A button in the world that sends one action to the console or the settings panel.</summary>
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
[AddComponentMenu("LumaRig/Console Button")]
public class LumaButton : UdonSharpBehaviour
{
    public LumaConsole console;
    [Tooltip("Set for buttons of the personal settings panel.")] public LumaPanel panel;
    [Tooltip("Set for the keys next to a single light.")] public LumaBooth booth;
    [Tooltip("Set for keys of the truss console.")] public LumaTrussDesk truss;
    [Tooltip("Set for keys of the performer console.")] public LumaPerformerDesk backstage;
    [Tooltip("Master, Haze, Blackout, Strobe, Cue, AutoCue, Follow, Perform, Select, Toggle, Clear, Level, Speed, Color, Motion, Pixels, Laser (0-8), Band (0-4), Page (0-5), Part (0-3), PartOwn, Flash, Multi, AllOff, ReduceStrobe, LowQuality, SavePreset, Preset (value 0-4), Seen, Clock, AimMode (0 turn, 1 spot), AimCenter. Panel only: Quality, Mirrors, HazeDetail, LessGlare, Reset. Booth only: Dimmer, Brighter, Color. Truss console only: Shape, Truss, TrussStop, TrussSave, TrussPreset. Performer console only: MySpot (0-2), SpotColor, Signal (0-3)")]
    public string action = "Blackout";
    public float value = 0;
    [HideInInspector] public int keyId = -1;

    public override void Interact()
    {
        if (booth != null) { booth.Press(action, keyId); return; }
        if (truss != null) { truss.Flash(keyId); truss.Press(action, value); return; }
        if (backstage != null) { backstage.Flash(keyId); backstage.Press(action, value); return; }
        if (panel != null) { panel.Flash(keyId); panel.Press(action, value); return; }
        if (console == null) return;
        console.Flash(keyId);
        if (action == "Cue" && console.ActiveCue() == Mathf.RoundToInt(value)) console.Press("CueOff", 0); // a second press turns it off
        else console.Press(action, value);
    }
}
