// The beams of the Laser Star: they jump from mirror to mirror, with a bright dot on every mirror they meet.
// Which mirror comes after which is stored in the mesh (see LaserWeb.cs), so a beam never misses. The mirrors sit on two
// halves that turn against each other, and the ends of every beam turn with their mirror: that folds and opens the web.
Shader "LumaRig/Laser Web"
{
    Properties
    {
        _Core ("Beam brightness", Range(0, 8)) = 2
        _Hit ("Hit point brightness", Range(0, 20)) = 8
        _Node ("Mirror brightness", Range(0, 20)) = 5
        _Hold ("Seconds each pattern stays", Range(1, 30)) = 5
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

            float _Core, _Hit, _Node, _Hold;
            #define LR_WEBS 6

            struct appdata
            {
                float4 vertex : POSITION;
                float4 uv0 : TEXCOORD0; // along the beam 0-1 (dot: -1 or 1), side -1 or 1, kind (0 beam, 1 dot, 2 beam that leaves, 3 thick beam from the laser), pattern
                float4 uv1 : TEXCOORD1; // from: mirror, its part
                float4 uv2 : TEXCOORD2; // to: mirror (or the direction out), its part
                float4 uv3 : TEXCOORD3; // height of the hub, chain, jump, jumps in this chain
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 screen : TEXCOORD0;
                float3 world : TEXCOORD1;
                float4 uv : TEXCOORD2;                    // side (dot: x), dot: y, metres along, width
                nointerpolation float3 src : TEXCOORD3;
                nointerpolation float3 dir : TEXCOORD4;
                float3 color : TEXCOORD5;
                nointerpolation float2 fx : TEXCOORD6;    // kind, length
                nointerpolation float4 block : TEXCOORD7;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float4 beam = LRBeamUse(true), fx = LRP(_LRFx); // ..., length, chains, haze response | pattern, changes, ...
                int mode = LRLaserMode(1);
                float kind = v.uv0.z, chain = v.uv3.y, chains = clamp(beam.z, 1, 32);
                // 11 goes through all patterns, 12 and up stay on one. The first number of the spin makes it change faster or slower.
                float hold = _Hold / (1 + saturate(abs(fx.y)) * 9) / max(LRTuneA().z, 0.02), t = LRSongTime() / (_UdonLRLocal.x > 0.5 ? max(hold, 8) : hold) + LRP(_LRAim).z * LR_WEBS, web = mode - 12, grown = 1;
                if (mode <= 11)
                {
                    web = fmod(floor(t), LR_WEBS);
                    grown = smoothstep(0, 1, frac(t) * hold / (_UdonLRLocal.x > 0.5 ? 2.0 : 0.45)); // the beam runs through the mirrors, one after the other
                }
                float level = LRLevel(frac(chain * 0.28125)) * LRUser(_UdonLRUser[1].x);
                float reach = grown * v.uv3.w - v.uv3.z; // how much of this jump is there already
                if (abs(v.uv0.w - web) > 0.5 || chain > chains - 0.5 || level < 0.0005 || reach <= 0 || LRHidden() || (kind == 1 && reach < 1)) return o; // all corners in one point

                float2 pt = LRPanTilt(v.uv3.x);
                float scale = length(unity_ObjectToWorld._m01_m11_m21);
                float3 pivot = float3(0, v.uv3.x, 0);
                float3 a = mul(unity_ObjectToWorld, float4(LRMovePos(v.uv1.xyz, pivot, v.uv1.w, pt), 1)).xyz, b;
                if (kind == 2) b = a + normalize(mul((float3x3)unity_ObjectToWorld, LRMoveDir(v.uv2.xyz, v.uv2.w, pt))) * beam.y * scale;
                else b = mul(unity_ObjectToWorld, float4(LRMovePos(v.uv2.xyz, pivot, v.uv2.w, pt), 1)).xyz;
                float3 dir = normalize(b - a); float far = distance(a, b);

                // two colours: every second beam takes the second colour, or a pale version of the one picked on the desk
                float3 c = LRColor(frac(chain * 0.28125));
                float4 accent = LRP(_LRAccent);
                float3 picked;
                if (fmod(chain, 2) > 0.5 && LRSecond(0.5, picked)) c = picked;
                else if (fmod(chain, 2) > 0.5 && accent.w > 0)
                {
                    bool desk = LRFromVideo() || (LRGrouped() && _UdonLRGroupTint[LRGroup()].a > 0.5) || LRP(_LRAudio).w > 0.5;
                    c = desk ? lerp(c, max(c.r, max(c.g, c.b)), 0.75) : GammaToLinearSpace(accent.rgb) * accent.w;
                    c *= LRSecondLevel();
                }
                c *= level * beam.w * pow(0.85, v.uv3.z) * (kind == 3 ? 1.3 : 0.45 + 0.85 * LRHash(chain * 1.7)); // every mirror swallows a little, and no two beams are the same

                float along = v.uv0.x * far * min(reach, 1);
                float3 world = kind == 1 ? b : a + dir * along, view = _WorldSpaceCameraPos - world;
                // never thinner than about a pixel and a half, dimmed to match, so far beams do not crawl
                float away = length(view), real = (kind == 3 ? 0.014 : 0.006) * scale, pixel = away * 1.5 / (_ScreenParams.y * abs(UNITY_MATRIX_P._m11)), width = max(real, pixel);
                if (kind == 1)
                {
                    width = max(0.06 * scale, pixel * 5);
                    float3 right = normalize(cross(view, UNITY_MATRIX_V[1].xyz) + 1e-6), up = normalize(cross(right, view));
                    world += (right * v.uv0.x + up * v.uv0.y) * width + view / max(away, 0.1) * 0.03 * scale; // a little in front of its mirror
                    c *= _Node * saturate(0.06 * scale / width + 0.25);
                }
                else
                {
                    world += normalize(cross(dir, view) + 1e-6) * v.uv0.y * width * 2.5;
                    c *= _Core * saturate(real / width + 0.25);
                }
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.screen = ComputeScreenPos(o.pos);
                o.world = world;
                o.uv = kind == 1 ? float4(v.uv0.xy, 0, width) : float4(v.uv0.y * 2.5, 0, along, width);
                o.src = a; o.dir = dir; o.color = c;
                o.block = LRBlockData();
                o.fx = float2(kind, far);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (i.fx.x == 1) // a mirror that is hit: small core, short rays
                {
                    float2 q = i.uv.xy; float r = dot(q, q);
                    float s = exp(-r * 45) * 2 + exp(-r * 9) * 0.25 + exp(-abs(q.x * q.y) * 260) * exp(-r * 7) * 0.35;
                    float3 c = i.color * s * saturate(1 - r);
                    return float4(c + dot(c, 0.33) * exp(-r * 60), 1);
                }
                float core = exp(-i.uv.x * i.uv.x * 2.2), fade = 1, spot = 0;
                if (i.fx.x == 2) // leaves the star: fades with the distance, stops at walls and leaves a dot there
                {
                    float3 rd = normalize(i.world - _WorldSpaceCameraPos), viewPos = mul(UNITY_MATRIX_V, float4(i.world, 1)).xyz;
                    float left = saturate(1 - i.uv.z / i.fx.y);
                    fade = left * LRLitAir(i.world, i.block);
                    float3 hit = _WorldSpaceCameraPos + rd * LRSceneDistance(i.screen.xy / i.screen.w, viewPos), l = hit - i.src;
                    float off = length(l - i.dir * dot(l, i.dir)) / (i.uv.w * 2.0);
                    spot = exp(-off * off) * _Hit * step(0.3, dot(l, i.dir)) * left * LRLitSurface(hit, i.block);
                    [branch] if (spot > 0.002)
                    {
                        float3 hn = LRSurfaceNormal(i.screen.xy / i.screen.w, viewPos, 12);
                        spot *= smoothstep(-0.15, 0.1, dot(hn, i.dir) * (dot(hn, rd) > 0 ? 1 : -1));
                    }
                }
                float3 c = i.color * (core * fade * LRHaze() * LRFog(i.world) + spot);
                return float4(c + dot(c, 0.33) * core * core * 0.35, 1);
            }
            ENDCG
        }
    }
}
