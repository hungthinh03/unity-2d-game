Shader "Nordic/Environment/Map1 Cave Rail Bed"
{
    Properties
    {
        [PerRendererData] _MainTex ("Rail painting", 2D) = "white" {}
        _Stone ("Untracked part of the mine floor", 2D) = "white" {}
        _RailLeft ("Start of track", Float) = 701.7
        _RailRight ("End of track", Float) = 713.7
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            struct Attributes { COMMON_2D_INPUTS half4 color:COLOR; };
            struct Varyings { COMMON_2D_OUTPUTS half4 color:COLOR; float worldX:TEXCOORD2; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            TEXTURE2D(_Stone); SAMPLER(sampler_Stone);
            float _RailLeft, _RailRight;
            Varyings vert(Attributes v)
            {
                SetUpSpriteInstanceProperties();
                v.positionOS = UnityFlipSprite(v.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonUnlitVertex(v);
                o.color = v.color * unity_SpriteColor;
                o.worldX = TransformObjectToWorld(v.positionOS).x;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                half4 rail = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                float phase = frac(i.worldX / 6.8);
                half4 a = SAMPLE_TEXTURE2D(_Stone,sampler_Stone,float2(.014+.35*phase,i.uv.y));
                half4 b = SAMPLE_TEXTURE2D(_Stone,sampler_Stone,float2(.014+.35*frac(phase+.5),i.uv.y));
                half4 rock = lerp(b,a,smoothstep(.02,.18,min(phase,1-phase)));
                float track = smoothstep(-.08,.08,min(i.worldX-_RailLeft,_RailRight-i.worldX));
                float top = smoothstep(.58,.68,i.uv.y);
                half4 surface=lerp(rail,rock,(1-track)*top)*i.color;
                surface.a*=smoothstep(.29,.62,i.uv.y+.017*sin(i.worldX*3.6));
                return surface;
            }
            ENDHLSL
        }
    }
}
