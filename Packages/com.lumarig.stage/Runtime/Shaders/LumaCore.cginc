// LumaRig core: fixture data, clock, AudioLink, motion, colour, gobos, depth.
// Every LumaRig shader includes this file, so a fixture's body, beam and lens always agree.
#ifndef LUMARIG_CORE_INCLUDED
#define LUMARIG_CORE_INCLUDED

#include "UnityCG.cginc"

// ---------- per fixture (written by LumaFixture through a MaterialPropertyBlock) ----------
#if defined(LR_LAMPS)
// The light map of the room (LumaGlow) works on all lamps at once: the same values as below, one entry per lamp.
float4 _Udon_LRColor[128], _Udon_LRBeam[128], _Udon_LRMove[128], _Udon_LRAim[128], _Udon_LRAudio[128], _Udon_LRFx[128], _Udon_LRAccent[128], _Udon_LRHousing[128], _Udon_LRBlock[128], _Udon_LRBlockAt[128], _Udon_LRFlash[128], _Udon_LRRing[128];
float4 _Udon_LRMatX[128], _Udon_LRMatY[128], _Udon_LRMatZ[128]; // rows of its matrix, object to world
static int LRLamp = 0; static float4x4 LRLampToWorld, LRWorldToLamp;
#undef unity_ObjectToWorld
#undef unity_WorldToObject
#define unity_ObjectToWorld LRLampToWorld
#define unity_WorldToObject LRWorldToLamp
#define LRP(name) _Udon##name[LRLamp]
#else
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
    UNITY_DEFINE_INSTANCED_PROP(float4, _LRFlash)   // flash panels in the housing: rgb (sRGB), intensity
    UNITY_DEFINE_INSTANCED_PROP(float4, _LRRing)    // glowing rings: own rgb (sRGB, black = colour of the light), (ring group + 1) + 32 * (flash panel group + 1)
UNITY_INSTANCING_BUFFER_END(Luma)
#define LRP(name) UNITY_ACCESS_INSTANCED_PROP(Luma, name)
#endif

// ---------- show wide (written by LumaConsole; all zero when a world has no console) ----------
float4 _UdonLRMaster;         // console active, master, haze, strobe Hz
float4 _UdonLRGroups[16];      // level, motion override (0 = none, else mode + 1), speed multiplier, pixel effect override
float4 _UdonLRGroupTint[16]; // rgb, 1 = override fixture colour, 2 = take it from the video, 3 = rainbow, 4 = AudioLink theme
float4 _UdonLRGroupLaser[16]; // x: laser pattern picked on the desk, 0 = every laser its own (see LRLaserMode). y: 1 = light on faces, never pulses
float4 _UdonLRGroupTuneA[16];  // sliders of the desk, 0-1 with 0.5 = as the fixture is set: laser beams, width, pattern speed, size of the movement
float4 _UdonLRGroupTuneB[16];  // speed of the pixel effect; strobe / 20 Hz; how strongly it reacts to music; delay from light to light
float4 _UdonLRGroupPart[16];   // AudioLink band + 1 (0 = own), level of the second colour, of rings and of flash panels (below 0 = together with the beams)
float4 _UdonLRGroupSecond[16], _UdonLRGroupRing[16], _UdonLRGroupFlash[16]; // their colours, same as _UdonLRGroupTint
float4 _UdonLRTarget;         // who is on stage: xyz, w = 0 at rest to 1 on the person, -1 follower lights off
float4 _UdonLRGroupAim[16];     // who each group follows
float4 _UdonLRGroupTurn[16];    // aim pad of the desk: turned to the right and to the back (-1 to 1), z = share of aiming at one spot
float4 _UdonLRGroupSpot[16];    // that spot, world
float4 _UdonLRPadRight;         // right as seen from the desk
float4 _UdonLRLocal;          // reduce strobe, low quality (set per player, never synced)
float4 _UdonLRUser[3];       // personal settings, see LumaPanel: active, all, beams, surfaces | lasers, dots, fixtures, quality | haze detail, mirrors, bloom, less glare
float  _VRChatMirrorMode;    // set by VRChat: above 0 while a mirror is drawn
float4 _UdonLRPicked;        // groups the desk works on (one bit each, 0 = all), several at once, every group is off
float4 _UdonLRHit;           // bass hits while the autopilot flies: light between them (0 = off), time of the last one, whole part: strength in percent, rest: glow left from the one before, seconds it takes to fade
float4 _UdonLRBeat;          // the tempo the desk found: beats per second (0 = none), number of the beat at the time z, that time, how wild it gets: 0 calm, 1 groove, 2 build, 3 drop
float  _UdonLRRate;          // speed picked on the desk: 0.5, 1 or 2 (0 = no desk yet)
float  _UdonLRSmooth;        // 1: heads float in their own time, 0: they dance to the beat
float4 _UdonLRFlash;         // the FLASH key: 0 not used yet, 1 all groups, else two times the sum of the bits of its groups; when it was pressed; when it was let go (0 = still held); how bright it was at the press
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
bool  LRDesk()   { return LRActive() && LRGroup() > -2; } // -2: decoration, the desk leaves it alone
bool  LRGrouped(){ return LRActive() && LRGroup() >= 0; }
float LRHaze()   { return LRDesk() ? _UdonLRMaster.z : 1.0; }

