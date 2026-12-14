Shader "Prism Foundry/Title Glass"
{
    Properties { [PerRendererData] _MainTex ("Artwork", 2D) = "white" {} }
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
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 tint : COLOR; };
            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.tint = v.color;
                return o;
            }

            half3 aurora(float2 uv, float aspect)
            {
                float t = _Time.y;
                float scale = max(.89,aspect / .5625);
                float x = (uv.x-.5)*scale;
                // Continue the outer sky on wider displays without stretching the central prism.
                float outside = max(abs(x)-.5,0.);
                float2 at = float2(.5 + sign(x)*(min(.5,abs(x))-.105*(1.-exp(-outside*9.))), uv.y);
                float yScale = min(1., aspect / (.5625*scale));
                at.y = saturate((uv.y-.435)/yScale+.435);
                half3 c = tex2D(_MainTex,at).rgb;
                c *= 1.-.43*(1.-smoothstep(.28,.315,uv.y));
                c = lerp(c,half3(.003,.006,.04),1.-exp(-outside*9.));
                // Glints cross bright facets, with faint rising motes over the lake.
                float beam = abs(frac(t*.185-.18*x+.09*uv.y)-.5);
                c += c * (.34*(1.-smoothstep(.0,.038,beam)) + .09*sin(3.*t+12.*uv.y));
                float2 cell = float2(x,uv.y*1.78)*12. + float2(0,-t*.31);
                float seed = frac(sin(dot(floor(cell),float2(23.3,177.1)))*2031.);
                float2 s = abs(frac(cell)-.18-.64*frac(seed*float2(36.,77.)));
                float star = (1.-smoothstep(.0,.032,length(s)))+.8*(1.-smoothstep(0.,.009,min(s.x,s.y)))
                    *(1.-smoothstep(0.,.14,max(s.x,s.y)));
                c += star * smoothstep(.76,.99,seed) * (.5+.5*sin(t*3.+seed*74.)) * half3(.5,.85,1.);
                return c;
            }

            half4 frag(v2f i) : SV_Target
            {
                float style = floor(i.uv.y*.5+.1);
                float2 uv = i.uv-float2(0,style*2.);
                float aa = max(abs(ddy(uv.y)),.0001);
                float aspect = aa / max(abs(ddx(uv.x)),.00001);
                if (style < .5) return half4(aurora(uv,aspect),1.);
                float2 p = (uv-.5)*float2(aspect,1.);
                bool gear = style < 1.5;
                bool play = abs(style-2.)<.5;
                bool levels = abs(style-3.)<.5;
                bool panel = abs(style-4.)<.5;
                float2 q = abs(float2(p.x-p.y*(play || levels ? .24 : 0.),p.y));
                float2 side = q - float2(aspect*.5-(panel ? .012 : .181), panel ? .488 : .406);
                float d = max(max(side.x,side.y), (side.x+side.y+(panel ? .055 : .135))*.707);
                if (gear) d = length(p)-.422;
                float stroke = panel ? .003 : .017;
                float edge = 1.-smoothstep(stroke-aa,stroke+aa,abs(d+stroke));
                half3 rim = lerp(half3(.13,.84,1.),half3(.64,.27,1.),saturate(uv.x+.26*p.y));
                half3 col = lerp(half3(.012,.011,.086),half3(.045,.066,.22),uv.y);
                if (panel) col *= .48;
                if (play)
                {
                    col = lerp(half3(.04,.52,1.),half3(.26,1.,.79),saturate(uv.y+.2-.37*uv.x));
                    col += .34*smoothstep(.54,.97,uv.y)+.14*(1.-smoothstep(.0,.13,abs(p.y-.32)));
                    col *= .56+.44*smoothstep(-.38,-.31,p.y);
                    col += .48*(1.-smoothstep(0.,.15,abs(p.x-p.y*.5+2.35-5.*frac(_Time.y*.32))));
                    rim = half3(.84,1.,1.);
                    float2 a = p-float2(-.99,.018);
                    float tri = max(-a.x-.10,abs(a.y)+a.x*.62-.109);
                    col = lerp(col,half3(.003,.01,.053),1.-smoothstep(-aa,aa,tri));
                    float stripe = abs(side.x+.16);
                    col += .52*(1.-smoothstep(.022,.022+aa,min(stripe,abs(side.x+.25))))*saturate(1.-5.*abs(p.y));
                }
                if (gear)
                {
                    float r = length(p);
                    float tooth = abs(frac(atan2(p.y,p.x+.00001)*1.27324+.5)-.5);
                    float shape = max(r-.205-.063*(1.-smoothstep(.14,.26,tooth)),.095-r);
                    col = lerp(col,half3(.85,.98,1.),1.-smoothstep(-aa,aa,shape));
                }
                if (levels)
                {
                    float2 grid = abs(abs(p+float2(1.43,0))-.093)-.063;
                    col = lerp(col,half3(.38,.95,1.),1.-smoothstep(-aa,aa,max(grid.x,grid.y)));
                }
                col = lerp(col,rim,edge);
                float halo = exp(-max(0.,d)*(panel ? 350. : 46.))*(play ? .8 : .42);
                halo *= smoothstep(0.,.055,min(min(uv.x,1.-uv.x)*aspect,min(uv.y,1.-uv.y)));
                float cover = 1.-smoothstep(-aa,aa,d);
                return half4(lerp(rim,col,cover),lerp(halo,1.,cover))*i.tint;
            }
            ENDCG
        }
    }
}
