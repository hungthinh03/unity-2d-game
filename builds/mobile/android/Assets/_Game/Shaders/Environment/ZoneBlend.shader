Shader "Nordic/Environment/Zone Blend"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1, 1, 1, 1)
        _Left ("Left edge", Float) = 43
        _Right ("Right edge", Float) = 83
        _Feather ("Feather metres", Float) = 7
        _VerticalEdges ("Wall bottom, top, feather (metres)", Vector) = (0,0,0,0)
        [Toggle] _ZoneBlend ("Fade at zone edges", Float) = 1
        _Saturation ("Saturation", Range(0, 2)) = 1
        _Contrast ("Contrast", Range(0, 2)) = 1
        _Brightness ("Brightness lift", Range(-0.2, 0.2)) = 0
        _MistColor ("Blue haze (alpha = coverage)", Color) = (0.65, 0.81, 0.88, 0)
        _CoolWood ("Cool grey blue recoloring", Range(0, 1)) = 0
        _BackdropAlpha ("Atmosphere crossfade", Range(0, 1)) = 1
        _DepthColorFilter ("Background profile color filter", Color) = (1,1,1,1)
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
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
                float2 worldXY : TEXCOORD1;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Left, _Right, _Feather, _ZoneBlend;
                float4 _VerticalEdges;
                half _Saturation, _Contrast, _Brightness;
                half4 _MistColor;
                half _CoolWood, _BackdropAlpha;
                half4 _DepthColorFilter;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonUnlitVertex(input);
                output.worldXY = TransformObjectToWorld(input.positionOS).xy;
                output.color = input.color * _Color * unity_SpriteColor;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = CommonUnlitFragment(input, input.color);
                float feather = max(_Feather, 0.001);
                float fade = smoothstep(_Left, _Left + feather, input.worldXY.x) *
                    (1 - smoothstep(_Right - feather, _Right, input.worldXY.x));
                if (_VerticalEdges.z > 0)
                    fade *= smoothstep(_VerticalEdges.x, _VerticalEdges.x + _VerticalEdges.z, input.worldXY.y) *
                        (1 - smoothstep(_VerticalEdges.y - _VerticalEdges.z, _VerticalEdges.y, input.worldXY.y));
                color.a *= lerp(1, fade, _ZoneBlend) * _BackdropAlpha;

                // Grade painted colors in display space. Keep zone and sprite alpha intact.
                half3 rgb = color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    rgb = LinearToSRGB(rgb);
                #endif
                half luminance = dot(rgb, half3(0.2126, 0.7152, 0.0722));
                rgb = lerp(luminance.xxx, rgb, _Saturation);
                rgb = saturate((rgb - 0.5) * _Contrast + 0.5 + _Brightness);
                // Recolor the silhouette while preserving the painted grain and alpha.
                half gray = dot(rgb, half3(0.2126, 0.7152, 0.0722));
                rgb = lerp(rgb, gray * half3(0.72, 0.93, 1.08), _CoolWood);
                half3 mist = _MistColor.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    mist = LinearToSRGB(mist);
                #endif
                rgb = lerp(rgb, mist, _MistColor.a);
                #ifndef UNITY_COLORSPACE_GAMMA
                    rgb = SRGBToLinear(rgb);
                #endif
                return half4(rgb * _DepthColorFilter.rgb, color.a);
            }
            ENDHLSL
        }
    }
}
