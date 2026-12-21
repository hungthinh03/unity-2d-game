Shader "Nordic/Environment/Soft Mote"
{
    Properties { [PerRendererData] _MainTex("Texture",2D)="white" {} _Color("Tint",Color)=(1,1,1,1) [HideInInspector] _RendererColor("Renderer Color",Color)=(1,1,1,1) [HideInInspector] _Flip("Flip",Vector)=(1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnitySprites.cginc"
            fixed4 frag(v2f i):SV_Target {float2 p=i.texcoord*2-1;float alpha=pow(saturate(1-dot(p,p)),2);return fixed4(i.color.rgb,i.color.a*alpha);}
            ENDCG
        }
    }
}
