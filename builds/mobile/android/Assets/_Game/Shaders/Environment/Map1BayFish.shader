Shader "Nordic/Environment/Bay Fish"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [PerRendererData] _SurfaceY ("Water Crest Y", Float) = 0
        [PerRendererData] _SwimPhase ("Swim Phase", Float) = 0
        [PerRendererData] _SwimAmp ("Swim Amplitude", Float) = 0.045
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" "CanUseSpriteAtlas"="False" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex FishVert
            #pragma fragment FishFrag
            #include "UnitySprites.cginc"

            float _SurfaceY;
            float _SwimPhase;
            float _SwimAmp;

            struct FishData
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
                fixed4 color : COLOR;
            };

            FishData FishVert(appdata_t v)
            {
                v2f sprite = SpriteVert(v);
                FishData o;
                o.vertex = sprite.vertex;
                o.uv = sprite.texcoord;
                o.color = sprite.color;
                o.world = mul(unity_ObjectToWorld, UnityFlipSprite(v.vertex, _Flip)).xy;
                return o;
            }

            half4 FishFrag(FishData i) : SV_Target
            {
                // Fish faces right in BayFish.png: uv.x=1 is snout, uv.x=0 is forked tail.
                float fromSnout = saturate(1.0 - i.uv.x);
                float tailWeight = smoothstep(0.20, 0.94, fromSnout);
                float wave = sin(fromSnout * 4.5 - _SwimPhase);
                float flex = cos(fromSnout * 4.5 - _SwimPhase);

                float2 uv = i.uv;
                uv.y += wave * _SwimAmp * tailWeight;
                uv.x += flex * (_SwimAmp * 0.16) * tailWeight;
                if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0)
                    return half4(0, 0, 0, 0);

                half4 c = SampleSpriteTexture(uv) * i.color;
                if (c.a <= 0.004)
                    return half4(0, 0, 0, 0);

                float waveCrest = _SurfaceY + 0.025 * (sin(i.world.x * 1.22 + _Time.y * 1.7) + 0.36 * sin(i.world.x * 2.54 - _Time.y * 2.3));
                float depth = waveCrest - i.world.y;
                float submerged = smoothstep(-0.04, 0.08, depth);

                half3 seaTint = half3(0.08, 0.38, 0.45);
                float blendAmount = submerged * lerp(0.28, 0.68, saturate(depth * 0.55));
                c.rgb = lerp(c.rgb, seaTint, blendAmount);

                // Subtle sunlit highlight rim where the fish crosses the waterline crest.
                float crestBand = exp(-abs(depth) * 14.0);
                c.rgb += half3(0.42, 0.86, 0.90) * (crestBand * 0.16);
                c.a *= lerp(1.0, 0.92 - 0.16 * saturate(depth * 0.45), submerged);
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
