Shader "Brassfall/Stock labels"
{
    Properties {
        _MainTex ("Stock", 2D) = "white" {}
    }
    SubShader {
        Tags { "Queue"="Transparent-40" "RenderType"="Transparent" }
        Cull Back ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct app { float4 p:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct data { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 ink:COLOR; };
            sampler2D _MainTex;
            data vert(app v) {
                data o;
                o.pos=UnityObjectToClipPos(v.p);
                o.uv=v.uv;
                o.ink=v.color;
                return o;
            }
            float4 frag(data i):SV_Target {
                float a=tex2D(_MainTex,i.uv).a;
                return float4(i.ink.rgb,i.ink.a*a);
            }
            ENDCG
        }
    }
}
