// Lighting shared by housings and the console. Include after UnityLightingCommon.cginc.
#ifndef LUMARIG_SURFACE_INCLUDED
#define LUMARIG_SURFACE_INCLUDED
float _Fill, _Reflect;

// What a surface reflects: the world's probe, plus a small made-up studio so shapes read in black rooms.
float3 Environment(float3 r, float rough)
{
    float4 probe = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, r, rough * (1.7 - 0.7 * rough) * 6);
    float3 c = DecodeHDR(probe, unity_SpecCube0_HDR) * _Reflect;
    float edge = 0.04 + rough * 0.6;
    float box = smoothstep(0.55 - edge, 0.55 + edge, r.y) * 0.16 + smoothstep(0.8 - edge, 0.8 + edge, dot(r, normalize(float3(-0.7, 0.15, -0.6)))) * 0.2
              + smoothstep(0.85 - edge, 0.85 + edge, dot(r, normalize(float3(0.8, -0.1, 0.5)))) * 0.12;
    return c + _Fill * (0.012 + box) * float3(0.9, 0.95, 1.05);
}

float3 Shade(float3 n, float3 view, float3 albedo, float metal, float rough)
{
    rough = clamp(rough, 0.03, 1);
    float nv = saturate(dot(n, view));
    float3 f0 = lerp(0.04, albedo, metal), diffuse = albedo * (1 - metal);
    float3 fresnel = f0 + (max(1 - rough, f0) - f0) * pow(1 - nv, 5);
    float3 ambient = max(ShadeSH9(float4(n, 1)), 0) + _Fill * 0.05 * (0.6 + 0.4 * n.y);
    float3 c = diffuse * ambient + Environment(reflect(-view, n), rough) * fresnel;
    float3 l = _WorldSpaceLightPos0.xyz, h = normalize(l + view + 1e-5);
    float a2 = rough * rough * rough * rough, nh = saturate(dot(n, h)), nl = saturate(dot(n, l)), dd = nh * nh * (a2 - 1) + 1;
    return c + _LightColor0.rgb * nl * (diffuse + fresnel * min(a2 / (dd * dd * max(4 * (nl + 0.1) * (nv + 0.1), 0.05)), 20));
}
#endif
