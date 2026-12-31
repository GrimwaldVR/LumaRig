// Writes the light of the rig into the atlas of VRC Light Volumes, so avatars and every material with light volumes take the light of
// the show. The rest of the atlas is passed on as it was baked. VolumeSetup.cs fills in the numbers.
Shader "Hidden/LumaRig/Volume"
{
    Properties
    {
        _MainTex ("Baked", 3D) = "black" {}
        _At0 ("", Vector) = (0, 0, 0, 0)
        _At1 ("", Vector) = (0, 0, 0, 0)
        _At2 ("", Vector) = (0, 0, 0, 0)
        _Low ("", Vector) = (0, 0, 0, 0)
        _Size ("", Vector) = (1, 1, 1, 0)
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #include "UnityCustomRenderTexture.cginc"
            #pragma vertex CustomRenderTextureVertexShader
            #pragma fragment frag
            #pragma target 4.5
            Texture3D<float4> _MainTex; SamplerState sampler_LinearClamp;
            Texture2D<float4> _UdonLRLamps; // what every lamp does right now, see LumaGlow.shader: color + reach, place, direction + tan of half the angle
            float4 _UdonLRLampCount, _UdonLRGlowMin;
            float4 _At0, _At1, _At2, _Low, _Size; // corners of the three blocks in the atlas, w: size of a block. Then the box in the world

            // Inside a block (and in the one voxel around it, which filtering reads): where in the box of the volume.
            bool Inside(float3 uvw, float3 corner, float3 size, float3 voxel, out float3 q)
            {
                q = (uvw - corner) / max(size, 1e-5); float3 rim = 1.1 * voxel / max(size, 1e-5);
                bool yes = all(q > -rim) && all(q < 1 + rim); q = saturate(q);
                return yes && size.x > 0;
            }
            // Light at one point of the room from all lamps. For each color: xyz = from where, times how much, w = how much.
            void Gather(float3 p, out float4 r, out float4 g, out float4 b)
            {
                r = g = b = 0;
                int count = _UdonLRGlowMin.w > 0.5 ? min((int)_UdonLRLampCount.x, 128) : 0;
                [loop] for (int k = 0; k < count; k++)
                {
                    float4 c = _UdonLRLamps.Load(int3(k, 0, 0)); float most = max(c.r, max(c.g, c.b));
                    if (most < 0.002) continue;
                    float3 lamp = _UdonLRLamps.Load(int3(k, 1, 0)).xyz; float4 aim = _UdonLRLamps.Load(int3(k, 2, 0));
                    float3 to = lamp - p; float far2 = dot(to, to), far = sqrt(far2) + 1e-4, along = -dot(to, aim.xyz), len = max(c.a, 0.1), h = clamp(along, 0, len);
                    float off = length(lamp + aim.xyz * h - p), wide = 0.1 + aim.w * h, end = 1 - h / len, face = saturate(0.5 + 0.5 * along / far);
                    // in the beam: as much as the beam fills of a voxel, so thin beams do not flicker from one to the next
                    float fills = wide / (wide + 0.45), edge = off / (wide + 0.45); edge *= edge;
                    float w = along > 0 ? 0.3 * fills * fills * end / (1 + edge * edge) : 0;
                    w += 0.05 / (off + 0.6 + wide * 0.7) * saturate(1 - off / 9) * end; // next to it: its haze
                    w += 1.6 * (0.04 + saturate(aim.w)) * face * face * face / (far2 + 9); // and what fills the room, most of it in front of the lamp
                    w /= 1 + 0.3 * most; // very strong lamps do not drown the others
                    float4 from = float4(to / far, 1) * w;
                    r += from * c.r; g += from * c.g; b += from * c.b;
                }
            }
            float4 frag(v2f_customrendertexture i) : SV_Target
            {
                float3 uvw = i.globalTexcoord.xyz, size = float3(_At0.w, _At1.w, _At2.w), n, q;
                _MainTex.GetDimensions(n.x, n.y, n.z); float3 voxel = 1 / max(n, 1);
                int block = 0;
                if (!Inside(uvw, _At0.xyz, size, voxel, q)) { block = 1; if (!Inside(uvw, _At1.xyz, size, voxel, q)) { block = 2; if (!Inside(uvw, _At2.xyz, size, voxel, q)) return _MainTex.SampleLevel(sampler_LinearClamp, uvw, 0); } }
                float4 r, g, b; Gather(_Low.xyz + q * _Size.xyz, r, g, b); // xyz: from where, w: how much
                r *= 0.5; g *= 0.5; b *= 0.5;
                if (block == 0) return float4(r.w, g.w, b.w, r.z);
                if (block == 1) return float4(r.x, g.x, b.x, g.z);
                return float4(r.y, g.y, b.y, b.z);
            }
            ENDCG
        }
    }
}
