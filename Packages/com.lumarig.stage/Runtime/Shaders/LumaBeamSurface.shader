// The light of a beam on floors, walls and avatars, as a second material on the same renderer. It multiplies what is already
// there by the colour of the beam, so a pink beam turns a white shirt pink. Drawn before all haze, so haze never gets brighter from it.
Shader "LumaRig/Beam Surface"
{
    Properties
    {
        _Surface ("Surface light brightness", Range(0, 4)) = 1
        _Strength ("How strongly surfaces take the colour", Range(0, 12)) = 4
    }
    SubShader
    {
        Tags { "Queue"="Transparent+80" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Pass
        {
            Blend DstColor One, Zero One // picture * light + picture
            ZWrite Off ZTest Always Cull Front

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            #define LR_SURFACE
            #include "LumaBeam.cginc"
            float _Strength;

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 eye = _WorldSpaceCameraPos, rd = normalize(i.world - eye);
                float scene = LRSceneDistance(i.screen.xy / i.screen.w, mul(UNITY_MATRIX_V, float4(i.world, 1)).xyz);
                float3 hit = eye + rd * scene, n = cross(ddy(hit), ddx(hit));
                if (scene > 9000) discard;
                return float4(min(SurfaceLight(i, rd, hit, n) * _Strength, 16), 0);
            }
            ENDCG
        }
    }
}
