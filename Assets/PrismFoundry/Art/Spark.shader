Shader "Prism Foundry/Spark"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend SrcAlpha One
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Vertex
            {
                float4 position : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Vertex v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.position);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half2 centered = abs(input.uv - .5);
                half diamond = 1.0 - smoothstep(.23, .49, centered.x + centered.y);
                half core = 1.0 - smoothstep(.0, .31, length(centered));
                return half4(lerp(input.color.rgb, (half3)1, core * .54), input.color.a * diamond);
            }
            ENDCG
        }
    }
}
