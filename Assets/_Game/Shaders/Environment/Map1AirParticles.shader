Shader "Nordic/Environment/Bay Air"
{
    Properties { _Kind ("Leaf, firefly or mist", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Kind;
            struct app { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct data { float4 vertex:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            data vert(app v){data o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o;}
            half4 frag(data i):SV_Target
            {
                float2 p=i.uv*2-1;
                half4 c=i.color;
                if (_Kind<.5)
                {
                    float spine=.16*(1-p.x*p.x);
                    float width=.34*max(0,1-abs(p.x)*abs(p.x))*(1-.35*p.x);
                    c.a*=saturate((width-abs(p.y-spine))*15);
                    c.rgb*=.72+.28*smoothstep(-.05,.06,p.y-spine);
                }
                else if (_Kind<1.5)
                {
                    float r=dot(p,p);
                    c.a*=.24*exp(-3*r)*(1-smoothstep(.45,1,r))+.76*exp(-23*r);
                }
                else
                {
                    float cloud=sin(p.x*6.1+p.y*2.1+_Time.y*.17)*.2 + sin(p.x*11-p.y*4)*.08;
                    c.a*=pow(saturate(1-p.x*p.x-pow(p.y+cloud,2)),2)*(.67+cloud);
                }
                return c;
            }
            ENDCG
        }
    }
}
