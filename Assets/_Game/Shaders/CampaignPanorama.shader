Shader "Nordic/Campaign Panorama"
{
    Properties
    {
        _Panel0 ("Arrival", 2D) = "white" {}
        _Panel1 ("Route 2", 2D) = "white" {}
        _Panel2 ("Route 3", 2D) = "white" {}
        _Panel3 ("Route 4", 2D) = "white" {}
        _Panel4 ("Approach", 2D) = "white" {}
        _Panel5 ("Finale", 2D) = "white" {}
        _Overlap ("Panel overlap", Range(0.05, 0.4)) = 0.2
        [HideInInspector] _ViewX ("Preview window", Vector) = (0, 1, 0, 0)
        [HideInInspector] _RouteGap0 ("Route gap 0", Vector) = (0,0,0,0)
        [HideInInspector] _RouteGap1 ("Route gap 1", Vector) = (0,0,0,0)
        [HideInInspector] _RouteGap2 ("Route gap 2", Vector) = (0,0,0,0)
        [HideInInspector] _RouteGap3 ("Route gap 3", Vector) = (0,0,0,0)
        [HideInInspector] _RouteGap4 ("Route gap 4", Vector) = (0,0,0,0)
        _ChasmColor ("Chasm fog", Color) = (.04,.09,.12,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Opaque" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Panel0, _Panel1, _Panel2, _Panel3, _Panel4, _Panel5;
            float _Overlap;
            float4 _ViewX;
            float4 _RouteGap0, _RouteGap1, _RouteGap2, _RouteGap3, _RouteGap4;
            fixed4 _ChasmColor;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }
            float routeGap(float2 world, float4 gap)
            {
                float sides = smoothstep(gap.x - .05, gap.x + .05, world.x) *
                    (1 - smoothstep(gap.y - .05, gap.y + .05, world.x));
                return sides * (1 - smoothstep(gap.z - .18, gap.z + .18, world.y)) * gap.w;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float overlap = clamp(_Overlap, 0.05, 0.4);
                float step = 1 - overlap;
                float x = saturate(_ViewX.x + i.uv.x * _ViewX.y) * (1 + 5 * step);
                float y = saturate(i.uv.y);
                fixed4 c = tex2D(_Panel0, float2(saturate(x), y));
                if (x >= step)
                    c = lerp(c, tex2D(_Panel1, float2(saturate(x-step), y)), smoothstep(step,step+overlap,x));
                if (x >= 2*step)
                    c = lerp(c, tex2D(_Panel2, float2(saturate(x-2*step), y)), smoothstep(2*step,2*step+overlap,x));
                if (x >= 3*step)
                    c = lerp(c, tex2D(_Panel3, float2(saturate(x-3*step), y)), smoothstep(3*step,3*step+overlap,x));
                if (x >= 4*step)
                    c = lerp(c, tex2D(_Panel4, float2(saturate(x-4*step), y)), smoothstep(4*step,4*step+overlap,x));
                if (x >= 5*step)
                    c = lerp(c, tex2D(_Panel5, float2(saturate(x-5*step), y)), smoothstep(5*step,5*step+overlap,x));
                // Painted walking lines must not imply solid ground across collider gaps.
                float gap = max(max(routeGap(i.world,_RouteGap0),routeGap(i.world,_RouteGap1)),
                    max(max(routeGap(i.world,_RouteGap2),routeGap(i.world,_RouteGap3)),routeGap(i.world,_RouteGap4)));
                float depth = saturate((i.world.y + 3.5) / 4);
                float mist = .025 * sin(i.world.x * 1.7 + i.world.y * 4) * sin(i.world.y * 2.5);
                c.rgb = lerp(c.rgb, _ChasmColor.rgb * (.4 + .65 * depth + mist), gap);
                return fixed4(c.rgb, 1);
            }
            ENDCG
        }
    }
}
