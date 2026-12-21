Shader "Nordic/Environment/Warehouse Wall Rig"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _RigTex ("Rig Atlas", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
        _SwayAmount ("Sway Amount", Float) = 0.0029
        _SwaySpeed ("Sway Speed", Float) = 1.45
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ PIXELSNAP_ON
            #include "UnitySprites.cginc"

            sampler2D _RigTex;
            float _SwayAmount;
            float _SwaySpeed;

            static const float2 ATLAS_SIZE = float2(2048.0, 1024.0);
            static const float2 SPRITE_SIZE = float2(1536.0, 461.0);
            static const float2 WALL_OFFSET = float2(4.0, 4.0);
            static const float2 ROPE_OFFSET = float2(4.0, 480.0);
            static const float ROPE_BAND_H = 280.0;

            fixed4 SampleTile(float2 imgPx, float2 tileOffset, float2 tileSize)
            {
                float inside = step(0.0, imgPx.x) * step(imgPx.x, tileSize.x)
                             * step(0.0, imgPx.y) * step(imgPx.y, tileSize.y);
                float2 clampedPx = clamp(imgPx, float2(0.0, 0.0), tileSize);
                float2 topUv = (tileOffset + clampedPx) / ATLAS_SIZE;
                fixed4 texel = tex2D(_RigTex, float2(topUv.x, 1.0 - topUv.y));
                texel.a *= inside;
                return texel;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float2 imgUv = float2(input.texcoord.x, 1.0 - input.texcoord.y);
                float2 imgPx = imgUv * SPRITE_SIZE;

                fixed4 wall = SampleTile(imgPx, WALL_OFFSET, SPRITE_SIZE);

                // Zero sway at the top beam attachment (y <= 54 px) and right post join (x >= 1408 px).
                float hang = saturate((imgPx.y - 54.0) / (208.0 - 54.0));
                float weight = hang * lerp(0.55, 1.0, hang);
                weight *= 1.0 - smoothstep(1386.0, 1408.0, imgPx.x);

                float phase = imgUv.x * 8.5;
                float breeze = sin(_Time.y * _SwaySpeed + phase) * 0.72
                             + sin(_Time.y * (_SwaySpeed * 0.58) + phase * 1.65 + 1.1) * 0.28;
                float dxPx = _SwayAmount * SPRITE_SIZE.x * weight * breeze;
                float dyPx = -abs(dxPx) * 0.14;

                float ropeBandMask = smoothstep(50.0, 56.0, imgPx.y) * (1.0 - smoothstep(266.0, 276.0, imgPx.y));
                fixed4 ropes = SampleTile(imgPx - float2(dxPx, dyPx), ROPE_OFFSET, float2(SPRITE_SIZE.x, ROPE_BAND_H));
                ropes.a *= ropeBandMask;

                fixed3 premul = ropes.rgb * ropes.a + wall.rgb * wall.a * (1.0 - ropes.a);
                fixed outAlpha = ropes.a + wall.a * (1.0 - ropes.a);
                return fixed4(premul * input.color.rgb, outAlpha) * input.color.a;
            }
            ENDCG
        }
    }
}
