Shader "Nordic/Checkpoint Light Column"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _GlowColor ("Light Color", Color) = (1, 0.7, 0.24, 1)
        _Intensity ("Intensity", Range(0, 2)) = 1
        _Reveal ("Column Reveal", Range(0, 1)) = 0
        _EffectTime ("Scaled Effect Time", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off
        // A tinted transparent beam stays readable against bright snow as well as dark scenery.
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _GlowColor;
            float _Intensity, _Reveal, _EffectTime;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert(appdata v)
            { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                float x=i.uv.x*2-1, y=i.uv.y;
                float core=exp2(-25*x*x), halo=.4*exp2(-6*x*x);
                float streakX=x-.15*sin(y*8-_EffectTime*1.6);
                float streak=.13*exp2(-150*streakX*streakX);
                float reach=lerp(.06,1,_Reveal);
                float vertical=smoothstep(0,.05,y)*(1-smoothstep(.5,1,y));
                vertical*=1-smoothstep(max(0,reach-.18),reach,y);
                float edges=1-smoothstep(.7,1,abs(x));
                float pulse=.92+.08*sin(_EffectTime*2.5);
                float alpha=saturate((core+halo+streak)*vertical*edges*_Reveal*_Intensity*pulse);
                fixed3 lightColor=lerp(_GlowColor.rgb,fixed3(1,.96,.72),core*.85);
                return fixed4(lightColor*i.color.rgb,alpha*_GlowColor.a*i.color.a);
            }
            ENDCG
        }
    }
}