float LRUser(float value)  { return _UdonLRUser[0].x > 0.5 ? value : 1; } // 1 in worlds without a settings panel
int   LRQuality()          { return _UdonLRUser[0].x > 0.5 ? (int)round(_UdonLRUser[1].w) : _UdonLRLocal.y > 0.5 ? 0 : 2; }
bool  LRPicked(int group)  { return group >= 0 && (((uint)round(_UdonLRPicked.x) >> (uint)max(group, 0)) & 1) == 1; }
float  _UdonLRGlare;          // 0 to 1 while this player stands on stage, see LumaConsole. Never synced
float  _VRChatCameraMode;     // set by VRChat: above 0 for the photo and stream camera and for screenshots
bool  LRHidden()           { return _VRChatMirrorMode > 0.5 && LRUser(_UdonLRUser[2].y) < 0.5; } // no lights in mirrors

// Performers look straight into every light that is aimed at them. For their own eyes those lights are softened, whoever watches
// them sees no difference. Photos keep the full light. Returns 1 for an eye inside the beam and 0 for one well outside of it.
float LRGlare(float3 lamp, float3 axis, float halfAngle)
{
    float soft = max(_UdonLRGlare, _UdonLRUser[0].x > 0.5 ? _UdonLRUser[2].w : 0);
    if (soft < 0.01 || _VRChatCameraMode > 0.5) return 0;
    float off = acos(clamp(dot(axis, normalize(_WorldSpaceCameraPos - lamp)), -1, 1)) - halfAngle;
    return soft * smoothstep(0.45, 0.08, off);
}
// Share that is left of a light this bright. A dim one keeps all of it.
float LRSoften(float bright, float most, float glare) { return pow(most / max(bright, most), glare); }

// ---------- the beat ----------
bool  LRBeatOn() { return _UdonLRBeat.x > 0.01 && LRGrouped(); }
float LRRate()   { return LRGrouped() && _UdonLRRate > 0.01 ? _UdonLRRate : 1; }
float LRBeats()  { return _UdonLRBeat.y + (_Time.y - _UdonLRBeat.z) * _UdonLRBeat.x; }
// Flashes so far of a strobe with this many a second. With a tempo it takes the nearest one that fits the beat.
float LRFlashes(float hz)
{
    if (!LRBeatOn() || hz < 0.0001) return LRTime() * hz;
    return LRBeats() * exp2(clamp(round(log2(hz / _UdonLRBeat.x)), -4, 3));
}
// Rounds something has made that runs at this many a second. With a tempo a round lasts 16, 8, 4 ... beats, whatever the tempo is:
// a faster song moves the lights faster. The speeds in the inspector are meant for 120 beats a minute then.
float LRTurns(float hz, float beats)
{
    if (!LRBeatOn() || abs(hz) < 0.0001) return LRTime() * hz * LRRate();
    return beats * LRRate() * exp2(clamp(round(log2(abs(hz) / 2)), -4, 3)) * sign(hz);
}
float LRRounds(float hz) { return LRTurns(hz, LRBeats()); }
// Heads dance: they push off on every beat and slow down before the next one. Calm looks glide.
bool  LRFloats() { return _UdonLRSmooth > 0.5 && LRGrouped(); }
float LRSteps(float hz)
{
    if (LRFloats()) return LRTime() * hz * LRRate() * (LRBeatOn() && _UdonLRBeat.w > 0.5 ? 0.5 : 1);
    float b = LRBeats() * LRRate(), push = _UdonLRBeat.w > 0.5 ? 0.75 : 0;
    return LRTurns(hz, (b + push * sin(LR_TAU * b) / LR_TAU) / LRRate());
}
float LRSongTime() { return (LRBeatOn() ? LRBeats() * (_UdonLRBeat.w > 2.5 ? 1 : 0.5) : LRTime()) * LRRate(); } // seconds of a song with 120 beats a minute, twice as fast in a drop
float LRReach()    { return LRBeatOn() ? 1 + 0.15 * _UdonLRBeat.w : 1; } // heads swing further the wilder it gets

