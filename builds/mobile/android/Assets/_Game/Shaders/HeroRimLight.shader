Shader "Nordic/Player/Directional Rim"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _RimColor ("Rim Color", Color) = (0.68, 0.88, 1, 0.9)
        _RimPixels ("Rim Width (pixels)", Range(0, 3)) = 1
        _LightDirection ("Direction Toward Light (screen XY)", Vector) = (-0.7, 0.7, 0, 0)
        _FaceTintStrength ("Painted directional tint", Range(0, 1)) = 0
        _LightBounds ("World centre XY / half size XY", Vector) = (0,0,1,1)
        _LitTint ("Upper left warm tint", Color) = (1,0.97,0.89,1)
        _ShadeTint ("Lower right cool tint", Color) = (0.76,0.85,0.95,1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
                float viewY : TEXCOORD1;
                float2 worldXY : TEXCOORD2;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _RimColor;
                float4 _LightDirection;
                float _RimPixels;
                float4 _LightBounds;
                half4 _LitTint, _ShadeTint;
                half _FaceTintStrength;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonUnlitVertex(input);
                output.viewY = TransformWorldToView(TransformObjectToWorld(input.positionOS)).y;
                output.worldXY = TransformObjectToWorld(input.positionOS).xy;
                output.color = input.color * _Color * unity_SpriteColor;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 lit = _LightDirection.xy;
                float2 away = -lit * rsqrt(max(dot(lit, lit), 1e-6));
                // Render targets can invert the raster Y axis. Recover camera-up from view space.
                away.y *= sign(ddy(input.viewY));
                // UV derivatives measure one raster pixel, including on flipped sprites.
                float2 offset = (ddx(input.uv) * away.x + ddy(input.uv) * away.y) * _RimPixels;
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half behind = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + offset).a;
                half rim = saturate(sprite.a - behind) * _RimColor.a;
                half4 result = sprite * input.color;
                float2 surface = (input.worldXY - _LightBounds.xy) / max(_LightBounds.zw, 0.001);
                half face = saturate(0.5 + dot(surface, normalize(_LightDirection.xy)) * 0.4);
                result.rgb *= lerp(half3(1,1,1), lerp(_ShadeTint.rgb, _LitTint.rgb, face), _FaceTintStrength);
                result.rgb = lerp(result.rgb, _RimColor.rgb, rim);
                return result;
            }
            ENDHLSL
        }
    }
}
