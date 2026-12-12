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
     // A luminous cutting edge and soft halo share one velocity-aligned ribbon.
     half t=q.x*.5+.5;
     half d=abs(q.y)/(t*.55+.45);
     half spine=saturate(1-d*4);
     half corona=saturate(1-d);
     half3 head=lerp(color*.35,color+half3(.07,.22,.23),t*t);
     return half4((head*spine*1.45+color*corona*corona*.39)*opacity*sqrt(t)*saturate((1-t)*17),0);
    }
    return half4(color*opacity,opacity);
   }
   ENDCG
  }
 }
}
