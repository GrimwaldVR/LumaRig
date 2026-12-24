// What a blacklight does to objects: a faint violet shine on everything, and paint made with LumaRig/Neon Paint lights up in
// its own colour. The paint marks its pixels in the stencil buffer, so nothing has to look for blacklights.
Shader "LumaRig/Blacklight Surface"
{
    Properties
    {
        _Surface ("Light brightness", Range(0, 4)) = 1
        _Strength ("How strongly surfaces take the violet", Range(0, 12)) = 1.5
        _Paint ("How strongly neon paint glows", Range(0, 200)) = 45
    }
    SubShader
    {
        Tags { "Queue"="Transparent+80" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Blend DstColor One, Zero One // picture * light + picture
        ZWrite Off ZTest GEqual Cull Front // only where something stands in front of the far side of the beam

        CGINCLUDE
        #define LR_SURFACE
        #define LR_FULL_SIZE
        #include "LumaBeam.cginc"
        float _Strength, _Paint;
        float3 Light(v2f i)
        {
            float3 eye = _WorldSpaceCameraPos, rd = normalize(i.world - eye);
            float scene = LRSceneDistance(LRAt(i), mul(UNITY_MATRIX_V, float4(i.world, 1)).xyz);
            if (scene > 9000) discard;
            return SurfaceLight(i, rd, eye + rd * scene);
        }
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return float4(min(Light(i) * _Strength, 16), 0);
            }
            ENDCG
        }
        Pass // neon paint only
        {
            Stencil { Ref 64 ReadMask 64 Comp Equal }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 l = Light(i);
                return float4(min(max(l.r, max(l.g, l.b)) * _Paint, 60).xxx, 0);
            }
            ENDCG
        }
    }
}
