Shader "Nordic/Environment/Harbor Wind"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
        _Color("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _WindData("Fabric, phase, width, height", Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex WindVert
            #pragma fragment SpriteFrag
            #include "UnitySprites.cginc"
            float4 _WindData;
            v2f WindVert(appdata_t v)
            {
                float2 uv = v.texcoord;
                float pennant = _WindData.x < .5;
                float time = _Time.y * lerp(1.55, 3.2, pennant) + _WindData.y;
                float delay = lerp(uv.y, 4 * uv.x, pennant);
                float wave = .8 * sin(time - delay) + .2 * sin(1.73 * time - delay);
                if (pennant)
                    v.vertex.y += wave * _WindData.w * .034 * smoothstep(.25, 1, uv.x);
                else if (_WindData.x < 1.5)
                    v.vertex.y += wave * _WindData.w * .03 * smoothstep(.23, .45, uv.x)
                        * (1-smoothstep(.55,.77,uv.x)) * (1-smoothstep(.7,.80,uv.y));
                else
                    v.vertex.x += wave * _WindData.z * .032 * (1-smoothstep(.08,.8,uv.y));
                return SpriteVert(v);
            }
            ENDCG
        }
    }
}
