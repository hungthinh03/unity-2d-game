Shader "Nordic/Environment/Map1 Shore Bank"
{
    Properties
    {
        _Foreground ("Foreground from the walkthrough", 2D) = "black" {}
        _Turf ("Grass and roots", 2D) = "white" {}
        _ShoreStart ("Landing X", Float) = 505.7
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Foreground, _Turf;
            float4 _Foreground_TexelSize;
            float _ShoreStart;
            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct Varying { float4 pos:SV_POSITION; float2 world:TEXCOORD0; float2 profile:TEXCOORD1; };
            Varying vert(Vertex v)
            {
                Varying o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.world=mul(unity_ObjectToWorld,v.pos).xy;
                o.profile=v.uv;
                return o;
            }
            fixed4 frag(Varying i):SV_Target
            {
                float2 p=i.world;
                float depth=i.profile.y;
                // The cropped panorama runs from the landing (505.7) to the far lip (651).
                // Use the image's aspect ratio to keep its rocks and posts in proportion.
                float width=145.3;
                float height=width*_Foreground_TexelSize.w/_Foreground_TexelSize.z;
                // The portal lip uses a second mesh with its own surface height.
                // Both sides use the same world-height datum at their join.
                float hollowBlend=smoothstep(127.5,131.5,p.x-_ShoreStart);
                float foregroundDepth=lerp(depth,-1.5-p.y,hollowBlend);
                float row=max(0,foregroundDepth-.32)/height;
                float u=(p.x-_ShoreStart)/width;
                float2 uv=float2(saturate(1-abs(1-u)),saturate(1-row));
                float3 foreground=tex2D(_Foreground,uv).rgb;
                // Past the bottom of the filmed strip the bank recedes into shadow.
                foreground*=1-smoothstep(.98,1.18,row);
                // The centre of the grass painting has no hard end caps. Two offset samples lap at each repeat.
                float phase=frac(p.x/15.7);
                float v=saturate(.78-depth/1.83);
                float4 grassA=tex2D(_Turf,float2(.12+.76*phase,v));
                float4 grassB=tex2D(_Turf,float2(.12+.76*frac(phase+.5),v));
                float4 turf=lerp(grassB,grassA,smoothstep(.08,.25,min(phase,1-phase)));
                float fade=(1-smoothstep(.65,1.46,depth))*turf.a*i.profile.x;
                float alpha=max(fade,smoothstep(.08,.30,depth));
                return fixed4(lerp(foreground,turf.rgb,fade),alpha);
            }
            ENDCG
        }
    }
}
