using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

/// <summary>
/// The light map of the room: trusses near a lamp take its color, live, without a single real light. Two tiny drawings, 30 times a
/// second, whatever the number of lights. Filled in by Tools > LumaRig > Setup. Use one per world.
/// </summary>
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
[AddComponentMenu("LumaRig/Stage Glow")]
public class LumaGlow : UdonSharpBehaviour
{
    [Range(0, 6), Tooltip("How strongly the light of the rig shows on trusses.")] public float strength = 3;

    [HideInInspector] public int count, mark;
    [HideInInspector] public Vector3 low, size = Vector3.one;
    [HideInInspector] public Vector4[] colors, beams, moves, aims, audios, effects, spots, rowX, rowY, rowZ; // one entry per lamp, always 128
    [HideInInspector] public Transform[] riding; // lamps on moving trusses, and their numbers
    [HideInInspector] public int[] ridingAt;
    [HideInInspector] public Vector3 volumeLow, volumeSize; // where LumaRig put its light volume, see VolumeSetup
    [HideInInspector] public RenderTexture lamps, grid;
    [HideInInspector] public Material maker;

    private float nextTime;
    private int idX, idY, idZ, idLow, idSize, idCount;
    [System.NonSerialized] private bool ready;

    void OnEnable() { ready = false; }
    void OnDisable() { VRCShader.SetGlobalVector(VRCShader.PropertyToID("_UdonLRGlowMin"), Vector4.zero); }

    void Update()
    {
        if (Time.time < nextTime) return;
        nextTime = Time.time + 0.03f;
        Tick();
    }

    /// <summary>Hands all lamps to the shaders again. Call it after changing a light that is in the map.</summary>
    public void Refresh() { ready = false; }

    public void Tick()
    {
        if (lamps == null || grid == null || maker == null || colors == null || colors.Length != 128) return;
        if (!ready)
        {
            ready = true;
            idX = VRCShader.PropertyToID("_Udon_LRMatX"); idY = VRCShader.PropertyToID("_Udon_LRMatY"); idZ = VRCShader.PropertyToID("_Udon_LRMatZ");
            idLow = VRCShader.PropertyToID("_UdonLRGlowMin"); idSize = VRCShader.PropertyToID("_UdonLRGlowSize"); idCount = VRCShader.PropertyToID("_UdonLRLampCount");
            VRCShader.SetGlobalVectorArray(VRCShader.PropertyToID("_Udon_LRColor"), colors);
            VRCShader.SetGlobalVectorArray(VRCShader.PropertyToID("_Udon_LRBeam"), beams);
            VRCShader.SetGlobalVectorArray(VRCShader.PropertyToID("_Udon_LRMove"), moves);
            VRCShader.SetGlobalVectorArray(VRCShader.PropertyToID("_Udon_LRAim"), aims);
            VRCShader.SetGlobalVectorArray(VRCShader.PropertyToID("_Udon_LRAudio"), audios);
            VRCShader.SetGlobalVectorArray(VRCShader.PropertyToID("_Udon_LRFx"), effects);
            VRCShader.SetGlobalVectorArray(VRCShader.PropertyToID("_Udon_LRBlockAt"), spots);
            Place();
            VRCShader.SetGlobalTexture(VRCShader.PropertyToID("_UdonLRGlow"), grid);
            VRCShader.SetGlobalTexture(VRCShader.PropertyToID("_UdonLRLamps"), lamps); // for LumaVolume.shader
        }
        VRCShader.SetGlobalVector(idCount, new Vector4(count, 0, 0, 0));
        VRCShader.SetGlobalVector(idLow, new Vector4(low.x, low.y, low.z, 1));
        VRCShader.SetGlobalVector(idSize, new Vector4(size.x, size.y, size.z, strength));
        if (riding != null && riding.Length > 0)
        {
            for (int i = 0; i < riding.Length; i++)
            {
                if (riding[i] == null) continue;
                Matrix4x4 m = riding[i].localToWorldMatrix; int k = ridingAt[i];
                rowX[k] = m.GetRow(0); rowY[k] = m.GetRow(1); rowZ[k] = m.GetRow(2);
            }
            Place();
        }
        VRCGraphics.Blit(null, lamps, maker, 0);
        VRCGraphics.Blit(lamps, grid, maker, 1);
    }

    private void Place()
    {
        VRCShader.SetGlobalVectorArray(idX, rowX);
        VRCShader.SetGlobalVectorArray(idY, rowY);
        VRCShader.SetGlobalVectorArray(idZ, rowZ);
    }
}
