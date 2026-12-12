Shader "Brassfall/Spall" {
 SubShader {
  Tags {"Queue"="Transparent+5" "RenderType"="Transparent"}
  ZWrite Off Cull Off Blend One OneMinusSrcAlpha ColorMask RGB
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct Input {float4 pos:POSITION; half4 tint:COLOR; float3 uv:TEXCOORD0;};
   struct Pixel {float4 pos:SV_POSITION; half4 tint:COLOR; float3 uv:TEXCOORD0;};
   Pixel vert(Input v){
    Pixel o;
    o.pos=UnityObjectToClipPos(v.pos);
    o.tint=v.tint;o.uv=v.uv;
    return o;
   }
   half4 frag(Pixel i):SV_Target{
    float2 q=i.uv.xy;
    half opacity=i.tint.a;
    half3 color=i.tint.rgb;
    float shape=i.uv.z;
    if(shape<.5){
     opacity*=saturate((1-abs(q.y))*2);
     return half4(color*opacity,0);
    }
    return half4(color*opacity,opacity);
   }
   ENDCG
  }
 }
}
