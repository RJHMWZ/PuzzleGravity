Shader "Prism Foundry/Glass Cut"
{
    Properties { [PerRendererData] _MainTex ("Snapshot", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Age, _LiveGlass;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 data : TEXCOORD1; };
            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.data = v.color;
                return o;
            }

            float hash(float s) { return frac(sin(s*13.153)*4315.16); }

            half4 tunnel(float2 p)
            {
                float t = max(0.,_Age-.29);
                float r = length(p);
                float a = atan2(p.y,p.x+.00001);
                float sector = a*36. + .8*sin(8.*r-8.*t);
                float seed = hash(floor(sector));
                float arc = abs(frac(sector)-.5);
                float head = frac(3.*seed+t*(.75+seed*1.4));
                float streak = (1.-smoothstep(.006,.135,arc))*smoothstep(head-.108*seed-.001,head,r)
                    *(1.-smoothstep(head,head+.005,r))*seed;
                float3 hue = lerp(float3(.17,.8,1.),float3(.78,.27,1.),.5+.5*sin(3.*a-4.*t));
                float wave = exp(-abs(r-t*2.6)*36.);
                float3 c = float3(.003,.005,.027)+float3(.09,.13,.25)*exp(-r*8.)+hue*.47*wave;
                // Fine spiral filaments and a faster layer of glinting dust behind the glass.
                float bend = a*5.+r*26.-t*11.+sin(3.*a+t*7.)*.9;
                float filament = abs(frac(bend*.159155)-.5)*(.09+r);
                float dust = hash(floor(a*92.));
                float delta = abs(r-frac(dust*18.+t*(1.7+dust)));
                float speck = (1.-smoothstep(0.,.019,delta))*(1.-smoothstep(0.,.19,abs(frac(a*92.)-.5)));
                c += (hue+.75)*(streak*1.3+speck*dust)*smoothstep(.03,.13,r);
                c += (hue+.5)*(.86*exp(-filament*510.)+.19*exp(-filament*78.))
                    * smoothstep(.018,.075,r)*(1.-smoothstep(.07,.34,r))*(.58+.42*cos(r*41.-t*13.));
                return half4(c,1.-smoothstep(.49,.93,_Age));
            }

            half4 slash(float2 uv,float aspect)
            {
                float tip = _Age*8.2-.085;
                float2 delta = float2((uv.x-tip)*aspect,uv.y-.21-.58*tip);
                float d = abs(uv.y-.21-uv.x*.58)*aspect/length(float2(aspect,.58));
                float trail = smoothstep(-.035,.02,tip-uv.x)*(1.-smoothstep(.145,.328,_Age));
                float core = 1.-smoothstep(.001,.006,d);
                float flare = exp(-length(delta)*21.)+exp(-abs(delta.x)*240.-abs(delta.y)*7.)
                    +exp(-abs(delta.y)*330.-abs(delta.x)*9.);
                float light = trail*(core+.95*exp(-d*79.)+.24*exp(-d*12.))+flare*2.;
                float flash = .34*exp(-abs(_Age-.295)*36.);
                return half4(lerp(float3(.17,.62,1.),1.,saturate(light-.14)),saturate(light+flash));
            }

            half4 frag(v2f i) : SV_Target
            {
                float aspect = _ScreenParams.x/_ScreenParams.y;
                if (i.uv.x > 3.5) return slash(i.uv-float2(4,0),aspect);
                if (i.uv.x > 1.5) return tunnel((i.uv-float2(2.5,.5))*float2(aspect,1.));

                float2 uv = i.uv;
                // ScreenCapture copies the native back buffer, including its texture origin.
                #if UNITY_UV_STARTS_AT_TOP
                    uv.y = 1.-uv.y;
                #endif
                float2 p = uv-.5;
                float r = length(p);
                float cracks = smoothstep(.084,.153,_Age-r*.146);
                float flight = smoothstep(.27,.52,_Age);
                // Fan vertices have zero red on the outline, one at the pivot.
                float edge = i.data.r / max(.00001,fwidth(i.data.r));
                float seam = (1.-smoothstep(.14,.93,edge))*cracks;
                float bevel = (1.-smoothstep(.1,1.16,abs(edge-1.05)))*cracks;
                float3 foil = .54+.46*cos(float3(1.9,.1,4.2)+p.x*8.+p.y*15.+_Age*16.);
                float refraction = i.data.b;
                // In Playworks draw cracks over the live UI, then switch behind opaque crystal.
                if (_LiveGlass > .5)
                {
                    float cover = smoothstep(.19,.28,_Age);
                    half3 crystal = float3(.02,.035,.12)+foil*(.18+.58*refraction+.45*bevel);
                    crystal = lerp(crystal,lerp(.01,foil+.32,flight),seam);
                    return half4(crystal,i.data.a*max(cover,seam+.35*bevel));
                }
                float2 offset = p*(.009*flight+.001*bevel);
                half3 c = tex2D(_MainTex,uv).rgb;
                c.r = tex2D(_MainTex,uv+offset).r;
                c.b = tex2D(_MainTex,uv-offset).b;
                c *= 1.-.19*cracks-.32*refraction;
                c += foil*((.045+.16*flight)*bevel+refraction*.48)+.54*pow(refraction,5.);
                c = lerp(c,lerp(float3(.005,.009,.031),foil+.25,flight),seam);
                return half4(c,i.data.a);
            }
            ENDCG
        }
    }
}
