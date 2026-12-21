Shader "Nordic/Coin Glow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _GlowColor ("Glow Color", Color) = (1, 0.62, 0.18, 1)
        _Intensity ("Glow Intensity", Range(0, 1)) = 0.24
        _PulseAmount ("Pulse Amount", Range(0, 1)) = 0.2
        _PulseSpeed ("Pulse Cycles Per Second", Range(0, 2)) = 0.45
        [PerRendererData] _TrailGlint ("Trail glint", Float) = 0
        [PerRendererData] _TrailPhase ("Trail phase", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off
        Blend SrcAlpha One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _GlowColor;
            float _Intensity, _PulseAmount, _PulseSpeed;
            float _TrailGlint, _TrailPhase;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; float phase : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color;
                // Offset each coin's pulse without a per-frame script or material instance.
                o.phase=unity_ObjectToWorld._m03 * .83 + unity_ObjectToWorld._m13 * 2.4;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float radius=length(i.uv * 2 - 1);
                // Keep the ring's hole clear; soften the halo outside the coin's rim.
                float halo=exp2(-26 * (radius - .53) * (radius - .53));
                halo *= smoothstep(.2, .38, radius) * (1 - smoothstep(.75, 1, radius));
                float pulse=1 + _PulseAmount * sin(_Time.y * 6.2831853 * _PulseSpeed + i.phase);
                float haloAlpha = halo * _Intensity * pulse * _GlowColor.a;
                if (_TrailGlint > .5)
                {
                    float beat = frac(_Time.y * .72 + _TrailPhase / 6.2831853);
                    float envelope = smoothstep(.04, .12, beat) * (1 - smoothstep(.12, .28, beat));
                    float angle = lerp(2.4, 1.15, saturate((beat - .04) / .24));
                    float2 delta = abs(i.uv * 2 - 1 - .54 * float2(cos(angle), sin(angle)));
                    float d = max(delta.x, delta.y) + 2.8 * min(delta.x, delta.y);
                    float glint = envelope * (1 - smoothstep(.055, .26, d));
                    return fixed4(lerp(_GlowColor.rgb, float3(1, 1, .9), glint) * i.color.rgb,
                                  saturate(haloAlpha + glint) * i.color.a);
                }
                return fixed4(_GlowColor.rgb * i.color.rgb, haloAlpha * i.color.a);
            }
            ENDCG
        }
    }
}