// Most lights cannot move, so the light itself does: a wave runs through the rig, one light after the other, once in four beats
// (two in a drop). Every eight beats it comes from another side. Stands still while a bass hit lights everything.
float LRRun(float idx)
{
    if (!LRBeatOn() || _UdonLRBeat.w < 0.5 || _UdonLRMaster.w > 0.01 || _UdonLRGroupLaser[LRGroup()].y > 0.5) return 1;
    float beats = LRBeats() * LRRate(); int side = (int)fmod(floor(beats / 8), 4);
    float3 at = unity_ObjectToWorld._m03_m13_m23, right = dot(_UdonLRPadRight.xyz, 1) != 0 ? _UdonLRPadRight.xyz : float3(1, 0, 0);
    float across = dot(at, right) / 11, ahead = dot(at, float3(-right.z, 0, right.x)) / 11, way = side == 0 ? across : side == 1 ? -ahead : side == 2 ? -across : across + ahead;
    float wave = 0.5 + 0.5 * cos(LR_TAU * (way + idx * 0.12 - beats / (_UdonLRBeat.w > 2.5 ? 2 : 4)));
    return lerp(1, 0.12 + 1.25 * wave * wave, (_UdonLRLocal.x > 0.5 ? 0.12 : 0.24) * _UdonLRBeat.w);
}

// Bass hits, 0 to 1. With less strobe they are a gentle swell.
float LRHitNow()
{
    if (_UdonLRHit.x < 0.01 || _UdonLRHit.y <= 0) return 0;
    bool calm = _UdonLRLocal.x > 0.5; float t = _Time.y - _UdonLRHit.y, fade = max(_UdonLRHit.w, 0.05) * (calm ? 1.6 : 1);
    float up = lerp(calm ? 0 : frac(_UdonLRHit.z), 1, smoothstep(0, calm ? 0.2 : 0.035, t)), down = saturate(1 - (t - 0.03) / fade);
    return up * down * down * floor(_UdonLRHit.z) * 0.01 * (calm ? 0.3 : 1);
}
float LRHit(int group) { return group >= 0 && _UdonLRGroupLaser[group].y < 0.5 ? LRHitNow() : 0; }

// The FLASH key, 0 to 1. Like a real lamp it comes up quickly and takes a little longer to go out. With less strobe both are slow.
float LRFlashNow()
{
    if (_UdonLRFlash.x < 0.5) return 0;
    bool calm = _UdonLRLocal.x > 0.5; float now = _Time.y, held = _UdonLRFlash.z > 0 ? min(now, _UdonLRFlash.z) : now;
    float up = lerp(_UdonLRFlash.w, 1, smoothstep(0, 1, (held - _UdonLRFlash.y) / (calm ? 0.35 : 0.05)));
    float down = _UdonLRFlash.z > 0 ? saturate(1 - (now - _UdonLRFlash.z) / (calm ? 0.8 : 0.22)) : 1;
    return up * down * down;
}
float LRFlash(int group)
{
    uint who = (uint)round(_UdonLRFlash.x);
    if (who != 1 && (group < 0 || ((who >> (uint)(max(group, 0) + 1)) & 1) == 0)) return 0;
    return LRFlashNow();
}
// Fader and master of a group, both pulled up while it flashes, also during a blackout.
// On a bass hit only groups that are lit go to full, and never through a blackout.
float LRGroupLevel(int group)
{
    float level = _UdonLRGroups[group].x, full = max(level, saturate(level * 2.5));
    if (_UdonLRHit.x > 0.01 && _UdonLRGroupLaser[group].y < 0.5) level = lerp(level * (_UdonLRLocal.x > 0.5 ? lerp(_UdonLRHit.x, 1, 0.6) : _UdonLRHit.x), full, LRHit(group));
    return lerp(level, max(level, 1), LRFlash(group));
}
float LRMaster(int group) { return lerp(_UdonLRMaster.y, max(_UdonLRMaster.y, 1), LRFlash(group)); }

// What a player who asked for less strobe sees in its place. It keeps time with the real strobe, but only every second, third ...
// flash is a full one, so there are never three in a second. The others are a faint shimmer, and it never goes dark.
// Fast flashing can cause seizures: keep it below three a second.
float LRCalm(float hz)
{
    float t = LRTime() * hz, w = frac(t / max(ceil(hz / 2.9), 1));
    float pulse = smoothstep(0, 0.12, w) * exp(-3.6 * max(w - 0.12, 0));
    return 0.16 + 0.54 * pulse + 0.04 * (0.5 + 0.5 * cos(LR_TAU * (frac(t) - 0.15)));
}

