Shader "Nordic/UI/Heart Break"
{
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        // Alpha zero adds light. Solid fragments use premultiplied source-over.
        Blend One OneMinusSrcAlpha, Zero One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Vertex { float4 position:POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Varying { float4 position:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
            Varying vert(Vertex v)
            {
                Varying o; o.position = UnityObjectToClipPos(v.position);
                o.color = v.color; o.uv = v.uv; return o;
            }
            fixed4 frag(Varying i):SV_Target
            {
                float strip = i.uv.x > 3.5 ? 4 : (i.uv.x > 1.5 ? 2 : 0);
                float2 p = float2(i.uv.x-strip, i.uv.y) * 2 - 1;
                float aa = 2 * max(fwidth(i.uv.x), fwidth(i.uv.y));
                if (i.uv.x > 3.5)
                {
                    float side = max(max(-p.x-.76+.32*p.y, p.x-.57-.18*p.y),
                                     max(p.y-.62+.54*p.x, -p.y-.65-.47*p.x));
                    float alpha = i.color.a * (1 - smoothstep(-aa,aa,side));
                    return fixed4(i.color.rgb * alpha, alpha);
                }
                float r = length(p);
                float a = atan2(p.y,p.x);
                float ink;
                if (i.uv.x < 1.5)
                {
                    float ray = pow(.5 + .5*cos(5*a), 3);
                    float silhouette = .40 + .52 * ray;
                    ink = 1 - smoothstep(silhouette-aa,silhouette+aa,r);
                    ink += .42 * exp2(-6*r*r) * (1-smoothstep(.78,1,r));
                }
                else
                {
                    float radius = .86 + .019*sin(3*a+.7) + .012*cos(5*a);
                    float pressure = .5 + .5*sin(a+.8);
                    float stroke = .008 + .027*pressure;
                    ink = (1-smoothstep(stroke,stroke+aa,abs(r-radius))) * smoothstep(.02,.21,pressure);
                }
                return fixed4(i.color.rgb * (ink*i.color.a),0);
            }
            ENDCG
        }
    }
}
