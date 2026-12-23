using UnityEngine;

/// <summary>
/// Marks a stage. Everyone inside this box counts as a performer, and lights that follow aim at them.
/// Move and scale the object until the box covers the stage. The console reads it; it has no collider and blocks nothing.
/// </summary>
[AddComponentMenu("LumaRig/Stage Area")]
public class LumaStageArea : MonoBehaviour, VRC.SDKBase.IEditorOnly
{
#if UNITY_EDITOR
    void OnDrawGizmos() { Draw(0.06f); }
    void OnDrawGizmosSelected() { Draw(0.16f); }
    private void Draw(float fill)
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.65f, 0.35f, 1, fill); Gizmos.DrawCube(Vector3.zero, Vector3.one);
        Gizmos.color = new Color(0.65f, 0.35f, 1, 0.9f); Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
    }
#endif
}
