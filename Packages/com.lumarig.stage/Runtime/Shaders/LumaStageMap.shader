// The live view of the stage on the desk's middle screen. Every fixture draws a tiny copy of itself onto that screen, with the
// same colour, level and movement code as the real light, so the two always agree. Seen from the desk, a little from above.
// Two views, swapped by pressing the screen. The plan has flat shapes, thin lines and no glow, and lights cover
// what is behind them, so nothing adds up to white. The show has soft beams that add up like real ones.
// Drawn after the haze of the room, which would only blur it.
// A third view: the see-through model of the stage above the desk. While it is open, everything draws itself there instead.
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
        float4 _UdonLRHoloO; // the model: where the middle of its floor is, its scale. 0 = closed
        float4 _UdonLRHoloF; // the place in the world that is there
        float4 _UdonLRHoloE; // half its width, its height, half its depth, in meters of the world; how far it has built up, 0 to 1
        float4 _UdonLRHoloP; // the panel that projects it
        float4 _UdonLRHoloB; // the ball: a place in the world, 1 while the picked group follows it

        struct appdata
        {
            float4 vertex : POSITION; // corner -1 to 1
            float4 uv0 : TEXCOORD0;   // lights: kind (0 beam, 1 lens, 2 pool on the floor, 5 a beam of the Laser Bloom: which of its fan, arm), place in a laser fan, emitter index, number of emitters. Scenery: kind 10 line, 11 video, 12 person, 13 line on a moving truss, 14 to 17 the ball, its line to the floor, its mark there and the frame of the model, 18 the light from the panel up to it, 19 what darkens the room behind it, then see StageMap.cs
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

        float3 Model(float3 p) { return _UdonLRHoloO.xyz + (p - _UdonLRHoloF.xyz) * _UdonLRHoloO.w; }
        // how far a beam gets before it leaves the model
        float Room(float3 src, float3 axis)
        {
            float3 r = Right(), f = float3(-r.z, 0, r.x), p = src - _UdonLRHoloF.xyz, e = _UdonLRHoloE.xyz;
            p = float3(dot(p, r), p.y - e.y / 2, dot(p, f)); axis = float3(dot(axis, r), axis.y, dot(axis, f)); e.y /= 2;
            float3 way = (sign(axis) * e - p) / (abs(axis) < 1e-4 ? 1e-4 : axis);
            return max(min(way.x, min(way.y, way.z)), 0);
        }
        float3 Side(float3 at, float3 along) { return normalize(cross(along, _WorldSpaceCameraPos - at) + 1e-7); }

        v2f Draw(appdata v, bool show)
        {
            bool model = _UdonLRHoloO.w > 0; show = show || model; float3 solid = 0, rx = Right(), rz = float3(-rx.z, 0, rx.x);
            float3 eyeX = UNITY_MATRIX_V[0].xyz, eyeY = UNITY_MATRIX_V[1].xyz;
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
            if (kind == 5) // the star, worked out like in LumaLaserBloom.shader. Only in the model: on the flat screen it would cover the rest
            {
                float4 beam = LRBeamUse(true), look = LRBloomLook();
                float arm = v.uv0.z, number = v.uv0.y, count = clamp(round(beam.z), 1, 4), idx = arm / 11, level = LRLevel(idx);
                gone = !model || level < 0.002 || number > count - 0.5;
                float across = count < 1.5 ? 0 : number / (count - 1) * 2 - 1, sa, ca, sr, cr;
                sincos(across * beam.x * look.z, sa, ca); sincos(look.y, sr, cr);
                float3 d = LRBloomTurn(LRRotY(LRRotX(float3(sa * sr, sa * cr, -ca), look.w), LR_TAU / 4 - look.x), arm);
                float3 src = mul(unity_ObjectToWorld, float4(v.uv1.xyz + LRBloomTurn(LRBloomTip(LRBloomOpen(arm)), arm), 1)).xyz, axis = normalize(mul((float3x3)unity_ObjectToWorld, d));
                float len = beam.y * length(unity_ObjectToWorld._m01_m11_m21), end = min(len, Room(src, axis)), h = c.y * 0.5 + 0.5;
                float3 second = LRP(_LRAccent).rgb; color = LRColor(idx);
                bool desk = LRFromVideo() || (LRGrouped() && _UdonLRGroupTint[LRGroup()].a > 0.5);
                if (dot(second, 1) > 0.001 && fmod(arm + number, 2) > 0.5) color = desk ? lerp(color, max(color.r, max(color.g, color.b)), 0.75) : GammaToLinearSpace(second);
                color *= level * 0.55 / max(1, max(color.r, max(color.g, color.b)) * level);
                float3 a3 = Model(src), b3 = Model(src + axis * end); solid = lerp(a3, b3, h) + Side(lerp(a3, b3, h), b3 - a3) * c.x * 0.0007;
                o.at = float4(c.x, h, 1, 1); kind = 0;
            }
            else if (kind < 10)
            {
                float2 pt = LRPanTilt(v.uv3.y, v.uv3.w);
                float4 beam = LRBeamUse(false);
                float scale = length(unity_ObjectToWorld._m01_m11_m21), r0 = v.uv2.w * scale, k = tan(clamp(beam.x, 0.002, 1.2)), len = beam.y * scale;
                float3 dir = v.uv2.xyz;
                if (v.uv0.y > -1.5) // one line of a laser fan
                {
                    float a = v.uv0.y * beam.x + (abs(LRSpin()) > 0.001 ? sin(LRSpin() * LRTime() * LR_TAU) * beam.x * 0.3 : 0);
                    dir = float3(sin(a), -cos(a), 0); k = 0.001; r0 = 0.02;
                }
                float3 src = mul(unity_ObjectToWorld, float4(LRMovePos(v.uv1.xyz, v.uv3.xyz, v.uv3.w, pt), 1)).xyz;
                float3 axis = normalize(mul((float3x3)unity_ObjectToWorld, LRMoveDir(dir, v.uv3.w, pt)));
                float level = LRLevel(v.uv0.z);
                color = LRPartColor(v.uv0.z, v.uv3.w) * level;
                color *= 1.5 / (1 + max(color.r, max(color.g, color.b))); // bright lights stay coloured
                // the group you are working on shows whole beams and where they land, all other lights a short pointer
                bool chosen = LRActive() && _UdonLRConsole.x > -0.5, mine = chosen && LRPicked(LRGroup()), full = mine || show;
                o.mark = mine;
                if (chosen && !mine && !show) color *= 0.3;
                float hit = axis.y < -0.02 ? (_UdonLRMapY.w - src.y) / axis.y : 1e5;
                bool lands = hit > 0 && hit < len;
                float end = lands ? hit : len;
                if (model) { float room = Room(src, axis); if (room < end - 0.05) { end = room; lands = false; } }
                if (kind == 0)
                {
                    if (!full) { float whole = length(Dir(axis * end)), most = v.uv0.y > -1.5 ? 0.3 : 0.2; if (whole > most) { end *= most / whole; lands = false; } }
                    float2 a2 = Dir(axis * end), side = normalize(float2(-a2.y, a2.x) + 1e-6);
                    float h = c.y * 0.5 + 0.5, w = max((r0 + k * h * end) * _UdonLRMapX.w, 0.007);
                    if (!full) w = min(w, 0.02 + 0.1 * h);
                    m = Map(src) + a2 * h + side * c.x * w;
                    if (model)
                    {
                        float3 a3 = Model(src), b3 = Model(src + axis * end); w = max((r0 + k * h * end) * _UdonLRHoloO.w, 0.0012);
                        solid = lerp(a3, b3, h) + Side(lerp(a3, b3, h), b3 - a3) * c.x * w; lands = lands || end < len;
                    }
                    o.at = float4(c.x * w, h, w, lands ? 1 : 0);
                    if (show) color *= 0.5 / (1 + k * 5) / (1 + 0.2 * (v.uv0.w - 1));
                    gone = level < 0.002;
                }
                else if (kind == 1)
                {
                    float size = clamp(r0 * _UdonLRMapX.w * 1.2, 0.012, show ? 0.04 : 0.022);
                    m = Map(src) + c * size * 3;
                    solid = Model(src) + (eyeX * c.x + eyeY * c.y) * clamp(r0 * _UdonLRHoloO.w * 1.2, 0.003, 0.008) * 3;
                    o.at = float4(c * 3, 0, 0);
                }
                else
                {
                    float2 size = max((r0 + k * hit) * _UdonLRMapX.w * float2(1, _UdonLRMapC.w), float2(0.02, 0.006));
                    m = Map(src + axis * hit) + c * size;
                    solid = Model(src + axis * hit) + (rx * c.x + rz * c.y) * max((r0 + k * hit) * _UdonLRHoloO.w, 0.004) + float3(0, 0.001, 0);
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
                float3 a3 = Model(p), b3 = Model(q); solid = lerp(a3, b3, c.y * 0.5 + 0.5) + Side(a3, b3 - a3) * c.x * v.uv2.w * 0.2;
                o.at = float4(c, 0, 0); color = v.uv3.rgb * (model ? 1.6 : 1);
            }
            else if (kind == 11)
            {
                float3 p = v.uv1.xyz + v.uv2.xyz * c.x + float3(0, v.uv2.w * c.y, 0);
                m = Map(p); solid = Model(p);
                o.at = float4(c, 0, 0);
            }
            else if (kind == 19)
            {
                // a side of the frame, and only while it is behind everything in the model
                float3 n = v.uv1.xyz, e = _UdonLRHoloE.xyz * float3(1, 0.5, 1), u = abs(n.y) > 0.5 ? float3(1, 0, 0) : float3(0, 1, 0), w3 = cross(n, u);
                float3 out_ = rx * n.x + float3(0, n.y, 0) + rz * n.z, centre = n * e, p = (n + u * c.x + w3 * c.y) * e; centre.y += e.y; p.y += e.y;
                solid = Model(_UdonLRHoloF.xyz + rx * p.x + rz * p.z + float3(0, p.y, 0));
                float3 middle = Model(_UdonLRHoloF.xyz + rx * centre.x + rz * centre.z + float3(0, centre.y, 0));
                gone = !model || dot(out_, _WorldSpaceCameraPos - middle) > 0; o.at = float4(c, n.y, 0); color = float3(0.001, 0.006, 0.009);
            }
            else if (kind == 18)
            {
                gone = !model; float side = v.uv0.y; // four sides, from the panel to the edges of the floor
                float2 e = side < 0.5 ? float2(c.x, -1) : side < 1.5 ? float2(1, c.x) : side < 2.5 ? float2(-c.x, 1) : float2(-1, -c.x);
                float3 low = _UdonLRHoloP.xyz + (rx * e.x * 0.238 + (rz * 0.966 + float3(0, 0.259, 0)) * e.y * 0.238) * _UdonLRHoloP.w, top = Model(_UdonLRHoloF.xyz + rx * e.x * _UdonLRHoloE.x + rz * e.y * _UdonLRHoloE.z);
                solid = lerp(low, top, c.y * 0.5 + 0.5); o.at = float4(c, 0, 0); color = float3(0.05, 0.4, 0.6);
            }
            else if (kind >= 14)
            {
                gone = !model; float3 b = Model(_UdonLRHoloB.xyz), foot = Model(float3(_UdonLRHoloB.x, _UdonLRHoloF.y, _UdonLRHoloB.z)); float on = _UdonLRHoloB.w;
                color = lerp(float3(0.25, 0.45, 0.6), float3(1, 0.5, 0.06), on) * (0.45 + 0.55 * on);
                o.at = float4(c * 3, 0, 0);
                if (kind == 14) solid = b + (eyeX * c.x + eyeY * c.y) * 0.024 * 3;
                else if (kind == 15) { solid = lerp(foot, b, c.y * 0.5 + 0.5) + Side(b, float3(0, 1, 0)) * c.x * 0.0008; color *= 0.5; }
                else if (kind == 16) { solid = foot + (rx * c.x + rz * c.y) * 0.026 + float3(0, 0.0015, 0); o.at = float4(c, 0, 0); color *= 0.8; }
                else
                {
                    float3 p = v.uv1.xyz * _UdonLRHoloE.xyz, q = v.uv2.xyz * _UdonLRHoloE.xyz;
                    p = Model(_UdonLRHoloF.xyz + rx * p.x + rz * p.z + float3(0, p.y, 0)); q = Model(_UdonLRHoloF.xyz + rx * q.x + rz * q.z + float3(0, q.y, 0));
                    solid = lerp(p, q, c.y * 0.5 + 0.5) + Side(p, q - p) * c.x * 0.0009; color = v.uv3.rgb;
                }
            }
            else
            {
                int who = (int)round(v.uv0.y);
                float4 p = who < 0 ? _UdonLRTarget : _UdonLRGroupAim[max(who, 0)];
                gone = p.w < 0.5 || (who >= 0 && distance(p.xyz, _UdonLRTarget.xyz) < 0.3);
                m = Map(p.xyz) + c * 0.06; solid = Model(p.xyz) + (eyeX * c.x + eyeY * c.y) * 0.012; color = float3(1, 0.62, 0.12);
                o.at = float4(c, 0, 0);
            }
            float aspect = length(_UdonLRMapX.xyz) / length(_UdonLRMapY.xyz);
            o.screen = float2(m.x / aspect, m.y);
            o.color = float4(color, kind);
            if (model)
            {
                // height in the model, and in meters for the scan lines. Now and then a thin slice of it slips to the side
                float high = (solid.y - _UdonLRHoloO.y) / max(_UdonLRHoloE.y * _UdonLRHoloO.w, 1e-4), tick = floor(LRTime() * 9);
                solid += rx * 0.004 * step(0.982, LRHash(tick)) * (1 - smoothstep(0, 0.12, abs(high - LRHash(tick + 7))));
                o.screen = float2(high, solid.y);
            }
            if (model) { if (!gone) o.pos = mul(UNITY_MATRIX_VP, float4(solid, 1)); return o; }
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

        // What makes it a hologram: it builds up from the floor behind a bright edge, scan lines run through it, and everything has a touch of cyan.
        float3 Hologram(float3 c, v2f i, int kind, float fine) // fine: how much the height changes from pixel to pixel
        {
            float t = _Time.y, grown = _UdonLRHoloE.w;
            float line_ = i.screen.y * 1047, clear = saturate(1.4 - fine * 1047 / 2.2);
            float scan = 1 - 0.3 * clear * (0.5 + 0.5 * sin(line_ - t * 5));
            float sweep = 1 + 0.5 * (1 - smoothstep(0, 0.05, abs(i.screen.x - frac(t * 0.11) * 1.3))); // a slow brighter band on its way up
            if (kind == 18)
            {
                float h = i.at.y * 0.5 + 0.5, rays = 0.55 + 0.45 * sin(i.at.x * 23 + sin(t * 0.7) * 2) * sin(i.at.x * 9 - t * 0.5);
                return c * grown * 0.16 * rays * lerp(1, 0.25, h) * scan;
            }
            if (kind == 19) return c;
            if (kind == 14) return c * saturate(grown * 4 - 3); // what you grab stays plain
            float edge = grown * 1.2 - i.screen.x; // above the edge nothing is there yet
            c = lerp(c, dot(c, 0.4) * float3(0.3, 0.9, 1.15), kind == 11 ? 0.45 : 0.2);
            c *= scan * sweep * (1 - 0.07 * step(0.93, LRHash(floor(t * 14))));
            float glow = grown < 1 ? 1 - smoothstep(0, 0.07, edge) : 0;
            return (c + glow * (c * 2 + float3(0.02, 0.12, 0.17))) * step(0, edge);
        }

        float4 Show(v2f i)
        {
            int kind = (int)round(i.color.w);
            float3 c = i.color.rgb; float fine = fwidth(i.screen.y);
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
            else if (kind == 14)
            {
                float r = length(i.at.xy); // a small sphere with a glow
                float round = sqrt(saturate(1 - r * r));
                c = c * (smoothstep(1.03, 0.97, r) * (0.35 + 0.9 * round) + 0.4 * pow(saturate(1 - r / 3), 3)) + smoothstep(0.35, 0, length(i.at.xy - float2(-0.35, 0.4))) * 0.6;
            }
            else if (kind == 16) { float r = length(i.at.xy); c *= smoothstep(0.16, 0.05, abs(r - 0.8)) + smoothstep(0.2, 0.1, r); }
            if (_UdonLRHoloO.w > 0) c = Hologram(c, i, kind, fine) * (kind == 11 ? 0.6 : 1);
            return float4(c * _Glow, kind == 19 ? (i.at.z < -0.5 ? 0.45 : 0.55) * _UdonLRHoloE.w : 0);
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
                if (_UdonLRHoloO.w <= 0 && max(abs(i.screen.x), abs(i.screen.y)) > 0.995) discard;
                return _UdonLRMapO.w > 1.5 || _UdonLRHoloO.w > 0 ? Show(i) : Plan(i);
            }
            ENDCG
        }
    }
}
