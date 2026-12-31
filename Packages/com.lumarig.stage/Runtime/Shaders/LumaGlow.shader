// Fills the light map of the room. Two passes: what every lamp does right now (128 x 3 pixels), then the grid.
Shader "Hidden/LumaRig/Glow"
{
    Properties { _MainTex ("Lamps", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #define LR_LAMPS
        #include "LumaCore.cginc"
        #include "LumaGlow.cginc"
        float4 _UdonLRLampCount; // lamps
        struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
        v2f vert(float4 vertex : POSITION, float2 uv : TEXCOORD0) { v2f o; o.pos = mul(UNITY_MATRIX_VP, float4(vertex.xyz, 1)); o.uv = uv; return o; }
        ENDCG

        Pass // row 0: colour, reach. row 1: place. row 2: direction, tan of half the angle
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            float4 frag(v2f i) : SV_Target
            {
                LRLamp = min((int)(i.uv.x * 128), 127); int row = (int)(i.uv.y * 3);
                if (LRLamp >= (int)_UdonLRLampCount.x) return 0;
                LRLampToWorld = float4x4(_Udon_LRMatX[LRLamp], _Udon_LRMatY[LRLamp], _Udon_LRMatZ[LRLamp], float4(0, 0, 0, 1));
                float3x3 turn = (float3x3)LRLampToWorld; float size = dot(turn._m00_m10_m20, turn._m00_m10_m20);
                float3 at = LRLampToWorld._m03_m13_m23;
                float3x3 back = transpose(turn) / max(size, 1e-6); float3 home = -mul(back, at);
                LRWorldToLamp = float4x4(float4(back[0], home.x), float4(back[1], home.y), float4(back[2], home.z), float4(0, 0, 0, 1));
                float3 spot = _Udon_LRBlockAt[LRLamp].xyz;
                if (row == 0)
                {
                    float3 c = (LRColor(0.1) * LRLevel(0.1) + LRColor(0.5) * LRLevel(0.5) + LRColor(0.9) * LRLevel(0.9)) / 3;
                    return float4(c, LRBeamUse(false).y);
                }
                if (row == 1) return float4(mul(LRLampToWorld, float4(spot, 1)).xyz, 1);
                float2 pt = LRPanTilt(spot.y, 2);
                float3 d = normalize(mul(turn, LRMoveDir(float3(0, -1, 0), 2, pt)));
                return float4(d, tan(clamp(LRBeamUse(false).x, 0.01, 1.3)));
            }
            ENDCG
        }
        Pass // the grid
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            Texture2D<float4> _MainTex;
            float4 frag(v2f i) : SV_Target
            {
                int2 at = (int2)floor(i.uv * LR_GATLAS), tile = at / int2(LR_GX, LR_GZ), cell = at % int2(LR_GX, LR_GZ);
                int channel = tile.y / 4; float3 grid = float3(cell.x, tile.x + (tile.y % 4) * LR_GROW, cell.y);
                float3 p = _UdonLRGlowMin.xyz + (grid + 0.5) / float3(LR_GX, LR_GY, LR_GZ) * _UdonLRGlowSize.xyz;
                float4 sum = 0; int count = min((int)_UdonLRLampCount.x, 128);
                [loop] for (int k = 0; k < count; k++)
                {
                    float4 c = _MainTex.Load(int3(k, 0, 0)); float light = c[channel];
                    if (light < 0.002) continue;
                    float3 lamp = _MainTex.Load(int3(k, 1, 0)).xyz; float4 aim = _MainTex.Load(int3(k, 2, 0));
                    float3 to = lamp - p; float far2 = dot(to, to), far = sqrt(far2) + 1e-4;
                    // spill around the lamp itself
                    float w = 0.16 / (far2 + 0.35) * saturate(1 - far / 9);
                    sum += float4(to / far, 1) * (w * light);
                    // the lit haze of its beam shines to the side
                    float h = clamp(-dot(to, aim.xyz), 0, c.a); float3 line_ = lamp + aim.xyz * h - p; float off = length(line_) + 1e-4, wide = 0.1 + aim.w * h;
                    float v = 0.055 / (off + 0.35 + wide * 0.7) * saturate(1 - off / 7) * (1 - h / max(c.a, 0.1));
                    sum += float4(line_ / off, 1) * (v * light);
                }
                return sum;
            }
            ENDCG
        }
    }
}
