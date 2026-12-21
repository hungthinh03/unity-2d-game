Shader "Nordic/Effects/Rune Shield"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _Field ("Rim, flash, fracture, crest", Vector) = (1,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Field;
            struct Attributes { float3 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 fieldUV : TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.position = TransformObjectToHClip(v.position);
                o.fieldUV = v.uv * 2.0 - 1.0;
                return o;
            }

            float CrestMask(float2 p)
            {
                float x = abs(p.x) / .73;
                float top = .86 - .34 * (1.0 - pow(saturate(1.0-x), 3.0)) + .11 * pow(x, 4.0);
                float bottom = -.84 + .58 * x + .16 * x*x + .63 * pow(x, 6.0);
                float edge = min(min(top-p.y, p.y-bottom), (.99-x)*.73);
                return smoothstep(-.027, .027, edge);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.fieldUV;
                float radius = length(p);
                float2 dir = p / max(radius, .001);
                float fracture = _Field.z;
                float edge = .70 + .22 * fracture;
                float aa = max(fwidth(radius), .003);
                float distanceToRim = abs(radius - edge);
                float rim = 1.0 - smoothstep(.004, .011 + aa, distanceToRim);
                float halo = exp2(-65.0 * distanceToRim);
                float light = saturate(dot(dir, float2(.24, .971)));
                float glint = pow(light, 12.0);
                float inner = exp2(-92.0 * abs(radius - edge + .046)) * pow(light, 3.0);
                float glass = (.005 + .013 * pow(saturate(radius / edge), 4.0)) * (1.0 - smoothstep(edge - aa, edge + aa, radius));
                float reflection = .06 + .30 * glint + .12 * saturate(dir.x - dir.y);
                float intact = glass + rim * reflection + halo * (.028 + .040 * light) + inner * .11;
                float angle = atan2(p.y, p.x + .00001);
                float segments = .5 + .5 * sin(8.0 * angle + 1.4 * sin(angle * 3.0));
                float pieces = smoothstep(fracture * .86 - .15, fracture * .86 + .04, segments);
                float shell = intact * _Field.x * lerp(1.0, pieces, saturate(fracture * 8.0)) * (1.0 - fracture);
                shell += rim * fracture * (1.0 - fracture) * pieces;

                // Four tapered diagonal rays, with a soft white core at collection.
                float2 diagonal = abs(float2(p.x + p.y, p.x - p.y) * .7071);
                float star = exp2(-5.5 * max(diagonal.x, diagonal.y) - 16.0 * min(diagonal.x, diagonal.y));
                float flare = saturate(4.7 * star + 2.5 * exp2(-7.5 * radius)) * _Field.y;
                flare *= 1.0 - smoothstep(.28, .92, radius);
                float crest = 0.0;
                if (_Field.w > 0.0)
                {
                    float2 c = p / lerp(.58, 1.0, saturate(max(_Field.w * 2.5, _Field.x)));
                    crest = (CrestMask(c) - .68 * CrestMask(c / float2(.78,.79))) * .69 * _Field.w;
                }
                float alpha = saturate(shell + crest + flare);
                float3 tint = lerp(float3(.07,.45,.32), float3(.57,.92,.80), glint);
                tint = lerp(tint, float3(.055,.54,.37), crest / max(shell + crest, .001));
                return half4(lerp(tint, float3(1.0,1.0,.98), saturate(flare / max(alpha,.001))), alpha);
            }
            ENDHLSL
        }
    }
}
