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

            #pragma target 3.0
            float _Travel;
            float4 _Scene, _Effect, _Flash, _Portal;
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
                float angle = atan2(p.y, p.x+.00001) * (density / 6.2831853);
                float sector = floor(angle);
                float n = hash(sector + seed);
                float speed = .14 + n * .16;
                float r = max(length(p),.0001);
                float delta = abs(frac(angle) - (.15 + hash(sector * 5 + seed) * .7));
                float streakWidth = 1.0 - smoothstep(.012, .055, delta);
                float d = frac(hash(sector + seed * 2) + _Travel * speed);
                float tail = (.011 + n * .094) * d;
                float trace = smoothstep(d - tail, d, r) * (1.0 - smoothstep(d, d + .002, r));
                return trace * streakWidth * n * smoothstep(.1, .35, d) * (1.0 - smoothstep(.72, 1.0, d));
            }


            float bandMask(float x, float width)
            {
                return 1.0 - smoothstep(0, width, abs(x));
            }

            float stars(float2 p, float time)
            {
                float2 id = floor(p);
                float seed = hash(dot(id, float2(73, 217)));
                float2 uv = frac(p) - .15 - .7 * frac(seed * float2(36, 91));
                float star = bandMask(length(uv), .03 + .065 * seed);
                float2 rays = abs(uv);
                float glint = bandMask(min(rays.x,rays.y),.018) * bandMask(max(rays.x,rays.y),.25);
                return (star + glint * step(.93,seed)) * smoothstep(.55, .99, seed) * (.66 + .34 * sin(time * 3 + seed * 84));
            }

            float3 jelly(float2 p, float t)
            {
                float beat = sin(t*2.7);
                p.y += .12*beat;
                p.x *= 1.+.085*beat;
                float dome = length(p*float2(1.,1.22));
                float flutes = sin(p.x*23.+2.*p.y);
                float bell = dome-1.+.016*flutes;
                float skirt = p.y+.025*flutes-.12*p.x*p.x;
                float3 light = float3(.42,.49,1.);
                float3 coral = float3(1.,.26,.66);
                float3 hue = lerp(coral,light,saturate(p.y*1.6));
                float3 c = hue*(.42*exp(-abs(bell)*6.)+.72*bandMask(bell,.04))*smoothstep(-.06,.04,skirt);
                c += (coral*bandMask(skirt,.065)+hue*(.2+.13*flutes)*smoothstep(-.04,.12,skirt))
                    * (1.-smoothstep(.94,1.,dome));
                float x = (p.x + .17*sin(4.*p.y+t*3.)*saturate(-p.y))*(1.+.38*saturate(-p.y));
                float thread = abs(frac(x*5.+.12*sin(x*12.+p.y*4.-t*3.))-.5);
                c += lerp(light,coral,.5+.5*sin(p.y*5.+t*3.))*(bandMask(thread,.1)+.18*bandMask(thread,.41))
                    * (1.-smoothstep(0.,.12,skirt)) * (1.-smoothstep(.7,.93,abs(x))) * smoothstep(-2.3,-.2,p.y);
                return c;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 p = (uv - float2(.5, .58)) * float2(aspect, 1) / min(.68,aspect);
                float t = _Travel;
                float r = max(.0001, length(p));
                float a = atan2(p.y, p.x + .00001);
                float world = _Scene.x, variant = _Scene.y, power = _Scene.z;
                float hit = _Effect.z, win = _Effect.w;
                // One scene evaluation per pixel. A curved, refracting edge separates the two skies.
                float portal = _Portal.y;
                float rim = 0., edgeDistance = 0.;
                UNITY_BRANCH if (portal < 1.)
                {
                    float reach = length(float2(aspect*.5,.58))/min(.68,aspect);
                    float radius = reach*portal*(1.57-.57*portal);
                    rim = smoothstep(0.,.13,portal)*(1.-smoothstep(.69,1.,portal))*_Portal.z;
                    float folds = sin(a*6.+portal*5.)*.019 + sin(11.*a-8.*portal)*.009;
                    edgeDistance = r-radius + rim*folds;
                    world = edgeDistance > 0. ? _Portal.x : world;
                    float lens = rim*exp(-abs(edgeDistance)*17.);
                    p *= 1.-.125*lens;
                    r *= 1.-.125*lens;
                    hit = 0.;
                }
                float front = .15 + (1.-hit)*.97;
                float ripple = exp(-abs(r-front)*24.) * hit;
                p *= 1. - ripple*.12;
                r *= 1. - ripple*.12;
                float phase = .7 * t + variant * 1.6;
                float2 q = p;
                float3 color = 0;
                float3 accent = 0;

                UNITY_BRANCH if (world < .5)
                {
                    // Layered curtains with thin, luminous folds.
                    accent = float3(.18,1,.84);
                    color = lerp(float3(.05,.04,.18),float3(.055,.19,.31),uv.y);
                    for (int j = 0; j < 3; j++)
                    {
                        float h = p.x + j * .36;
                        float wave = .37 * sin(h * 4 + phase + j) + .13 * sin(9*h - phase) - .06 * j;
                        float d = p.y - wave;
                        float ray = .74 + .16 * sin(80*h + sin(14*h + t)*4) + .1 * sin(h*238.+phase);
                        float glow = exp(-abs(d) * (d > 0 ? 5. : 18.)) * ray + .4 * bandMask(d,.014);
                        color += glow * lerp(accent, float3(.68,.21,1.), j * .5) * .59;
                    }
                    color += float3(.25,.08,.45) * exp(-abs(p.y+.57)*5.);
                }
                else if (world < 1.5)
                {
                    // Striped sunset and a neon floor running toward the viewer.
                    accent = float3(1,.12,.65);
                    q.y -= .055;
                    float sun = length(q);
                    color = float3(.12,.035,.25) + float3(.6,.06,.38) * exp(-abs(sun-.31)*6.);
                    float mask = (1.-smoothstep(.302,.305,sun)) * smoothstep(-.18,-.17,p.y);
                    mask *= smoothstep(.0,.035,frac(22*q.y+t*.27) - saturate(-q.y+.09)*1.9);
                    color = lerp(color,lerp(accent,float3(1,.77,.22),saturate(q.y*2.8+.32)),mask);
                    float depth = max(.012,-p.y-.145);
                    float2 grid = float2((p.x+.026*sin(phase))/depth*2.5,1.35/depth-t*2.);
                    float2 edge = abs(frac(grid)-.5);
                    float plane = bandMask(min(edge.x,edge.y),.04/max(.2,depth*3.));
                    color = lerp(color,float3(.095,.03,.235)+plane*float3(.14,.72,1.)*.78,smoothstep(.015,.095,depth));
                    color += bandMask(p.y+.145,.06) * accent;
                }
                else if (world < 2.5)
                {
                    accent = float3(1,.49,.08);
                    float orbit = r-.345-.012*sin(phase);
                    float flame = sin(a*13+t*1.7)+.45*sin(a*35-t*3)+.28*sin(a*92+t*2);
                    float edge = orbit - flame*.013;
                    color = float3(.105,.026,.114) + float3(.81,.145,.045)*exp(-abs(edge)*7.);
                    color += accent * exp(-abs(edge)*28.) + bandMask(orbit,.014) * float3(1,.94,.72);
                    color *= .095+.905*smoothstep(-.025,0.,orbit);
                    float ring = length(float2(p.x,p.y*4.+p.x*1.32))-.51;
                    color += bandMask(ring,.013)*float3(1,.58,.27) * smoothstep(-.07,.02,orbit);
                }
                else if (world < 3.5)
                {
                    accent = float3(.94,.36,1.);
                    color = float3(.09,.04,.22);
                    float petals = 6.+variant;
                    for(int k=0;k<4;k++)
                    {
                        float u = cos(a*petals + (k==0 || k==2 ? phase : -phase) + k*1.57 + 4.*r);
                        float leaf = r - .27 - k*.067 - .12*u;
                        float3 tint = lerp(float3(.14,.94,1.),accent,.5+.5*sin(phase+k*1.8));
                        color += tint*(.6*bandMask(leaf,.009)+.35*exp(-abs(leaf)*25.)+.13*bandMask(leaf+.07,.08));
                    }
                }
                else if (world < 4.5)
                {
                    // A blinking, faceted iris peering through the tunnel.
                    accent = float3(1.,.16,.35);
                    color = float3(.145,.016,.126) + .13*float3(1,.15,.4)*sin(a*12.+r*25.-t)*smoothstep(.28,.75,r);
                    float blink = 1.-.98*pow(saturate(cos(t*1.5)),60.);
                    float lid = abs(p.y) - (.31-.95*p.x*p.x)*blink;
                    float2 iris = p - float2(.083*sin(phase),.028*cos(t*2.));
                    float radius = length(iris);
                    float fiber = sin(atan2(iris.y,iris.x+.0001)*76.+radius*14.+phase);
                    float pupil = smoothstep(.065,.073,length(iris*float2(1.55,.49)));
                    float3 eye = lerp(float3(.03,.01,.06), float3(.99,.31+.16*fiber,.06)+.43*bandMask(radius-.15,.04),pupil);
                    eye = lerp(eye,float3(1,.64,.57),smoothstep(.22,.25,radius));
                    color += accent * exp(-abs(lid)*11.);
                    color = lerp(color,eye,1.-smoothstep(-.022,-.01,lid));
                    color += bandMask(lid,.014)*accent;
                }
                else if (world < 5.5)
                {
                    accent = float3(.22,.86,1.);
                    color = float3(.035,.022,.125);
                    float spin = a*3.+3.7*log(r+.03)-t*2.;
                    float caustic = sin(spin+sin(5.*spin+.6*t)*.16);
                    float bend = r-.315+.044*caustic;
                    float3 gas = lerp(float3(1,.23,.53),accent,.5+.5*cos(spin+.54));
                    color += gas*(.65+.28*caustic)*exp(-abs(bend)*3.5);
                    color += gas*bandMask(frac(bend*11.-phase*.62)-.5,.11)*.46;
                    color *= smoothstep(.25,.32,r);
                    color += float3(.87,.8,1.)*(bandMask(r-.288,.012)+.58*exp(-abs(r-.29)*53.));
                    color += float3(.47,.24,.94)*exp(-abs(p.y+p.x*.31)*66.);
                }
                else if (world < 6.5)
                {
                    // A vermilion moon and ink ridges mirrored in rippling water.
                    accent = float3(1.,.37,.17);
                    float water = -.14-p.y;
                    q.y = abs(water)-.14;
                    q.x += step(0.,water)*(.014*sin(p.y*167.+t*3.)+.009*sin(p.y*264.-t));
                    float moon = length(q-float2(.21+.025*sin(phase),.235))-.193;
                    color = lerp(float3(1.,.29,.19),float3(.15,.025,.22),smoothstep(-.11,.6,q.y));
                    color += accent*.28*exp(-abs(moon)*7.);
                    color = lerp(color,float3(1.,.86,.54),1.-smoothstep(-.004,0.,moon));
                    for(int j=0;j<3;j++)
                    {
                        float h = q.x+j*1.23+t*(.018+.008*j);
                        float ridge = .13*sin(7.*h)+.046*sin(17.*h)+.018*sin(59.*h)+.008*cos(h*147.);
                        float height = -.115+(.38-j*.12)*(.55+ridge*2.1);
                        color = lerp(color,float3(.48,.086,.23)*(1.-.42*j),1.-smoothstep(height,height+.006,q.y));
                    }
                    color *= 1.-smoothstep(0.,.78,water)*.81;
                    color += accent*(.42*bandMask(water,.014)+step(0.,water)*.26*bandMask(q.x-.21,.22)
                        *smoothstep(.4,.99,sin(p.y*213.+t*3.)));
                }
                else if (world < 7.5)
                {
                    // Nested, twisted neon hexagons.
                    accent = float3(.05,.9,1.);
                    float z = -log2(r+.024)+t*.86;
                    float sector = frac((a+.32*floor(z)+.27*sin(phase))*.95493)-.5;
                    float side = frac(z)-log2(cos(sector*1.0472))-.62;
                    float3 neon = lerp(accent,float3(1.,.07,.6),frac(floor(z)*.5)*2.);
                    float fade = smoothstep(0.,.18,frac(z))*(1.-smoothstep(.84,1.,frac(z)));
                    color = float3(.055,.02,.18)+fade*neon*(.19*exp(-abs(side)*5.)+.84*bandMask(side,.026)
                        +.4*bandMask(side+.074,.017)+.21*bandMask(abs(sector)-.49,.04));
                    color += float3(.61,.29,1.)*.35*bandMask(r-.39,.28);
                }
                else if (world < 8.5)
                {
                    // Iridescent air bubbles drifting at different depths.
                    accent = float3(.13,1.,.69);
                    color = lerp(float3(.012,.04,.18),float3(.02,.4,.38),uv.y);
                    color += accent*.15*pow(.5+.5*sin(19.*p.x+sin(t+7.*p.x)-p.y*3.),4.)*uv.y;
                    for(int j=0;j<2;j++)
                    {
                        float2 cell = p*(2.45+2.55*j)+float2(j*.42+.11*sin(t+p.y*4.),-t*(.29+j*.12));
                        float seed = hash(dot(floor(cell),float2(79.,217.)));
                        float2 b = frac(cell)-.5+float2(.085*sin(61.*seed),.07*cos(27.*seed));
                        float size = .134+.25*seed;
                        float film = length(b)-size;
                        float3 sheen = .56+.44*cos(float3(1.,3.,5.)+b.y*8.+b.x*4.+phase);
                        color += (sheen*(.8*bandMask(film,.018)+.34*exp(-abs(film)*19.))
                            +.85*bandMask(length(b+float2(.46,-.61)*size),.051))*(1.-j*.43);
                    }
                }
                else if (world < 9.5)
                {
                    // Moving brass astrolabe with fine divisions and orbiting jewels.
                    accent = float3(1.,.66,.17);
                    color = float3(.102,.029,.107)+float3(.49,.19,.032)*exp(-abs(r-.41)*5.);
                    for(int j=0;j<3;j++)
                    {
                        float orbit = r-.312-j*.126;
                        float spin = a+(j==1 ? -.45 : .31)*t+j*1.43;
                        float marks = abs(frac(spin*11.45916)-.5);
                        float bead = length(float2(orbit, .48*(frac(spin*.95493)-.5)));
                        color += accent*(.76*bandMask(orbit,.006)+.35*bandMask(orbit-.014,.004)
                            +.61*bandMask(marks,.078)*bandMask(orbit+.026,.034)
                            +.73*bandMask(bead-.029,.006));
                        color += float3(.6,1.,.96)*bandMask(bead,.022);
                    }
                }
                else
                {
                    accent = float3(.71,.38,1.);
                    color = float3(.034,.024,.16)+float3(.24,.035,.28)*uv.y;
                    color += jelly((p-float2(-.32+.032*sin(phase),.23+.07*sin(t)))/.212,t);
                    color += jelly((p-float2(.34,-.18+.105*cos(phase)))/.16,t+1.9);
                    color += jelly((p-float2(.19,.41+.045*cos(t)))/.087,t+3.)*.74;
                }
                float border = smoothstep(.10,.49,r);
                color *= lerp(.21,1.,border) * (.83+.22*power);
                color += stars(p*24.+float2(0,t*.62),t)*float3(.64,.83,1.);
                color += streaks(p,121,12.3) * accent * (.36 + power * .66 + win);
                color *= .47 + .53 * smoothstep(.0,.15,min(uv.y,1.-uv.y));
                float ring = abs(r-front);
                float3 lightColor = lerp(_Flash.rgb,1.,.19);
                color += hit * lightColor * (.8*bandMask(ring,.012)+.45*exp(-ring*16.));
                color += hit * hit * lightColor * streaks(p, 96, 55.7)*1.6;
                if (rim > 0.)
                {
                    float3 foil = .56+.44*cos(float3(.2,2.3,4.4)+a*3.+portal*8.);
                    float3 tint = lerp(lightColor,foil,.51);
                    color += rim*(tint*(.59*exp(-abs(edgeDistance)*20.)+.53*bandMask(edgeDistance+.046,.012))
                        + lerp(tint,1.,.65)*bandMask(edgeDistance,.013)
                        + foil*streaks(p,96,55.7)*1.35);
                }
                color += win*(.5+.5*cos(a*18.+r*4.))*lerp(accent,1.,.28)*(.44+bandMask(frac(r*6.+win*3.)-.5,.15));
                color += _Effect.x * float3(.12,.58,1.) * (.2+smoothstep(.28,.52,abs(p.x)));
                color += _Effect.y * float3(1.,.63,.13)*bandMask(abs(p.x)-.48,.025);
                // Keep the score readable during the reveal and leave the cutout dark enough to track.
                color *= 1.-.63*smoothstep(.79,.91,uv.y);
                color *= 1.-.32*bandMask(p.x,.34)*bandMask(p.y+.43,.37);
                color = lerp(float3(.045,.062,.16),color,.40+.6*_Scene.w);
                return half4(GammaToLinearSpace(saturate(color)),1);
            }
            ENDCG
        }
    }
}
