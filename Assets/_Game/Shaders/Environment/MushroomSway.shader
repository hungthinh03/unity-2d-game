Shader "Nordic/Environment/Mushroom Sway"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
        _Color("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _SwayParams("Phase, LeanLocal, AmpLocal, HeightUnits", Vector) = (0,0,0.05,1)
        [PerRendererData] _UvBounds("uMin, vMin, invUSpan, invVSpan", Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SwayVert
            #pragma fragment SpriteFrag
            #include "UnitySprites.cginc"

            float4 _SwayParams;
            float4 _UvBounds;

            v2f SwayVert(appdata_t v)
            {
                float u = saturate((v.texcoord.x - _UvBounds.x) * _UvBounds.z);
                float h = saturate((v.texcoord.y - _UvBounds.y) * _UvBounds.w);

                // Keep base roots anchored behind grass while upper stalks & caps curve smoothly.
                float bend = pow(smoothstep(0.06, 0.96, h), 1.32);
                float phase = _SwayParams.x;
                float wave = 0.78 * sin(phase - u * 1.9) + 0.22 * sin(phase * 2.17 + u * 2.35);

                float dx = (_SwayParams.y + wave * _SwayParams.z) * bend;
                float dy = -0.32 * (dx * dx) / max(0.25, _SwayParams.w);

                v.vertex.x += dx;
                v.vertex.y += dy;
                return SpriteVert(v);
            }
            ENDCG
        }
    }
}
