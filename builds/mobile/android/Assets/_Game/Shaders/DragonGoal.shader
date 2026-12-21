Shader "Nordic/Dragon Goal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _RuneFlow ("Stroke onset (R), coverage (G), signed distance (B)", 2D) = "black" {}
        _FractureMap ("Crown fragment distances (RGBA)", 2D) = "black" {}
        _FractureRect ("Crown region in stone UV", Vector) = (.28152493,.875,.46920821,.125)
        [PerRendererData] _CrackOpen ("Crown split", Range(0,1)) = 0
        [PerRendererData] _PieceMask ("Fragment channel", Vector) = (0,0,0,0)
        [PerRendererData] _Mode ("Stone (0), spirit (2), shard (3), halo (4), orbit (5), orb (6), stone chip (7)", Float) = 0
        [PerRendererData] _CarvingTime ("Seconds from activation", Float) = 0
        [PerRendererData] _Ignition ("Orb ignition", Range(0,1)) = 0
        [PerRendererData] _Flap ("Wing beat", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _RuneFlow, _FractureMap;
            float4 _FractureRect, _PieceMask;
            float _Mode, _CarvingTime, _Ignition, _Flap, _CrackOpen;
            // Art direction gives display sRGB values. All inputs here are compile-time constants.
            half3 Palette(float r, float g, float b)
            {
                float3 v = float3(r,g,b) / 255.0;
                #if defined(UNITY_COLORSPACE_GAMMA)
                    return v;
                #else
                    return float3(GammaToLinearSpaceExact(v.r), GammaToLinearSpaceExact(v.g), GammaToLinearSpaceExact(v.b));
                #endif
            }
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert(appdata v)
            {
                v2f o; o.vertex = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color;
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float2 crownUV = (uv - _FractureRect.xy) / _FractureRect.zw;
                if (_Mode > 6.5)
                {
                    half4 stone = tex2D(_MainTex, uv);
                    float piece = dot(tex2D(_FractureMap, crownUV), _PieceMask);
                    float lip = 1 - smoothstep(.54,.98,piece);
                    stone.rgb = stone.rgb * 1.35 + Palette(37,43,49) + lip * Palette(193,113,33);
                    stone.a *= smoothstep(.42,.58,piece);
                    return stone * i.color;
                }
                if (_Mode > 5.5)
                {
                    half4 orb = tex2D(_MainTex, uv);
                    float core = 1 - smoothstep(.11, .33, length(uv - .5));
                    orb.rgb = lerp(orb.rgb, Palette(254,248,203), core);
                    return orb * i.color;
                }
                if (_Mode > 4.5)
                {
                    float2 p = 2 * uv - 1;
                    float rim = 1 - smoothstep(.018,.075,abs(length(p) - .91));
                    float arc = smoothstep(-.48,.44,cos(3 * (atan2(p.y,p.x) - _Flap)));
                    return half4(1,.83,.34, rim * arc * i.color.a);
                }
                if (_Mode > 3.5)
                {
                    float d = dot(uv * 2 - 1, uv * 2 - 1);
                    return half4(half3(1, .68, .16) * i.color.rgb, pow(saturate(1 - d), 3.0) * i.color.a);
                }
                if (_Mode > 1.5 && _Mode < 2.5)
                {
                    // Dragon faces left: lift its curled tail on the right, with a shorter beat at the wing.
                    float tail = smoothstep(.68, .93, uv.x);
                    float wing = smoothstep(.4, .75, uv.y) * smoothstep(.30, .51, uv.x);
                    uv.y -= _Flap * (tail * .028 + wing * .026);
                    uv.x += _Flap * wing * .011;

                }
                half4 c = tex2D(_MainTex, uv);
                half lightness = dot(c.rgb, half3(.32,.58,.10));
                if (_Mode > 2.5)
                    c.rgb = lerp(half3(.84,.38,.035), half3(1,.96,.58), saturate(lightness * 2));
                else if (_Mode > 1.5)
                    c.rgb += half3(.24,.13,.02) * (.3 + lightness);
                else
                {
                    // The base sprite already contains the faint blue-black dormant lines.
                    if (_CarvingTime <= .86) return c * i.color;
                    float3 rune = tex2D(_RuneFlow, uv).rgb;
                    float onset = .86 + .74 * rune.r;
                    float lit = smoothstep(onset, onset + .012, _CarvingTime);
                    // One brief hot crest as the orb breaks free, then a steady amber inlay.
                    float flash = 4 * _Ignition * (1 - _Ignition);
                    half3 edge = lerp(Palette(186,161,73), Palette(187,122,25), _Ignition);
                    half3 body = lerp(Palette(227,205,95), Palette(241,178,56), _Ignition);
                    half3 core = lerp(Palette(242,220,115), Palette(255,226,128), _Ignition);
                    half3 stroke = lerp(edge, body, smoothstep(.50,.65,rune.b));
                    float center = smoothstep(.66,.96,rune.b);
                    stroke = lerp(stroke, core, center);
                    stroke = lerp(stroke, Palette(255,247,194), flash * center);
                    stroke = lerp(Palette(244,201,123), stroke, smoothstep(.95,1.10,_CarvingTime));
                    // Add reflected light to the painted stone without changing silhouette coverage.
                    float proximity = saturate(2 * rune.b);
                    float spill = proximity * proximity * proximity * (1 - rune.g);
                    c.rgb += (Palette(48,30,16) - Palette(10,11,15)) * (.44 * _Ignition + .56 * flash);
                    c.rgb += spill * (_Ignition * Palette(133,77,9) + flash * Palette(145,82,15));
                    c.rgb = lerp(c.rgb, stroke, lit * rune.g);
                    if (_CrackOpen > 0 && all(crownUV >= 0) && all(crownUV <= 1))
                    {
                        float4 chips = tex2D(_FractureMap, crownUV);
                        float d = max(max(chips.r,chips.g),max(chips.b,chips.a));
                        float propagation = saturate(12 * (_CrackOpen -
                            length((crownUV - float2(.466,.406)) * float2(1,.8))));
                        float seam = 1 - smoothstep(.06,.48,abs(d - .5));
                        // The broken cap lowers only the outer skyline; the exposed inner stone stays solid.
                        c.rgb = lerp(c.rgb, c.rgb * .28 + Palette(19,23,29), _Ignition * smoothstep(.44,.61,d));
                        half3 fractureLight = lerp(Palette(255,224,144), Palette(77,54,34), _Ignition);
                        c.rgb = lerp(c.rgb, fractureLight, seam * propagation);
                        float cap = smoothstep(.16,.39,crownUV.x) * (1 - smoothstep(.68,.87,crownUV.x));
                        float cutDepth = _Ignition * cap * (.024 + .007 * abs(frac(crownUV.x * 8) * 2 - 1));
                        float2 cutUV = uv + float2(0, cutDepth);
                        half exposed = tex2D(_MainTex, cutUV).a;
                        half lip = 1 - tex2D(_MainTex, cutUV + float2(0,.005)).a;
                        c.rgb = lerp(c.rgb, Palette(148,99,54), lip * cap * _Ignition);
                        c.a = min(c.a, exposed);
                    }
                }
                return c * i.color;
            }
            ENDCG
        }
    }
}
