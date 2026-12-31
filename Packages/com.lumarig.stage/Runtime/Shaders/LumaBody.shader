// Fixture housing. Yokes and heads turn on the GPU with the same maths as the beam. Finishes are stored in the
// vertices, lenses are drawn procedurally, and surfaces near a lens pick up its light.
Shader "LumaRig/Fixture Body"
{
    Properties
    {
        _Lens ("Lens brightness", Range(0, 10)) = 3
        _Spill ("Own light on the housing", Range(0, 4)) = 1
        _Fill ("Fill light, keeps housings readable in dark rooms", Range(0, 4)) = 0.5
        _Reflect ("Reflections", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        CGINCLUDE
        #include "LumaCore.cginc"
        struct appdata
        {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
            float4 uv0 : TEXCOORD0; // kind (0 solid, 1 lens, 2 glow), emitter index 0-1, spill, lens type
            float4 uv1 : TEXCOORD1; // lens position, metal, roughness
            float4 uv2 : TEXCOORD2; // colour (sRGB), takes housing colour
            float4 uv3 : TEXCOORD3; // pivot, part
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        void Place(inout appdata v)
        {
            float2 pt = LRPanTilt(v.uv3.y, v.uv3.w);
            [branch] if (LRIsBloom(v.uv3.w))
            {
                v.vertex.xyz = LRBloomPos(v.vertex.xyz, v.uv3.xyz, v.uv3.w); v.normal = LRBloomDir(v.normal, v.uv3.w);
                return;
            }
            v.vertex.xyz = LRMovePos(v.vertex.xyz, v.uv3.xyz, v.uv3.w, pt);
            v.normal = LRMoveDir(v.normal, v.uv3.w, pt);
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
            float _Lens, _Spill;
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 world : TEXCOORD1;
                float4 light : TEXCOORD2;                 // own light rgb, spill
                nointerpolation float2 kind : TEXCOORD3;  // kind, lens type
                float4 surface : TEXCOORD4;               // lens position, metal, roughness
                nointerpolation float3 albedo : TEXCOORD5;
                nointerpolation float4 accent : TEXCOORD6; // background glow rgb, show level
                UNITY_FOG_COORDS(7)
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
                bool lens = v.uv0.x > 0.5 && v.uv0.x < 1.5;
                float part = v.uv3.w;
                if (part > 39.5 && part < 44.5) o.light.rgb = LRUser(_UdonLRUser[1].z) * LRFlashLight(part);
                else if (lens || v.uv0.z > 0) o.light.rgb = LRUser(_UdonLRUser[1].z) * LRPartColor(lens ? v.uv0.y : 0.5, part) * LRLevel(lens ? v.uv0.y : 0.5);
                if (lens) o.light.rgb *= LRSoften(max(o.light.r, max(o.light.g, o.light.b)), 0.2, LRGlare(o.world, o.normal, LRP(_LRBeam).x));
                o.light.a = v.uv0.z;
                o.kind = float2(v.uv0.x, v.uv0.w);
                o.surface = v.uv1;
                float4 housing = LRP(_LRHousing);
                float coat = v.uv2.w;
                o.albedo = GammaToLinearSpace(lerp(v.uv2.rgb, housing.rgb, coat));
                o.surface.z = lerp(v.uv1.z, housing.w, coat);
                o.surface.w = lerp(v.uv1.w, lerp(v.uv1.w, 0.1, housing.w), coat);
                float4 accent = LRP(_LRAccent);
                float show = accent.w * LRShow() * LRUser(_UdonLRUser[1].z);
                float3 back = GammaToLinearSpace(accent.rgb);
                if (LRFromVideo()) back = LRVideoColor(0.5, LRP(_LRAudio).w > 7.5) * max(back.r, max(back.g, back.b));
                float3 picked;
                if (LRSecond(0.5, picked)) back = picked; else back *= LRSecondLevel();
                o.accent = float4(back, show);
                if (part > 19.5 && part < 39.5) { o.accent = LRRingLight(part); o.accent.w *= LRUser(_UdonLRUser[1].z); } // glowing rings
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            // Distance to the bright bars of a honeycomb blinder. n > 0: rays from the middle, n < 0: an inner frame.
            float Bars(float2 p, float n, float size)
            {
                float k = LR_TAU / abs(n), a = atan2(p.y, p.x) + LR_TAU / 4;
                a -= k * floor(a / k + 0.5);
                float2 f = length(p) * float2(cos(a), sin(a));
                if (n > 0) return length(float2(max(abs(f.x - size * 0.54) - size * 0.27, 0), f.y)) - size * 0.075;
                return length(float2(f.x - size * 0.5, max(abs(f.y) - size * 0.5 * tan(k * 0.5) * 0.72, 0))) - size * 0.075;
            }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                float3 dp1 = ddx(i.world), dp2 = ddy(i.world);
                float2 q = i.surface.xy, dq1 = ddx(q), dq2 = ddy(q);
                float nv = saturate(dot(n, view));
                float metal = i.surface.z, rough = clamp(i.surface.w, 0.03, 1);
                float3 albedo = i.albedo, glow = 0;

                if (i.kind.x > 1.5) glow = albedo * 0.6; // displays and status lights
                else if (i.kind.x > 0.5)
                {
                    // look into the lens: shift the picture behind the glass with the view
                    float3 r1 = cross(dp2, n), r2 = cross(n, dp1);
                    r1 *= dot(dp1, r1) < 0 ? -1 : 1; r2 *= dot(dp2, r2) < 0 ? -1 : 1; // same result whichever way up the image is
                    float3 tx = r1 * dq1.x + r2 * dq2.x, ty = r1 * dq1.y + r2 * dq2.y;
                    float inv = rsqrt(max(max(dot(tx, tx), dot(ty, ty)), 1e-20));
                    float2 slant = float2(dot(tx, view), dot(ty, view)) * inv / max(nv, 0.3);
                    float2 deep = q - slant * 0.22;
                    float r = length(q), rd = length(deep), type = i.kind.y;
                    float3 light = i.light.rgb * _Lens;
                    metal = 0; rough = 0.06;
                    if (type < 1.5)      { albedo = float3(0.010, 0.012, 0.022); glow = light * (0.22 + 1.6 * exp(-rd * rd * 5)) * smoothstep(1.35, 0.6, rd + 0.15); }          // clear glass
                    else if (type < 2.5) { float w = frac(r * 9); float2 tilt = q / max(r, 1e-3) * (w - 0.5) * 0.9 * step(0.12, r);                                                     // Fresnel rings
                                           n = normalize(n + (tx * tilt.x + ty * tilt.y) * inv); albedo = 0.05; glow = light * (0.35 + 0.5 * w) * (0.35 + 1.2 * exp(-rd * rd * 3)); }
                    else if (type < 3.5) { float2 g = q * 9; g.x += 0.5 * fmod(abs(floor(g.y)), 2); float2 c = frac(g) - 0.5; float bump = 1 - dot(c, c) * 2.4;                          // PAR bulb: pressed glass over a mirror
                                           n = normalize(n + (tx * c.x + ty * c.y) * inv * 0.7); albedo = lerp(0.32, 0.1, bump); metal = 0.7; rough = 0.16; glow = light * (0.12 + 0.4 * bump * bump + 1.3 * exp(-rd * rd * 6)); }
                    else if (type < 4.5) { float chip = smoothstep(0.38, 0.2, rd), petal = 0.5 + 0.5 * cos(atan2(deep.y, deep.x) * 6);                                                   // LED optic
                                           albedo = lerp(float3(0.09, 0.09, 0.1), float3(0.5, 0.5, 0.35), chip * 0.7); glow = light * (0.07 + 0.22 * petal * smoothstep(1, 0.45, rd) + 1.8 * chip) * smoothstep(1.02, 0.9, r); }
                    else if (type < 5.5) { float coil = smoothstep(0.16, 0.05, abs(deep.y)) * smoothstep(0.42, 0.3, abs(deep.x));                                                        // lamp with filament
                                           albedo = lerp(0.45, 0.2, r); metal = 0.8; rough = 0.2; glow = light * (0.12 + 0.5 * exp(-rd * rd * 4) + 2.6 * coil); }
                    else if (type < 6.5) { float2 c = frac(q * 80) - 0.5; float dot1 = lerp(smoothstep(0.36, 0.26, max(abs(c.x), abs(c.y))), 0.4, saturate((abs(ddx(q.x)) + abs(ddy(q.y)) + abs(ddx(q.y)) + abs(ddy(q.x))) * 80 - 0.4));                                                   // LED board behind glass, size in metres
                                           albedo = lerp(0.03, float3(0.42, 0.4, 0.22), dot1); glow = light * (0.18 + 0.9 * dot1); }
                    else if (type > 10.5) {                                                                                                                                               // flash panel: amber lamps behind a wire honeycomb, size in metres
                        float2 g = q / 0.0165, s = float2(1, 1.7320508);
                        float2 ga = g - s * floor(g / s + 0.5), gb = g - s * 0.5; gb -= s * floor(gb / s + 0.5);
                        float2 c = dot(ga, ga) < dot(gb, gb) ? ga : gb, ac = abs(c);
                        float hex = max(ac.x, dot(ac, float2(0.5, 0.8660254))), far = saturate((abs(ddx(q.x)) + abs(ddy(q.y)) + abs(ddx(q.y)) + abs(ddy(q.x))) * 60 - 0.4);
                        float open = lerp(smoothstep(0.47, 0.41, hex), 0.8, far);
                        float2 dome = c + slant * 0.3;
                        n = normalize(n + (tx * c.x + ty * c.y) * inv * 1.1 * (1 - far));
                        glow = light * open * (0.35 + 1.3 * exp(-dot(dome, dome) * 9));
                        albedo = lerp(float3(0.02, 0.02, 0.02), float3(0.85, 0.36, 0.03) * lerp(1, 0.55 + 0.45 * exp(-dot(dome, dome) * 14), 1 - far), open); metal = open * 0.35; rough = 0.22; }
                    else if (type > 9.5) {                                                                                                                                                // glowing ring around a lens, stays on between flashes
                        albedo = 0.62; rough = 0.4; glow = i.accent.rgb * i.accent.w * (1.1 + 0.5 * nv) + light * 0.05; }
                    else if (type > 8.5) {                                                                                                                                                // colour strobe, size in metres
                        float far = saturate((abs(ddx(q.x)) + abs(ddy(q.y)) + abs(ddx(q.y)) + abs(ddy(q.x))) * 60 - 0.4);                                                              // melts into its average far away instead of flickering
                        float2 g = q * float2(48, 62), c = frac(g) - 0.5;
                        float cup = lerp(1 - smoothstep(0.3, 0.52, length(c * float2(0.9, 1))), 0.6, far);
                        float rows = 0;                                                                                   // three rows of white chips across the middle
                        for (int k = -1; k <= 1; k++) rows += smoothstep(0.0055, 0.0035, abs(q.y - slant.y * 0.004 - k * 0.0155));
                        float chips = lerp(step(abs(frac(q.x * 130) - 0.5), 0.36), 0.72, far);
                        float t = LRTime(), wave = 0.5 + 0.5 * sin(q.x * 9 + q.y * 5 - t * 1.3);
                        float3 tone = lerp(i.accent.rgb, i.accent.brg, wave * 0.8) * (0.4 + 0.5 * wave);
                        n = normalize(n + (tx * c.x + ty * c.y) * inv * (1 - far) * (1 - rows));
                        glow = tone * i.accent.w * (0.25 + 0.95 * cup) * (1 - rows) + light * (rows * chips * 1.6 + exp(-abs(q.y) * 38) * 0.22 * cup);
                        albedo = lerp(lerp(0.12, 0.55, cup), float3(0.5, 0.48, 0.28), rows); metal = 0.6 * (1 - rows); rough = 0.2; }
                    else if (type > 7.5) {                                                                                                                                                // honeycomb blinder, size in metres
                        float bars = i.surface.z, size = i.surface.w, cell = clamp(size * 0.115, 0.012, 0.022);
                        float2 g = q / cell, s = float2(1, 1.7320508);
                        float2 ga = g - s * floor(g / s + 0.5), gb = g - s * 0.5; gb -= s * floor(gb / s + 0.5);
                        float2 c = dot(ga, ga) < dot(gb, gb) ? ga : gb, id = (g - c) * cell;
                        float2 ac = abs(c); float hex = max(ac.x, dot(ac, float2(0.5, 0.8660254)));                       // 0.5 at the wall
                        float open = lerp(smoothstep(0.46, 0.41, hex), 0.78, saturate((abs(ddx(q.x)) + abs(ddy(q.y)) + abs(ddx(q.y)) + abs(ddy(q.x))) / cell - 0.35));
                        float2 seen = q - slant * 0.012;                                                                  // the bars sit deeper than the grid
                        float ripple = 0.5 + 0.5 * sin(c.x * 26 + sin(c.y * 21) * 2) * cos(c.y * 24);
                        float2 dome = c + slant * 0.25;
                        float t = LRTime(), turn = atan2(id.y, id.x + 1e-5) / LR_TAU, away = length(id) / size;
                        float wave = 0.5 + 0.5 * sin(LR_TAU * (turn - t * 0.12) + away * 3);
                        float3 tone = lerp(i.accent.rgb, i.accent.rgb * float3(0.12, 0.6, 1) + i.accent.b * float3(0, 0.03, 0.25), wave * 0.9) * (0.35 + 0.45 * wave) * (0.8 + 0.4 * LRHash2(floor(id * 200)));
                        float3 back = tone * i.accent.w * (0.3 + 0.75 * exp(-dot(dome, dome) * 9) + 0.35 * ripple);
                        float d = Bars(seen, bars, size), along = 0.75 + 0.25 * sin(length(seen) * 700);
                        float core = smoothstep(0.002, -0.004, d), halo = exp(-max(d, 0) / (size * 0.11));
                        glow = (back * (1 - core * 0.7) + light * (core * 1.5 * along + halo * 0.22)) * open;
                        float edge = saturate(hex * 2);
                        n = normalize(n + (tx * c.x + ty * c.y) * inv * 0.9);
                        albedo = lerp(0.015, lerp(0.5, 0.28, ripple), open); metal = open * 0.5; rough = 0.2; glow *= 0.75 + 0.4 * edge; }
                    else                 { albedo = 0.55; rough = 0.35; glow = light * (0.45 + 0.35 * nv); }                                                                               // milky tube
                    nv = saturate(dot(n, view));
                }

                float3 c = Shade(n, view, albedo, metal, rough);

                // the fixture's own light on reflectors, barrels and barn doors
                c += i.light.rgb * i.light.a * _Spill * (albedo + 0.03) * (0.25 + 0.75 * nv * nv) * (i.kind.x < 0.5);
                c += glow;
                UNITY_APPLY_FOG(i.fogCoord, c);
                return float4(c, 1);
            }
            ENDCG
        }

        Pass // also what puts the housing into the depth texture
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
