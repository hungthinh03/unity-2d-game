Shader "Nordic/Environment/Village Fog Feather"
{
    Properties
    {
        [PerRendererData] _MainTex ("Mist texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment Fragment
            #include "UnitySprites.cginc"
            fixed4 Fragment(v2f IN) : SV_Target
            {
                fixed4 c=SampleSpriteTexture(IN.texcoord)*IN.color;
                float edge=saturate(1-abs(IN.texcoord.y*2-1));
                c.a*=edge*edge*(3-2*edge);
                c.rgb*=c.a;
                return c;
            }
            ENDCG
        }
    }
}
