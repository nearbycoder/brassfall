Shader "Brassfall/Plume" {
 Properties { _Tint ("Smoke", Color) = (1,1,1,1) _Flare("Light",Float)=0 }
 SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent"} Blend SrcAlpha OneMinusSrcAlpha
  ZWrite Off Cull Off ColorMask RGB
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _Wear;
   float4 _Tint;
   float _Flare;
   struct In {float4 vertex:POSITION;float2 uv:TEXCOORD0;};
   struct Out {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   Out vert(In v){Out o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
   half4 frag(Out i):SV_Target{
    float2 p=i.uv*2-1;
    float f=tex2D(_Wear,i.uv*.83+float2(_Time.y*.033,-_Time.y*.05)).r;
    float r=length(p);float a=saturate(1-r*r);
    if(_Flare>.5)a=pow(saturate(1-r),3.4);else a*=a*smoothstep(.14,.77,f);
    return half4(_Tint.rgb,a*_Tint.a);
   }
   ENDCG
  }
 }
}
