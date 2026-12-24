// After the beams: puts the picture back, with their light on surfaces and their haze enlarged over it. See LumaCore.
Shader "Hidden/LumaRig/Haze End"
{
    SubShader
    {
        Tags { "Queue"="Transparent+104" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        GrabPass { "_LRSmall" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off ColorMask RGB

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            #include "LumaCore.cginc"
            LR_GRAB(_LRSmall)

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = float4(v.vertex.xy * 2, 0.5, 1);
                if (!LRShrunk() || LRHidden()) o.pos = 0;
                return o;
            }
            float Depth(float2 p) { return LRInvDepth(LRSnap(LRPixelToScreen(p)), LRPixelToDirection(p)); }
            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 start = LREyeStart(), p = i.pos.xy - start, n = LRSmall(), full = LREye();
                float here = Depth(p);
                // slope of the surface here, so a floor seen at a flat angle counts as one surface
                float4 side = float4(Depth(p + float2(1, 0)) - here, here - Depth(p - float2(1, 0)), Depth(p + float2(0, 1)) - here, here - Depth(p - float2(0, 1)));
                float2 slope = float2(abs(side.x) < abs(side.y) ? side.x : side.y, abs(side.z) < abs(side.w) ? side.z : side.w);
                // Haze takes 4 x 4 pixels. Weights 1-f, 1, 1, f count each of the nine sampling steps of LumaBeam the same, so no
                // pattern is left. Light on surfaces takes the nearest 2 x 2.
                float2 at = p / full * n - 0.5, mid = floor(at), f = at - mid;
                float4 wx = float4(1 - f.x, 1, 1, f.x), wy = float4(1 - f.y, 1, 1, f.y);
                float3 haze = 0, light = 0; float sumH = 0, sumL = 0;
                [unroll] for (int y = 0; y < 4; y++)
                [unroll] for (int x = 0; x < 4; x++)
                {
                    float2 cell = clamp(mid + float2(x - 1, y - 1), 0, n - 1), q = (cell + 0.5) / n * full + LRPick(cell, n);
                    float off = abs(Depth(q) - here - dot(slope, q - p)) / here; // only pixels at the same depth lend their light
                    float h = wx[x] * wy[y] / (0.0025 + off * off);
                    haze += LR_LOAD(_LRSmall, int2(start + cell)).rgb * h; sumH += h;
                    if (x == 0 || x == 3 || y == 0 || y == 3) continue;
                    float l = ((x == 1 ? 1 - f.x : f.x) * (y == 1 ? 1 - f.y : f.y) + 1e-4) / (0.01 + off * off * 40);
                    light += LR_LOAD(_LRSmall, int2(start + cell + float2(n.x, 0))).rgb * l; sumL += l;
                }
                return float4(LR_LOAD(_LRScreen, int2(i.pos.xy)).rgb * (light / sumL * 16) + haze / sumH, 1);
            }
            ENDCG
        }
    }
}
