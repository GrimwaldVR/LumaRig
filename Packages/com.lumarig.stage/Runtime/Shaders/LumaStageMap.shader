// The live view of the stage on the desk's middle screen. Every fixture draws a tiny copy of itself onto that screen, with the
// same colour, level and movement code as the real light, so the two always agree. Seen from the desk, a little from above.
// Two views, swapped by pressing the screen. The plan has flat shapes, thin lines and no glow, and lights cover
// what is behind them, so nothing adds up to white. The show has soft beams that add up like real ones.
// Drawn after the haze of the room, which would only blur it.
// Everything folds to nothing when no desk is there or the camera is far from it.
Shader "LumaRig/Stage Map"
{
    Properties { _Glow ("Brightness", Range(0, 3)) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent+106" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        ZWrite Off ZTest LEqual Cull Off ColorMask RGB

        CGINCLUDE
        #include "LumaCore.cginc"
        float _Glow;
        // written by LumaConsole
        float4 _UdonLRMapO; // middle of the screen, 1 = plan, 2 = show
        float4 _UdonLRMapX; // from there to its right edge, screen half heights per metre
        float4 _UdonLRMapY; // from there to its top edge, height of the stage floor
        float4 _UdonLRMapC; // what is in the middle of the view, how much depth moves things up
        float4 _UdonLRConsole; // selected group

        struct appdata
        {
            float4 vertex : POSITION; // corner -1 to 1
            float4 uv0 : TEXCOORD0;   // lights: kind (0 beam, 1 lens, 2 pool on the floor), place in a laser fan, emitter index, number of emitters. Scenery: kind 10 line, 11 video, 12 person, 13 line on a moving truss, then see StageMap.cs
            float4 uv1 : TEXCOORD1;   // emitter position. Scenery: world position
            float4 uv2 : TEXCOORD2;   // emitter direction, lens radius. Scenery: other end of a line, thickness
            float4 uv3 : TEXCOORD3;   // pivot, part. Scenery: colour
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct v2f
        {
            float4 pos : SV_POSITION;
            float4 at : TEXCOORD0;    // position on the shape, its half width here, how bright a beam this wide is
            nointerpolation float4 color : TEXCOORD1; // rgb, kind
            float2 screen : TEXCOORD2; // -1 to 1 on the desk screen
            nointerpolation float mark : TEXCOORD3; // selected
            UNITY_VERTEX_OUTPUT_STEREO
        };

        float3 Right() { return normalize(float3(_UdonLRMapX.x, 0, _UdonLRMapX.z)); }
        float2 Dir(float3 d) { float3 r = Right(), f = float3(-r.z, 0, r.x); return float2(dot(d, r), d.y + dot(d, f) * _UdonLRMapC.w) * _UdonLRMapX.w; }
        float2 Map(float3 p) { return Dir(p - _UdonLRMapC.xyz); }

        v2f Draw(appdata v, bool show)
        {
            v2f o;
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_INITIALIZE_OUTPUT(v2f, o);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.pos = 0;
            [branch] if (_UdonLRMapO.w < 0.5 || distance(_WorldSpaceCameraPos, _UdonLRMapO.xyz) > 14) return o;

            int kind = (int)round(v.uv0.x);
            float2 c = v.vertex.xy, m = 0;
            float3 color = 0;
            bool gone = false;
            if (kind < 10)
            {
                float2 pt = LRPanTilt(v.uv3.y);
                float4 beam = LRP(_LRBeam);
                float scale = length(unity_ObjectToWorld._m01_m11_m21), r0 = v.uv2.w * scale, k = tan(clamp(beam.x, 0.002, 1.2)), len = beam.y * scale;
                float3 dir = v.uv2.xyz;
                if (v.uv0.y > -1.5) // one line of a laser fan
                {
                    float a = v.uv0.y * beam.x + (abs(LRP(_LRFx).y) > 0.001 ? sin(LRP(_LRFx).y * LRTime() * LR_TAU) * beam.x * 0.3 : 0);
                    dir = float3(sin(a), -cos(a), 0); k = 0.001; r0 = 0.02;
                }
                float3 src = mul(unity_ObjectToWorld, float4(LRMovePos(v.uv1.xyz, v.uv3.xyz, v.uv3.w, pt), 1)).xyz;
                float3 axis = normalize(mul((float3x3)unity_ObjectToWorld, LRMoveDir(dir, v.uv3.w, pt)));
                float level = LRLevel(v.uv0.z);
                color = LRColor(v.uv0.z) * level;
                color *= 1.5 / (1 + max(color.r, max(color.g, color.b))); // bright lights stay coloured
                // the group you are working on shows whole beams and where they land, all other lights a short pointer
                bool chosen = LRActive() && _UdonLRConsole.x > -0.5, mine = chosen && abs(_UdonLRConsole.x - LRGroup()) < 0.5, full = mine || show;
                o.mark = mine;
                if (chosen && !mine && !show) color *= 0.3;
                float hit = axis.y < -0.02 ? (_UdonLRMapY.w - src.y) / axis.y : 1e5;
                bool lands = hit > 0 && hit < len;
                float end = lands ? hit : len;
                if (kind == 0)
                {
                    if (!full) { float whole = length(Dir(axis * end)), most = v.uv0.y > -1.5 ? 0.3 : 0.2; if (whole > most) { end *= most / whole; lands = false; } }
                    float2 a2 = Dir(axis * end), side = normalize(float2(-a2.y, a2.x) + 1e-6);
                    float h = c.y * 0.5 + 0.5, w = max((r0 + k * h * end) * _UdonLRMapX.w, 0.007);
                    if (!full) w = min(w, 0.02 + 0.1 * h);
                    m = Map(src) + a2 * h + side * c.x * w;
                    o.at = float4(c.x * w, h, w, lands ? 1 : 0);
                    if (show) color *= 0.5 / (1 + k * 5) / (1 + 0.2 * (v.uv0.w - 1));
                    gone = level < 0.002;
                }
                else if (kind == 1)
                {
                    float size = clamp(r0 * _UdonLRMapX.w * 1.2, 0.012, show ? 0.04 : 0.022);
                    m = Map(src) + c * size * 3;
                    o.at = float4(c * 3, 0, 0);
                }
                else
                {
                    float2 size = max((r0 + k * hit) * _UdonLRMapX.w * float2(1, _UdonLRMapC.w), float2(0.02, 0.006));
                    m = Map(src + axis * hit) + c * size;
                    o.at = float4(c, 0, 0);
                    if (show) color *= 0.6 / (1 + k * 3) / (1 + 0.2 * (v.uv0.w - 1));
                    gone = !lands || !full || level < 0.002;
                }
            }
            else if (kind == 10 || kind == 13) // 13: part of a moving truss
            {
                float3 p = v.uv1.xyz, q = v.uv2.xyz;
                if (kind == 13) { p = mul(unity_ObjectToWorld, float4(p, 1)).xyz; q = mul(unity_ObjectToWorld, float4(q, 1)).xyz; }
                float2 a = Map(p), b = Map(q), d = b - a, side = normalize(float2(-d.y, d.x) + 1e-6);
                m = lerp(a, b, c.y * 0.5 + 0.5) + side * c.x * v.uv2.w;
                o.at = float4(c, 0, 0); color = v.uv3.rgb;
            }
            else if (kind == 11)
            {
                m = Map(v.uv1.xyz + v.uv2.xyz * c.x + float3(0, v.uv2.w * c.y, 0));
                o.at = float4(c, 0, 0);
            }
            else
            {
                int who = (int)round(v.uv0.y);
                float4 p = who < 0 ? _UdonLRTarget : _UdonLRGroupAim[max(who, 0)];
                gone = p.w < 0.5 || (who >= 0 && distance(p.xyz, _UdonLRTarget.xyz) < 0.3);
                m = Map(p.xyz) + c * 0.06; color = float3(1, 0.62, 0.12);
                o.at = float4(c, 0, 0);
            }
            float aspect = length(_UdonLRMapX.xyz) / length(_UdonLRMapY.xyz);
            o.screen = float2(m.x / aspect, m.y);
            o.color = float4(color, kind);
            if (!gone) o.pos = mul(UNITY_MATRIX_VP, float4(_UdonLRMapO.xyz + _UdonLRMapX.xyz * o.screen.x + _UdonLRMapY.xyz * m.y, 1));
            return o;
        }

        float Person(float2 q) // head and shoulders
        {
            return 0.9 * max(smoothstep(0.36, 0.28, length(q - float2(0, 0.45))), smoothstep(0.62, 0.54, length(q - float2(0, -0.5))) * step(-0.5, q.y));
        }

        float4 Plan(v2f i)
        {
            int kind = (int)round(i.color.w);
            float3 c = i.color.rgb; float cover = 0, bright = saturate(max(c.r, max(c.g, c.b)) * 1.5); // scenery only adds its faint lines, dim beams hide little
            if (kind == 0) // a line where it points, and a faint flat cone for its width
            {
                float x = abs(i.at.x), px = fwidth(i.at.x), fade = i.at.w > 0.5 ? 1 : saturate((1 - i.at.y) * 2.5);
                float core = smoothstep(0.0025 + px, 0.0025, x), cone = smoothstep(i.at.z, i.at.z - px * 1.5, x);
                c *= fade * max(core * 0.75, cone * 0.12); cover = fade * max(core, cone * 0.2) * bright;
            }
            else if (kind == 1)
            {
                float r = length(i.at.xy), px = fwidth(r);
                float disc = smoothstep(1 + px, 1, r), ring = i.mark * smoothstep(0.3 + px, 0.3, abs(r - 2));
                float3 lamp = max(c * 1.3, 0.05) * disc; // a light that is off is still there
                c = max(lamp, ring * float3(1, 0.5, 0.06)); cover = max(disc, ring); // ring: belongs to the group you are working on
            }
            else if (kind == 2) { float r = length(i.at.xy), px = fwidth(r); float on = max(0.16 * smoothstep(1, 1 - px, r), 0.35 * smoothstep(px * 1.5, 0, abs(r - 1 + px * 1.5))); c *= on; cover = on * bright; } // where it lands
            else if (kind == 11)
            {
                float2 e = abs(i.at.xy); // one plain colour: the average of the picture
                c = LRVideoReady() ? _UdonLRVideoTex.SampleLevel(sampler_LinearClamp, 0.5, 5).rgb * 0.04 : float3(0.006, 0.01, 0.018);
                c += float3(0.02, 0.05, 0.07) * step(0.97, max(e.x, e.y));
            }
            else if (kind == 12) { cover = Person(i.at.xy); c *= cover; }
            return float4(c * _Glow, cover);
        }

        float4 Show(v2f i)
        {
            int kind = (int)round(i.color.w);
            float3 c = i.color.rgb;
            if (kind == 0)
            {
                float x = i.at.x / max(i.at.z, 1e-4), body = saturate(1 - x * x);
                c *= body * sqrt(body) * (i.at.w > 0.5 ? 1 - 0.55 * i.at.y : (1 - i.at.y) * (1 - 0.4 * i.at.y));
            }
            else if (kind == 1)
            {
                float r = length(i.at.xy);
                float3 lamp = c * (smoothstep(1.1, 0.7, r) * 1.4 + 0.35 * pow(saturate(1 - r / 3), 2));
                lamp += 0.05 * smoothstep(1.1, 0.8, r); // a light that is off is still there
                lamp += i.mark * float3(1, 0.5, 0.06) * smoothstep(0.45, 0.2, abs(r - 2)) * 0.9; // belongs to the group you are working on
                c = lamp;
            }
            else if (kind == 2) c *= pow(saturate(1 - dot(i.at.xy, i.at.xy)), 1.2);
            else if (kind == 11)
            {
                float2 uv = i.at.xy * 0.5 + 0.5; float2 e = abs(i.at.xy);
                c = LRVideoReady() ? _UdonLRVideoTex.SampleLevel(sampler_LinearClamp, uv, 0).rgb * 0.13 : float3(0.006, 0.01, 0.018);
                c += float3(0.02, 0.05, 0.07) * step(0.97, max(e.x, e.y));
            }
            else if (kind == 12) c *= Person(i.at.xy);
            return float4(c * _Glow, 0);
        }
        ENDCG

        Pass
        {
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            v2f vert(appdata v) { return Draw(v, _UdonLRMapO.w > 1.5); }
            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (max(abs(i.screen.x), abs(i.screen.y)) > 0.995) discard;
                return _UdonLRMapO.w > 1.5 ? Show(i) : Plan(i);
            }
            ENDCG
        }
    }
}
