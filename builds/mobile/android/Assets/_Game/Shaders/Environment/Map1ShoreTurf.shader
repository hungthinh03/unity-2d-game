Shader "Nordic/Environment/Map1 Shore Turf"
{
    Properties { [PerRendererData] _MainTex("Painted bank",2D)="white"{} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Attributes { COMMON_2D_INPUTS half4 color:COLOR; };
            struct Varyings { COMMON_2D_OUTPUTS half4 color:COLOR; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            float4 _MainTex_TexelSize;
            Varyings vert(Attributes v)
            {
                SetUpSpriteInstanceProperties();
                v.positionOS=UnityFlipSprite(v.positionOS,unity_SpriteProps.xy);
                Varyings o=CommonUnlitVertex(v);
                o.color=v.color*unity_SpriteColor;
                return o;
            }
            #define PAINT(uv) SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv)
            half4 frag(Varyings i):SV_Target
            {
                float2 uv=i.uv;
                half4 c=PAINT(uv);
                float2 dx=float2(2*_MainTex_TexelSize.x,0);
                float2 dy=float2(0,2*_MainTex_TexelSize.y);
                float core=min(min(PAINT(uv+dx).a,PAINT(uv-dx).a),
                               min(PAINT(uv+dy).a,PAINT(uv-dy).a));
                float3 rgb=c.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    rgb=LinearToSRGB(rgb);
                #endif
                float matte=smoothstep(.31,.77,min(rgb.r,min(rgb.g,rgb.b)))*(1-smoothstep(.18,.96,core));
                c.a*=1-matte;
                float endFade=smoothstep(.041,.108,min(uv.x,1-uv.x));
                float rootDepth=(uv.y+.009*sin(uv.x*38)+.007*sin(uv.x*79))*_MainTex_TexelSize.w;
                float rootFade=smoothstep(.007,.075,rootDepth*_MainTex_TexelSize.x);
                c.a*=endFade*rootFade;
                return c*i.color;
            }
            ENDHLSL
        }
    }
}