// Settings of the fixture with the sliders of its group on top.
float4 LRTuneA() { return LRGrouped() ? _UdonLRGroupTuneA[LRGroup()] * 2 : 1; }
float4 LRTuneB() { return LRGrouped() ? _UdonLRGroupTuneB[LRGroup()] : float4(0.5, 0, 0.5, 0); }
float4 LRBeamUse(bool laser)
{
    float4 beam = LRP(_LRBeam), tune = LRTuneA();
    beam.x = min(beam.x * tune.y, max(beam.x, 1.2));
    if (laser) beam.z = max(round(beam.z * tune.x), 1);
    return beam;
}
float LRSpin() { return LRP(_LRFx).y * LRTuneA().z; }
float LRStrobe() { return max(LRP(_LRFx).z, LRTuneB().y * 20); }
float4 LRAudioUse()
{
    float4 audio = LRP(_LRAudio);
    if (!LRGrouped()) return audio;
    float4 tune = LRTuneB(); float band = _UdonLRGroupPart[LRGroup()].x;
    if (band > 0.5) audio.x = band - 1;
    audio.y = tune.z < 0.5 ? audio.y * tune.z * 2 : lerp(saturate(audio.y), 1, tune.z * 2 - 1);
    audio.z = saturate(audio.z + tune.w * frac(LRP(_LRAim).z));
    return audio;
}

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
    return (desk > 1.5 && desk < 2.5 && (src < 1 || src > 6) || desk < 0.5 && src >= 7) && LRVideoReady();
}

// ---------- colour and level ----------
// What a colour of the desk stands for. False when the group keeps its own.
bool LRTint(float4 tint, float idx, out float3 c)
{
    c = GammaToLinearSpace(tint.rgb);
    if (tint.a < 0.5) return false;
    if (tint.a < 1.5) return true;
    if (tint.a < 2.5) { if (LRVideoReady()) c = LRVideoColor(idx, false); return LRVideoReady(); }
    c = LRHue(LRTime() * 0.05 + LRP(_LRAim).z + idx * 0.6);
    if (tint.a > 3.5 && LRHasAudioLink()) c = _AudioTexture.Load(int3((int)(saturate(idx) * 3.99), 23, 0)).rgb;
    return true;
}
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
        float3 desk;
        if (LRTint(_UdonLRGroupTint[LRGroup()], idx, desk)) return desk;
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
    float t = LRRounds(1.5 * LRTuneB().x * (LRBeatOn() ? _UdonLRGroups[LRGroup()].z : 1)) + LRP(_LRAim).z;
    float band = LRAudioUse().x;
    if (fx == 1) return LRChase(idx, t);                                                          // chase
    if (fx == 2) return pow(0.5 + 0.5 * sin(LR_TAU * (idx * 1.5 - t)), 2);                         // wave
    if (fx == 3) return step(0.6, LRHash2(float2(idx * 91.7, floor(t * (_UdonLRLocal.x > 0.5 ? 2 : LRBeatOn() ? 8 : 10))))); // sparkle
    if (fx == 4) return LRCentre(idx, t);                                                         // centre out
    if (fx == 5) return smoothstep(0.02, -0.02, abs(idx - 0.5) * 2 - LRBand(band, 0));             // level meter
    if (fx == 6) return LRBand(band, abs(idx - 0.5) * 0.5);                                        // audio ripple
    return 1;
}

float LRLevel(float idx)
{
    float4 audio = LRAudioUse();
    float punch = LRGrouped() ? LRHit(LRGroup()) : 0;
    float level = max(LRP(_LRColor).a, 0) * lerp(LRPixel(idx), 1, punch * 0.8) * lerp(LRRun(idx), 1, punch) * LRUser(_UdonLRUser[0].y);
    float hz = LRStrobe(), heard = saturate(audio.y);
    if (LRDesk())
    {
        // FLASH is full light, with or without music. STROBE wakes up lights that only shine with music, or a quiet song would leave them dark.
        float hit = max(_UdonLRMaster.w, LRTuneB().y * 20) > 0.01 ? smoothstep(0.9, 1, heard) : 0;
        heard *= 1 - max(max(hit, punch), LRFlash(LRGroup()));
        level *= LRMaster(LRGroup());
        if (_UdonLRTarget.w < -0.5 && round(LRP(_LRMove).x) == 9) level = 0; // follow spots, switched off
        hz = max(hz, _UdonLRMaster.w);
        if (LRGrouped()) level *= LRGroupLevel(LRGroup());
    }
    level *= lerp(1, LRBand(audio.x, audio.z), heard);
    if (hz > 0.01) level *= _UdonLRLocal.x > 0.5 ? LRCalm(hz) : step(frac(LRFlashes(hz)), 0.3);
    return level;
}

