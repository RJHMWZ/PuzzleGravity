Shader "Prism Foundry/Coated"
{
    Properties
    {
        _Color ("Tint", Color) = (0.25, 0.8, 0.7, 1)
        _Glow ("Glow", Range(0, 1)) = 0
        _Polish ("Polish", Range(0, 1)) = 0.55
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            UNITY_INSTANCING_BUFFER_START(Surface)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
                UNITY_DEFINE_INSTANCED_PROP(float, _Glow)
            UNITY_INSTANCING_BUFFER_END(Surface)
            half _Polish;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 local : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.position = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.local = v.vertex.xyz;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half3 tint = UNITY_ACCESS_INSTANCED_PROP(Surface, _Color).rgb;
                half glow = UNITY_ACCESS_INSTANCED_PROP(Surface, _Glow);
                half3 n = normalize(input.normal);
                half3 view = normalize(UnityWorldSpaceViewDir(input.world));
                half3 key = normalize(half3(-0.54, 0.81, 0.39));
                half3 fill = normalize(half3(0.73, 0.22, -0.45));
                half keyLight = saturate(dot(n, key));
                half fillLight = saturate(dot(n, fill));
                half spec = pow(saturate(dot(n, normalize(view + key))), 21.0) * _Polish;
                half rim = pow(1.0 - saturate(dot(n, view)), 3.0) * (0.15 + _Polish * 0.38);
                half height = saturate(input.local.y + 0.5);
                half3 color = tint * (0.33 + keyLight * 0.57 + fillLight * 0.10 + height * 0.15 + glow * 0.52);
                color += half3(0.44, 0.73, 0.91) * fillLight * rim * 0.35;
                color += (tint * 0.45 + half3(0.72, 0.86, 0.94)) * spec * 0.53;
                color += tint * rim * (0.45 + glow);
                return half4(color, 1);
            }
            ENDCG
        }
    }
}
