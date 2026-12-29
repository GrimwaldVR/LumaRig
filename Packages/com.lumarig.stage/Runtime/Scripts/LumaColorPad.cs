using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common;

/// <summary>
/// The color sheet on the console. Hold and move to pick: hue runs left to right, from white at the top to full color at the bottom.
/// Desktop picks where you look. In VR, touch the sheet with a finger, or hold from further away and move your hand to steer the marker.
/// X runs right and Y up the sheet. The picture and the marker are drawn by the console shader.
/// </summary>
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
[AddComponentMenu("LumaRig/Console Color Sheet")]
public class LumaColorPad : UdonSharpBehaviour
{
    public LumaConsole console;
    [Tooltip("Width and height in meters.")] public Vector2 size = new Vector2(0.55f, 0.36f);

    private bool grabbed, inVR, touching;
    private HandType hand = HandType.RIGHT;
    private float grabTime;
    private Vector2 startMarker, startPoint;

    public override void InputUse(bool value, UdonInputEventArgs args)
    {
        if (value)
        {
            if (grabbed && Time.time - grabTime > 0.1f) return;
            hand = args.handType;
            if (grabbed) Begin();
        }
        else if (grabbed && (!inVR || args.handType == hand)) { grabbed = false; Send(true); }
    }

    public override void Interact()
    {
        if (console == null || !Utilities.IsValid(Networking.LocalPlayer) || !console.MayOperate()) return;
        inVR = Networking.LocalPlayer.IsUserInVR();
        grabTime = Time.time;
        grabbed = true;
        Begin();
    }

    void OnDisable() { grabbed = false; } // its page was closed

    void Update() { if (grabbed) Send(false); }

    private void Begin()
    {
        touching = false;
        if (inVR)
        {
            Vector3 tip = Finger();
            touching = tip != Vector3.zero && Mathf.Abs(transform.InverseTransformPoint(tip).z) < 0.1f;
        }
        Color now = console.GetColor();
        float h = 0, s = 0, v = 0;
        Color.RGBToHSV(now, out h, out s, out v);
        startMarker = new Vector2(h, 1 - s / 1.1f);
        startPoint = Point();
    }

    private void Send(bool released)
    {
        Vector2 at = Point();
        if (inVR && !touching) at = startMarker + (at - startPoint) * 1.5f;
        float hue = Mathf.Clamp(at.x, 0, 0.999f), full = Mathf.Clamp01((1 - at.y) * 1.1f); // same as the shader
        console.SetColor(Color.HSVToRGB(hue, full, 1), released);
    }

    private Vector3 Finger()
    {
        HumanBodyBones bone = HumanBodyBones.RightIndexDistal;
        if (hand == HandType.LEFT) bone = HumanBodyBones.LeftIndexDistal;
        return Networking.LocalPlayer.GetBonePosition(bone);
    }

    // Where the player points on the sheet, 0 to 1.
    private Vector2 Point()
    {
        VRCPlayerApi me = Networking.LocalPlayer;
        Vector3 p;
        if (inVR)
        {
            if (touching) p = Finger();
            else
            {
                VRCPlayerApi.TrackingDataType which = VRCPlayerApi.TrackingDataType.RightHand;
                if (hand == HandType.LEFT) which = VRCPlayerApi.TrackingDataType.LeftHand;
                p = me.GetTrackingData(which).position;
            }
            p = transform.InverseTransformPoint(p);
        }
        else
        {
            VRCPlayerApi.TrackingData head = me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
            Vector3 o = transform.InverseTransformPoint(head.position), d = transform.InverseTransformDirection(head.rotation * Vector3.forward);
            if (Mathf.Abs(d.z) < 0.01f) return startPoint;
            p = o - d * (o.z / d.z);
        }
        return new Vector2(p.x / size.x + 0.5f, p.y / size.y + 0.5f);
    }
}
