// Shared by the two halves of a beam: LumaBeam (haze and lens glow) and LumaBeamSurface (light on objects).
#ifndef LUMARIG_BEAM_INCLUDED
#define LUMARIG_BEAM_INCLUDED
#include "LumaCore.cginc"

float _Steps, _Volume, _Surface, _Flare;
#if defined(LR_SURFACE)
    #define LR_FIELD float2(1, 0)
#else
    #define LR_FIELD float2(0, 0)
#endif

struct appdata
{
    float4 vertex : POSITION;   // xz on the unit ring, y brightness per lamp of a merged cone
    float4 uv0 : TEXCOORD0;     // along 0-1, is flare quad, lamps in a merged cone (0 = single), index of its last lamp
    float4 uv1 : TEXCOORD1;     // emitter position, emitter index 0-1
    float4 uv2 : TEXCOORD2;     // emitter direction, lens radius
    float4 uv3 : TEXCOORD3;     // pivot, part
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct v2f
{
    float4 pos : SV_POSITION;
    float4 screen : TEXCOORD0;
    float3 world : TEXCOORD1;
    nointerpolation float4 src : TEXCOORD2;   // lens centre, lens radius
    nointerpolation float4 axis : TEXCOORD3;  // direction, tan of half angle
    nointerpolation float4 side : TEXCOORD4;  // gobo x axis, length
    nointerpolation float4 color : TEXCOORD5; // linear rgb, softness
    nointerpolation float4 fx : TEXCOORD6;    // gobo, spin, haze response, flare quad strength
    float2 quad : TEXCOORD7;
    nointerpolation float4 block : TEXCOORD8;
    float4 edge : SV_ClipDistance0;
    UNITY_VERTEX_OUTPUT_STEREO
};

v2f vert(appdata v)
{
    v2f o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(v2f, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

    float4 beam = LRBeamUse(false);
    float2 pt = LRPanTilt(v.uv3.y, v.uv3.w);
    float scale = length(unity_ObjectToWorld._m01_m11_m21);
    float3 src = mul(unity_ObjectToWorld, float4(LRMovePos(v.uv1.xyz, v.uv3.xyz, v.uv3.w, pt), 1)).xyz;
    float3 axis = normalize(mul((float3x3)unity_ObjectToWorld, LRMoveDir(v.uv2.xyz, v.uv3.w, pt)));
    // which way the pattern faces is fixed to the lamp head, as in a real one. Deriving it from the world's up
    // direction would make patterns spin whenever a beam passes straight down.
    float3 rest = abs(v.uv2.y) < 0.9 ? float3(0, 1, 0) : float3(1, 0, 0);
    float3 side = mul((float3x3)unity_ObjectToWorld, LRMoveDir(cross(rest, v.uv2.xyz), v.uv3.w, pt));
    side = normalize(side - axis * dot(side, axis));
    float3 side2 = cross(axis, side);
    float r0 = v.uv2.w * scale, k = tan(clamp(beam.x, 0.002, 1.3)), len = beam.y * scale;
    float level = 0;
    float3 color = 0;
    int lamps = (int)round(v.uv0.z);
    float soft = beam.z, air = beam.w, gobo = LRP(_LRFx).x;
    if (v.uv3.w > 39.5) // flash panels: one wide soft cone for all of them
    {
        color = LRFlashLight(v.uv3.w) * 3; level = max(color.r, max(color.g, color.b));
        k = 1.5; len = min(len, 11 * scale); soft = 1; air *= 0.35; gobo = 0;
    }
    else if (lamps == 0) { level = LRLevel(v.uv1.w); color = LRPartColor(v.uv1.w, v.uv3.w) * level; }
    else for (int n = 0; n < lamps; n++) // merged cone: the light of all its lamps together
    {
        float idx = lerp(v.uv1.w, v.uv0.w, n / max(lamps - 1.0, 1)), l = LRLevel(idx);
        level = max(level, l); color += LRColor(idx) * l * v.vertex.y;
    }

    float glare = LRGlare(src, axis, atan(k)), bright = max(color.r, max(color.g, color.b));
    air *= LRSoften(bright, 0.12, glare);
    float3 world;
    float flare = 0;
    if (v.uv0.y > 0.5) // glow around the lens, facing the eye
    {
        float3 toEye = _WorldSpaceCameraPos - src;
        float dist = length(toEye);
        toEye /= max(dist, 1e-3);
        float3 x = normalize(cross(float3(0, 1, 0.001), toEye)), y = cross(toEye, x);
        float facing = saturate(dot(axis, toEye));
        flare = 0.12 * facing + 0.9 * pow(facing, 8);
        flare *= LRSoften(bright, 0.06, glare);
        float size = (r0 * 3 + 0.02 * dist) * (1 + 2 * flare);
        world = src + axis * 0.03 + (x * v.vertex.x + y * v.vertex.z) * size;
        float3 centre = src + axis * 0.05;
        float4 cs = ComputeScreenPos(mul(UNITY_MATRIX_VP, float4(centre, 1)));
        float3 cv = mul(UNITY_MATRIX_V, float4(centre, 1)).xyz;
        if (cs.w > 0 && LRSceneDistance(cs.xy / cs.w, cv) < dist - 0.12) flare = 0;
    }
    else
    {
        float h = v.uv0.x * len;
        world = src + axis * h + (side * v.vertex.x + side2 * v.vertex.z) * (r0 + k * h) * 1.05;
    }

    o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
    o.screen = ComputeScreenPos(o.pos);
    o.pos = LRShrink(o.pos, LR_FIELD, o.edge);
    #if defined(LR_SURFACE)
    if (v.uv0.y > 0.5) flare = 0; // glows are drawn with the haze
    #endif
    if (level < 0.0005 || LRHidden() || (v.uv0.y > 0.5 && flare < 0.001)) o.pos = float4(0, 0, 0, 0); // dark: costs no pixels
    o.world = world;
    o.src = float4(src, r0);
    o.axis = float4(axis, k);
    o.side = float4(side, len);
    o.color = float4(color, soft);
    o.fx = float4(gobo, LRSpin(), air, v.uv0.y > 0.5 ? flare : -1);
    o.quad = v.vertex.xz;
    o.block = LRBlockData();
    return o;
}

float Falloff(float h, float r, float len)
{
    float fade = saturate(1 - h / len);
    r += 0.06;
    return rsqrt(r) / r * fade * fade * (3 - 2 * fade) * 0.35;
}

// The point of the screen a pixel of a beam stands for.
float2 LRAt(v2f i)
{
    [branch] if (!LRShrunk()) return i.screen.xy / i.screen.w;
    float2 small = LRSmall(), cell = floor(i.pos.xy - LREyeStart() - LR_FIELD * small);
    return LRSnap(LRPixelToScreen((cell + 0.5) / small * LREye() + LRPick(cell, small)));
}

// Light of the beam on whatever stands in it: rgb, without the colour of the surface itself.
// hit: the point the depth picture shows.
float3 SurfaceLight(v2f i, float3 rd, float3 hit)
{
    float3 a = i.axis.xyz, sx = i.side.xyz, sy = cross(a, sx), l = hit - i.src.xyz;
    float k = i.axis.w, r0 = i.src.w, len = i.side.w, h = dot(l, a);
    if (h < 0.02 || h > len) return 0;
    float r = r0 + k * h;
    float2 q = float2(dot(l, sx), dot(l, sy)) / max(r, 1e-3);
    float edge = saturate((1 - length(q)) / lerp(0.04, 0.95, saturate(i.color.w)));
    [branch] if (edge <= 0) return 0;
    float3 n;
    [branch] if (LRShrunk()) n = LR_LOAD(_LRNormals, int2(i.pos.xy + (float2(0, 1) - LR_FIELD) * LRSmall())).xyz * 2 - 1;
    else n = LRSurfaceNormal(i.screen.xy / i.screen.w, mul(UNITY_MATRIX_V, float4(i.world, 1)).xyz, 12);
    n *= dot(n, rd) > 0 ? -1 : 1;
    float wrap = saturate((dot(n, -normalize(l)) + 0.3) / 1.3); // light reaches a little around the side, as it does on skin and cloth
    float ndl = wrap * (0.5 + 0.5 * wrap) * LRLitSurface(hit, i.block);
    return i.color.rgb * (edge * edge * (3 - 2 * edge) * Falloff(h, r, len) * ndl * LRGobo(q, (int)round(i.fx.x), i.fx.y) * _Surface * LRUser(_UdonLRUser[0].w));
}
#endif
