// Shrinks the video picture to a few strong light colours. Drawn into a 32 x 32 texture that LumaVideo owns.
Shader "Hidden/LumaRig/Video Reader"
{
    SubShader
    {
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha // eases from the last colours to the new ones
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "LumaVideo.cginc"
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex.xyz);
                o.uv = uv;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                // Plain averaging turns most pictures brown. Strong, bright pixels count for more here.
                float3 sum = 0; float weight = 0, bright = 0;
                [loop] for (int k = 0; k < 36; k++)
                {
                    float2 cell = (float2(k % 6, k / 6) + 0.5) / 6 - 0.5;
                    float3 c = LRPicture(saturate(i.uv + cell * 2.0 / 32));
                    float high = max(c.r, max(c.g, c.b)), low = min(c.r, min(c.g, c.b));
                    float w = 0.02 + high * 0.1 + (high - low);
                    sum += c * w; weight += w; bright += high;
                }
                sum /= weight; bright /= 36;
                float top = max(sum.r, max(sum.g, sum.b));
                float3 hue = pow(sum / (top + 0.003), max(_UdonLRVideoLook.y, 1));
                float level = lerp(1, saturate(sqrt(bright) * 1.3), _UdonLRVideoLook.z);
                return float4(hue * level, saturate(_UdonLRVideoLook.x));
            }
            ENDCG
        }
    }
}
