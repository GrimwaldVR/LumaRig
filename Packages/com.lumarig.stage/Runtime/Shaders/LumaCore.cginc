// LumaRig core: fixture data, clock, AudioLink, motion, colour, gobos, depth.
// Every LumaRig shader includes this file, so a fixture's body, beam and lens always agree.
#ifndef LUMARIG_CORE_INCLUDED
#define LUMARIG_CORE_INCLUDED

#include "UnityCG.cginc"

// ---------- per fixture (written by LumaFixture through a MaterialPropertyBlock) ----------
UNITY_INSTANCING_BUFFER_START(Luma)
    UNITY_DEFINE_INSTANCED_PROP(float4, _LRColor) // rgb (sRGB), intensity
    UNITY_DEFINE_INSTANCED_PROP(float4, _LRBeam)  // half angle (rad), length (m), edge softness, haze response
    UNITY_DEFINE_INSTANCED_PROP(float4, _LRMove)  // motion mode, cycles per second, pan size (rad), tilt size (rad)
    UNITY_DEFINE_INSTANCED_PROP(float4, _LRAim)   // pan (rad), tilt (rad), phase 0-1, group (-1 = none)
    UNITY_DEFINE_INSTANCED_PROP(float4, _LRAudio) // band, amount, delay 0-1, colour source
    UNITY_DEFINE_INSTANCED_PROP(float4, _LRFx)    // pattern (gobo / laser), pattern spin, strobe Hz, pixel effect
    UNITY_DEFINE_INSTANCED_PROP(float4, _LRAccent)  // background glow rgb (sRGB), intensity
    UNITY_DEFINE_INSTANCED_PROP(float4, _LRHousing) // housing rgb (sRGB), polish
    UNITY_DEFINE_INSTANCED_PROP(float4, _LRBlock)   // where the surroundings were measured (world), map number + 1 (0 = none)
    UNITY_DEFINE_INSTANCED_PROP(float4, _LRBlockAt) // the same point on the fixture (local), further heights it was measured at + metres between them / 32
UNITY_INSTANCING_BUFFER_END(Luma)
#define LRP(name) UNITY_ACCESS_INSTANCED_PROP(Luma, name)

// ---------- show wide (written by LumaConsole; all zero when a world has no console) ----------
float4 _UdonLRMaster;         // console active, master, haze, strobe Hz
float4 _UdonLRGroups[16];      // level, motion override (0 = none, else mode + 1), speed multiplier, pixel effect override
float4 _UdonLRGroupTint[16]; // rgb, 1 = override fixture colour, 2 = take it from the video
float4 _UdonLRTarget;         // who is on stage: xyz, w = 1 valid, 0 nobody, -1 follower lights off
float4 _UdonLRGroupAim[16];     // who each group follows
float4 _UdonLRLocal;          // reduce strobe, low quality (set per player, never synced)
float4 _UdonLRUser[3];       // personal settings, see LumaPanel: active, all, beams, surfaces | lasers, dots, fixtures, quality | haze detail, mirrors, bloom
float  _VRChatMirrorMode;    // set by VRChat: above 0 while a mirror is drawn
float  _UdonLRClock;          // offset that turns _Time.y into a clock shared by all players

// colours read from the video screen (written by LumaVideo; all zero when a world has none)
float4 _UdonLRVideo;         // in use, input (0 shared by the player, 1 set by hand, 2 set by hand but missing), raw stream, test picture
float4 _UdonLRVideoLook;     // share of the new picture, vividness, follow brightness, mip level
float _UdonLRVideoFill;       // dark spots of the picture still give this share of its overall light
float4 _UdonLRVideoU, _UdonLRVideoV; // world position to place in the picture
Texture2D<float4> _UdonLRVideoTex;   // 32 x 32 light colours, linear
Texture2D<float4> _Udon_VideoTex;    // the picture itself, a name shared by VizVid, VideoTXL and ProTV

SamplerState sampler_LinearClamp;

