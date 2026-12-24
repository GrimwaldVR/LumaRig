// Neon paint: dull in normal light, glows in its own colour under a Blacklight Bar. Put it on walls, props and clothes.
Shader "LumaRig/Neon Paint"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 0.1, 0.6, 1)
        _MainTex ("Picture", 2D) = "white" {}
        _Idle ("Brightness without a blacklight", Range(0, 0.2)) = 0.02
    }
    SubShader
    {
        // after all other solid objects, so whatever stands in front of the paint is never marked
        Tags { "RenderType"="Opaque" "Queue"="AlphaTest+49" }
        Pass
        {
            Stencil { Ref 64 WriteMask 64 Comp Always Pass Replace }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            Texture2D _MainTex; SamplerState sampler_MainTex;
            float4 _MainTex_ST, _Color;
            float _Idle;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 uv0 : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 light : TEXCOORD1;
                UNITY_FOG_COORDS(2)
                UNITY_VERTEX_OUTPUT_STEREO
            };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = mul(UNITY_MATRIX_VP, float4(mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz, 1));
                o.uv = v.uv0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
                o.light = min(max(ShadeSH9(float4(UnityObjectToWorldNormal(v.normal), 1)), 0) * 0.3, 0.12);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 c = _MainTex.Sample(sampler_MainTex, i.uv).rgb * _Color.rgb * (_Idle + i.light);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return float4(c, 1);
            }
            ENDCG
        }
        Pass // depth, so the blacklight finds the paint
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { V2F_SHADOW_CASTER; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
