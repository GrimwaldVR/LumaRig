// The LumaRig logo as a lit sign. Desks made before 0.8.1 use it; newer ones have the logo cut into the model. The three beams in it breathe with the bass.
Shader "LumaRig/Logo"
{
    Properties
    {
        _MainTex ("Logo", 2D) = "white" {}
        _Glow ("Brightness", Range(0, 6)) = 1.15
        _Beat ("Beams follow the bass", Range(0, 3)) = 1.6
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off Offset -1, -1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "LumaCore.cginc"
            Texture2D<float4> _MainTex; SamplerState sampler_MainTex;
            float _Glow, _Beat;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; nointerpolation float bass : TEXCOORD1; UNITY_FOG_COORDS(2) UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = mul(UNITY_MATRIX_VP, mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)));
                o.uv = v.uv;
                o.bass = LRBand(0, 0);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float4 c = _MainTex.Sample(sampler_MainTex, i.uv);
                float beam = saturate((max(c.r, max(c.g, c.b)) - min(c.r, min(c.g, c.b))) * 3); // only the coloured parts
                c.rgb *= _Glow * lerp(1, 0.7 + _Beat * i.bass, beam);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
}
