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
    [Tooltip("On: this is the aim pad of the Move page.")] public bool aim = false;
    [Tooltip("On: this is the ball in the model of the stage.")] public bool ball = false;
    [Tooltip("Width and height in meters.")] public Vector2 size = new Vector2(0.55f, 0.36f);

    private bool grabbed, inVR, touching;
    private HandType hand = HandType.RIGHT;
    private float grabTime;
    private Vector2 startMarker, startPoint;
    private Vector3 startBall, startHand, ballAt, planeOut; private float reach;

    public override void InputUse(bool value, UdonInputEventArgs args)
    {
        if (value)
        {
            if (grabbed && Time.time - grabTime > 0.1f) return;
            hand = args.handType;
            if (grabbed) Begin();
        }
        else if (grabbed && (!inVR || args.handType == hand)) { grabbed = false; if (ball) MoveBall(true); else Send(true); }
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

    void Update()
    {
        if (ball && console != null) { if (grabbed) MoveBall(false); else transform.position = console.BallInModel(); return; }
        if (grabbed) Send(false);
    }

    // ---------- the ball: moves in all directions ----------
    private Vector3 Hand()
    {
        VRCPlayerApi.TrackingDataType which = VRCPlayerApi.TrackingDataType.RightHand;
        if (hand == HandType.LEFT) which = VRCPlayerApi.TrackingDataType.LeftHand;
        return Networking.LocalPlayer.GetTrackingData(which).position;
    }

    // Desktop: across and up where you look, on an upright plane that faces the desk.
    private Vector3 Look()
    {
        VRCPlayerApi.TrackingData head = Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        Vector3 d = head.rotation * Vector3.forward; float toward = Vector3.Dot(d, planeOut);
        if (toward < 0.05f) return startHand;
        return head.position + d * (Vector3.Dot(startBall - head.position, planeOut) / toward);
    }

    private void GrabBall()
    {
        startBall = console.BallInModel(); ballAt = startBall; planeOut = console.transform.forward; reach = 1;
        if (inVR) { startHand = Hand(); if (Vector3.Distance(startHand, startBall) > 0.35f) reach = 1.6f; }
        else { startHand = startBall; startHand = Look(); }
    }

    private void MoveBall(bool released)
    {
        if (inVR) ballAt = startBall + (Hand() - startHand) * reach;
        else
        {
            float wheel = Input.GetAxis("Mouse ScrollWheel"); // to the back and the front
            if (wheel != 0)
            {
                Vector3 step = planeOut * Mathf.Clamp(wheel * 0.25f, -0.05f, 0.05f);
                startBall += step; startHand = startBall + Look() - (ballAt + step); // the plane moves, the ball goes straight back or forward
            }
            ballAt = startBall + Look() - startHand;
        }
        console.SetBall(ballAt, released);
        transform.position = console.BallInModel();
    }

    private void Begin()
    {
        touching = false;
        if (ball) { GrabBall(); return; }
        if (inVR)
        {
            Vector3 tip = Finger();
            touching = tip != Vector3.zero && Mathf.Abs(transform.InverseTransformPoint(tip).z) < 0.1f;
        }
        if (aim) { startMarker = console.GetAim(); startPoint = Point(); return; }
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
        if (aim) { console.SetAim(at, released); return; }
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
