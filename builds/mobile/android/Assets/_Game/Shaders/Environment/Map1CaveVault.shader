Shader "Nordic/Environment/Map1 Cave Vault"
{
    Properties { _Rock ("Painted rock texture",2D)="white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_Rock); SAMPLER(sampler_Rock);
            struct Input {float3 pos:POSITION; float2 uv:TEXCOORD0;};
            struct Output {float4 pos:SV_POSITION; float2 world:TEXCOORD0; float depth:TEXCOORD1;};
            Output Vert(Input v)
            {
                Output o; o.pos=TransformObjectToHClip(v.pos);o.world=TransformObjectToWorld(v.pos).xy;
                o.depth=v.uv.x;return o;
            }
            half4 Frag(Output i):SV_Target
            {
                float2 p=i.world;
                float2 uv=p/7.3 + .045*float2(sin(p.y*.98),sin(p.x*.72));
                float a=Luminance(SAMPLE_TEXTURE2D(_Rock,sampler_Rock,frac(uv)).rgb);
                float b=Luminance(SAMPLE_TEXTURE2D(_Rock,sampler_Rock,frac(p/12.4+.32)).rgb);
                float grain=saturate(.65*a+.35*b);
                #ifndef UNITY_COLORSPACE_GAMMA
                    grain=LinearToSRGB(grain);
                #endif
                float edge=i.depth+.11*sin(p.x*7+p.y*3)+.07*sin(p.y*9-p.x*4);
                float bevel=1-smoothstep(0,1.1,edge);
                float3 stone=float3(.022,.045,.050)+grain*float3(.125,.17,.17);
                stone*=.72+.46*bevel;
                // The exit marker is pigment on this wall and follows the rock grain.
                float2 mark=p-float2(719.5,7.4);
                float wobble=.016*sin(p.y*31)+.012*sin(p.x*38);
                float stem=min(.22-abs(mark.x),min(mark.y+.94,.23-mark.y));
                float head=min(mark.y-.09,(1.04-mark.y)*.88-abs(mark.x));
                float arrow=smoothstep(-.02,.035,max(stem,head)+wobble);
                float wear=smoothstep(.016,.065,abs(mark.y+.18+.03*sin(mark.x*9)));
                stone=lerp(stone,float3(.57,.245,.09)*(.65+grain),arrow*wear*.82);
                #ifndef UNITY_COLORSPACE_GAMMA
                    stone=SRGBToLinear(stone);
                #endif
                return half4(stone,smoothstep(-.05,.37,edge));
            }
            ENDHLSL
        }
    }
}
