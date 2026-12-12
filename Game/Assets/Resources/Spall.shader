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
   sampler2D _Wear;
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
     return half4((head*spine*1.94+color*corona*corona*.57)*opacity*sqrt(t)*saturate((1-t)*17),0);
    }
    if(shape<1.5){
     half edge=max(abs(q.x+.24*q.y),abs(q.y-.21*q.x)+.17*q.x);
     half cut=max(edge,dot(q,float2(.61,-.94)));
     opacity*=saturate((.89-cut)*16);
     color*=lerp(.55,1.3,step(q.y,q.x*.43+.16));
     color+=half3(.43,.32,.17)*step(.71,cut);
    }
    else if(shape<2.5){
     half r2=dot(q,q);
     half core=saturate(1-r2*13);
     half3 halo=color*saturate(1-r2)/(1+11*r2);
     return half4(opacity*(core*(color+.38)+halo),0);
    }
    else if(shape<3.5){
     float grit=tex2D(_Wear,q*.41+.5).r;
     float swirl=tex2D(_Wear,q*.21+grit*.09).g;
     float r=saturate(1-dot(q,q));
     opacity*=r*r*smoothstep(.19,.74,grit*.62+swirl*.59);
     color*=.61+swirl*.75;
    }
    else if(shape<4.5){
     half ring=abs(length(q)-.83);
     half gap=saturate(9*abs(q.x*q.y)-.21);
     half power=saturate(1-ring*42)+.31*saturate(1-ring*11);
     return half4(color*opacity*gap*power,0);
    }
    return half4(color*opacity,opacity);
   }
   ENDCG
  }
 }
}
