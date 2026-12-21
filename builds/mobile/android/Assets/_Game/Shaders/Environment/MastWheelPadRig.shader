Shader "Nordic/Environment/Mast Pad Rig"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _RigTex ("Rig Atlas", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
        _Press ("Pad Press Amount", Range(0, 1)) = 0
        _Glow ("Active Glow Amount", Range(0, 2)) = 0
        _IdleBeacon ("Dormant Beacon", Range(0, 1)) = 1
        _BeaconPhase ("Beacon Phase", Float) = -1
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
            float _Press;
            float _Glow;
            float _IdleBeacon;
            float _BeaconPhase;

            static const float2 ATLAS_SIZE = float2(1024.0, 1024.0);
            static const float2 PAD_OFFSET = float2(4.0, 4.0);
            static const float2 PAD_SIZE = float2(835.0, 691.0);
            static const float2 DISC_ROI_ORIGIN = float2(137.0, 372.0);
            static const float2 DISC_ROI_SIZE = float2(500.0, 130.0);
            static const float2 DISC_TILE_OFFSET = float2(4.0, 720.0);
            static const float2 MASK_TILE_OFFSET = float2(516.0, 720.0);
            static const float2 DISC_ELLIPSE_CENTER = float2(250.5, 55.0);
            static const float2 DISC_ELLIPSE_RADII = float2(219.5, 36.0);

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

            fixed4 frag(v2f input) : SV_Target
            {
                float2 imgUv = float2(input.texcoord.x, 1.0 - input.texcoord.y);
                float2 imgPx = imgUv * PAD_SIZE;

                fixed4 baseCol = SampleAtlasClamped(PAD_OFFSET + imgPx, PAD_OFFSET, PAD_OFFSET + PAD_SIZE);
                float2 roiPx = imgPx - DISC_ROI_ORIGIN;
                float inRoi = step(0.0, roiPx.x) * step(roiPx.x, DISC_ROI_SIZE.x)
                            * step(0.0, roiPx.y) * step(roiPx.y, DISC_ROI_SIZE.y);

                float holeMask = SampleAtlasClamped(MASK_TILE_OFFSET + roiPx, MASK_TILE_OFFSET, MASK_TILE_OFFSET + DISC_ROI_SIZE).a * inRoi;
                float pressPx = saturate(_Press) * 6.0;
                float2 shiftedRoi = roiPx - float2(0.0, pressPx);

                float shiftedHole = SampleAtlasClamped(MASK_TILE_OFFSET + shiftedRoi, MASK_TILE_OFFSET, MASK_TILE_OFFSET + DISC_ROI_SIZE).a * inRoi;
                fixed4 discCol = SampleAtlasClamped(DISC_TILE_OFFSET + shiftedRoi, DISC_TILE_OFFSET, DISC_TILE_OFFSET + DISC_ROI_SIZE);

                // Exposed upper socket rim when depressed gets a rich dark metallic shadow; depressed plate glows warm orange.
                float upperLipGap = saturate(holeMask - shiftedHole);
                float pulse = 1.0 + _Glow * (0.20 + 0.08 * sin(_Time.y * 4.5));
                fixed3 discLit = discCol.rgb * pulse;
                discLit = lerp(discLit, discLit * fixed3(0.32, 0.24, 0.22), upperLipGap * saturate(_Press * 1.5));

                float blendAmount = holeMask * step(0.002, _Press + _Glow);
                fixed3 rgb = lerp(baseCol.rgb, discLit, blendAmount);

                // Dormant interactable beacon ("chớp sáng"): rhythmic double-blink + expanding pulse ring + diagonal sheen sweep.
                float dormantFactor = saturate(_IdleBeacon) * (1.0 - saturate(_Glow * 1.2 + _Press));
                if (dormantFactor > 0.002 && inRoi > 0.5)
                {
                    float tSec = (_BeaconPhase >= 0.0) ? _BeaconPhase : _Time.y;
                    float u = frac(tSec / 1.70);

                    float d1 = (u - 0.14) / 0.085;
                    float flash1 = exp(-d1 * d1);
                    float d2 = (u - 0.34) / 0.070;
                    float flash2 = 0.90 * exp(-d2 * d2);
                    float emberBreath = 0.08 + 0.06 * sin(u * 6.2831853);
                    float flash = saturate(max(emberBreath, max(flash1, flash2))) * dormantFactor;

                    float2 ellipPos = (roiPx - DISC_ELLIPSE_CENTER) / DISC_ELLIPSE_RADII;
                    float ellipR = length(ellipPos);

                    // Isolate carved glowing rune channels on the disc so grooves flash molten gold-white cleanly.
                    float emberChannel = saturate((discCol.r - discCol.b) * 1.45 - 0.12);

                    // Outward radiating ripple across the button plate during Flash 1.
                    float wavePhase = saturate((u - 0.03) / 0.26);
                    float waveR = lerp(0.06, 1.05, wavePhase);
                    float dWave = (ellipR - waveR) / 0.15;
                    float ringWave = exp(-dWave * dWave) * smoothstep(0.02, 0.07, u) * (1.0 - smoothstep(0.22, 0.32, u)) * dormantFactor;

                    // Oblique white-gold sheen glint sweeping across the disc during the double-flash beat.
                    float sheenSweep = saturate((u - 0.03) / 0.38);
                    float diag = ellipPos.x * 0.86 - ellipPos.y * 0.42;
                    float dSheen = (diag - lerp(-1.18, 1.18, sheenSweep)) / 0.22;
                    float sheen = exp(-dSheen * dSheen) * saturate(flash1 + flash2) * dormantFactor;

                    // Contrast: soften disc luminance slightly in resting gaps so each beacon flash visibly pops gold-white.
                    float restDim = lerp(0.76, 1.0, smoothstep(0.05, 0.45, flash));
                    fixed3 basePlate = rgb * restDim;
                    fixed3 beaconAdd = fixed3(1.0, 0.78, 0.24) * (flash * (0.42 + 1.05 * emberChannel))
                                     + fixed3(1.0, 0.96, 0.70) * (0.85 * sheen + 0.70 * ringWave * (0.40 + 0.60 * emberChannel));

                    // Confine main ignition cleanly inside the button hole; let a soft warm halo kiss the inner metal rim bevel (< 1.11 so zero box clip).
                    float innerGlow = 1.0 + flash * (0.55 + 0.95 * emberChannel);
                    rgb = lerp(rgb, basePlate * innerGlow + beaconAdd, holeMask);

                    float bezelRim = (1.0 - holeMask) * smoothstep(1.11, 0.94, ellipR) * flash;
                    rgb += fixed3(1.0, 0.64, 0.18) * (bezelRim * 0.72);
                }

                return fixed4(rgb * baseCol.a * input.color.rgb, baseCol.a) * input.color.a;
            }
            ENDCG
        }
    }
}