Texture2D<float4> _AudioTexture; // provided globally by AudioLink when it is in the world

#define LR_TAU 6.28318530718

float LRTime()   { return _Time.y + _UdonLRClock; }
bool  LRActive() { return _UdonLRMaster.x > 0.5; }
int   LRGroup()  { return (int)round(LRP(_LRAim).w); }
bool  LRGrouped(){ return LRActive() && LRGroup() >= 0; }
float LRHaze()   { return LRActive() ? _UdonLRMaster.z : 1.0; }

float LRUser(float value)  { return _UdonLRUser[0].x > 0.5 ? value : 1; } // 1 in worlds without a settings panel
int   LRQuality()          { return _UdonLRUser[0].x > 0.5 ? (int)round(_UdonLRUser[1].w) : _UdonLRLocal.y > 0.5 ? 0 : 2; }
bool  LRHidden()           { return _VRChatMirrorMode > 0.5 && LRUser(_UdonLRUser[2].y) < 0.5; } // no lights in mirrors

float  LRHash(float n)   { return frac(sin(n * 127.1 + 11.7) * 43758.5453); }
float  LRHash2(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
float3 LRHue(float h)    { return saturate(abs(frac(h + float3(0, 2.0/3.0, 1.0/3.0)) * 6 - 3) - 1); }

// ---------- AudioLink (read directly, so the package is optional) ----------
bool LRHasAudioLink()
{
    uint w, h;
    _AudioTexture.GetDimensions(w, h);
    return w > 16;
}
// band: 0 bass, 1 low mid, 2 high mid, 3 treble. delay: 0-1 walks back through AudioLink's history.
float LRBand(float band, float delay)
{
    // Without AudioLink: a 120 BPM stand-in so fixtures can be previewed.
    float value = exp(-4.0 * frac(LRTime() * 2.0 * (band > 1.5 ? 2.0 : 1.0) - delay));
    if (LRHasAudioLink())
        value = _AudioTexture.Load(int3((int)(saturate(delay) * 127), (int)clamp(band, 0, 3), 0)).r;
    return value;
}

// ---------- colours from the video ----------
bool LRHasVideo() // a picture is there. Unset textures are tiny.
{
    uint w, h;
    if (_UdonLRVideo.y > 1.5) return false;
    if (_UdonLRVideo.y > 0.5) return true;
    _Udon_VideoTex.GetDimensions(w, h);
    return w > 16;
}
bool LRVideoReady() { return _UdonLRVideo.x > 0.5 && (_UdonLRVideo.w > 0.5 || LRHasVideo()); }
// Every light reads the spot of the picture that matches where it hangs. The lamps of a bar, idx 0-1, spread over a metre.
float3 LRVideoColor(float idx, bool whole)
{
    float3 p = mul(unity_ObjectToWorld, float4(idx - 0.5, 0, 0, 1)).xyz;
    float2 uv = float2(dot(_UdonLRVideoU.xyz, p) + _UdonLRVideoU.w, dot(_UdonLRVideoV.xyz, p) + _UdonLRVideoV.w);
    float3 all = _UdonLRVideoTex.SampleLevel(sampler_LinearClamp, 0.5, 5).rgb;
    if (whole) return all;
    float3 here = _UdonLRVideoTex.SampleLevel(sampler_LinearClamp, saturate(uv), _UdonLRVideoLook.w).rgb;
    // Lights at the edge of the rig read the edge of the picture, which is black in many videos. They take the colour of the whole picture then.
    float bright = max(here.r, max(here.g, here.b)), most = max(all.r, max(all.g, all.b));
    return here + all * max(_UdonLRVideoFill - bright / max(most, 1e-4), 0);
}
// The fixture asks for the video, or the desk does. A plain colour picked on the desk wins over the fixture.
bool LRFromVideo()
{
    int src = (int)round(LRP(_LRAudio).w);
    float desk = LRGrouped() ? _UdonLRGroupTint[LRGroup()].a : 0;
    return (desk > 1.5 && (src < 1 || src > 6) || desk < 0.5 && src >= 7) && LRVideoReady();
}

// ---------- colour and level ----------
float3 LRColor(float idx)
{
    float3 c = LRP(_LRColor).rgb;
    int src = (int)round(LRP(_LRAudio).w); // 0 fixture, 1-4 AudioLink theme 0-3, 5 rainbow, 6 ColorChord strip, 7 video where the light hangs, 8 whole video
    if (src == 5) return LRHue(LRTime() * 0.05 + LRP(_LRAim).z + idx * 0.6);
    if (src >= 1 && src <= 6 && LRHasAudioLink())
        return src == 6 ? _AudioTexture.Load(int3((int)(idx * 127), 24, 0)).rgb
                        : _AudioTexture.Load(int3(clamp(src - 1, 0, 3), 23, 0)).rgb;
    if (LRFromVideo()) return LRVideoColor(idx, src == 8);
    if (LRGrouped())
    {
        float4 g = _UdonLRGroupTint[LRGroup()];
        if (g.a > 0.5 && g.a < 1.5) c = g.rgb;
    }
    return GammaToLinearSpace(c);
}

// Both run without a gap: a lamp fades in before the peak reaches it, and the next round starts while the last one leaves.
float LRChase(float idx, float t)  { float f = frac(t - idx); return max(smoothstep(0.4, 0.0, f), smoothstep(0.84, 1.0, f)); }
float LRCentre(float idx, float t) { float w = 0.5 + 0.5 * cos(LR_TAU * (t - abs(idx - 0.5) * 1.5)); return w * w * (3 - 2 * w); }

float LRPixel(float idx)
{
    int fx = (int)round(LRP(_LRFx).w);
    if (LRGrouped() && _UdonLRGroups[LRGroup()].w > 0.5) fx = (int)round(_UdonLRGroups[LRGroup()].w);
    float t = LRTime() * 0.75 + LRP(_LRAim).z;
    float band = LRP(_LRAudio).x;
    if (fx == 1) return LRChase(idx, t);                                                          // chase
    if (fx == 2) return pow(0.5 + 0.5 * sin(LR_TAU * (idx * 1.5 - t)), 2);                         // wave
    if (fx == 3) return step(0.6, LRHash2(float2(idx * 91.7, floor(t * (_UdonLRLocal.x > 0.5 ? 2 : 10))))); // sparkle
    if (fx == 4) return LRCentre(idx, t);                                                         // centre out
    if (fx == 5) return smoothstep(0.02, -0.02, abs(idx - 0.5) * 2 - LRBand(band, 0));             // level meter
    if (fx == 6) return LRBand(band, abs(idx - 0.5) * 0.5);                                        // audio ripple
    return 1;
}

float LRLevel(float idx)
{
    float4 audio = LRP(_LRAudio);
    float level = max(LRP(_LRColor).a, 0) * LRPixel(idx) * LRUser(_UdonLRUser[0].y);
    level *= lerp(1, LRBand(audio.x, audio.z), saturate(audio.y));
    float hz = LRP(_LRFx).z;
    if (LRActive())
    {
        level *= _UdonLRMaster.y;
        if (_UdonLRTarget.w < -0.5 && round(LRP(_LRMove).x) == 9) level = 0; // follow spots, switched off
        hz = max(hz, _UdonLRMaster.w);
        if (LRGrouped()) level *= _UdonLRGroups[LRGroup()].x;
    }
    if (hz > 0.01) level *= _UdonLRLocal.x > 0.5 ? 0.35 : step(frac(LRTime() * hz), 0.3);
    return level;
}

// ---------- motion ----------
// At rest a fixture hangs from its clamp and points down (-Y). Pan turns about Y, tilt about X.
float2 LRPanTilt(float pivotY)
{
    float4 mv = LRP(_LRMove), aim = LRP(_LRAim);
    int mode = (int)round(mv.x);
    float speed = mv.y;
    if (LRGrouped())
    {
        float4 g = _UdonLRGroups[LRGroup()];
        if (g.y > 0.5 && mode != 0 && mode != 9) mode = (int)round(g.y) - 1; // static fixtures stay static, follow spots keep following
        speed *= g.z;
    }
    float2 pt = aim.xy, size = mv.zw;
    float t = LRTime() * speed + aim.z;
    float a = LR_TAU * t;
    if (mode == 1) pt.x += sin(a) * size.x;                                  // sweep
    else if (mode == 2) pt.y += sin(a) * size.y;                             // nod
    else if (mode == 3) pt += float2(cos(a), sin(a)) * size;                 // circle
    else if (mode == 4) pt += float2(sin(a), sin(a * 2)) * size;             // figure eight
    else if (mode == 5)                                                      // ballyhoo
    {
        float s = aim.z * 37.0, b = LRTime() * speed * LR_TAU;
        pt += float2(sin(b * 0.73 + s) + sin(b * 1.37 + s * 2.1), sin(b * 0.91 + s * 1.7) + sin(b * 1.13 + s * 0.6)) * 0.5 * size;
    }
    else if (mode == 6)                                                      // snap to a new position each step
    {
        float k = floor(t), f = smoothstep(0, 0.25, frac(t)), s = floor(aim.z * 64) * 7.0;
        float2 p0 = float2(LRHash(k + s), LRHash(k + s + 3.3)), p1 = float2(LRHash(k + 1 + s), LRHash(k + 1 + s + 3.3));
        pt += (lerp(p0, p1, f) * 2 - 1) * size;
    }
    else if (mode == 7) pt.x += a;                                           // spin
    else if (mode == 8) pt.y += LRBand(LRP(_LRAudio).x, aim.z * 0.5) * size.y; // audio bounce
    else if (mode == 9)                                                      // follow
    {
        float4 who = LRGrouped() ? _UdonLRGroupAim[LRGroup()] : _UdonLRTarget;
        float3 d = mul(unity_WorldToObject, float4(who.xyz, 1)).xyz - float3(0, pivotY, 0);
        if (who.w > 0.5) pt = float2(atan2(-d.x, -d.z), atan2(length(d.xz), -d.y));
    }
    return pt;
}
float3 LRRotX(float3 v, float a) { float s, c; sincos(a, s, c); return float3(v.x, v.y * c - v.z * s, v.y * s + v.z * c); }
float3 LRRotY(float3 v, float a) { float s, c; sincos(a, s, c); return float3(v.x * c + v.z * s, v.y, -v.x * s + v.z * c); }
// part: 0 fixed, 1 pans, 2 pans and tilts, 3 tilts the opposite way, 4 mirror (tilts half as far as its beam),
// 5 to 8 turn about their own pivot: 5 pans and tilts, 6 pans the opposite way, 7 and 8 are the mirrors of 5 and 6. 9 only tilts, for drums in a fixed frame.
void LRPart(float part, float2 pt, out float pan, out float tilt)
{
    int p = (int)round(part);
    pan = p == 0 ? 0 : p == 6 || p == 8 ? -pt.x : pt.x;
    if (p == 9) { pan = 0; tilt = pt.y; return; }
    tilt = p < 2 ? 0 : pt.y * (p == 3 ? -1 : 1) * (p == 4 || p >= 7 ? 0.5 : 1);
}
float3 LRMoveDir(float3 d, float part, float2 pt)
{
    float pan, tilt; LRPart(part, pt, pan, tilt);
    return LRRotY(LRRotX(d, tilt), pan);
}
float3 LRMovePos(float3 p, float3 pivot, float part, float2 pt)
{
    float pan, tilt; LRPart(part, pt, pan, tilt);
    float3 axis = part > 4.5 ? float3(pivot.x, 0, pivot.z) : 0;
    return axis + LRRotY(pivot + LRRotX(p - pivot, tilt) - axis, pan);
}

// ---------- gobos: q is -1..1 across the beam ----------
float LRGobo(float2 q, int id, float spin)
{
    if (id == 0) return 1;
    float s, c, t = LRTime();
    sincos(spin * t * LR_TAU, s, c);
    if (id != 8) q = float2(q.x * c - q.y * s, q.x * s + q.y * c);
    float r = length(q), a = atan2(q.y, q.x), e = 0.05;
    if (id == 1) { float k = LR_TAU / 7; float2 p = r * float2(cos(a - k * round(a / k)), sin(a - k * round(a / k)));   // dots
                   return max(smoothstep(0.2 + e, 0.2 - e, length(p - float2(0.62, 0))), smoothstep(0.2 + e, 0.2 - e, r)); }
    if (id == 2) { float n = sin(q.x * 7.1 + sin(q.y * 5.3) * 1.7) + sin(q.y * 8.3 + sin(q.x * 6.1) * 1.9); return smoothstep(-0.1, 0.35, n); } // breakup
    if (id == 3) return smoothstep(e, -e, r - lerp(0.35, 0.9, pow(abs(cos(a * 2.5)), 3)));                             // star
    if (id == 4) return smoothstep(-0.15, 0.15, sin(a * 3 + r * 7));                                                  // spiral
    if (id == 5) return smoothstep(-0.2, 0.2, sin(q.x * 14));                                                         // bars
    if (id == 6) { float2 w = abs(q); return smoothstep(0.66, 0.62, max(w.x, w.y)) * smoothstep(0.04, 0.09, min(w.x, w.y)); } // window
    if (id == 7) { float k = LR_TAU / 3; float d = r * cos(a - k * round(a / k)); return smoothstep(0.45 + e, 0.45 - e, d) * smoothstep(0.27, 0.35, d); } // triangle
    if (id == 8) { float2 p = q * 5; float n = 0;                                                                     // water
                   for (int i = 1; i < 4; i++) { p += float2(sin(p.y * 1.3 + t * 0.7 * i), cos(p.x * 1.4 - t * 0.6 * i)) * 0.6; n += abs(sin(p.x) * cos(p.y)); }
                   return pow(saturate(1 - n * 0.42), 2) * 2.5; }
    if (id == 9) return smoothstep(0.1, 0.5, cos(a * 8)) * smoothstep(0.15, 0.3, r);                                  // flower
    return 1;
}

// Drifting haze density: slow billows with finer wisps, 0.25 to about 2.
float LRFog(float3 p)
{
    if (LRQuality() == 0 || LRUser(_UdonLRUser[2].x) < 0.5) return 1;
    float t = LRTime();
    float3 a = p * 0.7 + float3(t * 0.12, -t * 0.05, t * 0.08);
    a += 0.6 * sin(a.zxy * 1.3); // bend the waves so no grid shows
    float billows = 1 + 0.45 * dot(sin(a), cos(a.yzx));
    if (LRQuality() == 1) return billows;
    float3 b = a * 2.7 + float3(-t * 0.15, t * 0.1, 0);
    return max(0.25, billows + 0.22 * dot(sin(b), cos(b.zxy)));
}

// ---------- light blocking ----------
// One small map per fixture, measured in the editor: how far light gets in every direction before it meets a wall,
// floor or prop. The map is an unfolded octahedron with straight down in the middle. It stores 1 / distance with
// distance = |x| + |y| + |z|, because that is linear across a flat surface, so walls stay exact between texels.
Texture2DArray<float> _UdonLRBlock;
#define LR_BLOCK 96.0 // map size, same as LightBlocking.Size

// Call in the vertex shader. A fixture that moved away from where it was measured is not blocked at all.
// On a moving truss there is a map for every step of the way: the nearest one is used. It is not a guess, only seen from a bit aside,
// so floors and walls stay exact and just the shadow edges of things in between can be a little off.
float4 LRBlockData()
{
    float4 b = LRP(_LRBlock);
    float4 at = LRP(_LRBlockAt);
    float3 now = mul(unity_ObjectToWorld, float4(at.xyz, 1)).xyz;
    float reach = 0.25;
    if (at.w > 0.5 && b.w > 0.5)
    {
        float most = floor(at.w), step = (at.w - most) * 32, k = clamp(round((now.y - b.y) / step), 0, most);
        b.y += k * step; b.w += k; reach = step * 0.5 + 0.9; // leaning moves the lights at the edge as well
    }
    if (distance(now, b.xyz) > reach) b.w = 0;
    return b;
}
// 1 where light from the fixture arrives, 0 behind the first surface. slack and soft are in metres.
float LRLit(float3 p, float4 block, float slack, float soft)
{
    if (block.w < 0.5) return 1;
    float3 d = p - block.xyz;
    float t = max(dot(abs(d), 1), 1e-4);
    d /= t;
    float2 o = d.y > 0 ? (1 - abs(d.zx)) * (d.xz >= 0 ? 1.0 : -1.0) : d.xz;
    float2 at = (o * 0.5 + 0.5) * (LR_BLOCK - 1); // in texels
    float2 cell = min(floor(at), LR_BLOCK - 2), f = at - cell;
    float4 inv = max(_UdonLRBlock.Gather(sampler_LinearClamp, float3((cell + 1) / LR_BLOCK, round(block.w) - 1)), 1e-5); // corners 01 11 10 00
    float4 weight = float4((1 - f.x) * f.y, f.x * f.y, f.x * (1 - f.y), (1 - f.x) * (1 - f.y));
    float start = slack + 0.004 * t, width = soft + 0.006 * t;
    // on a surface: exact. Across the edge of something: compare every corner by itself, for an even shadow edge.
    float flat = saturate(1 - (t - 1 / dot(inv, weight) - start) / width);
    float edge = smoothstep(1.25, 1.6, max(max(inv.x, inv.y), max(inv.z, inv.w)) / min(min(inv.x, inv.y), min(inv.z, inv.w)));
    if (edge <= 0) return flat;
    return lerp(flat, dot(saturate(1 - (t - 1 / inv - start - 0.05 * t) / width), weight), edge);
}
float LRLitAir(float3 p, float4 block)     { return LRLit(p, block, 0, 0.03); }
float LRLitSurface(float3 p, float4 block) { return LRLit(p, block, 0.04 + 0.012 * length(p - block.xyz), 0.05); }

// ---------- scene depth ----------
UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

// Distance from the eye to the opaque scene along the ray through viewPos. It inverts the full
// projection, so it stays right in VRChat mirrors, whose near plane is tilted.
float LRSceneDistance(float2 uv, float3 viewPos)
{
    float z = UNITY_SAMPLE_DEPTH(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0)));
    #if !defined(UNITY_REVERSED_Z)
        z = z * 2 - 1;
    #endif
    float2 d = viewPos.xy / -viewPos.z;
    float4 p = UNITY_MATRIX_P[2];
    float k = z - (p.x * d.x + p.y * d.y - p.z);
    float s = p.w / (abs(k) < 1e-7 ? 1e-7 : k);
    return s > 0 ? s * length(float3(d, 1)) : 1e4;
}

