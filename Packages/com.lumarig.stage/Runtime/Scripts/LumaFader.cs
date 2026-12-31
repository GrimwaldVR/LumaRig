using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common;

/// <summary>
/// A big console fader. Press and hold to grab it, then move your hand (VR) or look up and down (desktop); let go to release.
/// On desktop a slider that lies flat follows where you look. The object's Y axis is the direction of travel. The cap itself is moved by the console shader.
/// </summary>
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
[AddComponentMenu("LumaRig/Console Fader")]
public class LumaFader : UdonSharpBehaviour
{
    public LumaConsole console;
    [Tooltip("Set for faders of the personal settings panel.")] public LumaPanel panel;
    [Tooltip("Set for faders of the truss console.")] public LumaTrussDesk truss;
    [Tooltip("Set for faders of the performer console.")] public LumaPerformerDesk backstage;
    [Tooltip("0-7 groups, 8 master, 9 haze, 10 speed, 11 strobe, 108-115 groups 8-15. 20-26 settings panel, 30-33 truss console. 40-41 performer console. 130-137 and 140 sliders on the touch screen.")] public int index = 0;
    [Tooltip("Travel in meters.")] public float travel = 0.3f;

    private bool grabbed, inVR;
    private HandType hand = HandType.RIGHT;
    private float startValue, startPoint, grabTime;

    public override void InputUse(bool value, UdonInputEventArgs args)
    {
        if (value)
        {
            // the press can arrive just before or just after Interact; either way it tells which hand it was
            if (grabbed && Time.time - grabTime > 0.1f) return;
            hand = args.handType;
            if (grabbed) startPoint = Point();
        }
        else if (grabbed && (!inVR || args.handType == hand)) { grabbed = false; Send(true); }
    }

    public override void Interact()
    {
        if (!Utilities.IsValid(Networking.LocalPlayer)) return;
        if (truss != null) { if (!truss.MayOperate()) return; startValue = truss.GetFader(index); }
        else if (backstage != null) startValue = backstage.GetFader(index);
        else if (panel != null) startValue = panel.GetFader(index);
        else if (console != null && console.MayOperate()) startValue = console.GetFader(index);
        else return;
        inVR = Networking.LocalPlayer.IsUserInVR();
        startPoint = Point();
        grabTime = Time.time;
        grabbed = true;
    }

    void OnDisable() { grabbed = false; } // its page was closed

    void Update()
    {
        if (grabbed) Send(false);
    }

    private void Send(bool released)
    {
        if (truss != null) truss.SetFader(index, Current(), released);
        else if (backstage != null) backstage.SetFader(index, Current(), released);
        else if (panel != null) panel.SetFader(index, Current(), released);
        else console.SetFader(index, Current(), released);
    }

    private float Current() { return Mathf.Clamp01(startValue + (Point() - startPoint) / travel); }

    // Where the player points along the track, in meters.
    private float Point()
    {
        VRCPlayerApi me = Networking.LocalPlayer;
        if (inVR)
        {
            VRCPlayerApi.TrackingDataType which = hand == HandType.LEFT ? VRCPlayerApi.TrackingDataType.LeftHand : VRCPlayerApi.TrackingDataType.RightHand;
            return transform.InverseTransformPoint(me.GetTrackingData(which).position).y;
        }
        VRCPlayerApi.TrackingData head = me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        Vector3 o = transform.InverseTransformPoint(head.position), d = transform.InverseTransformDirection(head.rotation * Vector3.forward);
        if (Mathf.Abs(d.z) < 0.01f) return startPoint;
        return Mathf.Clamp(o.y - d.y * o.z / d.z, -3f, 3f); // the view ray meets the desk surface
    }
}
