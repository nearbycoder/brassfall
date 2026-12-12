Shader "Brassfall/Sky"
{
    SubShader { Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
    Cull Off ZWrite Off
    Pass {
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        float4 _Zenith, _Haze, _Cloud;
        struct V {float4 p:SV_POSITION; float3 dir:TEXCOORD0;};
        V vert(float4 v:POSITION){ V o;o.p=UnityObjectToClipPos(v);o.dir=v.xyz;return o; }
        float rand2(float2 p){
            float3 p3=frac(float3(p.xyx)*.1031);
            p3+=dot(p3,p3.yzx+33.33);
            return frac((p3.x+p3.y)*p3.z);
        }
        float noise(float2 p){
            float2 a=floor(p),b=frac(p); b=b*b*(3-2*b);
            return lerp(lerp(rand2(a),rand2(a+float2(1,0)),b.x),lerp(rand2(a+float2(0,1)),rand2(a+1),b.x),b.y);
        }
        half4 frag(V i):SV_Target{
            float3 d=normalize(i.dir);
            float3 sky=lerp(_Haze.rgb,_Zenith.rgb,pow(saturate(d.y*1.35),.68));
            float2 uv=d.xz/max(.03,d.y+.09)*2.5+_Time.x*.067;
            float f=noise(uv)*.54+noise(uv*2.43)*.27+noise(uv*5.14)*.13+noise(uv*10)*.06;
            float3 cloud=lerp(_Haze.rgb*.94,_Cloud.rgb,smoothstep(.44,.68,f));
            sky=lerp(sky,cloud,smoothstep(.46,.57,f)*smoothstep(.01,.19,d.y)*.95);
            float a=saturate(dot(d,normalize(float3(-.68,.48,.84))));
            sky+=float3(1,.82,.58)*(.36*pow(a,18)+.55*pow(a,160)+step(.9985,a));
            return half4(sky,1);
        }
        ENDCG
    }}
}
