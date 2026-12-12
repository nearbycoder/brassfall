Shader "Brassfall/Enamel"
{
    Properties { _Tint ("Tint", Color) = (1,1,1,1) _Glow ("Glow",Float) = 0 }
    SubShader { Tags { "RenderType"="Opaque" }
    Pass {
        Cull Off
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        struct app { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; };
        struct data { float4 p:SV_POSITION; half3 col:COLOR; float3 world:TEXCOORD0; };
        float4 _Tint, _Haze, _Filter;
        float _Glow;
        data vert(app v) {
            data o;
            o.p=UnityObjectToClipPos(v.vertex);
            o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
            float3 n=UnityObjectToWorldNormal(v.normal);
            float3 eye=normalize(_WorldSpaceCameraPos.xyz-o.world);
            float3 light=normalize(float3(-.65,.82,-.42));
            float3 base=v.color.rgb*_Tint.rgb;
            float3 fill=float3(.56,.65,.79)+n.y*.16;
            float sun=saturate(dot(n,light));
            float rim=pow(1-saturate(dot(eye,n)),4);
            float spec=pow(saturate(dot(n,normalize(eye+light))),32);
            float3 lit=base*(fill+sun*float3(.63,.53,.35))+.18*spec+rim*.08;
            lit*=lerp(_Filter.rgb,float3(1,1,1),.26);
            o.col=lerp(lit,base+base*.16,saturate(_Glow));
            return o;
        }
        half4 frag(data i):SV_Target {
            float dist=distance(_WorldSpaceCameraPos.xyz,i.world);
            float fog=1-exp(-max(0,dist-14)*.014);
            float3 color=lerp(i.col,_Haze.rgb,saturate(fog));
            return half4(color,1);
        }
        ENDCG
    }}
}