float4 _CameraDepthTexture_TexelSize;
// 1 / depth at a point of the screen; d is the direction of that point as (x, y) per metre of depth. Linear across flat surfaces.
float LRInvDepth(float2 uv, float2 d)
{
    float z = UNITY_SAMPLE_DEPTH(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0)));
    #if !defined(UNITY_REVERSED_Z)
        z = z * 2 - 1;
    #endif
    float4 p = UNITY_MATRIX_P[2];
    return max((z - (p.x * d.x + p.y * d.y - p.z)) / p.w, 1e-4);
}
// How far the screen moves when d moves by one.
float2 LRScreenPerDirection()
{
    float2 k = 0.5 * float2(UNITY_MATRIX_P._m00, UNITY_MATRIX_P._m11 * _ProjectionParams.x);
    #if defined(UNITY_SINGLE_PASS_STEREO)
        k *= unity_StereoScaleOffset[unity_StereoEyeIndex].xy;
    #endif
    return k;
}
// Middle of the pixel a point falls in. Points on the border between two pixels always pick the same one.
float2 LRSnap(float2 uv) { return (floor(uv * _CameraDepthTexture_TexelSize.zw + 0.25) + 0.5) * _CameraDepthTexture_TexelSize.xy; }

// Which way the surface behind a pixel faces, in world space. The depth picture only knows flat triangles, so on an avatar every
// triangle would show. This lays a plane through many points within a few centimetres instead, and leaves out points that
// belong to something in front or behind.
#define LR_NORMAL_RADIUS 0.06 // metres
float3 LRSurfaceNormal(float2 uv, float3 viewPos, int count)
{
    float2 toUV = LRScreenPerDirection(), px = _CameraDepthTexture_TexelSize.xy;
    float2 at = LRSnap(uv), d0 = viewPos.xy / -viewPos.z + (at - uv) / toUV;
    float w0 = LRInvDepth(at, d0);
    // slope right here: of the two neighbours on each axis, the one closer in depth is on the same surface
    float2 sx = float2(px.x, 0), sy = float2(0, px.y);
    float a = LRInvDepth(at + sx, d0 + sx / toUV) - w0, b = w0 - LRInvDepth(at - sx, d0 - sx / toUV);
    float c = LRInvDepth(at + sy, d0 + sy / toUV) - w0, e = w0 - LRInvDepth(at - sy, d0 - sy / toUV);
    float2 slope = float2(abs(a) < abs(b) ? a : b, abs(c) < abs(e) ? c : e) * toUV / px;
    float2 size = clamp(abs(toUV) * LR_NORMAL_RADIUS * w0, px * 2.5, 0.2);
    float2 g = slope; float middle = 0;
    // twice: the first plane tells much better than a single triangle which points belong to the surface
    [loop] for (int turn = 0; turn < 2; turn++)
    {
        float limit = (turn == 0 ? 0.3 : 0.4) * LR_NORMAL_RADIUS * w0 * w0;
        float total = 1e-3, m = 0; float2 md = 0, mdm = 0; float3 mdd = 0; // weighted sums; positions in units of size
        [loop] for (int i = 0; i < count; i++)
        {
            float r = (i + 0.5) / count;
            float2 dir; sincos(i * 2.39996, dir.y, dir.x);
            float2 o = LRSnap(at + dir * sqrt(r) * size) - at, q = o / size;
            float w = LRInvDepth(at + o, d0 + o / toUV) - w0, off = (w - middle - dot(g, o / toUV)) / limit;
            off *= off;
            float k = (1 - r * r) / (1 + off * off);
            total += k; m += k * w; md += k * q; mdm += k * q * w; mdd += k * float3(q.x * q.x, q.y * q.y, q.x * q.y);
        }
        m /= total; md /= total; mdm = mdm / total - md * m; mdd = mdd / total - float3(md * md, md.x * md.y);
        mdd.xy += 0.004;
        mdm += 0.004 * slope * size / toUV; // with too few points to go by, the slope found right here counts
        g = float2(mdd.y * mdm.x - mdd.z * mdm.y, mdd.x * mdm.y - mdd.z * mdm.x) / (mdd.x * mdd.y - mdd.z * mdd.z) / size * toUV;
        middle = m - dot(md, g * size / toUV);
    }
    return normalize(mul(float3(g, -(w0 - dot(g, d0))), (float3x3)UNITY_MATRIX_V));
}