// Colour of one part: the back ends of a Duo Beam Bar take the second colour, or a pale version of the one picked on the desk.
bool LRSecond(float idx, out float3 c) // the second colour picked on the desk
{
    c = 0;
    if (!LRGrouped() || !LRTint(_UdonLRGroupSecond[LRGroup()], idx, c)) return false;
    c *= _UdonLRGroupPart[LRGroup()].y * 2;
    return true;
}
float LRSecondLevel() { return LRGrouped() ? _UdonLRGroupPart[LRGroup()].y * 2 : 1; }
float3 LRPartColor(float idx, float part)
{
    float3 c = LRColor(idx);
    float3 second = LRP(_LRAccent).rgb;
    if (part < 29.5 || part > 39.5) return c;
    float3 picked;
    if (LRSecond(idx, picked)) return picked;
    if (dot(second, 1) < 0.001) return c * LRSecondLevel();
    bool desk = LRFromVideo() || (LRGrouped() && _UdonLRGroupTint[LRGroup()].a > 0.5) || LRP(_LRAudio).w > 0.5;
    return (desk ? lerp(c, max(c.r, max(c.g, c.b)), 0.7) : GammaToLinearSpace(second)) * LRSecondLevel();
}
// Level of everything in the housing that is not a beam.
float LRShow(int group) { return LRUser(_UdonLRUser[0].y) * (LRDesk() ? LRMaster(group) * (group >= 0 ? LRGroupLevel(group) : 1) : 1); }
float LRShow() { return LRShow(LRGroup()); }
// Rings and flash panels can listen to a group of their own, so they stay on, or flash, while the beams are dark. -1 = same group as the beams.
int LRRingGroup()  { return (int)fmod(round(LRP(_LRRing).w), 32) - 1; }
int LRFlashGroup() { return (int)floor(round(LRP(_LRRing).w) / 32) - 1; }
// The colour their own group has on the desk. False when it has none.
bool LRGroupColor(int group, out float3 c)
{
    c = 0;
    if (!LRDesk() || group < 0) return false;
    return LRTint(_UdonLRGroupTint[group], 0.5, c);
}
// Level of the rings or flash panels: their own group, else their own slider, else together with the beams.
float LRExtraShow(int group, float level) { return group < 0 && LRGrouped() && level >= 0 ? LRUser(_UdonLRUser[0].y) * LRMaster(LRGroup()) * level : LRShow(group < 0 ? LRGroup() : group); }
float4 LRPartLevels() { return LRGrouped() ? _UdonLRGroupPart[LRGroup()] : -1; }
float4 LRRingLight(float part) // rgb, level
{
    int group = LRRingGroup();
    float3 c, own = LRP(_LRRing).rgb;
    if (!LRGroupColor(group, c) && !(LRGrouped() && LRTint(_UdonLRGroupRing[LRGroup()], 0.5, c))) c = dot(own, 1) > 0.001 ? GammaToLinearSpace(own) : LRPartColor(0.5, part);
    return float4(c, LRP(_LRAccent).w * LRExtraShow(group, LRPartLevels().z));
}
// Flash panels: two of the four fire on every beat, by turns the left, middle and right ones. With strobe they follow the strobe.
// part 40 to 43: one panel, 44: the light of all of them.
float3 LRFlashLight(float part)
{
    float4 flash = LRP(_LRFlash), audio = LRAudioUse();
    int group = LRFlashGroup();
    float3 tone;
    if (!LRGroupColor(group, tone) && !(LRGrouped() && LRTint(_UdonLRGroupFlash[LRGroup()], 0.5, tone))) tone = GammaToLinearSpace(flash.rgb);
    float show = flash.w * LRExtraShow(group, LRPartLevels().w), t = LRTime(), hz = LRStrobe();
    if (show < 0.001) return 0;
    if (LRDesk()) hz = max(hz, _UdonLRMaster.w);
    float beat = audio.y > 0.01 ? smoothstep(0.45, 0.85, LRBand(audio.x, audio.z)) : exp(-5 * frac(t * 1.5 + LRP(_LRAim).z));
    if (hz > 0.01) beat = step(frac(LRFlashes(hz)), 0.3);
    if (_UdonLRLocal.x > 0.5) beat = 0.35 * LRCalm(hz > 0.01 ? hz : 1); // less strobe
    else if (part < 43.5 && hz < 0.01)
    {
        float k = floor(t * 1.5 + LRP(_LRAim).z) % 3, i = part - 40;
        beat *= i > k - 0.5 && i < k + 1.5 ? 1 : 0;
    }
    return tone * show * beat;
}

