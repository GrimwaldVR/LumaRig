// Every beam of a fixture (1 to 37) in one instanced draw call. Each pixel solves the cone exactly, marches a few
// haze samples up to the scene depth. LumaBeamSurface draws the light on objects.
Shader "LumaRig/Beam"
{
    Properties
    {
        [IntRange] _Steps ("Haze samples", Range(4, 24)) = 10
        _Volume ("Haze brightness", Range(0, 4)) = 1
        _Surface ("Surface light brightness", Range(0, 4)) = 1
        _Flare ("Lens flare brightness", Range(0, 4)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent+103" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Pass
        {
            Blend One One, Zero One
            ZWrite Off ZTest Always Cull Front

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            #include "LumaBeam.cginc"

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.screen.xy / i.screen.w;
                float3 eye = _WorldSpaceCameraPos, rd = normalize(i.world - eye);
                float scene = LRSceneDistance(LRAt(i), mul(UNITY_MATRIX_V, float4(i.world, 1)).xyz);
                float3 hit = eye + rd * scene;

                if (i.fx.w >= 0)
                {
                    float q = length(i.quad);
                    float g = saturate(1 - q);
                    return float4(i.color.rgb * i.fx.w * _Flare * LRUser(_UdonLRUser[1].z) * (g * g * g * 0.5 + 0.02 * g / (q * q + 0.02)), 0);
                }

                float3 a = i.axis.xyz;
                float k = i.axis.w, r0 = i.src.w, len = i.side.w;
                float3 sx = i.side.xyz, sy = cross(a, sx);
                int gobo = (int)round(i.fx.x);

                // ray against the slab 0 <= h <= len, then against the cone
                float3 o = eye - i.src.xyz;
                float oa = dot(o, a), da = dot(rd, a);
                da = abs(da) < 1e-5 ? 1e-5 : da;
                float ta = -oa / da, tb = (len - oa) / da;
                float t0 = max(min(ta, tb), 0), t1 = max(ta, tb);
                float3 op = o - a * oa, dp = rd - a * da;
                float rr = r0 + k * oa;
                float A = dot(dp, dp) - k * k * da * da, B = dot(op, dp) - k * da * rr, C = dot(op, op) - rr * rr;
                A = abs(A) < 1e-6 ? 1e-6 : A;
                float disc = B * B - A * C;
                if (disc < 0) { if (A > 0) discard; }
                else
                {
                    float s = sqrt(disc), x0 = min((-B - s) / A, (-B + s) / A), x1 = max((-B - s) / A, (-B + s) / A);
                    if (A > 0) { t0 = max(t0, x0); t1 = min(t1, x1); }
                    else if (x0 > t0) t1 = min(t1, x0);
                    else t0 = max(t0, x1);
                }

                float haze = 0;
                float tEnd = min(t1, scene);
                float amount = LRHaze() * i.fx.z * _Volume * LRUser(_UdonLRUser[0].z);
                float c = dot(a, -rd); // haze scatters forward: beams coming at you look brighter
                amount *= 0.55 * (0.35 + 0.75 * pow(1.3 / max(1.6 - 1.1 * c, 0.05), 1.5) * 0.6);
                // How bright this beam can get here, roughly. Whoever stands on stage looks through dozens of beams at once and
                // most of them add next to nothing: those get a few samples and plain haze, the ones you see get all of theirs.
                float hA = max(min(oa + da * t0, oa + da * tEnd), 0), hB = max(oa + da * (t0 + tEnd) * 0.5, 0);
                float guess = max(i.color.r, max(i.color.g, i.color.b)) * amount * max(tEnd - t0, 0) * 0.5 * (Falloff(hA, r0 + k * hA, len) + Falloff(hB, r0 + k * hB, len));
                [branch] if (tEnd > t0 && guess > 0.0002)
                {
                    int steps = (int)(_Steps * (gobo == 0 ? 1.0 : 1.6)); // patterned beams need finer sampling
                    int quality = LRQuality();
                    // Low, Medium and High are for playing; Ultra is for recording and takes no shortcuts.
                    float budget = steps * (quality == 0 ? 0.25 : quality == 1 ? 0.35 : quality == 2 ? 0.5 : 2) * (_VRChatMirrorMode > 0.5 ? 0.5 : 1);
                    // A ray that crosses a plain beam sideways sees one smooth hump and needs far fewer samples than one that runs
                    // along it. Beams that are thin on screen need fewer as well.
                    // Wide floods keep all of theirs: they are brightest right at the lens, where too few samples show as grain.
                    if (gobo == 0)
                    {
                        float mid = (t0 + tEnd) * 0.5, wide = max(r0 + k * max(oa + da * mid, 0), 0.01);
                        budget *= lerp(0.5, 1, max(saturate(((tEnd - t0) / wide - 2.5) / 6), saturate(k * 2.5 - 0.3))) * lerp(0.7, 1, saturate(wide / mid * 25));
                    }
                    if (quality < 3) budget *= saturate(sqrt(guess / 0.08));
                    steps = max((int)(budget + 0.5), quality < 3 ? (LRShrunk() ? 1 : 2) : 4);
                    float fog = saturate(guess * 100 - 0.5);
                    float dt = (tEnd - t0) / steps;
                    float jitter = frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715))));
                    // nine pixels share the work: Haze End takes the average of every 3 x 3
                    if (LRShrunk()) { uint2 c3 = (uint2)i.pos.xy % 3u; jitter = ((c3.x * 3u + (c3.y + c3.x) % 3u * 4u) % 9u + 0.5) / 9; }
                    [loop] for (int j = 0; j < steps; j++)
                    {
                        float t = t0 + (j + jitter) * dt;
                        float3 p = eye + rd * t;
                        float3 l = p - i.src.xyz;
                        float h = dot(l, a), r = r0 + k * h;
                        float2 q = float2(dot(l, sx), dot(l, sy)) / r;
                        float d = pow(saturate(1 - dot(q, q)), 0.7 + 1.6 * i.color.w); // dense core, thin rim
                        haze += d * Falloff(h, r, len) * (fog > 0 ? lerp(1, LRFog(p), fog) : 1) * LRGobo(q, gobo, i.fx.y) * LRLitAir(p, i.block) * saturate(t * 0.2 + 0.05); // thins out at the eye, so standing in a beam is no whiteout
                    }
                    haze *= dt * amount;
                }

                // A little light is added whatever the colour of the surface, so even black outfits show up.
                float3 lit = 0;
                [branch] if (scene > t0 - 0.05 && scene < t1 + 0.05 && scene < 9000) lit = SurfaceLight(i, rd, hit);
                return float4(i.color.rgb * haze + lit * 0.18, 0);
            }
            ENDCG
        }
    }
}
