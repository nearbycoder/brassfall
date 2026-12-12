Shader "Brassfall/Fallout" {
 SubShader { Tags {"Queue"="Transparent+8" "RenderType"="Transparent"}
 Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off ColorMask RGB
 Pass {
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  float4 _Drift, _Dust;
  float _Density;
  struct In {float4 vertex:POSITION;float2 uv:TEXCOORD0;};
  struct Out {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float opacity:TEXCOORD1;};
  Out vert(In v){
    Out o;
    float3 rnd=v.vertex.xyz;
    float z=1+12*rnd.z;
    float t=_Time.y*(1.35-rnd.z*.54);
    float2 flow=float2(_Drift.x*t+.023*sin(t*1.1+rnd.y*15),_Drift.y*t);
    float2 p=frac(rnd.xy+flow)*2.24-1.12;
    float2 tip=2*v.uv-1;
    float2 offset=tip*_Drift.zw;
    offset.x+=tip.y*_Drift.w*clamp(_Drift.x/(_Drift.y+.001),-.35,.35);
    float4 center=mul(UNITY_MATRIX_P,float4(0,0,-z,1));
    center.xy+=p*center.w+offset*float2(_ScreenParams.y/_ScreenParams.x,1)*1.2;
    o.pos=center;o.uv=tip;
    o.opacity=_Dust.w*step(frac(rnd.y*133),_Density)*(.5+.35*sin(t+rnd.x*21));
    return o;
  }
  half4 frag(Out i):SV_Target {return half4(_Dust.xyz,i.opacity*saturate(1-dot(i.uv,i.uv)));}
  ENDCG
 }
 }}
