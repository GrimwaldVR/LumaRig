// The Laser Bloom: twelve lasers on swinging arms, each throwing a fan of beams. Where the arms are and where the
// lasers aim is worked out in LumaCore.cginc, so the beams always start at the lenses of the housing.
Shader "LumaRig/Laser Bloom"
{
    Properties
    {
        _Core ("Beam brightness", Range(0, 8)) = 2
        _Hit ("Hit point brightness", Range(0, 20)) = 8
        _Node ("Lens brightness", Range(0, 20)) = 5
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

            float _Core, _Hit, _Node;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 uv0 : TEXCOORD0; // along the beam 0-1 (dot: -1 or 1), side -1 or 1, kind (1 dot, 2 beam), arm
                float4 uv1 : TEXCOORD1; // hub, number of the beam in its fan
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

                float4 beam = LRBeamUse(true); // half the fan, length, beams of each laser, haze response
                float kind = v.uv0.z, arm = v.uv0.w, number = v.uv1.w, count = clamp(round(beam.z), 1, 8), idx = arm / 11;
                float level = LRLevel(idx) * LRUser(_UdonLRUser[1].x);
                if (level < 0.0005 || LRHidden() || (kind == 2 && number > count - 0.5) || kind > 3) return o; // all corners in one point

                float4 look = LRBloomLook();
                float across = kind == 1 || count < 1.5 ? 0 : number / (count - 1) * 2 - 1;
                float sa, ca, sr, cr;
                sincos(across * beam.x * look.z, sa, ca); sincos(look.y, sr, cr);
                float3 d = LRRotX(float3(sa * sr, sa * cr, -ca), look.w);
                d = LRBloomTurn(LRRotY(d, LR_TAU / 4 - look.x), arm);
                float3 nose = LRBloomTurn(LRRotY(float3(0, 0, -0.1), LR_TAU / 4 - look.x), arm); // the lens sits a little in front of the joint
                float scale = length(unity_ObjectToWorld._m01_m11_m21), far = beam.y * scale;
                float3 a = mul(unity_ObjectToWorld, float4(v.uv1.xyz + LRBloomTurn(LRBloomTip(LRBloomOpen(arm)), arm) + nose, 1)).xyz;
                float3 dir = normalize(mul((float3x3)unity_ObjectToWorld, d));

                // two colours take turns within a fan and from arm to arm
                float3 c = LRColor(idx), second = LRP(_LRAccent).rgb, picked;
                bool two = LRSecond(idx, picked);
                if (two || dot(second, 1) > 0.001)
                {
                    bool desk = LRFromVideo() || (LRGrouped() && _UdonLRGroupTint[LRGroup()].a > 0.5) || LRP(_LRAudio).w > 0.5;
                    float3 other = desk ? lerp(c, max(c.r, max(c.g, c.b)), 0.75) : GammaToLinearSpace(second) * LRP(_LRAccent).w;
                    other = two ? picked : other * LRSecondLevel();
                    c = kind == 1 ? (c + other) * 0.5 : fmod(arm + number, 2) > 0.5 ? other : c;
                }
                c *= level * beam.w * (kind == 2 ? 0.7 + 0.5 * LRHash(arm * 9 + number * 1.7) : 1);

                float along = v.uv0.x * far;
                float3 world = kind == 1 ? a : a + dir * along, view = _WorldSpaceCameraPos - world;
                // never thinner than about a pixel and a half, dimmed to match, so far beams do not crawl
                float away = length(view), real = 0.007 * scale, pixel = away * 1.5 / (_ScreenParams.y * abs(UNITY_MATRIX_P._m11)), width = max(real, pixel);
                if (kind == 1)
                {
                    width = max(0.06 * scale, pixel * 5);
                    float3 right = normalize(cross(view, UNITY_MATRIX_V[1].xyz) + 1e-6), up = normalize(cross(right, view));
                    world += (right * v.uv0.x + up * v.uv0.y) * width + view / max(away, 0.1) * 0.03 * scale; // a little in front of the lens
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
                if (i.fx.x == 1) // a lens that shines at you: small core, short rays
                {
                    float2 q = i.uv.xy; float r = dot(q, q);
                    float s = exp(-r * 45) * 2 + exp(-r * 9) * 0.25 + exp(-abs(q.x * q.y) * 260) * exp(-r * 7) * 0.35;
                    float3 c = i.color * s * saturate(1 - r);
                    return float4(c + dot(c, 0.33) * exp(-r * 60), 1);
                }
                float3 rd = normalize(i.world - _WorldSpaceCameraPos), viewPos = mul(UNITY_MATRIX_V, float4(i.world, 1)).xyz;
                float left = saturate(1 - i.uv.z / i.fx.y), fade = left * LRLitAir(i.world, i.block);
                float core = exp(-i.uv.x * i.uv.x * 2.2);
                float3 hit = _WorldSpaceCameraPos + rd * LRSceneDistance(i.screen.xy / i.screen.w, viewPos), l = hit - i.src;
                float off = length(l - i.dir * dot(l, i.dir)) / (i.uv.w * 2.0);
                float spot = exp(-off * off) * _Hit * step(0.3, dot(l, i.dir)) * left * LRLitSurface(hit, i.block);
                [branch] if (spot > 0.002)
                {
                    float3 hn = LRSurfaceNormal(i.screen.xy / i.screen.w, viewPos, 12);
                    spot *= smoothstep(-0.15, 0.1, dot(hn, i.dir) * (dot(hn, rd) > 0 ? 1 : -1));
                }
                float3 c = i.color * (core * fade * LRHaze() * LRFog(i.world) + spot);
                return float4(c + dot(c, 0.33) * core * core * 0.35, 1);
            }
            ENDCG
        }
    }
}
