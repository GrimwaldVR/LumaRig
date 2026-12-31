// Trusses, and anything else that should glow in the light of the rig. It reads the light map of the room, see LumaGlow.
Shader "LumaRig/Stage Surface"
{
    Properties
    {
        _Color ("Color", Color) = (0.62, 0.63, 0.65, 1)
        _MainTex ("Picture", 2D) = "white" {}
        _Metallic ("Metal", Range(0, 1)) = 0.85
        _Glossiness ("Polish", Range(0, 1)) = 0.6
        _Brushed ("Brushed", Range(0, 1)) = 0.5
        _Glow ("Light of the rig", Range(0, 4)) = 1
        _Room ("Light of the room", Range(0, 2)) = 0.6
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        CGINCLUDE
        #include "LumaCore.cginc"
        #include "LumaGlow.cginc"
        ENDCG
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "UnityLightingCommon.cginc"
            Texture2D<float4> _MainTex; SamplerState sampler_MainTex; float4 _MainTex_ST;
            float4 _Color; float _Metallic, _Glossiness, _Brushed, _Glow, _Room;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 normal : TEXCOORD0; float3 world : TEXCOORD1; float2 uv : TEXCOORD2; float3 local : TEXCOORD3; UNITY_FOG_COORDS(4) UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz; o.local = v.vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            float Grain(float3 p) { return LRHash2(floor(p.xy * float2(260, 14)) + floor(p.z * 260) * 1.7) + LRHash2(floor(p.zy * float2(90, 5)) + floor(p.x * 90) * 3.1); }
            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                float3 albedo = _Color.rgb * _MainTex.Sample(sampler_MainTex, i.uv).rgb;
                float near = saturate(1.6 - length(_WorldSpaceCameraPos - i.world) * 0.12);
                float polish = _Glossiness;
                if (_Brushed > 0.01 && near > 0) polish *= lerp(1, 0.72 + 0.28 * Grain(i.local), _Brushed * near);
                float nv = saturate(dot(n, view)); float3 m = reflect(-view, n);
                float3 f0 = lerp(0.04, albedo, _Metallic), matt = albedo * (1 - _Metallic * 0.85);
                float3 mirror = f0 + (max(polish, f0) - f0) * pow(1 - nv, 5);
                float4 r, g, b; LRGlowAt(i.world + n * 0.12, r, g, b);
                float tight = lerp(2, 26, polish * polish), rig = _Glow * _UdonLRGlowSize.w * LRUser(_UdonLRUser[0].w);
                float3 lit = float3(LRGlowMatt(r, n), LRGlowMatt(g, n), LRGlowMatt(b, n));
                float3 shine = float3(LRGlowShine(r, m, tight), LRGlowShine(g, m, tight), LRGlowShine(b, m, tight));
                // the plain light of the room: from above, so every bar has a bright and a dark side
                float3 room = max(ShadeSH9(float4(n, 1)), 0) * _Room * (0.55 + 0.45 * n.y);
                float4 probe = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, m, (1 - polish) * 6);
                float3 c = matt * (room + lit * rig) + mirror * (DecodeHDR(probe, unity_SpecCube0_HDR) + room * (0.35 + 0.65 * smoothstep(0.1, 0.9, m.y)) + shine * rig);
                float3 l = _WorldSpaceLightPos0.xyz;
                c += _LightColor0.rgb * saturate(dot(n, l)) * matt;
                UNITY_APPLY_FOG(i.fogCoord, c);
                return float4(c, 1);
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            #pragma multi_compile_shadowcaster
            struct v2f { V2F_SHADOW_CASTER; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata_base v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
