// The video picture: used by the video wall and by the reader that turns it into light colours.
#ifndef LUMARIG_VIDEO_INCLUDED
#define LUMARIG_VIDEO_INCLUDED
#include "LumaCore.cginc"

float4 _Udon_VideoTex_ST;        // set by the video player together with _Udon_VideoTex
Texture2D<float4> _UdonLRPicture; // picture chosen on the LumaVideo component

// Test picture for scenes without a video player: slow colour fields, rings and a sweeping bar.
float3 LRTestPicture(float2 uv)
{
    float t = LRTime(), scene = floor(t / 12), change = smoothstep(0, 0.12, frac(t / 12));
    float2 p = (uv - 0.5) * float2(1.8, 1);
    float hue = lerp(LRHash(scene - 1), LRHash(scene), change);
    float2 q = p + 0.25 * float2(sin(t * 0.31 + p.y * 3), cos(t * 0.27 + p.x * 2.4));
    float field = 0.5 + 0.5 * sin(q.x * 2.6 + sin(q.y * 3.1 + t * 0.4) * 1.3);
    float3 c = LRHue(hue + field * 0.42) * (0.25 + 0.75 * smoothstep(0.1, 0.9, 0.5 + 0.5 * sin(q.x * 4 - q.y * 3 + t * 0.7)));
    float ring = frac(length(p) * 1.6 - t * 0.35);
    c += LRHue(hue + 0.55) * smoothstep(0.16, 0, abs(ring - 0.5)) * 0.9;
    float bar = p.x * 0.8 + p.y * 0.35 - (frac(t * 0.13) * 3 - 1.5);
    c = lerp(c, 1, smoothstep(0.07, 0.02, abs(bar)) * 0.8);
    return c * c; // to linear light
}

float2 LRPictureSize()
{
    uint w, h;
    if (_UdonLRVideo.y > 0.5) _UdonLRPicture.GetDimensions(w, h); else _Udon_VideoTex.GetDimensions(w, h);
    return float2(w, h);
}

// Colour of the picture in linear light. Bottom left is 0, 0.
float3 LRPicture(float2 uv)
{
    if (!LRHasVideo()) return _UdonLRVideo.x > 0.5 && _UdonLRVideo.w < 0.5 ? 0 : LRTestPicture(uv);
    float3 c; bool raw;
    if (_UdonLRVideo.y > 0.5)
    {
        raw = _UdonLRVideo.z > 0.5;
        if (raw) uv.y = 1 - uv.y;
        c = _UdonLRPicture.SampleLevel(sampler_LinearClamp, uv, 0).rgb;
    }
    else
    {
        float4 st = _Udon_VideoTex_ST;
        if (abs(st.x) + abs(st.y) < 1e-4) st = float4(1, 1, 0, 0); // players that do not set it
        raw = st.y < 0; // a stream straight from the decoder is upside down and still in gamma space
        c = _Udon_VideoTex.SampleLevel(sampler_LinearClamp, uv * st.xy + st.zw, 0).rgb;
    }
    return raw ? GammaToLinearSpace(saturate(c)) : max(c, 0);
}
#endif
