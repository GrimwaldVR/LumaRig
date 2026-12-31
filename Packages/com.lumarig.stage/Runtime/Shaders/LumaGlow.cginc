// The light map of the room: a small 3D grid that holds the light of all lamps, as it is right now. Any surface can read it.
#ifndef LUMARIG_GLOW_INCLUDED
#define LUMARIG_GLOW_INCLUDED
#define LR_GX 48
#define LR_GY 20
#define LR_GZ 48
#define LR_GROW 5   // floors next to each other in the texture
#define LR_GATLAS float2(LR_GX * LR_GROW, LR_GZ * 4 * 3)
Texture2D<float4> _UdonLRGlow;
float4 _UdonLRGlowMin, _UdonLRGlowSize; // where the grid is, w = 1 while it runs; how big it is, w = strength
#ifndef LUMARIG_CORE_INCLUDED
SamplerState sampler_LinearClamp;
#endif

// Red, green and blue each have a map of their own: xyz = from where, times how much, w = how much.
float4 LRGlowRead(float2 cell, float floorAt, int channel)
{
    float2 tile = float2(fmod(floorAt, LR_GROW), floor(floorAt / LR_GROW) + channel * 4);
    return _UdonLRGlow.SampleLevel(sampler_LinearClamp, (tile * float2(LR_GX, LR_GZ) + cell) / LR_GATLAS, 0);
}
void LRGlowAt(float3 p, out float4 r, out float4 g, out float4 b)
{
    r = g = b = 0;
    if (_UdonLRGlowMin.w < 0.5) return;
    float3 q = (p - _UdonLRGlowMin.xyz) / _UdonLRGlowSize.xyz;
    float3 e = saturate((0.5 - abs(q - 0.5)) * 20); // fades out at the edge of the grid
    float fade = e.x * e.y * e.z;
    if (fade <= 0) return;
    float2 cell = clamp(q.xz * float2(LR_GX, LR_GZ), 0.5, float2(LR_GX, LR_GZ) - 0.5);
    float y = clamp(q.y * LR_GY - 0.5, 0, LR_GY - 1.001), low = floor(y), k = y - low;
    r = lerp(LRGlowRead(cell, low, 0), LRGlowRead(cell, low + 1, 0), k) * fade;
    g = lerp(LRGlowRead(cell, low, 1), LRGlowRead(cell, low + 1, 1), k) * fade;
    b = lerp(LRGlowRead(cell, low, 2), LRGlowRead(cell, low + 1, 2), k) * fade;
}
// Light on a matt surface that faces n, and what a rough mirror shows in direction m.
float LRGlowMatt(float4 c, float3 n) { return max(0.5 * (c.w + dot(c.xyz, n)), 0); }
float LRGlowShine(float4 c, float3 m, float tight)
{
    float far = length(c.xyz), clear = saturate(far / max(c.w, 1e-5)); // 1: all of it comes from one side
    float d = saturate(0.5 + 0.5 * dot(c.xyz / max(far, 1e-5), m));
    return c.w * lerp(0.5, pow(d, tight) * (0.5 + tight * 0.22), clear);
}
#endif
