Shader "Prism Foundry/Coated"
{
    Properties
    {
        _Color ("Tint", Color) = (0.25,0.8,0.7,1)
        _Glow ("Glow", Range(0,1)) = 0
        _Polish ("Polish", Range(0,1)) = .55
        _Finish ("Finish, plate, fit, stress", Vector) = (0,0,0,0)
        _Burst ("Age, speed, mode, gain", Vector) = (0,0,0,0)
        _Ink ("Accent",Color) = (1,.6,.2,1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "DisableBatching" = "True" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            // Meshes have distinct contours and object-space fracture coordinates.
            float4 _Color, _Ink, _Finish, _Burst;
            half _Polish, _Glow;
            struct Vertex
            {
                float4 position : POSITION;
                float4 pivot : TEXCOORD0;
                float4 edges : TEXCOORD1;
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 local : TEXCOORD2;
                float4 edge : TEXCOORD3;
                float3 rim : TEXCOORD4;
                half3 shard : TEXCOORD5;
            };

            float3 spin(float3 p, float3 axis, float2 sc)
            {
                return p*sc.y + cross(axis,p)*sc.x + axis*dot(axis,p)*(1.-sc.y);
            }

            Varyings vert(Vertex v)
            {
                Varyings o;
                float4 burst = _Burst;
                float4 finish = _Finish;
                float3 pos = v.position.xyz;
                float seed = v.pivot.z;
                float2 origin = v.pivot.xy;
                float radius = length(origin);
                float time = max(0.,burst.x - .058*saturate(radius-.32) - seed*.024);
                UNITY_BRANCH if (time > 0.)
                {
                    float randomY = frac(seed*37.17);
                    float randomZ = frac(seed*17.37);
                    float3 pivot = float3(origin.x,lerp(-.1375,-.0775,finish.y),origin.y);
                    float2 radial = normalize(origin+float2(.001, .001));
                    float2 tangent = float2(-radial.y,radial.x);
                    float2 velocity = radial*(.56+seed*.91)+tangent*(randomY-.5)*.84;
                    float vertSpeed = randomZ*5.1-1.3;
                    if (burst.z > 1.5) // crystalline fan
                    {
                        velocity *= float2(1.15,.80);
                        vertSpeed += 2.7;
                    }
                    else if (burst.z > .5) // spiral
                        velocity = velocity*.63+tangent*(1.38-time);
                    float3 axis = normalize(float3(seed-.47,randomY-.49,randomZ-.51));
                    float angle = (time*1.24-time*time*.53)*(7.+randomY*13.);
                    float2 sc = float2(sin(angle),cos(angle));
                    float scale = (1.-.34*randomY*smoothstep(.01,.22,time))*(1.-smoothstep(.20+.14*seed,.74,time));
                    pos = pivot + spin(pos-pivot,axis,sc)*scale;
                    float seconds = time*.64;
                    float drive = burst.y*seconds*(1.58-.86*time);
                    pos.xz += velocity*drive;
                    pos.y += vertSpeed*seconds-6.8*seconds*seconds;
                }
                o.position = UnityObjectToClipPos(float4(pos,1));
                o.world = mul(unity_ObjectToWorld,float4(pos,1)).xyz;
                o.local = v.position.xyz;
                o.edge = float4(v.edges.xyz,v.pivot.w);
                float3 edgeFlags = fmod(floor(v.edges.w/float3(1,2,4)),2.);
                o.rim = v.edges.xyz + (1.-edgeFlags);
                o.shard = half3(seed,time, radius);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float4 finish = _Finish;
                float4 burst = _Burst;
                float glow = _Glow;
                float3 base = LinearToGammaSpace(_Color.rgb);
                float3 accent = LinearToGammaSpace(_Ink.rgb);
                float2 p = i.local.xz;
                float3 n = normalize(cross(ddx(i.world),ddy(i.world)));
                // Account for the different screen Y conventions across graphics APIs.
                if (dot(n,_WorldSpaceCameraPos.xyz-i.world) < 0.) n = -n;
                float2 world = i.world.xz;
                float key = 1.-finish.y;
                float fit = max(finish.z,0.);
                float outer = min(i.rim.x,min(i.rim.y,i.rim.z));
                float seam = min(i.edge.x,min(i.edge.y,i.edge.z));
                float aa = clamp(fwidth(seam),.003,.038);
                float top = 1.-step(.00001,abs(i.edge.w));
                float rim = 1.-smoothstep(.02,.045+aa,outer);
                float thread = 1.-smoothstep(.006,.012+aa,outer);
                float2 cell = abs(frac(p/.385)-.5);
                float grid = smoothstep(.44,.49,max(cell.x,cell.y));
                float radius = length(p);
                float stripe = dot(world,float2(.46,.88));
                float facet = i.shard.x;
                float3 ink = lerp(accent,float3(.22,1.,.79),fit*.78);
                float3 body = base;
                float3 frame = base;
                float wave = sin(stripe*5.5+dot(p,float2(4.2,1.1)));
                float gloss = pow(saturate(1.-abs(stripe-.29)*2.6),4.);
                UNITY_BRANCH if (finish.x < .5)
                {
                    // Hard candy with a mirrored bevel and a deep blue enamel surround.
                    body = base*(.73+.32*(p.y+.46)) + float3(.24,.045,.015);
                    body = lerp(body,1.,.12*wave+.13+gloss*.23);
                    frame = lerp(float3(.12,.19,.37),float3(.53,.63,.86),saturate(.5+p.y*.32+wave*.15));
                    frame *= 1.-.13*grid;
                    frame += ink*.42*(1.-smoothstep(.003,.015,abs(max(abs(p.x),abs(p.y))-1.23)));
                }
                else if (finish.x < 1.5)
                {
                    // Ice facets
                    body = lerp(base*.63,float3(.84,1.,1.),facet*.47+.12+.17*wave);
                    frame = lerp(float3(.18,.36,.64),float3(.76,.91,1.),facet*.75+.16*wave);
                    frame += .13*(1.-smoothstep(.001,.013+aa,seam));
                    ink = lerp(float3(.47,.95,1.),ink,.36);
                }
                else if (finish.x < 2.5)
                {
                    // Backlit circuitry
                    float2 q = abs(frac((p+.19)*2.5974)-.5);
                    float track = 1.-smoothstep(.015,.054,abs(max(q.x,q.y)-.30));
                    float dotLight = 1.-smoothstep(.06,.106,length(q));
                    body = base*(.84+.16*wave)+track*.22+dotLight*.33;
                    frame = float3(.16,.13,.36)+ink*(.26+track*.26+dotLight*.44);
                    frame += grid*float3(.07,.06,.15);
                }
                else if (finish.x < 3.5)
                {
                    // Liquid metal
                    float marble = sin(14.*radius+sin(8.*p.x+4.*p.y)*2.+wave*2.);
                    float vein = pow(saturate(.5+.5*marble),8.);
                    body = lerp(base*.64,base+.34,saturate(vein*.57+.42+.37*wave));
                    frame = lerp(float3(.25,.16,.34),float3(1.,.78,.38),.52+.29*wave+.15*marble);
                    frame += vein*.21;
                }
                else if (finish.x < 4.5)
                {
                    // Dichroic foil
                    float3 rainbow = .53+.47*cos(float3(0.,2.094,4.189)+stripe*4.7+sin(p.x*3.+p.y*2.));
                    body = lerp(base,rainbow,.58)+.14;
                    frame = float3(.16,.11,.32)+rainbow*.49+.12*facet;
                    ink = lerp(rainbow,ink,.55)+.19;
                }
                else
                {
                    // Ember seams
                    float hot = 1.-smoothstep(.002,.016+aa,seam);
                    body = base*(.58+.51*facet)+hot*float3(.69,.27,.04);
                    frame = float3(.19,.085,.17)+facet*float3(.27,.085,.065)+hot*float3(.89,.29,.045);
                    ink = float3(1.,.59,.19);
                }
                float3 color = lerp(frame,body,key);
                if (finish.z < 0.) color = lerp(color,float3(1.,.23,.16),.59);
                color = lerp(color,float3(.36,1.,.84),fit*finish.y*.22);
                float3 edgeColor = lerp(ink,lerp(base,1.,.67),key);
                edgeColor = lerp(edgeColor,float3(.83,1.,.95),fit*.77);
                if (finish.z < 0.) edgeColor = float3(1.,.44,.27);
                float lamp = saturate(dot(n,normalize(float3(-.44,.82,.36))));
                float3 wall = color*(.45+.31*lamp)+.065*ink;
                float thickness = lerp(.275,.155,finish.y);
                wall += edgeColor*(.35+.28*fit)*(1.-smoothstep(.003,.025,abs(i.local.y+thickness*.66)));
                color = color*(.84+.14*lamp)+.29*gloss*_Polish;
                color = lerp(color,edgeColor,rim*.68);
                color += thread*.22+.08*glow;
                color = lerp(wall,color,top);
                float charge = finish.w*(1.-smoothstep(.0,.115,i.shard.y));
                float crack = (1.-smoothstep(.003,.016+aa,seam))*top;
                color += charge*(.045+crack*.75)*lerp(ink,1.,.64);
                if (burst.x > 0.)
                {
                    float flash = 1.-smoothstep(.0,.17,i.shard.y);
                    color *= .80+.25*lamp;
                    color = lerp(color,lerp(ink,1.,.53),flash*.28*burst.w);
                    color += .13*flash + .12*lamp + .18*crack*flash;
                }
                float fog = smoothstep(11.,56.,-i.world.y);
                color = lerp(color,float3(.10,.13,.26),fog*.79);
                return half4(GammaToLinearSpace(saturate(color)),1);
            }
            ENDCG
        }
    }
}
