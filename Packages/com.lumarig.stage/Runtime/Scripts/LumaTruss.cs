using UnityEngine;

/// <summary>Settings of one parametric truss. Only the editor uses it: VRChat gets the plain mesh.</summary>
[SelectionBase, AddComponentMenu("LumaRig/Truss")]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class LumaTruss : MonoBehaviour, VRC.SDKBase.IEditorOnly
{
    public LumaTrussShape shape = LumaTrussShape.Goalpost;
    public LumaTrussProfile profile = LumaTrussProfile.Square;
    [Range(0.15f, 1f), Tooltip("Outer size of the truss section in metres. 0.29 is the common concert size.")]
    public float profileSize = 0.29f;
    [Range(0.5f, 60f), Tooltip("Width, or diameter for circles.")] public float width = 8;
    [Range(0.5f, 30f)] public float height = 4;
    [Range(0.5f, 60f)] public float depth = 6;
    [Range(0, 8), Tooltip("Extra bars across a stage roof.")] public int crossBars = 1;
    public bool basePlates = true;
    [Tooltip("Adds box colliders to straight pieces.")] public bool colliders = true;
}
