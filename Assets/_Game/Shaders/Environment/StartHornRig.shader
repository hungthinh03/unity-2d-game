Shader "Nordic/Environment/Start Horn Rig"
{
    Properties
    {
        [PerRendererData] _MainTex ("Original sprite", 2D) = "white" {}
        _RigTex ("Separated post, flag and horn", 2D) = "black" {}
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
                // Allow the loose tip to cross the rest-pose rectangle.
                input.vertex.xy *= 1.20;
                input.texcoord = (input.texcoord - .5) * 1.20 + .5;
                return SpriteVert(input);
            }

            half4 layer(float2 p, float4 rect, float2 slot)
            {
                float2 local = p - rect.xy;
                float2 uv = (slot + clamp(local, 0, rect.zw)) / float2(512,1024);
                half4 ink = tex2D(_RigTex, float2(uv.x, 1-uv.y));
                ink.a *= all(local >= 0) && all(local <= rect.zw);
                ink.rgb *= ink.a;
                return ink;
            }

            half4 frag(v2f input) : SV_Target
            {
                // Drawing coordinates match prepare_start_horn_rig.py (origin at top left).
                float2 p = float2(input.texcoord.x, 1-input.texcoord.y) * float2(418,620);
                half4 post = layer(p, float4(210,0,208,620), float2(2,2));
                float beat = _Time.y * (6.283185 / .56);
                float reach = saturate((214 - p.x) / 197);
                float2 cloth = p;
                cloth.x = 214 + (p.x-214) / (1 + .095 * sin(beat) * reach);
                float ripple = beat - 4.3 * reach;
                cloth.y -= reach * reach * (25 * sin(ripple) + 7 * sin(.5 * beat - 3.2 * reach));
                half4 flag = layer(cloth, float4(0,16,218,139), float2(219,2));

                float angle = .098 * sin(_Time.y * (6.283185 / 3.85));
                float sn, cs;
                sincos(angle, sn, cs);
                float2 pivot = float2(228,96);
                float2 arm = p - pivot;
                float2 rest = pivot + float2(cs*arm.x + sn*arm.y, -sn*arm.x + cs*arm.y);
                half4 horn = layer(rest, float4(0,94,382,301), float2(2,630));
                half4 art = flag + (1 - flag.a) * post;
                art = horn + (1 - horn.a) * art;
                return half4(art.rgb * input.color.rgb * input.color.a, art.a * input.color.a);
            }
            ENDCG
        }
    }
}
