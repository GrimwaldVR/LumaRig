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
        float4 _UdonLRPress;     // last pressed key, time
        float4 _UdonLRMapO;      // live stage view: w = 1 while it runs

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
        float3 GroupColor(int i) { float4 c = _UdonLRGroupTint[i]; if (c.a > 1.5 && LRVideoReady()) return _UdonLRVideoTex.SampleLevel(sampler_LinearClamp, float2((i % 8 + 0.5) / 8, 0.5), 2).rgb; return LRActive() && c.a > 0.5 ? GammaToLinearSpace(c.rgb) : float3(0.55, 0.6, 0.7); }
        int Lead() { return max((int)round(_UdonLRConsole.x), 0); } // group whose settings the keys show

        float Fader(int i)
        {
            if (i >= 100) return LRActive() ? saturate(_UdonLRGroups[i - 100].x) : 0.8; // groups 8-15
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
            if (action == 11) return _UdonLRLocal.x;
            if (action == 14) return LRQuality() == (int)round(value);
            if (action == 15) return LRUser(_UdonLRUser[2].y);
            if (action == 16) return LRUser(_UdonLRUser[2].x);
            if (!LRActive()) return action == 1 && value < 0 ? 1 : 0;
            float4 desk = _UdonLRGroupDesk[Lead()];
            if (action == 1) return abs(_UdonLRConsole.x - value) < 0.5;
            if (action == 2) return _UdonLRGroups[(int)value].x > 0.005;
            if (action == 3) return abs(desk.x - value) < 0.5;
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
            return action < 6 || action > 9 ? lit : lit * lerp(0.12, 1.2, smoothstep(0, 1, 0.5 + 0.5 * cos(LR_TAU * _Time.y)));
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
                if (mode == 8) return float2(0, LRBand(0, 0) * 2 - 1);
                return 0;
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
                    float sel = abs(_UdonLRConsole.x - i) < 0.5 || !LRActive() && i == first;
                    c += float3(1, 0.55, 0.08) * sel * (1 - Box(f, 0.5, float2(0.46, 0.47), 0.01)) * step(0.02, abs(f.x - 0.5));
                }
                else if (mode == 4) // strip above the faders
                {
                    int i = (int)clamp(floor(uv.x * 8), 0, 7) + first; float2 f = float2(frac(uv.x * 8), uv.y);
                    float cell = Box(f, 0.5, float2(0.46, 0.44), 0.02);
                    float3 tint = GroupColor(i); float sel = abs(_UdonLRConsole.x - i) < 0.5 || _UdonLRConsole.x < -0.5;
                    c += cell * lerp(tint * 0.1, tint * 0.85, step(f.x, 0.04 + 0.92 * GroupLevel(i)) * step(f.y, 0.3));
                    c += cell * sel * float3(1, 0.5, 0.05) * step(0.9, f.y);
                }
                else if (mode == 6) // colour sheet: hue across, white at the top. LumaColorPad.cs uses the same layout.
                {
                    float2 q = float2(uv.x / 0.92, uv.y);
                    c = GammaToLinearSpace(lerp(1, LRHue(q.x), saturate((1 - q.y) * 1.1))) * 0.8;
                    float4 use = _UdonLRGroupTint[Lead()];
                    float high = max(use.r, max(use.g, use.b)), low = min(use.r, min(use.g, use.b)), span = high - low;
                    if (uv.x > 0.925) c = use.a > 0.5 ? GroupColor(Lead()) : 0.03;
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
