// The whole lighting desk in one mesh and one draw call: body, keys, faders, LED strips and live screens.
// Everything that lights up reads the show state from shader globals, so it needs no Udon.
Shader "LumaRig/Console"
{
    Properties
    {
        _Screen ("Screen brightness", Range(0, 3)) = 1
        _Keys ("Key brightness", Range(0, 4)) = 1.2
        _Strip ("Light strip brightness", Range(0, 6)) = 2
        _Fill ("Fill light, keeps the desk readable in dark rooms", Range(0, 2)) = 1.3
        _Reflect ("Reflections", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        CGINCLUDE
        #include "LumaCore.cginc"
        float4 _UdonLRConsole;   // selected group (-1 all), cue, auto cue, someone on stage
        float4 _UdonLRGroupDesk[16]; // colour, motion, pixel effect, speed
        float4 _UdonLRScreen;    // the touch screen of this player: page, part whose colour is edited, its colour number, its slider (+ 10 = at its own setting)
        float4 _UdonLRPress;     // last pressed key, time
        float4 _UdonLRMapO;      // live stage view: w = 1 while it runs
        float4 _UdonLRPreset;    // presets of this player: which are filled (one bit each), the one in use + 1, waiting for a number to save to

        // the truss console, see LumaTrussDesk.cs. Sizes in half heights of its screen, measured from the stage up
        float4 _UdonLRTruss[24];   // 0-7 where a group is: unused, height 0 to 1, lean, tilt. 8-15 where it goes: height, lean, tilt, how far that is
        float4 _UdonLRTrussPart[32]; // every truss: across, half width, lowest, highest place
        float4 _UdonLRTrussKind[32]; // its group on this console, its lights + 100 when round, 1 or -1 when it tilts the other way, how far beside it the number of its group stands (99 = no number)
        float _UdonLRTrussParts;     // how many
        float4 _UdonLRTrussSpot[32]; // the part of the screen its row is drawn in: middle, stage, half width, height. 0 = the whole screen
        float4 _UdonLRTrussDesk;   // number of trusses, the one on the faders (-1 all), shape, on their way
        float4 _UdonLRTrussFader;  // height, lean, tilt, speed
        float4 _UdonLRTrussPreset; // like _UdonLRPreset

        // the performer console, see LumaPerformerDesk.cs
        float4 _UdonLRBackstage;      // this player's spot (0 follow, 1 only me, 2 none), signal that is on + 1, less glare, brightness of the spots
        float4 _UdonLRBackstageColor; // colour number of the spots, 1 while it runs

        float4 _UdonLRCall; // signal from a performer: colour (sRGB), 0 none, 1 noticed, 2 new
        // A bit more than once a second, and slow and soft for players who asked for less strobe.
        float CallNow() { return _UdonLRCall.w < 1.5 ? 0.45 : _UdonLRLocal.x > 0.5 ? 0.55 + 0.35 * sin(_Time.y * 2) : lerp(0.12, 1, smoothstep(-0.25, 0.25, sin(_Time.y * 8))); }

        float4 _UdonLRShow; // the Show page: color scheme (-1 = the look's own), 1 while the autopilot flies, its mood, 1 while this player has the model open
        float4 _UdonLRMusic; // kind of music the autopilot hears, the one picked by hand (0 = by itself): 1 EDM, 2 band, 3 orchestra. z: speed + 1, w: heads float
        float4 _UdonLRPad; // aim pad of the picked group: across, up (0 to 1), 1 = one spot

        struct appdata
        {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
            float4 uv0 : TEXCOORD0; // kind: 0 body, 3 key, 4 screen, 5 strip, 6 fader cap, 7 fader ladder, 8 engraving; then three values
            float4 uv1 : TEXCOORD1; // position on the part 0-1, metal, roughness
            float4 uv2 : TEXCOORD2; // colour (sRGB)
            float4 uv3 : TEXCOORD3; // travel of keys and fader caps
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        float GroupLevel(int i) { return LRActive() ? _UdonLRGroups[i].x : 0.8; }
        float3 GroupColor(int i) { float4 c = _UdonLRGroupTint[i]; if (c.a > 2.5) return LRHue(LRTime() * 0.05 + i * 0.1); if (c.a > 1.5 && LRVideoReady()) return _UdonLRVideoTex.SampleLevel(sampler_LinearClamp, float2((i % 8 + 0.5) / 8, 0.5), 2).rgb; return LRActive() && c.a > 0.5 ? GammaToLinearSpace(c.rgb) : float3(0.55, 0.6, 0.7); }
        int Lead() { return max((int)round(_UdonLRConsole.x), 0); } // group whose settings the keys show

        float4 PartTint() { int i = Lead(), part = (int)round(_UdonLRScreen.y); return part == 1 ? _UdonLRGroupSecond[i] : part == 2 ? _UdonLRGroupRing[i] : part == 3 ? _UdonLRGroupFlash[i] : _UdonLRGroupTint[i]; }

        float Fader(int i)
        {
            if (i >= 130) // sliders of the touch screen
            {
                if (!LRActive()) return i == 135 || i == 137 ? 0 : i == 140 ? 0.8 : 0.5;
                if (i == 140) return saturate(fmod(_UdonLRScreen.w, 10));
                return i < 134 ? _UdonLRGroupTuneA[Lead()][i - 130] : _UdonLRGroupTuneB[Lead()][i - 134];
            }
            if (i == 40 || i == 41) return _UdonLRBackstageColor.y > 0.5 ? saturate(i == 40 ? _UdonLRBackstage.z : _UdonLRBackstage.w) : 0.8; // performer console
            if (i >= 100) return LRActive() ? saturate(_UdonLRGroups[i - 100].x) : 0.8; // groups 8-15
            if (i >= 30) return _UdonLRTrussDesk.x > 0.5 ? _UdonLRTrussFader[i - 30] : 0.5; // truss console
            if (i >= 20) // settings panel
            {
                i -= 20;
                return saturate(LRUser(i < 3 ? _UdonLRUser[0][i + 1] : i < 6 ? _UdonLRUser[1][i - 3] : _UdonLRUser[2].z));
            }
            if (!LRActive()) return i == 11 ? 0 : 0.8;
            if (i < 8) return saturate(_UdonLRGroups[i].x);
            if (i == 8) return saturate(_UdonLRMaster.y);
            if (i == 9) return saturate(_UdonLRMaster.z / 2);
            if (i == 10) return saturate(_UdonLRGroupDesk[Lead()].w / 3);
            return saturate(_UdonLRMaster.w / 20);
        }

        // 1 = on. Numbers match ConsoleBuilder.cs.
        float KeyLit(int action, float value)
        {
            if (action == 18) return _UdonLRConsole.w;
            if (action == 22) return _UdonLRPreset.z;
            if (action == 23) return abs(_UdonLRPreset.y - value - 1) < 0.5 ? 1 : ((int)round(_UdonLRPreset.x) >> (int)round(value)) & 1 ? 0.35 : 0;
            if (action == 29) return LRActive() && abs(_UdonLRGroupLaser[Lead()].x - value) < 0.5;
            if (action == 30) return abs(_UdonLRScreen.x - value) < 0.5;
            if (action == 31) return abs(_UdonLRScreen.y - value) < 0.5;
            if (action == 32) return abs((LRActive() ? _UdonLRGroupPart[Lead()].x : 0) - value) < 0.5;
            if (action == 33) return _UdonLRScreen.w > 9.5;
            if (action == 34) return LRFlashNow();
            if (action == 35) return _UdonLRPicked.y;
            if (action == 36) return LRActive() ? _UdonLRPicked.z : 0;
            if (action == 37) return _UdonLRUser[2].w; // less glare, on the settings panel
            if (action == 41) return abs(_UdonLRPad.z - value) < 0.5;
            if (action == 42) return LRActive() && _UdonLRPad.z < 0.5 && distance(_UdonLRPad.xy, 0.5) < 0.004;
            if (action == 43) return _UdonLRShow.y;
            if (action == 44) return LRActive() && abs(_UdonLRShow.x - value) < 0.5;
            if (action == 45) return 0;
            if (action == 49) return LRActive() ? _UdonLRMusic.w : 0;
            if (action == 48) return LRActive() && abs(_UdonLRMusic.z - 1 - value) < 0.5;
            if (action == 47) return !LRActive() ? 0 : _UdonLRMusic.y > 0.5 ? abs(_UdonLRMusic.y - value) < 0.5 : abs(_UdonLRMusic.x - value) < 0.5 ? 0.45 : 0; // half lit: heard by itself
            if (action == 46) return _UdonLRShow.w;
            if (action == 38) return abs(_UdonLRBackstage.x - value) < 0.5;
            if (action == 39) return abs((_UdonLRBackstageColor.y > 0.5 ? _UdonLRBackstageColor.x : -1) - value) < 0.5;
            if (action == 40) return abs(_UdonLRBackstage.y - 1 - value) < 0.5;
            if (action > 23) // truss console
            {
                bool runs = _UdonLRTrussDesk.x > 0.5;
                if (action == 24) return abs((runs ? _UdonLRTrussDesk.z : 6) - value) < 0.5;
                if (action == 25) return abs((runs ? _UdonLRTrussDesk.y : -1) - value) < 0.5;
                if (action == 26) return runs && _UdonLRTrussDesk.z < -1.5;
                if (action == 27) return _UdonLRTrussPreset.z;
                return abs(_UdonLRTrussPreset.y - value - 1) < 0.5 ? 1 : ((int)round(_UdonLRTrussPreset.x) >> (int)round(value)) & 1 ? 0.35 : 0;
            }
            if (action == 11) return _UdonLRLocal.x;
            if (action == 14) return LRQuality() == (int)round(value);
            if (action == 15) return LRUser(_UdonLRUser[2].y);
            if (action == 16) return LRUser(_UdonLRUser[2].x);
            if (!LRActive()) return action == 1 && value < 0 ? 1 : 0;
            float4 desk = _UdonLRGroupDesk[Lead()];
            if (action == 1) return value < 0 ? _UdonLRConsole.x < -0.5 : LRPicked((int)round(value));
            if (action == 2) return _UdonLRGroups[(int)value].x > 0.005;
            if (action == 3) return abs(_UdonLRScreen.z - value) < 0.5;
            if (action == 4) return abs(desk.y - value) < 0.5;
            if (action == 5) return abs(desk.z - value) < 0.5;
            if (action == 6) return abs(_UdonLRConsole.y - value) < 0.5;
            if (action == 7) return _UdonLRConsole.z;
            if (action == 8) return _UdonLRMaster.y < 0.005;
            if (action == 9) return _UdonLRMaster.w > 0.01;
            if (action == 10) return _UdonLRTarget.w > -0.5; // follower lights
            if (action == 12) return _UdonLRLocal.y;
            return 0;
        }
        float Pressed(float id) { return abs(_UdonLRPress.x - id) < 0.5 ? saturate(1 - (_Time.y - _UdonLRPress.y) * 4) * step(_UdonLRPress.y, _Time.y + 0.1) : 0; }

        // Keys that take over the lights breathe once a second while they are on, so nobody wonders why the show changed.
        float KeyGlow(int action, float value)
        {
            float lit = KeyLit(action, value);
            // SAVE was pressed: it and the numbers blink until one is chosen
            if (action == 22 || (action == 23 && _UdonLRPreset.z > 0.5)) return max(lit * 0.3, _UdonLRPreset.z * lerp(0.15, 1.1, step(0.5, frac(_Time.y * 2))));
            if (action == 27 || (action == 28 && _UdonLRTrussPreset.z > 0.5)) return max(lit * 0.3, _UdonLRTrussPreset.z * lerp(0.15, 1.1, step(0.5, frac(_Time.y * 2))));
            return (action < 6 || action > 9) && action != 36 ? lit : lit * lerp(0.12, 1.2, smoothstep(0, 1, 0.5 + 0.5 * cos(LR_TAU * _Time.y)));
        }

        void Place(inout appdata v)
        {
            if (v.uv0.x > 5.5 && v.uv0.x < 6.5) v.vertex.xyz += v.uv3.xyz * Fader((int)round(v.uv0.y));
            else if (v.uv0.x > 2.5 && v.uv0.x < 3.5) v.vertex.xyz -= v.uv3.xyz * Pressed(v.uv0.w);
        }
        ENDCG

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "UnityLightingCommon.cginc"
            #include "LumaSurface.cginc"
            float _Screen, _Keys, _Strip;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 world : TEXCOORD1;
                nointerpolation float4 kind : TEXCOORD2;
                float4 surface : TEXCOORD3;
                nointerpolation float4 color : TEXCOORD4; // linear rgb, lit
                UNITY_FOG_COORDS(5)
                UNITY_VERTEX_OUTPUT_STEREO
            };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                Place(v);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.kind = v.uv0;
                o.surface = v.uv1;
                float lit = 0;
                if (v.uv0.x > 2.5 && v.uv0.x < 3.5) lit = max(KeyGlow((int)round(v.uv0.y), v.uv0.z), Pressed(v.uv0.w) * 1.5);
                o.color = float4(GammaToLinearSpace(v.uv2.rgb), lit);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            float Box(float2 p, float2 c, float2 h, float soft) { float2 d = abs(p - c) - h; return smoothstep(soft, 0, max(d.x, d.y)); }
            float Line(float d, float w, float soft) { return smoothstep(w + soft, w, abs(d)); }

            // Where a motion program points at time t, -1 to 1.
            float2 MotionPoint(int mode, float t, float seed)
            {
                float a = LR_TAU * t;
                if (mode == 1) return float2(sin(a), 0);
                if (mode == 2) return float2(0, sin(a));
                if (mode == 3) return float2(cos(a), sin(a));
                if (mode == 4) return float2(sin(a), sin(a * 2));
                if (mode == 5) return float2(sin(a * 0.73) + sin(a * 1.37 + 2), sin(a * 0.91 + 1) + sin(a * 1.13)) * 0.5;
                if (mode == 6) return float2(LRHash(floor(t) + seed), LRHash(floor(t) + seed + 3.3)) * 2 - 1;
                if (mode == 7) return float2(cos(a), sin(a) * 0.35);
                if (mode == 8) return float2(0, LRBand(0, 0) * 2 - 1);
                return 0;
            }

            // Digits 1-8 from seven bars, for numbers that move. p from -1 to 1 over the height.
            float Digit(int n, float2 p, float soft)
            {
                static const int bars[9] = { 63, 6, 91, 79, 102, 109, 125, 7, 127 }; // top, right top, right low, bottom, left low, left top, middle
                int b = bars[clamp(n, 0, 8)]; float on = 0; const float w = 0.13;
                float2 a = abs(p);
                float flat = saturate(1 - max(a.x - 0.55, 0) / soft), tall = saturate(1 - max(max(-p.y, p.y - 0.9), 0) / soft), deep = saturate(1 - max(max(p.y, -p.y - 0.9), 0) / soft);
                if (b & 1) on = max(on, flat * Line(p.y - 0.85, w, soft)); if (b & 8) on = max(on, flat * Line(p.y + 0.85, w, soft)); if (b & 64) on = max(on, flat * Line(p.y, w, soft));
                if (b & 2) on = max(on, tall * Line(p.x - 0.42, w, soft)); if (b & 32) on = max(on, tall * Line(p.x + 0.42, w, soft));
                if (b & 4) on = max(on, deep * Line(p.x - 0.42, w, soft)); if (b & 16) on = max(on, deep * Line(p.x + 0.42, w, soft));
                return on;
            }
            // at: x, y, tilt
            float2 TrussAt(float2 p, float3 at) // from its middle, turned with it
            {
                p -= at.xy; float s = sin(at.z), c = cos(at.z);
                return float2(c * p.x + s * p.y, c * p.y - s * p.x);
            }
            // Distance to the outline of a truss, seen from the front and a little from below. around: 1 = ring, 0 = straight
            float TrussLine(float2 q, float lean, float wide, float around)
            {
                if (around < 0.5) return length(float2(max(abs(q.x) - wide, 0), q.y));
                float2 r = float2(wide, wide * max(abs(sin(0.24 + lean)), 0.03)); float k = length(q / r);
                return abs(k - 1) * k / max(length(q / (r * r)), 1e-4);
            }
            float3 TrussScreen(float2 uv, float aspect, float px)
            {
                float2 whole = float2((uv.x - 0.5) * 2 * aspect, uv.y * 2 - 0.3); px *= 2; // 0 is the stage
                float2 p = whole; float line_ = 0;
                float3 c = float3(0.004, 0.006, 0.011) + float3(0.008, 0.01, 0.026) * uv.y, amber = float3(1, 0.5, 0.06), steel = float3(0.2, 0.24, 0.3);
                bool runs = _UdonLRTrussDesk.x > 0.5; int count = runs ? min((int)round(_UdonLRTrussParts), 32) : 3; float chosen = runs ? _UdonLRTrussDesk.y : -1;
                c += float3(0.02, 0.09, 0.13) * step(p.y, 0) * Line(frac(p.x / (1 - p.y * 1.6) * 4) - 0.5, 0.01, 0.04) + float3(0.05, 0.5, 0.75) * 0.6 * Line(p.y, 0.003, px);
                [loop] for (int i = 0; i < count; i++)
                {
                    // without a running world: three rings as an example
                    float4 part = runs ? _UdonLRTrussPart[i] : float4((i - 1) * 0.82, 0.3, 0.55, 1.15), kind = runs ? _UdonLRTrussKind[i] : float4(i, 100, 1, 0);
                    int desk = (int)round(kind.x); if (desk < 0) continue;
                    float4 now = runs ? _UdonLRTruss[desk] : float4(0, 0.5 + 0.37 * sin(LRTime() * 0.5 - i), 0.1, 0.18 * cos(LRTime() * 0.5 - i));
                    float4 goal = runs ? _UdonLRTruss[desk + 8] : 0;
                    now = float4(part.x, lerp(part.z, part.w, now.y), now.z, now.w * kind.z); goal = float4(lerp(part.z, part.w, goal.x), goal.y, goal.z * kind.z, goal.w);
                    float around = kind.y > 50, wide = part.y; int group = (int)round(kind.y - around * 100);
                    bool mine = chosen < -0.5 || abs(chosen - desk) < 0.5;
                    float4 view = runs ? _UdonLRTrussSpot[i] : 0; p = whole - view.xy;
                    if (view.w > 0)
                    {
                        if (abs(p.x) > view.z || p.y < -0.01 || p.y > view.w) continue;
                        line_ = max(line_, Line(p.y, 0.003, px)); // the stage of this row
                    }
                    if (kind.w < 50) c += (mine ? amber : steel * 2) * Digit(desk + 1, (p - float2(now.x + kind.w, now.y + 0.105 + max(kind.w * sin(now.w), 0) + around * (0.03 + wide * 0.3))) / 0.05, px / 0.05); // number above it
                    float2 away = p - float2(now.x, 0); float near = abs(away.x) / max(wide, 0.01);
                    if (near > 1.9) continue;
                    // its way, with an end at the lowest and the highest point
                    float way = Line(away.x, 0.0015, px) * step(part.z, p.y) * step(p.y, part.w) + step(near, 0.16) * (Line(p.y - part.z, 0.002, px) + Line(p.y - part.w, 0.002, px));
                    c += float3(0.05, 0.5, 0.75) * 0.35 * way;
                    float2 q = TrussAt(p, float3(now.xy, now.w));
                    // cables
                    float2 hook = float2(cos(now.w), sin(now.w)) * wide * 0.8;
                    for (int s = -1; s <= 1; s += 2) c += steel * 0.35 * Line(away.x - hook.x * s, 0.001, px) * step(now.y + hook.y * s, p.y);
                    // light of its lamps
                    float3 tint = group >= 0 ? GroupColor(group) * GroupLevel(group) * (LRActive() ? saturate(_UdonLRMaster.y) : 1) : 0.4;
                    for (int k = -1; k <= 1; k++)
                    {
                        float2 b = q - float2(k * wide * 0.7, -0.03); float along = -b.y, w = 0.012 + max(along, 0) * 0.16;
                        c += tint * 0.5 * smoothstep(w, w * 0.2, abs(b.x)) * step(0, along) * saturate(1 - along * 2.2) * step(0, p.y);
                    }
                    // where it goes: a dashed outline
                    if (goal.w > 0.004)
                    {
                        float2 g = TrussAt(p, float3(now.x, goal.x, goal.z));
                        float dash = step(0.45, frac(around > 0.5 ? atan2(g.y / max(abs(sin(0.24 + goal.y)), 0.03), g.x) * 5 : g.x * 22));
                        c += amber * 0.8 * dash * Line(TrussLine(g, goal.y, wide, around), 0.004, px);
                    }
                    float body = Line(TrussLine(q, now.z, wide, around), 0.011, px);
                    c = lerp(c, mine ? amber : steel * 1.6, body);
                }
                c += float3(0.05, 0.5, 0.75) * 0.45 * line_;
                return c;
            }

            float3 Screen(int mode, float2 uv, float aspect, float px, int first) // first: the first group it shows, for the stage view the number of groups
            {
                float t = LRTime();
                float2 p = float2(uv.x * aspect, uv.y);
                float3 c = float3(0.004, 0.006, 0.011), cyan = float3(0.05, 0.5, 0.75);
                if (mode == 1) // stage view. Without a running world: one beam per group as an example
                {
                    c += float3(0.01, 0.012, 0.03) * uv.y;
                    if (_UdonLRMapO.w > 0.5) return c; // the lights of the world draw themselves here, see LumaStageMap
                    float floorLine = 0.16;
                    c += cyan * 0.12 * step(uv.y, floorLine) * Line(frac((uv.x - 0.5) / (0.25 + (floorLine - uv.y) * 2.5) * 4 + 0.5) - 0.5, 0.015, 0.03);
                    c += cyan * 0.5 * Line(uv.y - floorLine, 0.002, px);
                    c += float3(0.12, 0.13, 0.15) * Box(uv, float2(0.5, 0.86), float2(0.46, 0.008), px);
                    for (int i = 0; i < first; i++)
                    {
                        float2 src = float2((0.07 + 0.861 * i / (first - 1)) * aspect, 0.85);
                        int motion = LRActive() ? (int)round(_UdonLRGroupDesk[i].y) : 3;
                        float speed = LRActive() ? max(_UdonLRGroupDesk[i].w, 0.2) : 1;
                        float ang = MotionPoint(motion < 0 ? 3 : motion, t * 0.18 * speed + i * 0.125, i * 7.0).x * 0.45;
                        float2 d = p - src, dir = float2(sin(ang), -cos(ang));
                        float along = dot(d, dir), across = abs(d.x * dir.y - d.y * dir.x), w = 0.008 + max(along, 0) * 0.085;
                        float beam = smoothstep(w, w * 0.2, across) * step(0, along) * saturate(1.15 - along * 0.9) * step(floorLine - 0.03, uv.y);
                        float3 g = GroupColor(i) * GroupLevel(i) * (LRActive() ? saturate(_UdonLRMaster.y) : 1);
                        c += g * (beam * 0.75 + 0.9 * smoothstep(0.02, 0.006, length(d)));
                        float2 spot = src + dir * ((0.85 - floorLine) / max(-dir.y, 0.2));
                        c += g * 0.8 * smoothstep(1, 0, length((p - spot) / float2(0.085, 0.02)));
                    }
                }
                else if (mode == 2) // sound: four bands travelling through time
                {
                    int band = (int)clamp(floor(uv.y * 4), 0, 3);
                    float y = frac(uv.y * 4), v = LRBand(band, 1 - uv.x) * 0.86;
                    float3 tone = LRHue(0.92 - band * 0.17);
                    float bar = step(0.12, frac(uv.x * 48));
                    c += tone * smoothstep(v + 0.02, v, y) * bar * (0.12 + 0.75 * y);
                    c += tone * Line(y - v, 0.02, 0.02) * bar * 1.2;
                    c += 0.05 * Line(y, 0.01, 0.01);
                }
                else if (mode == 3) // pool: what every group is doing
                {
                    float2 g = uv * float2(8, 4); int i = (int)clamp(floor(g.x), 0, 7) + first, row = (int)clamp(floor(g.y), 0, 3);
                    float2 f = frac(g), q = (f - 0.5) * float2(aspect / 8 * 4, 1);
                    float cell = Box(f, 0.5, float2(0.45, 0.43), 0.03);
                    float3 tint = GroupColor(i); float4 desk = _UdonLRGroupDesk[i];
                    float3 tile = float3(0.018, 0.022, 0.032);
                    if (row == 3) tile = lerp(tile, tint, step(f.y, 0.07 + 0.86 * GroupLevel(i)) * 0.8);
                    else if (row == 2) tile = lerp(tile, tint, 0.75 * smoothstep(0.34, 0.31, length(q)));
                    else if (row == 1)
                    {
                        int motion = LRActive() ? (int)round(desk.y) : i % 8; float speed = LRActive() ? desk.w : 1;
                        for (int k = 0; k < 7; k++) { float2 m = MotionPoint(motion, t * 0.3 * speed + i * 0.1 - k * 0.025, i * 7.0) * 0.27; tile += float3(1, 0.55, 0.08) * smoothstep(0.075, 0.03, length(q - m)) * (1 - k / 7.0) * 0.6; }
                        tile += 0.04 * Line(length(q) - 0.36, 0.005, 0.02);
                    }
                    else
                    {
                        float n = floor(f.x * 6), fx = LRActive() ? desk.z : 1 + fmod(i, 4);
                        float on = fx < 0.5 ? 0.6 : fx < 1.5 ? LRChase(n / 5, t) : fx < 2.5 ? pow(0.5 + 0.5 * sin(LR_TAU * (n / 5 * 1.5 - t)), 2) : fx < 3.5 ? step(0.6, LRHash2(float2(n, floor(t * 6)))) : fx < 4.5 ? LRCentre(n / 5, t) : step(abs(n / 5 - 0.5) * 2, LRBand(0, 0));
                        tile += cyan * on * Box(float2(frac(f.x * 6), f.y), 0.5, float2(0.34, 0.24), 0.06);
                    }
                    c += tile * cell;
                    float sel = LRPicked(i) || !LRActive() && i == first;
                    c += float3(1, 0.55, 0.08) * sel * (1 - Box(f, 0.5, float2(0.46, 0.47), 0.01)) * step(0.02, abs(f.x - 0.5));
                }
                else if (mode == 4) // strip above the faders
                {
                    int i = (int)clamp(floor(uv.x * 8), 0, 7) + first; float2 f = float2(frac(uv.x * 8), uv.y);
                    float cell = Box(f, 0.5, float2(0.46, 0.44), 0.02);
                    float3 tint = GroupColor(i); float sel = LRPicked(i) || _UdonLRConsole.x < -0.5;
                    c += cell * lerp(tint * 0.1, tint * 0.85, step(f.x, 0.04 + 0.92 * GroupLevel(i)) * step(f.y, 0.3));
                    c += cell * sel * float3(1, 0.5, 0.05) * step(0.9, f.y);
                }
                else if (mode == 6) // colour sheet: hue across, white at the top. LumaColorPad.cs uses the same layout.
                {
                    float2 q = float2(uv.x / 0.92, uv.y);
                    c = GammaToLinearSpace(lerp(1, LRHue(q.x), saturate((1 - q.y) * 1.1))) * 0.8;
                    float4 use = PartTint();
                    float high = max(use.r, max(use.g, use.b)), low = min(use.r, min(use.g, use.b)), span = high - low;
                    if (uv.x > 0.925) c = use.a > 1.5 ? LRHue(LRTime() * 0.1) : use.a > 0.5 ? GammaToLinearSpace(use.rgb) : 0.03;
                    else if (use.a > 0.5 && use.a < 1.5 && high > 0.01)
                    {
                        float hue = span < 0.001 ? 0 : high == use.r ? frac((use.g - use.b) / span / 6 + 1) : high == use.g ? (2 + (use.b - use.r) / span) / 6 : (4 + (use.r - use.g) / span) / 6;
                        float2 m = (q - float2(hue, 1 - span / high / 1.1)) * float2(aspect * 0.92, 1);
                        float d = length(m);
                        c = lerp(c, 0, Line(d - 0.045, 0.012, px * 1.5)); c = lerp(c, 1, Line(d - 0.036, 0.006, px * 1.5));
                    }
                    if (abs(uv.x - 0.9225) < 0.0035) c = 0;
                    return c;
                }
                else if (mode == 7) c = TrussScreen(uv, aspect, px);
                else if (mode == 11) // aim pad. LumaColorPad.cs reads the same square
                {
                    float2 at = LRActive() ? _UdonLRPad.xy : 0.5, p = uv - at; float spot = step(0.5, _UdonLRPad.z);
                    c = float3(0.003, 0.007, 0.014) + float3(0.004, 0.016, 0.03) * (Line(frac(uv.x * 8 + 0.5) - 0.5, 0.012, px * 8) + Line(frac(uv.y * 8 + 0.5) - 0.5, 0.012, px * 8));
                    c += float3(0.02, 0.12, 0.2) * (Line(uv.x - 0.5, 0.002, px) + Line(uv.y - 0.5, 0.002, px));
                    float2 e = abs(uv - 0.5) - 0.3333; float stage = max(e.x, e.y);
                    c += spot * (float3(0.05, 0.4, 0.6) * Line(stage, 0.003, px) + float3(0.004, 0.02, 0.035) * step(stage, 0)); // the stage, the crowd is below it
                    float3 tone = lerp(float3(0.1, 0.8, 1), float3(1, 0.5, 0.08), spot);
                    for (int k = -2; k <= 2; k++) // five beams, as they stand to each other
                    {
                        float2 from = float2(0.5 + k * 0.16, 0.97), to = spot > 0.5 ? at : float2(from.x + (at.x - 0.5) * 1.2, at.y - 0.02), w = to - from, v = uv - from;
                        float h = saturate(dot(v, w) / max(dot(w, w), 1e-4)); c += tone * 0.16 * Line(length(v - w * h), 0.004 + 0.012 * h, px) * (0.4 + 0.6 * h);
                    }
                    float d = length(p);
                    c += tone * (Line(d - 0.045, 0.006, px) * 1.2 + Line(d, 0.012, px) * 1.4 + exp(-d * 18) * 0.25);
                    return LRActive() && _UdonLRShow.w > 0.5 ? c * 0.12 + float3(0.002, 0.012, 0.018) : c; // steps back while the model rises from it
                }
                else if (mode == 10) return float3(0.004, 0.009, 0.016) + float3(0.02, 0.16, 0.28) * smoothstep(0.9, 1, max(abs(uv.x - 0.5) * 2.06, abs(uv.y - 0.5) * 2.2)) * 0.35; // clock
                else if (mode == 9) // call sign on the lighting desk
                {
                    float on = step(0.5, _UdonLRCall.w); float3 tone = GammaToLinearSpace(_UdonLRCall.rgb);
                    float2 e = abs(uv - 0.5) * 2; float frame = saturate(smoothstep(0.965, 0.98, e.x) + smoothstep(0.8, 0.9, e.y));
                    c = float3(0.006, 0.007, 0.012) + on * tone * CallNow() * lerp(0.35, 1.4, frame);
                    return c;
                }
                else if (mode == 8) // performer console: calm background for its texts
                {
                    c = lerp(float3(0.004, 0.006, 0.014), float3(0.012, 0.008, 0.03), uv.y);
                    c += float3(0.05, 0.25, 0.5) * Line(uv.y - 0.27, 0.0015, px) * smoothstep(0, 0.1, uv.x) * smoothstep(1, 0.9, uv.x);
                    if (_UdonLRBackstage.y > 0.5) c += float3(0.01, 0.12, 0.04) * step(uv.y, 0.268) * (0.6 + 0.4 * sin(_Time.y * 5)); // a signal is on
                }
                else // round meter
                {
                    float2 q = (uv - 0.5) * float2(aspect, 1); float r = length(q), a = atan2(q.x, q.y) / LR_TAU + 0.5;
                    for (int k = 0; k < 4; k++)
                    {
                        float ring = Line(r - (0.42 - k * 0.09), 0.03, 0.008), seg = step(0.2, frac(a * 40));
                        c += LRHue(0.92 - k * 0.17) * ring * seg * (a < LRBand(k, 0) ? 1 : 0.05);
                    }
                    c += float3(1, 0.3, 0.6) * smoothstep(0.1, 0.02, r) * LRBand(0, 0);
                }
                return c * (0.9 + 0.1 * sin(uv.y * 900)) * smoothstep(0, 0.01, uv.x) * smoothstep(1, 0.99, uv.x);
            }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                float kind = i.kind.x; float2 uv = i.surface.xy;
                float px = fwidth(uv.y);
                float3 albedo = i.color.rgb, glow = 0; float metal = i.surface.z, rough = i.surface.w;
                if (kind > 7.5) // engraved logo: lit from the bottom of the cut. uv: depth (0 bottom, 1 front), height along a beam
                {
                    float up = saturate(uv.x), rim = smoothstep(0.78, 0.86, up); // walls end in a bright machined edge
                    float beat = i.kind.y > 0.5 ? lerp(0.22, 1, uv.y) * (0.7 + 0.9 * LRBand(0, 0)) * 1.6 : 1;
                    float light = lerp(0.62, 0.05, sqrt(up)) + 0.5 * exp(-up * 9) * step(0.001, up);
                    glow = lerp(albedo * light * beat, 0.2, rim) * i.kind.z;
                    albedo = lerp(0.03, 0.75, rim); metal = rim; rough = 0.3;
                }
                else if (kind > 6.5) // ladder beside a fader
                {
                    float seg = step(0.22, frac(uv.y * 20)), y = (floor(uv.y * 20) + 0.5) / 20;
                    float3 c = i.kind.y > 19.5 && i.kind.y < 99 ? float3(0.05, 0.55, 0.9) : y > 0.9 ? float3(1, 0.05, 0.02) : y > 0.7 ? float3(1, 0.55, 0.03) : float3(0.05, 0.9, 0.3);
                    albedo = 0.01; glow = c * seg * (y < Fader((int)round(i.kind.y)) ? 1.1 : 0.03) * _Keys;
                }
                else if (kind > 5.5) glow = i.kind.z > 0.5 ? albedo * _Keys : 0; // fader cap, with its bright line
                else if (kind > 4.5) // running light along the edge
                {
                    float t = LRTime(), k = i.kind.y + uv.x * i.kind.z;
                    int g = (int)clamp(floor(frac(k * 0.5) * 8), 0, 7);
                    float3 c = LRActive() && _UdonLRGroupTint[g].a > 0.5 ? GroupColor(g) : LRHue(k * 0.35 - t * 0.06);
                    glow = c * (0.35 + 0.9 * LRBand(0, abs(frac(k * 0.5) - 0.5) * 0.4)) * _Strip; albedo = 0.02;
                    if (i.kind.w > 0.5 && _UdonLRCall.w > 1.5) glow = GammaToLinearSpace(_UdonLRCall.rgb) * CallNow() * 1.6 * _Strip; // lighting desk: a performer calls
                }
                else if (kind > 3.5) { albedo = 0.004; rough = 0.06; metal = 0; glow = Screen((int)round(i.kind.y), uv, i.kind.z, px, (int)round(i.kind.w)) * _Screen; }
                else if (kind > 2.5)
                {
                    float2 e = abs(uv - 0.5) * 2; float edge = smoothstep(0.7, 1, max(e.x, e.y));
                    float face = saturate(dot(n, view) + 0.4);
                    glow = albedo * _Keys * face * lerp(0.07 + 0.05 * edge, 0.75 + 0.6 * edge, saturate(i.color.w)) + saturate(i.color.w - 1) * 0.5;
                    if (abs(i.kind.y - 14) < 0.5 && i.kind.z > 2.5) glow = max(glow, albedo * _Keys * face * 0.35); // Ultra: always red, as a warning
                    albedo = albedo * 0.08 + 0.015; rough = 0.35;
                }
                float3 c = Shade(n, view, albedo, metal, rough) + glow;
                UNITY_APPLY_FOG(i.fogCoord, c);
                return float4(c, 1);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            struct v2f { V2F_SHADOW_CASTER; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                Place(v);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
