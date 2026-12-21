Shader "Nordic/Regular Coin Flash"
{
    Properties
    {
        _PickupFace ("Pickup sprite", 2D) = "white" {}
        _FaceUV ("Sprite texture rectangle", Vector) = (0,0,0,0)
        _TrailRing ("Expanding trail coin", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _PickupFace;
            float4 _FaceUV;
            float _TrailRing;

            struct ParticleVertex { float4 position : POSITION; float3 uvAge : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float3 uvAge : TEXCOORD0; };

            Varyings vert(ParticleVertex input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.position);
                output.uvAge = input.uvAge;
                return output;
            }

            float coverage(float distance)
            {
                float aa = max(fwidth(distance) * .65, .002);
                return 1 - smoothstep(-aa, aa, distance);
            }

            float sparkle(float2 p, float2 direction, float age, float size)
            {
                float2 q = abs(p - direction * lerp(.28, .76, age));
                // Four pointed facets with tapered sides.
                float radius = size * (1 - .65 * age);
                float distance = max(q.x, q.y) + 2.6 * min(q.x, q.y) - radius;
                return coverage(distance);
            }

            fixed4 frag(Varyings input) : SV_Target
            {
                float2 p = input.uvAge.xy * 2 - 1;
                float t = saturate(input.uvAge.z);
                float r = length(p);
                if (_TrailRing > .5)
                {
                    float expand = 1 - (1 - t) * (1 - t);
                    float radius = lerp(.36, .80, expand);
                    float outline = coverage(abs(r - radius) - lerp(.075, .013, expand));
                    float core = (1 - smoothstep(.04, .48, r)) * (1 - smoothstep(.05, .32, t));
                    float flecks = max(sparkle(p, float2(-.83, .64), t, .19),
                                       sparkle(p, float2(.72, .76), t, .14));
                    float opacity = max(core, max(outline, flecks)) * (1 - smoothstep(.33, 1, t));
                    return fixed4(1, lerp(.90, 1, expand), lerp(.60, 1, expand), opacity);
                }
                float flash = (1 - smoothstep(.02, .28, r)) * (1 - smoothstep(.03, .30, t));

                float angle = .18 + .46 * t;
                float sn, cs;
                sincos(angle, sn, cs);
                float2 q = float2(cs*p.x + sn*p.y, cs*p.y - sn*p.x);
                // A slightly oval rim and a thicker lit edge make the turn visible.
                float ringRadius = lerp(.36, .50, 1 - (1-t)*(1-t));
                float rim = abs(length(q * float2(1.07, .97)) - ringRadius);
                float ghost = coverage(rim - lerp(.018, .031, saturate(q.y + .5)))
                    * (1 - smoothstep(.24, 1, t));

                sincos(-1.3 + 3.7 * t, sn, cs);
                float2 sweep = float2(cs*p.x + sn*p.y, cs*p.y - sn*p.x) - float2(.08, 0);
                float crescent = coverage(length(sweep) - (.40 + .15*t))
                    * (1 - coverage(length(sweep + float2(.115, 0)) - (.42 + .15*t)))
                    * (1 - smoothstep(.16, .79, t));

                float stars = max(sparkle(p, float2(-.77, .54), t, .17),
                              max(sparkle(p, float2(.66, .67), t, .13),
                                  sparkle(p, float2(.40, -.73), t, .105)));
                stars *= 1 - smoothstep(.26, .91, t);
                if (_FaceUV.z > 0)
                {
                    float2 uv = q / (1.15 + .35*t) + .5;
                    float inside = step(0, min(uv.x,uv.y)) * step(max(uv.x,uv.y),1);
                    float face = tex2D(_PickupFace,_FaceUV.xy + saturate(uv)*_FaceUV.zw).a;
                    return fixed4(1,.93,.58,max(stars,max(flash, inside * face * (1-t))));
                }
                return fixed4(1, .99, .96, max(max(flash, ghost), max(stars, crescent)));
            }
            ENDCG
        }
    }
}
