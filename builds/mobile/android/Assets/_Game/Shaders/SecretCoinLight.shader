Shader "Nordic/Secret Coin Light"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _Age ("Seconds since collection (-1 for idle)", Float) = -1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off
        Blend One OneMinusSrcAlpha, Zero One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Age;
            struct Vertex { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varying { float4 position : SV_POSITION; float2 p : TEXCOORD0; float seed : TEXCOORD1; };
            Varying vert(Vertex v)
            {
                Varying o;
                o.position = UnityObjectToClipPos(v.position);
                o.p = v.uv * 2 - 1;
                o.seed = unity_ObjectToWorld._m03 * .31 + unity_ObjectToWorld._m13;
                return o;
            }
            float2 unitVector(float a) { return float2(cos(a), sin(a)); }
            float star(float2 p, float size)
            {
                float2 a = abs(p);
                return 1 - smoothstep(.05, 1, (max(a.x,a.y) + 3.8 * min(a.x,a.y)) / size);
            }
            half4 frag(Varying i) : SV_Target
            {
                float2 p = i.p;
                float r = length(p);
                const float3 amber = float3(1,.45,.08);
                const float3 pearl = float3(1,.96,.80);
                if (_Age < 0)
                {
                    float t = _Time.y;
                    float breath = .5 + .5 * sin(2.7*t + i.seed);
                    float halo = exp2(-15 * pow(abs(r - .40), 2)) * (.27 + .25 * breath);
                    float glints = 0;
                    [unroll] for (int k=0; k<3; k++)
                    {
                        float offset = k * 2.094 + i.seed;
                        float pulse = pow(saturate(.5 + .5*cos(t*3.4 + offset)), 4);
                        glints += pulse * star(p - unitVector(offset + t*.55) * (.54+.05*k), .09+.07*pulse);
                    }
                    return half4(amber * halo * (1-smoothstep(.72,.98,r)) + pearl*glints, 0);
                }

                float age = _Age;
                float flash = 1 - smoothstep(.035,.25,age);
                float core = exp2(-115*r*r);
                float flare = exp2(-abs(p.y)*124) * (1-smoothstep(.05,.98,abs(p.x)));
                float3 light = flash * (amber * exp2(-19*r*r) * .83 + pearl * (1.85*core + 1.5*flare));
                float wave = saturate((age-.15)/.47);
                float radius = lerp(.16,.72,1-(1-wave)*(1-wave));
                float edge = abs(r-radius);
                float rim = 1-smoothstep(.006, .012 + fwidth(r), edge);
                light += (pearl*rim + amber*.45*exp2(-82*edge))
                    * smoothstep(.145,.165,age) * (1-smoothstep(.34,.62,age));

                float tail = saturate((age-.20)/.80);
                float envelope = smoothstep(.19,.27,age) * (1-smoothstep(.70,1,age));
                float discs = 0;
                [unroll] for (int b=0; b<5; b++)
                {
                    float a = b*2.4 + i.seed;
                    float2 center = unitVector(a + .13*tail) * (.27 + .20*frac(b*.67) + .18*tail);
                    float size = .07 + .10*frac((b+1)*.618);
                    float discRadius = length(p-center)/size;
                    discs += .76*(1-smoothstep(.61,1.12,discRadius)) + .18*exp2(-32*abs(discRadius-.78));
                }
                float opacity = saturate(discs)*.56*envelope;
                float3 paint = float3(.86,.39,.061)*opacity;
                [unroll] for (int k=0; k<14; k++)
                {
                    float a = k*2.4+i.seed;
                    float travel = .16+(.38+.31*frac(k*.618))*(1-(1-tail)*(1-tail));
                    float2 q = p - unitVector(a)*travel + float2(0,.18*tail*tail);
                    float2 axis = unitVector(a + tail*(3+k*.22));
                    float2 local = abs(float2(dot(q,axis), dot(q,float2(-axis.y,axis.x))));
                    float size = .008+.014*frac((k+1)*.415);
                    float foil = 1-smoothstep(size,size+.003,max(local.x,local.y));
                    float leaf = foil * envelope;
                    float3 gold = lerp(float3(.90,.33,.035),float3(1,.82,.29),frac(k*.37));
                    paint = lerp(paint, gold, leaf);
                    opacity = lerp(opacity, 1, leaf);
                    light += pearl * .12 * leaf;
                }
                return half4(paint + light, opacity);
            }
            ENDCG
        }
    }
}
