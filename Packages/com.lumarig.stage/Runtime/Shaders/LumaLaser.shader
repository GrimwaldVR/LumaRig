// Laser beams and laser sheets in one instanced draw call. Beams stop at solid objects and leave a hot spot there.
Shader "LumaRig/Laser"
{
    Properties
    {
        _Core ("Beam brightness", Range(0, 8)) = 2
        _Hit ("Hit point brightness", Range(0, 20)) = 8
        _Sheet ("Sheet brightness", Range(0, 4)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent+110" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Pass
        {
            Blend One One, Zero One
            ZWrite Off ZTest LEqual Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            #include "LumaCore.cginc"

            float _Core, _Hit, _Sheet;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 uv0 : TEXCOORD0; // index along the pattern 0-1, along the beam 0-1, side (-1, 1, or 0 for sheets), beam number
                float4 uv1 : TEXCOORD1; // aperture position
                float4 uv3 : TEXCOORD3; // pivot, part
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 screen : TEXCOORD0;
                float3 world : TEXCOORD1;
                float4 uv : TEXCOORD2; // side, metres along, pattern index, width
                nointerpolation float3 src : TEXCOORD3;
                float3 dir : TEXCOORD4;
                float3 color : TEXCOORD5;
                nointerpolation float2 fx : TEXCOORD6; // is sheet, length
                nointerpolation float4 block : TEXCOORD7;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Direction (and aperture offset) of beam t for a pattern. Rest direction is -Y.
            float3 Pattern(int mode, float t, float num, float spread, float count, inout float3 src)
            {
                float time = LRSongTime() * LRTuneA().z, spin = LRP(_LRFx).y * time * LR_TAU;
                float a = (t * 2 - 1) * spread, z = 0;
                if (mode == 1 || mode == 9) { float p = t * LR_TAU + spin; return float3(sin(spread) * cos(p), -cos(spread), sin(spread) * sin(p)); } // tunnel
                if (mode == 2 || mode == 10) z = sin(t * LR_TAU * 1.5 + time * 2) * 0.25 * spread;                      // wave
                if (mode == 3) { float k = floor(time * 2), p = LRHash(num + k * 13) * LR_TAU, r = spread * sqrt(LRHash(num * 3.1 + k)); return float3(sin(r) * cos(p), -cos(r), sin(r) * sin(p)); } // burst
                if (mode == 5) { float w = ceil(sqrt(count)); float2 g = (float2(fmod(num, w), floor(num / w)) / max(w - 1, 1) * 2 - 1) * spread * 0.7; return LRRotY(normalize(float3(g.x, -1, g.y)), spin); } // grid
                if (mode == 7) { src.x += (t * 2 - 1) * 0.48; return float3(0, -1, 0); }                                // parallel bar
                float3 d = normalize(float3(sin(a), -cos(a), z));
                if (mode == 4) d = LRRotY(d, spin + fmod(num, 2) * LR_TAU / 4);                                        // cross
                else if (mode == 6) d = LRRotX(d, sin(time * 1.5) * 0.5 * (fmod(num, 2) * 2 - 1));                     // scissor
                else d = LRRotY(d, spin);
                return d;
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float4 beam = LRBeamUse(true); // half spread, length, beam count, haze response
                int mode = LRLaserMode(0);
                bool sheet = abs(v.uv0.z) < 0.5, wantSheet = mode >= 8;
                float count = max(beam.z, 1), num = v.uv0.w;
                float t = sheet ? v.uv0.x : (count > 1.5 ? num / (mode == 1 ? count : count - 1) : 0.5);
                float2 pt = LRPanTilt(v.uv3.y);
                float scale = length(unity_ObjectToWorld._m01_m11_m21);
                float3 src = v.uv1.xyz;
                float3 dir = Pattern(mode, t, num, beam.x, count, src);
                src = mul(unity_ObjectToWorld, float4(LRMovePos(src, v.uv3.xyz, v.uv3.w, pt), 1)).xyz;
                dir = normalize(mul((float3x3)unity_ObjectToWorld, LRMoveDir(dir, v.uv3.w, pt)));

                float along = v.uv0.y * beam.y * scale;
                float3 world = src + dir * along;
                float3 view = _WorldSpaceCameraPos - world;
                // never thinner than about a pixel and a half, dimmed to match, so far beams do not crawl
                float real = 0.012 * scale, pixel = length(view) * 1.5 / (_ScreenParams.y * abs(UNITY_MATRIX_P._m11));
                float width = max(real, pixel);
                if (!sheet) world += normalize(cross(dir, view) + 1e-6) * v.uv0.z * width * 2.5;

                float level = LRLevel(t);
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                if (sheet != wantSheet || level < 0.0005 || LRHidden() || (!sheet && num > count - 0.5)) o.pos = float4(0, 0, 0, 0);
                o.screen = ComputeScreenPos(o.pos);
                o.world = world;
                o.uv = float4(v.uv0.z * 2.5, along, t, width);
                o.src = src;
                o.dir = dir;
                o.color = LRColor(t) * LRUser(_UdonLRUser[1].x) * level * beam.w * (sheet ? _Sheet : _Core * saturate(real / width + 0.25));
                o.block = LRBlockData();
                o.fx = float2(sheet ? 1 : 0, beam.y * scale);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 rd = normalize(i.world - _WorldSpaceCameraPos);
                float fade = saturate(1 - i.uv.y / i.fx.y) * LRLitAir(i.world, i.block);
                float haze = LRHaze();
                float3 gn = cross(ddx(i.world), ddy(i.world));
                float scene = LRSceneDistance(i.screen.xy / i.screen.w, mul(UNITY_MATRIX_V, float4(i.world, 1)).xyz);
                float3 hit = _WorldSpaceCameraPos + rd * scene;
                if (i.fx.x > 0.5)
                {
                    float t = LRTime();
                    float3 p = i.world * 1.4 + float3(t * 0.25, 0, t * 0.15);
                    p += sin(p.yzx * 1.7 + t * 0.3) * 0.7; // swirl
                    float smoke = 0.5 + 0.5 * sin(p.x * 1.9 + sin(p.z * 2.3)) * cos(p.y * 1.6 + p.z * 1.3);
                    float grazing = 1 / max(abs(dot(normalize(gn + 1e-12), rd)), 0.12); // a thin sheet is brighter edge on
                    return float4(i.color * haze * fade * (0.1 + smoke * smoke) * grazing * 0.12 / (0.6 + 0.25 * i.uv.y), 1);
                }
                float core = exp(-i.uv.x * i.uv.x * 2.2);
                float3 l = hit - i.src;
                float3 dir = normalize(i.dir);
                float off = length(l - dir * dot(l, dir)) / (i.uv.w * 2.0);
                float spot = exp(-off * off) * _Hit * step(0.05, dot(l, dir)) * saturate(1 - i.uv.y / i.fx.y) * LRLitSurface(hit, i.block);
                [branch] if (spot > 0.002)
                {
                    float3 hn = LRSurfaceNormal(i.screen.xy / i.screen.w, mul(UNITY_MATRIX_V, float4(i.world, 1)).xyz, 12);
                    spot *= smoothstep(-0.15, 0.1, dot(hn, dir) * (dot(hn, rd) > 0 ? 1 : -1));
                } // only the side of the surface that the laser strikes
                float hot = core * core * 0.35; // white-hot centre
                float3 c = i.color * (core * fade * haze * LRFog(i.world) + spot);
                return float4(c + dot(c, 0.33) * hot, 1);
            }
            ENDCG
        }
    }
}
