Shader "Nordic/UI/Sheep Iris"
{
    Properties
    {
        _MainTex ("Sheep atlas", 2D) = "white" {}
        _IrisSize ("Aperture scale", Float) = 1
        _Ink ("Sheep colour", Range(0,1)) = 1
        _Opacity ("Overlay opacity", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST, _MainTex_TexelSize;
            float _IrisSize, _Ink, _Opacity;

            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(appdata_img v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 screen = (i.uv - 0.5) * float2(aspect, 1) / min(aspect, 1.0);
                float2 pixels = _MainTex_TexelSize.zw * _MainTex_ST.xy;
                // At rest the wool silhouette occupies the same visual area as the reference emblem.
                float2 local = screen / (0.43 * _IrisSize * float2(pixels.x / pixels.y, 1)) + 0.5;
                float inside = step(0,local.x) * step(local.x,1) * step(0,local.y) * step(local.y,1);
                half4 sheep = tex2D(_MainTex, saturate(local) * _MainTex_ST.xy + _MainTex_ST.zw);
                half aa = clamp(fwidth(sheep.a), 0.012, 0.5);
                half silhouette = inside * smoothstep(0.5-aa, 0.5+aa, sheep.a);
                // An open silhouette shows the live scene. At full ink it becomes the painted sheep.
                return half4(sheep.rgb * silhouette * _Ink, 1-silhouette*(1-_Ink)) * _Opacity;
            }
            ENDCG
        }
    }
}
