Shader "Woody/UI/Christmas Harbor"
{
    Properties
    {
        _MainTex ("Painted pier", 2D) = "white" {}
        _Regions ("Water, ship and characters", 2D) = "black" {}
        _CharacterCels ("Boots and closed eyelid", 2D) = "black" {}
        _Flight ("Reindeer and sleigh", 2D) = "black" {}
        _Boar ("Boar body and head", 2D) = "black" {}
        _Lettering ("Đi Tìm Woody", 2D) = "black" {}
        _SceneTime ("Seconds", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Regions, _Flight, _CharacterCels;
            sampler2D _Boar, _Lettering;
            float _SceneTime;
            static const float2 artSize = float2(1664,936);
            struct Vertex { float4 position : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            Varyings vert(Vertex v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.position);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            float2 textureUV(float2 p) { return float2(p.x/artSize.x,1-p.y/artSize.y); }
            float spot(float2 p, float2 center, float2 radii)
            {
                float2 d = (p-center)/radii;
                return 1-smoothstep(0,1,dot(d,d));
            }
            float windowPane(float2 p, float2 center, float2 halfSize)
            {
                float2 d=abs(p-center)-halfSize;
                return 1-smoothstep(0,4,max(d.x,d.y));
            }
            float houseCircuit(float t, float offset)
            {
                // Long lit and dark holds with a short transition at the switch.
                float phase = fmod(t+offset,13.0);
                return 1-smoothstep(5.5,5.77,phase)*(1-smoothstep(8.9,9.18,phase));
            }
            float blinkAt(float phase, float start)
            {
                float age=phase-start;
                return smoothstep(0,.075,age)*(1-smoothstep(.125,.255,age));
            }
            fixed4 characterCel(float2 local, float2 slot, float2 size)
            {
                if(any(local<0) || any(local>=size)) return 0;
                float2 uv=(slot+local)/float2(256,192);
                return tex2D(_CharacterCels,float2(uv.x,1-uv.y));
            }
            fixed4 swingingShin(float2 p, float2 knee, float angle, float2 topLeft, float2 slot, float2 size)
            {
                // Ease into rotation below the kneecap where the painted layers overlap.
                angle *= smoothstep(803,838,p.y);
                float s,c;
                sincos(angle,s,c);
                float2 d=p-knee;
                float2 at=knee+float2(c*d.x+s*d.y,-s*d.x+c*d.y);
                return characterCel(at-topLeft,slot,size);
            }
            float star(float2 p, float2 anchor, float t, float phase)
            {
                float beat=.5+.5*sin(t*1.63+phase);
                return pow(beat,4)*(spot(p,anchor,float2(3.8,1.2))+
                    spot(p,anchor,float2(1.15,3.9)))*.30;
            }
            float mist(float2 p, float2 nose, float age, float variation)
            {
                float life = saturate(age/1.55);
                float2 c = nose + float2(43*life,-26*life*life+2*variation);
                float2 radii = float2(3+16*life,2+9*life);
                float vapor = .64*spot(p,c,radii) + .36*spot(p,c+float2(5,-5)*life,radii*.83);
                return vapor*smoothstep(0,.13,life)*(1-smoothstep(.38,1,life));
            }
            float3 drawBoar(float3 color, float2 p, float t)
            {
                // Two independent atlas cells share the shoulder pivot in pier coordinates.
                float phase=fmod(t,7.6);
                float dip=smoothstep(1.35,2.36,phase)*(1-smoothstep(4.16,5.25,phase));
                float rub=smoothstep(2.34,2.58,phase)*(1-smoothstep(3.96,4.18,phase));
                float press=sin((phase-2.38)*8.2)*rub;
                float angle=.506*dip+.031*press+.027*sin(2.37*t)*(1-dip);
                float s,c;
                sincos(angle,s,c);
                float2 local=p-float2(30,615);
                float2 pivot=float2(148,119);
                float breath=1.65*sin(t*2.37)*(1-.6*dip);
                float2 shoulder=float2(4*press,breath+1.5*dip);
                float2 body=local-shoulder*(1-smoothstep(124,184,local.y))*smoothstep(34,142,local.x);
                float2 d=local-pivot-shoulder;
                float2 head=pivot+float2(c*d.x+s*d.y,-s*d.x+c*d.y);
                fixed4 torso=tex2D(_Boar,float2(body.x/560,1-body.y/220));
                fixed4 face=tex2D(_Boar,float2((280+head.x)/560,1-head.y/220));
                if(body.x>=279) torso.a=0;
                if(head.x<1) face.a=0;
                // Both the lid and the eye highlight are evaluated in head space.
                float2 eye=head-float2(182,117);
                if(abs(eye.x)<12 && abs(eye.y)<12)
                {
                    float blink=max(blinkAt(phase,.64),blinkAt(phase,5.88));
                    float closed=max(blink,smoothstep(1.96,2.28,phase)*(1-smoothstep(4.15,4.65,phase)));
                    float irisMask=1-smoothstep(8,10.4,length(eye));
                    float2 furUV=float2(280+head.x,220-(102+eye.y*.32))/float2(560,220);
                    float3 fur=tex2D(_Boar,furUV).rgb;
                    float lash=1.55-.038*eye.x*eye.x;
                    float lid=1-smoothstep(.62,1.75,abs(eye.y-lash));
                    lid*=1-smoothstep(6.0,8.3,abs(eye.x));
                    float3 shut=lerp(fur*(.87-.012*eye.y),float3(.015,.007,.004),lid);
                    float cover=1-smoothstep(-1,1,eye.y-lerp(-12,12,closed));
                    face.rgb=lerp(face.rgb,shut,irisMask*cover);
                }
                float shadow=spot(local,float2(122,193),float2(99,12));
                color*=1-.46*shadow;
                color=lerp(color,torso.rgb,torso.a);
                color=lerp(color,face.rgb,face.a);
                float2 snout=pivot+shoulder+float2(87*c-16*s,87*s+16*c);
                float powder=spot(local,float2(snout.x+1,191),float2(17,5));
                float age=frac((phase-2.4)*1.3);
                powder+=spot(local,float2(snout.x+10+18*age,189-43*age*(1-age)),float2(2.1,1.6))*(1-age);
                color=lerp(color,float3(.97,.86,.7),saturate(powder*rub*.86));
                float vapor=mist(local,snout,phase-5.32,0)+.55*mist(local,snout,phase-5.62,1);
                return lerp(color,float3(.79,.90,.94),saturate(vapor*.53));
            }
            float meteor(float2 p, float age, float2 start, float2 path, float duration)
            {
                if(age<0 || age>duration) return 0;
                float progress = age/duration;
                float2 head = start+path*progress;
                float2 delta = head-p;
                float2 dir = normalize(path);
                float trail = dot(delta,dir);
                float side = abs(dot(delta,float2(-dir.y,dir.x)));
                float streak = (1-smoothstep(.25,1.8,side))*saturate(1-trail/78)*step(0,trail);
                return (streak+.7*spot(p,head,float2(4,3)))*
                    smoothstep(.01,.14,progress)*(1-smoothstep(.80,1,progress));
            }
            fixed4 frag(Varyings input) : SV_Target
            {
                float t = _SceneTime;
                float2 p = float2(input.uv.x,1-input.uv.y)*artSize;
                float3 regions = tex2D(_Regions,input.uv).rgb;
                float2 sampleAt = p;
                float sky=(1-smoothstep(348,461,p.y))*(1-smoothstep(806,867,p.x));
                float skyBeat=sin(.30*t+.010*p.y);
                sampleAt += sky*float2(11*skyBeat+3*sin(.53*t+p.y*.024),
                                        2.1*sin(.40*t+p.x*.004));
                float swell = sin(t*.94);
                sampleAt += regions.g*float2(1.7*swell+(805-p.y)*.002*sin(t*.78),2.3*sin(t*1.18));
                float ribbons = spot(p,float2(1068,510),float2(66,82));
                sampleAt.x += 4.3*ribbons*sin(2.45*t+p.y*.038);
                sampleAt.y += 2.1*spot(p,float2(1500,178),float2(180,160))*sin(t*1.32+p.x*.021);
                sampleAt.y += 2.8*spot(p,float2(730,506),float2(47,23))*sin(t*2.5+p.x*.047);
                float water = regions.r;
                sampleAt += water*float2(3.2*sin(.108*p.y+1.85*t)+1.7*sin(.06*p.y-1.2*t+.007*p.x),
                                         1.25*sin(.024*p.x+.08*p.y-1.47*t));
                float boarSide=(1-smoothstep(263,282,p.x))*smoothstep(667,724,p.y);
                float body=regions.b*(1-boarSide)*(1-smoothstep(724,784,p.y));
                float inhale=sin(1.72*t);
                sampleAt += body*float2(1.45*sin(1.72*t-.45),2.45*inhale);
                float hat=spot(p,float2(264,549),float2(42,30));
                float scarf=spot(p,float2(263,706),float2(61,53));
                sampleAt += hat*float2(2.1*sin(2*t),3.4*sin(2*t+p.x*.017));
                sampleAt += scarf*float2(2.8*sin(2*t+.4),4.5*sin(2*t+p.x*.028));
                float3 color = tex2D(_MainTex,textureUV(sampleAt)).rgb;
                if(p.x>35 && p.x<336 && p.y>633 && p.y<832)
                    color=drawBoar(color,p,t);
                if(p.x>366 && p.x<540 && p.y>787)
                {
                    float swing=t*1.95;
                    fixed4 farLeg=swingingShin(p,float2(480,786),.088*sin(swing-.95),
                        float2(444,790),float2(100,2),float2(82,137));
                    fixed4 nearLeg=swingingShin(p,float2(420,789),.116*sin(swing+.65),
                        float2(376,793),float2(2,2),float2(89,136));
                    color=lerp(color,farLeg.rgb,farLeg.a);
                    color=lerp(color,nearLeg.rgb,nearLeg.a);
                }
                if(p.x>388 && p.x<438 && p.y>552 && p.y<605)
                {
                    float phase=fmod(t,12.2);
                    float blink=max(blinkAt(phase,2.65),max(blinkAt(phase,6.84),
                        max(blinkAt(phase,7.17),blinkAt(phase,10.60))));
                    float2 local=sampleAt-float2(395,558);
                    fixed4 lid=characterCel(local,float2(198,2),float2(35,40));
                    // Sweep the painted lid down across the iris, then reveal the open eye.
                    float sweep=1-smoothstep(lerp(7,35,blink)-2,lerp(7,35,blink)+2,local.y);
                    color=lerp(color,lid.rgb,lid.a*sweep*saturate(blink*12));
                }
                if(sky>0)
                {
                    float glint=star(sampleAt,float2(196,117),t,0)+star(sampleAt,float2(266,71),t,2.3)
                        +star(sampleAt,float2(600,267),t,4.2)+star(sampleAt,float2(751,209),t,1.4)
                        +star(sampleAt,float2(410,376),t,5.3)+star(sampleAt,float2(133,269),t,3.2);
                    color+=sky*glint*float3(.75,.80,.94);
                    float timeInSky=fmod(t,14.6);
                    float streak=meteor(p,timeInSky,float2(492,26),float2(304,84),1.13)
                        +.70*meteor(p,timeInSky-3.1,float2(84,250),float2(205,69),.90)
                        +.47*meteor(p,timeInSky-3.55,float2(216,242),float2(148,50),.78)
                        +.85*meteor(p,timeInSky-8.5,float2(612,147),float2(198,96),1.08)
                        +.62*meteor(p,timeInSky-12.2,float2(380,249),float2(212,64),.96);
                    color+=sky*streak*float3(.72,.86,1);
                }
                if (p.y < 448 && p.x > 330 && p.x < 1150)
                {
                    float flight = frac(t/26+.38);
                    float2 origin = float2(356+700*flight,376-101*flight+8*sin(flight*9));
                    float2 local = (p-origin)/float2(237,96);
                    if (all(local>0) && all(local<1))
                    {
                        fixed4 sleigh = tex2D(_Flight,float2(local.x,1-local.y));
                        float fade = smoothstep(0,.1,flight)*(1-smoothstep(.82,1,flight));
                        color = lerp(color,sleigh.rgb,sleigh.a*fade*(1-regions.g));
                    }
                }
                float2 titleUV=(p-float2(64,74))/float2(602,142.47);
                if(all(titleUV>0) && all(titleUV<1))
                {
                    fixed4 title=tex2D(_Lettering,float2(titleUV.x,1-titleUV.y));
                    color=lerp(color,title.rgb,title.a);
                }
                if(p.x>481 && p.x<704 && p.y>605 && p.y<685)
                {
                    float left=windowPane(p,float2(512,640),float2(8,10));
                    float door=windowPane(p,float2(602,655),float2(11,23));
                    float right=windowPane(p,float2(674,643),float2(9,10));
                    float off=max(left*(1-houseCircuit(t,.4)),max(door*(1-houseCircuit(t,0)),
                        right*(1-houseCircuit(t,.22))));
                    float sconces=max(windowPane(p,float2(567,640),float2(4,6)),
                        windowPane(p,float2(634,640),float2(4,5)));
                    off=max(off,sconces*(1-houseCircuit(t,.12)));
                    // Map the baked amber glass and spill to cool, unlit glass.
                    // Dark mullions retain their original contrast.
                    float warmth=smoothstep(.018,.18,color.r-color.b);
                    float luminance=dot(color,float3(.2126,.7152,.0722));
                    float3 darkGlass=float3(.020,.048,.058)+luminance*float3(.040,.065,.071);
                    color=lerp(color,darkGlass,off*warmth);
                }
                float glow = (.14+.09*sin(t*2.2)) * spot(p,float2(768,650),float2(11,16))
                           + (.14+.08*sin(t*1.8+.9)) * spot(p,float2(923,656),float2(12,17));
                float pulse = .12+.18*(.5+.5*sin(1.46*t));
                glow += pulse*spot(sampleAt,float2(1045,61),float2(16,10));
                color += glow*float3(1,.51,.12);
                return fixed4(color,1)*input.color;
            }
            ENDCG
        }
    }
}
