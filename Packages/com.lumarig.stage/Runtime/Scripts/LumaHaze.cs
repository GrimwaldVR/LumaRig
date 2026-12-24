using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

/// <summary>
/// Draws all beams of the world together at a smaller size and lays them over the picture once. Standing between the lights
/// then costs a fraction. While this object is off or missing, every beam is drawn at full size. One per world; runs no Update.
/// </summary>
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
[AddComponentMenu("LumaRig/Fast Haze")]
public class LumaHaze : UdonSharpBehaviour
{
    void OnEnable() { Tell(1); }
    void Start() { Tell(1); }
    void OnDisable() { Tell(0); }

    private void Tell(float on) { VRCShader.SetGlobalFloat(VRCShader.PropertyToID("_UdonLRHaze"), on); }
}
