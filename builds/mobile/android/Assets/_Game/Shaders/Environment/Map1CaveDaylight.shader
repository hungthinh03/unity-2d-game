Shader "Nordic/Environment/Cave Daylight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Skylight ("Light entering the opening", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off Blend SrcAlpha One
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Skylight;
            struct Input { float3 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Output { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Output Vert(Input v)
            {
                Output o;
                o.pos=TransformObjectToHClip(v.pos); o.uv=v.uv;
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                float height=i.uv.y;
                float center=lerp(.38,.67,height);
                float width=lerp(.34,.13,height);
                float d=(i.uv.x-center)/width;
                float band=exp(-3*d*d);
                float dust=.78+.14*sin(d*12+height*2+_Time.y*.55)+.08*sin(d*23-height*4-_Time.y*.38);
                float ends=smoothstep(0,.12,height)*(1-smoothstep(.78,1,height));
                float3 color=lerp(float3(.52,.82,.64),lerp(float3(.37,.77,.64),float3(1,.87,.43),smoothstep(.46,.88,height)),_Skylight);
                float mouth=exp(-1.65*d*d)*smoothstep(.08,.91,height);
                return half4(color,lerp(band*dust*ends*.29,mouth*.77,_Skylight));
            }
            ENDHLSL
        }
    }
}
