// Before the beams: keeps the picture, clears a corner of it for them, and works out which way every surface faces. See LumaCore.
Shader "Hidden/LumaRig/Haze Start"
{
    SubShader
    {
        Tags { "Queue"="Transparent+101" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        GrabPass { "_LRScreen" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off ColorMask RGB

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            #include "LumaCore.cginc"

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float2 at = (v.vertex.xy + 0.5) * 2 * LRSmall() / LREye(); // the corner that holds the fields
                o.pos = float4((at * 2 - 1) * float2(1, LR_ROWS), 0.5, 1);
                if (!LRShrunk() || LRHidden()) o.pos = 0;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p = i.pos.xy - LREyeStart(), n = LRSmall();
                bool2 second = p >= n;
                if (!second.y) return second.x ? 1 / 16.0 : 0;
                // which full-size pixel this one stands for: the nearest or the farthest it covers
                float2 cell = floor(p - n * (second.x ? 1 : float2(0, 1))), step1 = LREye() / n; p = (cell + 0.5) * step1;
                int many = (int)ceil(step1.x - 0.01); bool nearest = ((int)(cell.x + cell.y) & 1) == 0;
                float best = nearest ? 0 : 1e9; float2 pick = 0;
                [loop] for (int k = 0; k < many * many; k++)
                {
                    float2 o = ((float2(k % (uint)many, k / (uint)many) + 0.5) / many - 0.5) * step1;
                    float w = LRInvDepth(LRSnap(LRPixelToScreen(p + o)), LRPixelToDirection(p + o));
                    if (nearest ? w > best * 1.002 : w < best * 0.998) { best = w; pick = o; }
                }
                pick = clamp(round(pick * 32) / 32, -3.9, 3.9);
                if (second.x) return float4((pick + 4) / 8, 0, 0);
                p += pick;
                float2 uv = LRPixelToScreen(p), d = LRPixelToDirection(p);
                if (LRInvDepth(LRSnap(uv), d) < 0.002) return 0.5;
                return float4(LRSurfaceNormal(uv, float3(d, -1), 28) * 0.5 + 0.5, 0);
            }
            ENDCG
        }
        GrabPass { "_LRNormals" }
    }
}