// ---------- the small picture ----------
// Standing on stage, dozens of beams lie over the whole view, and drawing all of them at full size is what costs the time.
// So Haze Start keeps a copy of the picture and clears one corner of it, all beams are drawn small into that corner, and
// Haze End puts the picture back with the enlarged beams over it. Four fields, each LRSmall() pixels: haze, light on surfaces
// (starts at 1/16 and is multiplied by every beam), the direction surfaces face, and which full-size pixel each one stands for. This works in every camera, mirror and headset.
float _UdonLRHaze; // 1 while a LumaHaze object is in the world. Without one, beams are drawn at full size.
#if defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
    #define LR_GRAB(t) Texture2DArray<float4> t;
    #define LR_LOAD(t, p) t.Load(int4(p, unity_StereoEyeIndex, 0))
#else
    #define LR_GRAB(t) Texture2D<float4> t;
    #define LR_LOAD(t, p) t.Load(int3(p, 0))
#endif
#if defined(UNITY_UV_STARTS_AT_TOP) && !defined(LR_ROWS_UP)
    #define LR_ROWS -1.0 // pixel rows count down from the top
#else
    #define LR_ROWS 1.0
#endif
bool LRShrunk()
{
    #if defined(LR_FULL_SIZE)
        return false;
    #else
        return _UdonLRHaze > 0.5;
    #endif
}
LR_GRAB(_LRScreen)
float2 LREye() // pixels of one eye, asked from the copy of the picture: it always has the size of the camera that is drawing
{
    float2 size;
    #if defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
        float layers; _LRScreen.GetDimensions(size.x, size.y, layers);
    #else
        _LRScreen.GetDimensions(size.x, size.y);
    #endif
    #if defined(UNITY_SINGLE_PASS_STEREO)
        size.x *= 0.5;
    #endif
    return size;
}
float2 LREyeStart()
{
    #if defined(UNITY_SINGLE_PASS_STEREO)
        return float2(LREye().x * unity_StereoEyeIndex, 0);
    #else
        return 0;
    #endif
}
// Never below about 520 rows, so small windows and small cameras do not turn blocky.
float2 LRSmall()
{
    int q = LRQuality(); float2 eye = LREye();
    float share = max(q == 0 ? 0.25 : q == 1 ? 0.3334 : q == 2 ? 0.4 : 0.5, min(520 / eye.y, 0.5));
    return floor(eye * share);
}
// Moves a corner of a beam into field (0,0), (1,0) or (0,1). edge keeps it inside.
float4 LRShrink(float4 pos, float2 field, out float4 edge)
{
    edge = 1;
    if (!LRShrunk()) return pos;
    edge = float4(pos.w + pos.x, pos.w - pos.x, pos.w + pos.y, pos.w - pos.y);
    float2 s = LRSmall() / LREye(), o = float2(1, LR_ROWS);
    pos.xy = pos.xy * s + pos.w * o * (s * (1 + 2 * field) - 1);
    return pos;
}
// Screen position, as in ComputeScreenPos, of a pixel of one eye. Fractions are fine.
float2 LRPixelToScreen(float2 p)
{
    float2 uv = p / LREye();
    uv.y = (uv.y - 0.5) * LR_ROWS * _ProjectionParams.x + 0.5;
    #if defined(UNITY_SINGLE_PASS_STEREO)
        uv = uv * unity_StereoScaleOffset[unity_StereoEyeIndex].xy + unity_StereoScaleOffset[unity_StereoEyeIndex].zw;
    #endif
    return uv;
}
// (x, y) per metre of depth for a pixel of one eye.
float2 LRPixelToDirection(float2 p)
{
    float2 ndc = p / LREye() * 2 - 1;
    ndc.y *= LR_ROWS;
    return (ndc + float2(UNITY_MATRIX_P._m02, UNITY_MATRIX_P._m12)) / float2(UNITY_MATRIX_P._m00, UNITY_MATRIX_P._m11);
}
// A small pixel covers several full-size ones. By turns it stands for the nearest and the farthest of them, like a chessboard, so
// both a thin truss and the wall behind it are always there for Haze End to pick from.
LR_GRAB(_LRNormals)
float2 LRPick(float2 cell, float2 small) // of one eye, in full-size pixels from the middle of the cell
{
    return LR_LOAD(_LRNormals, int2(LREyeStart() + small + cell)).xy * 8 - 4;
}
#endif
