Shader "Nordic/Environment/Bay Surface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        _Reflection ("Mirror", Float) = 0
        [PerRendererData] _SurfaceY ("Crest height", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnitySprites.cginc"
            float _Reflection, _SurfaceY;
            float4 _Piles[8];
            int _PileCount;
            struct data { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float2 world:TEXCOORD1; fixed4 color:COLOR; };
            data vert(appdata_t v)
            {
                v2f sprite = SpriteVert(v);
                data o;
                o.vertex = sprite.vertex; o.uv = sprite.texcoord; o.color = sprite.color;
                o.world = mul(unity_ObjectToWorld, UnityFlipSprite(v.vertex,_Flip)).xy;
                return o;
            }
            half4 frag(data i):SV_Target
            {
                float depth = _SurfaceY - i.world.y;
                float t = _Time.y;
                float2 uv = i.uv;
                half4 c;
                if (_Reflection > .5)
                {
                    clip(depth);
                    float ripple = sin(depth*18-t*3+i.world.x*.65) + .4*sin(depth*33+t*2);
                    uv.x += ripple * .003 * saturate(depth*4);
                    c = SampleSpriteTexture(uv) * i.color;
                    c.rgb = lerp(c.rgb, half3(.15,.43,.48), .53);
                    c.a *= .38 * exp(-1.45*depth) * (.68+.32*sin(depth*21-t*2));
                }
                else
                {
                    float band = exp(-abs(depth)*1.7);
                    uv.y += .0021 * band * (sin(i.world.x*1.22+t*1.7)+.36*sin(i.world.x*2.54-t*2.3));
                    c = SampleSpriteTexture(uv) * i.color;
                    float foam = 0;
                    for (int n=0;n<_PileCount;n++)
                    {
                        float2 local = float2((i.world.x-_Piles[n].x)/_Piles[n].z, (.06-depth)/.25);
                        float r = length(local);
                        float wave = .5+.5*cos(12*r-3*t+_Piles[n].x);
                        foam += pow(wave,8)*smoothstep(.16,.48,r)*(1-smoothstep(.62,1.4,r));
                    }
                    c.rgb = lerp(c.rgb, half3(.73,.91,.92), saturate(foam)*.50);
                }
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
