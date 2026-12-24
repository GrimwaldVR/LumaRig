// LED wall. Shows the video that a player shares or that LumaVideo was given, and a moving test picture otherwise.
Shader "LumaRig/Video Wall"
{
    Properties
    {
        _Brightness ("Brightness", Range(0, 4)) = 1.1
        _Pitch ("Distance between LEDs (m)", Range(0.002, 0.06)) = 0.012
        [Toggle] _Crop ("Fill the wall, cropping the picture", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "LumaVideo.cginc"
            float _Brightness, _Pitch, _Crop;
            struct appdata { float4 vertex : POSITION; float4 uv0 : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                nointerpolation float2 size : TEXCOORD1; // metres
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
                o.uv = v.uv0.xy;
                o.size = float2(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21));
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 led = i.uv * i.size / _Pitch;
                float blur = max(length(ddx(led)), length(ddy(led))); // LEDs per screen pixel
                float2 cell = frac(led) - 0.5;
                float near = saturate(1.4 - blur * 2.2);
                float2 uv = lerp(i.uv, (floor(led) + 0.5) * _Pitch / i.size, near);

                float2 q = uv - 0.5, fit = 1;
                if (LRHasVideo())
                {
                    float2 picture = LRPictureSize();
                    float ratio = (i.size.x / i.size.y) / (picture.x / max(picture.y, 1));
                    fit = (_Crop > 0.5) == (ratio > 1) ? float2(1, 1 / ratio) : float2(ratio, 1);
                }
                q *= fit;
                float3 c = all(abs(q) <= 0.5) ? LRPicture(q + 0.5) : 0;
                float dot1 = smoothstep(0.42, 0.26, length(cell)) * 3.1; // same total light as an even surface
                c = c * lerp(1, dot1, near) * _Brightness + 0.004;
                UNITY_APPLY_FOG(i.fogCoord, c);
                return float4(c, 1);
            }
            ENDCG
        }
        Pass // depth, so beams stop at the wall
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
