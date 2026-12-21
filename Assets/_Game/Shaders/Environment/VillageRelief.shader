Shader "Nordic/Environment/Village Relief"
{
    Properties
    {
        _MainTex ("Coastal painting", 2D) = "white" {}
        _CaveTex ("Cavern painting", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _CaveTex;
            struct Vertex { float4 position:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Varying { float4 position:SV_POSITION; float2 uv:TEXCOORD0; float cave:TEXCOORD1; fixed4 color:COLOR; };
            Varying vert(Vertex v)
            {
                Varying o;
                o.position=UnityObjectToClipPos(v.position);
                o.uv=v.uv;
                float x=mul(unity_ObjectToWorld,v.position).x;
                o.cave=smoothstep(93.,103.,x)*(1.-smoothstep(176.,184.,x));
                o.color=v.color;
                return o;
            }
            fixed4 frag(Varying i):SV_Target
            {
                return lerp(tex2D(_MainTex,i.uv),tex2D(_CaveTex,i.uv),i.cave)*i.color;
            }
            ENDCG
        }
    }
}
