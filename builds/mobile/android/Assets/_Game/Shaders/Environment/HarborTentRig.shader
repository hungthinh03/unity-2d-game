Shader "Nordic/Environment/Harbor Tent Rig"
{
    Properties
    {
        [PerRendererData] _MainTex ("Original sprite", 2D) = "white" {}
        _RigTex ("Separated tent and flag", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" "DisableBatching"="True" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnitySprites.cginc"
            sampler2D _RigTex;

            v2f vert(appdata_t input)
            {
                // Allow the loose flag tip to wave outside the rest-pose rectangle.
                input.vertex.xy *= 1.15;
                input.texcoord = (input.texcoord - .5) * 1.15 + .5;
                return SpriteVert(input);
            }

            half4 layer(float2 p, float4 rect, float2 slot)
            {
                float2 local = p - rect.xy;
                float2 uv = (slot + clamp(local, 0, rect.zw)) / float2(1024, 512);
                half4 ink = tex2D(_RigTex, float2(uv.x, 1 - uv.y));
                ink.a *= all(local >= 0) && all(local <= rect.zw);
                ink.rgb *= ink.a;
                return ink;
            }

            half4 frag(v2f input) : SV_Target
            {
                // Drawing coordinates match prepare_harbor_tent_rig.py (origin at top left).
                float2 p = float2(input.texcoord.x, 1 - input.texcoord.y) * float2(536, 507);
                half4 tent = layer(p, float4(0, 0, 536, 507), float2(2, 2));

                float beat = _Time.y * (6.283185 / .56) + 1.4;
                float reach = saturate((206 - p.x) / 166);
                float2 cloth = p;
                cloth.x = 206 + (p.x - 206) / (1 + .09 * sin(beat) * reach);
                float ripple = beat - 4.3 * reach;
                cloth.y -= reach * reach * (18 * sin(ripple) + 5 * sin(.5 * beat - 3.2 * reach));
                half4 flag = layer(cloth, float4(0, 15, 226, 165), float2(544, 4));

                half4 art = tent + (1 - tent.a) * flag;
                return half4(art.rgb * input.color.rgb * input.color.a, art.a * input.color.a);
            }
            ENDCG
        }
    }
}
