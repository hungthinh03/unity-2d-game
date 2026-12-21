Shader "Nordic/Environment/Lift Pier Post Rig"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _RigTex ("Rig Atlas", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
        _GearAngle ("Big Gear Angle (Rad)", Float) = 0
        _SmallGearAngle ("Small Gear Angle (Rad)", Float) = 0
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
            "DisableBatching"="True"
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
            #pragma multi_compile_local _ PIXELSNAP_ON
            #include "UnitySprites.cginc"

            sampler2D _RigTex;
            float _GearAngle;
            float _SmallGearAngle;

            static const float2 ATLAS_SIZE = float2(512.0, 2048.0);
            static const float2 POST_OFFSET = float2(4.0, 4.0);
            static const float2 POST_SIZE = float2(154.0, 1536.0);
            static const float2 BIG_GEAR_CENTER = float2(272.0, 144.0);
            static const float2 SMALL_GEAR_CENTER = float2(272.0, 336.0);

            fixed4 SampleAtlasClamped(float2 atlasPx, float2 minPx, float2 maxPx)
            {
                float inside = step(minPx.x, atlasPx.x) * step(atlasPx.x, maxPx.x)
                             * step(minPx.y, atlasPx.y) * step(atlasPx.y, maxPx.y);
                float2 clamped = clamp(atlasPx, minPx, maxPx);
                float2 topUv = clamped / ATLAS_SIZE;
                fixed4 texel = tex2D(_RigTex, float2(topUv.x, 1.0 - topUv.y));
                texel.a *= inside;
                return texel;
            }

            fixed4 SampleRotatedGear(float2 imgPx, float2 gearCenter, float angleRad, float2 atlasCenter)
            {
                float2 d = imgPx - gearCenter;
                float s, c;
                sincos(angleRad, s, c);
                // Positive angle rotates counter-clockwise on screen (left edge descends with elevator).
                float2 rot = float2(c * d.x - s * d.y, s * d.x + c * d.y);
                float2 atlasPx = atlasCenter + rot * 2.0;
                fixed4 g = SampleAtlasClamped(atlasPx, atlasCenter - 78.0, atlasCenter + 78.0);
                // Subtle static top-left socket lighting gradient across the rotating gear surface.
                float shade = 1.04 - 0.14 * saturate((d.y / 56.0 + 0.5) * 0.7 + (d.x / 56.0 + 0.5) * 0.3);
                g.rgb *= shade;
                return g;
            }

            fixed4 CompositeGearBox(fixed4 baseCol, float2 imgPx, float2 bigCenter, float2 smallCenter, float brkY)
            {
                fixed4 gSmall = SampleRotatedGear(imgPx, smallCenter, _SmallGearAngle, SMALL_GEAR_CENTER);
                fixed4 gBig = SampleRotatedGear(imgPx, bigCenter, _GearAngle, BIG_GEAR_CENTER);

                // Clip teeth cleanly above the static lower bronze rivet block and post alpha.
                float pocketMask = (1.0 - smoothstep(brkY - 2.0, brkY + 0.5, imgPx.y)) * step(0.1, baseCol.a);
                gSmall.a *= pocketMask;
                gBig.a *= pocketMask;

                fixed3 rgb = lerp(baseCol.rgb, gSmall.rgb, gSmall.a);
                rgb = lerp(rgb, gBig.rgb, gBig.a);
                return fixed4(rgb, baseCol.a);
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float2 imgUv = float2(input.texcoord.x, 1.0 - input.texcoord.y);
                float2 imgPx = imgUv * POST_SIZE;

                fixed4 col = SampleAtlasClamped(POST_OFFSET + imgPx, POST_OFFSET, POST_OFFSET + POST_SIZE);
                col = CompositeGearBox(col, imgPx, float2(88.5, 459.5), float2(90.5, 505.0), 534.0);
                col = CompositeGearBox(col, imgPx, float2(89.0, 1170.5), float2(91.0, 1216.5), 1244.0);

                return fixed4(col.rgb * col.a * input.color.rgb, col.a) * input.color.a;
            }
            ENDCG
        }
    }
}
