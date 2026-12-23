// Used only in the editor to measure what surrounds a fixture: writes 1 / depth.
Shader "Hidden/LumaRig/Surroundings"
{
    SubShader
    {
        Pass
        {
            Cull Back ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos : SV_POSITION; float depth : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.depth = -UnityObjectToViewPos(vertex.xyz).z;
                return o;
            }
            float4 frag(v2f i) : SV_Target { return 1 / max(i.depth, 1e-3); }
            ENDCG
        }
    }
}
