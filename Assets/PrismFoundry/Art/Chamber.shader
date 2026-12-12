Shader "Prism Foundry/Chamber"
{
    Properties { _Travel ("Travel", Float) = 0 }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Opaque" }
        Pass
        {
            Cull Off ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Travel;
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = float4(v.vertex.xy * 2, .5, 1);
                o.uv = v.vertex.xy + .5;
                #if UNITY_UV_STARTS_AT_TOP
                    if (_ProjectionParams.x < 0) o.uv.y = 1.0 - o.uv.y;
                #endif
                return o;
            }

            float hash(float p) { return frac(sin(p * 45.129 + 3.31) * 4231.874); }

            float streaks(float2 p, float density, float seed)
            {
                float angle = atan2(p.y, p.x) * (density / 6.2831853);
                float sector = floor(angle);
                float n = hash(sector + seed);
                float speed = .14 + n * .16;
                float r = length(p);
                float delta = abs(frac(angle) - (.15 + hash(sector * 5 + seed) * .7));
                float streakWidth = 1.0 - smoothstep(.012, .055, delta);
                float d = frac(hash(sector + seed * 2) + _Travel * speed);
                float tail = (.011 + n * .094) * d;
                float trace = smoothstep(d - tail, d, r) * (1.0 - smoothstep(d, d + .002, r));
                return trace * streakWidth * n * smoothstep(.1, .35, d) * (1.0 - smoothstep(.72, 1.0, d));
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv - float2(.5, .31);
                p.x *= _ScreenParams.x / _ScreenParams.y;
                float r = length(p);
                float aura = exp(-8.0 * dot(p, p));
                float bloom = exp(-32.0 * dot(p, p));
                float horizon = smoothstep(0.0, .97, i.uv.y);
                half3 sky = lerp(half3(.034,.031,.115), half3(.045,.076,.19), horizon);
                sky += aura * half3(.07,.082,.21) + bloom * half3(.024,.068,.085);
                sky += half3(.115,.055,.14) * exp(-18.0 * dot(p - float2(-.24,.32), p - float2(-.24,.32)));
                sky = GammaToLinearSpace(sky * half3(1.02, 1.18, 1.04));
                sky += half3(.14,.43,.67) * streaks(p, 147, 12.3);
                sky += half3(.43,.33,.61) * streaks(p, 95, 102.7);
                return half4(sky, 1);
            }
            ENDCG
        }
    }
}
