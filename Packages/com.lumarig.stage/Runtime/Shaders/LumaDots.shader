// Mirror ball and star projector: moving dots on every surface within reach, drawn from one box.
Shader "LumaRig/Dots"
{
    Properties
    {
        _Density ("Dots per quarter turn", Range(4, 40)) = 22
        _Size ("Dot size", Range(0.05, 0.6)) = 0.2
        _Bright ("Brightness", Range(0, 8)) = 2
    }
    SubShader
    {
        Tags { "Queue"="Transparent+90" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Pass
        {
            Blend One SrcAlpha, Zero One
            ZWrite Off ZTest Always Cull Front

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            #include "LumaCore.cginc"
            float _Density, _Size, _Bright;

            struct appdata { float4 vertex : POSITION; float4 uv1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 screen : TEXCOORD0;
                float3 world : TEXCOORD1;
                nointerpolation float4 src : TEXCOORD2;   // centre, radius
                nointerpolation float4 color : TEXCOORD3; // rgb, spin angle
                nointerpolation float rainbow : TEXCOORD4;
                nointerpolation float4 block : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float scale = length(unity_ObjectToWorld._m01_m11_m21), radius = LRP(_LRBeam).y * scale, level = LRLevel(0.5);
                float3 src = mul(unity_ObjectToWorld, float4(v.uv1.xyz, 1)).xyz;
                o.world = src + v.vertex.xyz * radius;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                if (level < 0.0005 || LRHidden()) o.pos = float4(0, 0, 0, 0);
                o.screen = ComputeScreenPos(o.pos);
                o.src = float4(src, radius);
                o.color = float4(LRColor(0.5) * LRUser(_UdonLRUser[1].y) * level, LRPanTilt(0).x);
                o.block = LRBlockData();
                o.rainbow = round(LRP(_LRAudio).w) == 5;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 rd = normalize(i.world - _WorldSpaceCameraPos);
                float scene = LRSceneDistance(i.screen.xy / i.screen.w, mul(UNITY_MATRIX_V, float4(i.world, 1)).xyz);
                float3 l = _WorldSpaceCameraPos + rd * scene - i.src.xyz;
                float dist = length(l);
                if (scene > 9000 || dist > i.src.w || dist < 0.3) discard;
                float3 d = LRRotY(l / dist, -i.color.w);
                // rows of mirrors: fewer per row toward the poles, like the real ball
                float row = asin(clamp(d.y, -1, 1)) / 1.5708 * _Density, r = floor(row);
                float per = max(3, round(4 * _Density * cos((r + 0.5) / _Density * 1.5708)));
                float col = (atan2(d.z, d.x) / LR_TAU + 0.5) * per + LRHash(r);
                float2 cell = float2(floor(col), r), f = float2(frac(col), row - r) - 0.5;
                f += (float2(LRHash2(cell), LRHash2(cell + 7.7)) - 0.5) * 0.35;
                float dot1 = smoothstep(_Size, _Size * 0.55, length(f)) * (0.4 + 0.6 * LRHash2(cell + 3.1));
                float fade = saturate(1 - dist / i.src.w);
                float3 c = i.color.rgb;
                if (i.rainbow > 0.5) c = LRHue(LRHash2(cell + 1.3)) * dot(c, 0.33) * 2;
                dot1 *= fade;
                if (dot1 < 0.002) discard;
                float3 n = LRSurfaceNormal(i.screen.xy / i.screen.w, mul(UNITY_MATRIX_V, float4(i.world, 1)).xyz, 12);
                n *= dot(n, rd) > 0 ? -1 : 1;
                c *= dot1 * _Bright * LRLitSurface(l + i.src.xyz, i.block) * smoothstep(-0.15, 0.1, dot(n, -l) / dist); // only surfaces that face the ball
                return float4(c * 0.25, 1 + min(dot(c, 0.33) * 3, 10));
            }
            ENDCG
        }
    }
}
