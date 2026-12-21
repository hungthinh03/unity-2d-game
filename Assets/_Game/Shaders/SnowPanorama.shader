Shader "Nordic/Snow Panorama"
{
    Properties
    {
        _Panel0 ("Village", 2D) = "white" {}
        _Panel1 ("Pine trail", 2D) = "white" {}
        _Panel2 ("Ice valley", 2D) = "white" {}
        _Panel3 ("Stone grove", 2D) = "white" {}
        _Panel4 ("Sanctuary", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Opaque" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Panel0, _Panel1, _Panel2, _Panel3, _Panel4;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.vertex = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
            // Each 28-unit panel overlaps the next by six units. At either end of
            // a transition this evaluates to the same sample as the adjacent region.
            fixed4 frag(v2f i) : SV_Target
            {
                float x = i.uv.x, y = saturate(i.uv.y);
                fixed4 c = tex2D(_Panel0, float2(saturate((x + 25) / 28), y));
                if (x >= -3) c = lerp(c, tex2D(_Panel1, float2(saturate((x + 3) / 28), y)), smoothstep(-3, 3, x));
                if (x >= 19) c = lerp(c, tex2D(_Panel2, float2(saturate((x - 19) / 28), y)), smoothstep(19, 25, x));
                if (x >= 41) c = lerp(c, tex2D(_Panel3, float2(saturate((x - 41) / 28), y)), smoothstep(41, 47, x));
                if (x >= 63) c = lerp(c, tex2D(_Panel4, float2(saturate((x - 63) / 28), y)), smoothstep(63, 69, x));
                return fixed4(c.rgb, 1);
            }
            ENDCG
        }
    }
}