// ---------- motion ----------
// At rest a fixture hangs from its clamp and points down (-Y). Pan turns about Y, tilt about X.
// The heads of a Duo Beam Bar (parts 20 to 37) only tilt, each a tenth of a cycle after its neighbour. What other lights do with
// pan, they do with tilt, so every movement of the desk works on them.
// Pan and tilt that point the head along l (space of the fixture), the way that is nearest to where it is now.
float2 LRPoint(float3 l, float2 now, bool one)
{
    if (one) return float2(now.x, atan2(-l.z, -l.y));
    float2 to = float2(atan2(-l.x, -l.z), atan2(length(l.xz), -l.y));
    float way = to.x - now.x; way -= LR_TAU * round(way / LR_TAU);
    if (abs(way) > LR_TAU / 4) { way -= sign(way) * LR_TAU / 2; to.y = -to.y; } // the same direction, with the head tipped the other way
    return float2(now.x + way, to.y);
}
float3 LRMoveDir(float3 d, float part, float2 pt);
// The aim pad. TURN swings every beam to the same side, so a row keeps its fan. SPOT lets all of them meet in one place.
float2 LRPad(float2 pt, float pivotY, bool one)
{
    float4 turn = _UdonLRGroupTurn[LRGroup()]; float far = length(turn.xy);
    if (far > 0.003)
    {
        float3 d = normalize(mul((float3x3)unity_ObjectToWorld, LRMoveDir(float3(0, -1, 0), 2, pt)));
        float3 right = _UdonLRPadRight.xyz, ahead = float3(-right.z, 0, right.x);
        float level = dot(d, ahead); // beams that lie flat go up and down with the pad, all others to the back and the front
        float3 to = right * turn.x + lerp(ahead, float3(0, 1, 0), level * level) * turn.y;
        to -= d * dot(to, d);
        float a = far * 1.2; d = d * cos(a) + to / max(length(to), 1e-4) * sin(a);
        pt = LRPoint(normalize(mul((float3x3)unity_WorldToObject, d)), pt, one);
    }
    if (turn.z > 0.001)
    {
        float3 l = mul(unity_WorldToObject, float4(_UdonLRGroupSpot[LRGroup()].xyz, 1)).xyz - float3(0, pivotY, 0);
        pt = lerp(pt, LRPoint(l, pt, one), smoothstep(0, 1, turn.z));
    }
    return pt;
}
float2 LRPanTilt(float pivotY, float part)
{
    int bar = (int)round(part);
    bar = bar >= 20 && bar < 40 ? bar % 10 : -1;
    float4 mv = LRP(_LRMove), aim = LRP(_LRAim);
    int mode = (int)round(mv.x);
    float speed = mv.y;
    bool one = bar >= 0;
    if (one) aim.z += bar * 0.1;
    if (LRGrouped())
    {
        float4 g = _UdonLRGroups[LRGroup()];
        if (g.y > 0.5 && mode != 0 && mode != 9) mode = (int)round(g.y) - 1; // static fixtures stay static, follow spots keep following
        speed *= g.z;
    }
    float2 pt = aim.xy, size = mv.zw * LRTuneA().w * LRReach();
    if (LRGrouped() && round(mv.x) != 0 && mode != 9) pt = LRPad(pt, pivotY, one); // lights that never move stay where they are
    float t = LRSteps(speed) + aim.z;
    float a = LR_TAU * t;
    if (one && mode == 1) pt.y += sin(a - LR_TAU * bar * 0.1) * size.y;           // all heads together
    else if (one && mode == 7) pt.y += a;                                    // tumbling over and over
    else if (mode == 1) pt.x += sin(a) * size.x;                                  // sweep
    else if (mode == 2) pt.y += sin(a) * size.y;                             // nod
    else if (mode == 3) pt += float2(cos(a), sin(a)) * size;                 // circle
    else if (mode == 4) pt += float2(sin(a), sin(a * 2)) * size;             // figure eight
    else if (mode == 5)                                                      // ballyhoo
    {
        float s = aim.z * 37.0, b = LRSteps(speed) * LR_TAU;
        pt += float2(sin(b * 0.73 + s) + sin(b * 1.37 + s * 2.1), sin(b * 0.91 + s * 1.7) + sin(b * 1.13 + s * 0.6)) * 0.5 * size;
    }
    else if (mode == 6)                                                      // snap to a new position each step
    {
        if (LRBeatOn() && !LRFloats()) t = LRRounds(speed * 4); // all of them on the beat
        float k = floor(t), f = smoothstep(0, LRFloats() ? 1 : 0.25, frac(t)), s = floor(aim.z * 64) * 7.0;
        float2 p0 = float2(LRHash(k + s), LRHash(k + s + 3.3)), p1 = float2(LRHash(k + 1 + s), LRHash(k + 1 + s + 3.3));
        pt += (lerp(p0, p1, f) * 2 - 1) * size;
    }
    else if (mode == 7) pt.x += a;                                           // spin
    else if (mode == 8 && LRFloats()) pt.y += (0.5 + 0.5 * sin(a)) * size.y; // the same way up and down, without the music
    else if (mode == 8) pt.y += LRBand(LRAudioUse().x, aim.z * 0.5) * size.y; // audio bounce
    else if (mode == 9)                                                      // follow
    {
        float4 who = LRGrouped() ? _UdonLRGroupAim[LRGroup()] : _UdonLRTarget;
        float3 d = mul(unity_WorldToObject, float4(who.xyz, 1)).xyz - float3(0, pivotY, 0);
        if (who.w > 0.001)
        {
            float2 way = (one ? float2(0, atan2(-d.z, -d.y)) : float2(atan2(-d.x, -d.z), atan2(length(d.xz), -d.y))) - pt;
            way.x -= LR_TAU * round(way.x / LR_TAU); // the short way round
            pt += way * smoothstep(0, 1, who.w); // glides between rest and the person
        }
    }
    return pt;
}
float2 LRPanTilt(float pivotY) { return LRPanTilt(pivotY, 0); }
float3 LRRotX(float3 v, float a) { float s, c; sincos(a, s, c); return float3(v.x, v.y * c - v.z * s, v.y * s + v.z * c); }
float3 LRRotY(float3 v, float a) { float s, c; sincos(a, s, c); return float3(v.x * c + v.z * s, v.y, -v.x * s + v.z * c); }
// part: 0 fixed, 1 pans, 2 pans and tilts, 3 tilts the opposite way, 4 mirror (tilts half as far as its beam),
// 5 to 8 turn about their own pivot: 5 pans and tilts, 6 pans the opposite way, 7 and 8 are the mirrors of 5 and 6. 9 only tilts, for drums in a fixed frame. 10 pans the opposite way and never tilts.
// 20 to 27 are the heads of a bar that only tilt, 30 to 37 their other ends in the second colour, 40 to 44 its flash panels, which stay put.
void LRPart(float part, float2 pt, out float pan, out float tilt)
{
    int p = (int)round(part);
    if (p >= 20) { pan = 0; tilt = p < 40 ? pt.y : 0; return; }
    pan = p == 0 ? 0 : p == 6 || p == 8 || p == 10 ? -pt.x : pt.x;
    if (p == 9) { pan = 0; tilt = pt.y; return; }
    tilt = p < 2 || p == 10 ? 0 : pt.y * (p == 3 ? -1 : 1) * (p == 4 || p >= 7 ? 0.5 : 1);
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

// ---------- laser patterns from the desk ----------
// The desk has one row of keys for all lasers: 1 fan, 2 tunnel, 3 wave, 4 cross, 5 burst, 6 web, 7 sheet, 8 all in turn. Each kind of laser answers
// with the pattern of its own that comes closest. type: 0 = ordinary laser, 1 = Laser Star, 2 = Laser Bloom.
static const int LRLaserKeys[27] = { 0, 0, 1, 2, 4, 3, 5, 8, 0,   11, 13, 14, 17, 15, 12, 16, -1, 11,   18, 23, 22, 20, 24, 21, 19, -1, 18 };
int LRLaserMode(int type)
{
    int own = (int)round(LRP(_LRFx).x), key = LRGrouped() ? (int)round(_UdonLRGroupLaser[LRGroup()].x) : 0;
    if (type == 0 ? own > 10 : type == 1 ? own < 11 || own > 17 : own < 18) own = LRLaserKeys[type * 9]; // set to a pattern of another kind
    if (key < 1 || key > 8 || own == 7) return own; // the lenses of the Laser Bar only do parallel beams
    if (type == 0 && key == 8) key = 1 + (int)fmod(floor(LRTime() / 6), 6);
    int mode = LRLaserKeys[type * 9 + key];
    return mode < 0 ? own : mode;
}

// ---------- the Laser Bloom ----------
// Twelve arms around a hub, each with a second arm that swings on its end, and a laser on the tip of that one. Every arm is stored
// lying along +X with the front toward -Z, measured from the hub: parts 50 to 61 swing, 70 to 81 are the lasers, which swing along
// and aim by themselves. Sizes are the same as in LaserBloom.cs.
#define LR_BLOOM_HINGE float3(1.4, 0, -0.16)
#define LR_BLOOM_SWING 0.96
// aim of the lasers: 0 = across the middle, 90 = straight to the front, 180 = outward (degrees), roll of the fan, how wide it opens, twist to the side
static const float4 LRBloomLooks[6] = { float4(24, 0, 1, 0), float4(52, 10, 0.5, 38), float4(96, 90, 1, 0), float4(68, 0, 0.3, 0), float4(148, 0, 0.9, 0), float4(56, 90, 1.1, 0) };
static const int LRBloomOrder[8] = { 0, 5, 1, 2, 0, 3, 4, 1 };
float4 LRBloomLook() // aim, roll, twist in radians, z is how wide
{
    int mode = LRLaserMode(2) - 19;
    float t = LRSongTime() + LRP(_LRAim).z * 42;
    float4 look = LRBloomLooks[clamp(mode, 0, 5)];
    if (mode < 0) // goes through all of them, and each one flows into the next
    {
        float k = t / 7 * (1 + saturate(abs(LRP(_LRFx).y)) * 9) * LRTuneA().z, n = fmod(floor(k), 8);
        look = lerp(LRBloomLooks[LRBloomOrder[(int)fmod(n + 7, 8)]], LRBloomLooks[LRBloomOrder[(int)n]], smoothstep(0, 0.35, frac(k)));
    }
    look.x += 7 * sin(t * 0.31); look.y += 14 * sin(t * 0.23); look.z *= 0.88 + 0.12 * sin(t * 0.47);
    look.xyw *= LR_TAU / 360;
    return look;
}
// How far arm k is open, in radians: 0 = folded over the hub, a quarter turn = to the front, half a turn = wide open.
float LRBloomOpen(float k)
{
    float4 mv = LRP(_LRMove), aim = LRP(_LRAim);
    int mode = (int)round(mv.x);
    float speed = mv.y;
    if (LRGrouped())
    {
        float4 g = _UdonLRGroups[LRGroup()];
        if (g.y > 0.5 && mode != 0) mode = (int)round(g.y) - 1;
        speed *= g.z;
    }
    float t = LRSteps(speed) + aim.z, a = LR_TAU * t, at = k / 12, w = 0;
    if (mode == 1) w = sin(a) * (fmod(k, 2) > 0.5 ? -1 : 1);     // every second arm the other way
    else if (mode == 2) w = sin(a);                              // all together
    else if (mode == 3) w = sin(a + LR_TAU * at);                // one wave round the star
    else if (mode == 4) w = sin(a + LR_TAU * at * 2);            // two
    else if (mode == 7) w = sin(a + LR_TAU * at * 3);            // three
    else if (mode == 5) w = 0.5 * (sin(a * 0.73 + k * 2.4) + sin(a * 1.31 + k * 4.1)); // each on its own
    else if (mode == 6)                                          // a new star on every step, always even all the way round
    {
        float n = floor(t), f = smoothstep(0, 0.6, frac(t));
        float2 fold = 2 + floor(float2(LRHash(n + 5.1), LRHash(n + 6.1)) * 3); // repeats every 2, 3 or 4 arms
        float2 h = float2(LRHash(n * 3.7 + fmod(k, fold.x) * 1.9), LRHash((n + 1) * 3.7 + fmod(k, fold.y) * 1.9));
        w = lerp(h.x, h.y, f) * 2 - 1;
    }
    else if (mode == 8) w = LRBand(LRAudioUse().x, abs(at - 0.5) * 0.4) * 2 - 1;      // opens with the music
    return clamp(LR_TAU / 4 + aim.y + w * mv.w * LRTuneA().w, 0.05, LR_TAU / 2 - 0.05);
}
float3 LRBloomTurn(float3 v, float k) { float s, c; sincos(k * LR_TAU / 12, s, c); return float3(v.x * c - v.y * s, v.x * s + v.y * c, v.z); }
float3 LRBloomTip(float open) { return LR_BLOOM_HINGE + LR_BLOOM_SWING * float3(-cos(open), 0, -sin(open)); }
bool LRIsBloom(float part) { return part > 49.5 && part < 81.5; }
float3 LRBloomDir(float3 d, float part)
{
    float k = round(part) - (part < 69.5 ? 50 : 70);
    return LRBloomTurn(LRRotY(d, LR_TAU / 4 - (part < 69.5 ? LRBloomOpen(k) : LRBloomLook().x)), k);
}
float3 LRBloomPos(float3 p, float3 hub, float part)
{
    float k = round(part) - (part < 69.5 ? 50 : 70), open = LRBloomOpen(k);
    if (part < 69.5) p = LR_BLOOM_HINGE + LRRotY(p - LR_BLOOM_HINGE, LR_TAU / 4 - open);
    else p = LRBloomTip(open) + LRRotY(p, LR_TAU / 4 - LRBloomLook().x);
    return hub + LRBloomTurn(p, k);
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
