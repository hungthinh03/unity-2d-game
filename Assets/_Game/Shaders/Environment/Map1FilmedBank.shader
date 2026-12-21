Shader "Nordic/Environment/Filmed Bank"
{
    Properties
    {
        _MainTex ("Walkthrough foreground", 2D) = "black" {}
        [Toggle(DETAILED_FOOTING)] _DetailedFooting ("Detailed shore footing", Float) = 0
        _FootTex ("Shore rock", 2D) = "gray" {}
        _BankFace ("Painted coastal bluff", 2D) = "black" {}
        _LowBank ("Painted low bank", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _ DETAILED_FOOTING
            #include "UnityCG.cginc"
            #if defined(DETAILED_FOOTING)
            sampler2D _FootTex, _BankFace, _LowBank;
            float4 _FootTex_TexelSize, _BankFace_TexelSize, _LowBank_TexelSize;
            #endif
            sampler2D _MainTex;
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                #if defined(DETAILED_FOOTING)
                float2 world : TEXCOORD1;
                float bankDepth : TEXCOORD2;
                #endif
            };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                #if defined(DETAILED_FOOTING)
                o.world=mul(unity_ObjectToWorld,v.vertex).xy;
                o.bankDepth=v.texcoord1.x;
                #endif
                return o;
            }
            fixed4 frag(Varyings i):SV_Target
            {
                #if defined(DETAILED_FOOTING)
                // Place the bluff under the red thorn and overlap it with the low
                // bank. Each painting's cut edge lands inside the other painting.
                const float span = 12.3;
                float x = (frac((i.world.x - 231.7) / span + .5) - .5) * span;
                float lowX = x - sign(x) * (.5 * span);
                float2 bluffUV = float2(.335, .78) + float2(x, -i.bankDepth) * (100 * _BankFace_TexelSize.xy);
                float2 lowUV = float2(.52, .42) + float2(lowX, .65 - i.bankDepth) * (89 * _LowBank_TexelSize.xy);
                half4 bluff = tex2D(_BankFace, clamp(bluffUV, float2(.045, .04), float2(.65, .78)));
                half4 low = tex2D(_LowBank, clamp(lowUV, float2(.15, .04), float2(.87, .60)));
                float blend = smoothstep(2.3, 3.65, abs(x));
                half4 face = lerp(bluff, low, blend);
                float baseDepth = lerp(3.1, 2.16, blend);
                float2 stoneUV = i.world * (82 * _FootTex_TexelSize.xy);
                half3 bedrock = tex2D(_FootTex, stoneUV).rgb;
                float cover = face.a * (1 - smoothstep(baseDepth - .55, baseDepth, i.bankDepth));
                half3 bank = lerp(bedrock * .70, face.rgb * .86, cover);
                return fixed4(bank * (1 - smoothstep(3, 8, i.bankDepth)), 1);
                #else
                float depth=i.uv.y;
                fixed3 foreground=tex2D(_MainTex,float2(i.uv.x,saturate(1-depth))).rgb;
                return fixed4(foreground*(1-smoothstep(.98,1.23,depth)),1);
                #endif
            }
            ENDCG
        }
    }
}
