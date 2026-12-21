Shader "Nordic/UI/Level Completion Additive"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "False"
        }

        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        // Premultiplied dark paint and additive light share one mesh. Preserve the target alpha.
        Blend One OneMinusSrcAlpha, Zero One

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Attributes
            {
                float4 position : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 shape : TEXCOORD1;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float shape : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.position);
                output.color = input.color;
                output.uv = input.uv;
                output.shape = input.shape.x;
                return output;
            }

            fixed4 frag(Varyings input) : SV_Target
            {
                float2 localUV = input.uv * 2.0 - 1.0;
                float2 axis = abs(localUV);
                float radius = length(localUV);
                float alpha;
                float edge = 1.0 - smoothstep(0.75, 1.0, max(axis.x, axis.y));

                if (input.shape < 0.5)
                {
                    float core = exp2(-900.0 * localUV.y * localUV.y);
                    float haze = exp2(-42.0 * localUV.y * localUV.y);
                    float lengthFade = exp2(-2.8 * localUV.x * localUV.x);
                    alpha = (0.78 * core + 0.22 * haze) * lengthFade * edge;
                }
                else if (input.shape < 1.5)
                {
                    alpha = exp2(-5.5 * dot(localUV, localUV)) * edge;
                }
                else if (input.shape < 2.5)
                {
                    float triangleEdge = min(localUV.y + 0.52, (0.74 - localUV.y) * 0.62 - axis.x);
                    float outer = smoothstep(-0.1, 0.07, triangleEdge);
                    float inset = smoothstep(0.12, 0.24, triangleEdge);
                    float halo = 0.12 * exp2(-5.0 * dot(localUV, localUV)) * edge;
                    alpha = outer * (1.0 - 0.89 * inset) + halo;
                }
                else if (input.shape < 3.5)
                {
                    float arms = max(axis.x, axis.y) + 3.5 * min(axis.x, axis.y);
                    float star = 1.0 - smoothstep(0.23, 0.91, arms);
                    alpha = star + 0.14 * exp2(-5.0 * dot(localUV, localUV)) * edge;
                }
                else if (input.shape < 4.5)
                {
                    float ring = radius - 0.51;
                    alpha = (0.86 * exp2(-45.0 * ring * ring) + 0.12 * exp2(-5.0 * radius * radius)) * edge;
                }
                else
                {
                    float seed = input.shape - 5.0;
                    float v = input.uv.y; // zero at the falling tip
                    float drift = .09 * sin(v * 7.0 + seed * 2.3) + .04 * sin(v * 17.0 + seed);
                    float breadth = lerp(.13, .88, smoothstep(0.0, .28, v));
                    float brushX = (localUV.x - drift) / breadth;
                    float body = 1.0 - smoothstep(.27, 1.0, abs(brushX));
                    float grain = .87 + .13 * cos(brushX * 13.0 + seed);
                    alpha = input.color.a * body * grain * smoothstep(0.0, .09, v);
                    return fixed4(input.color.rgb * alpha, alpha);
                }

                return fixed4(input.color.rgb * saturate(input.color.a * alpha), 0.0);
            }
            ENDCG
        }
    }
}
