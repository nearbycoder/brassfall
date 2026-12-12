Shader "Brassfall/Sky"
{
    SubShader { Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
    Cull Off ZWrite Off
    Pass {
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        float4 _Zenith, _Haze, _Cloud,_SunVector;
        sampler2D _Wear;
        struct V {float4 p:SV_POSITION; float3 dir:TEXCOORD0;};
        V vert(float4 v:POSITION){ V o;o.p=UnityObjectToClipPos(v);o.dir=v.xyz;return o; }
        half4 frag(V i):SV_Target {
            float3 d=normalize(i.dir);
            float2 uv=d.xz/(max(0,d.y)+.131)*.137;
            uv.x+=_Time.y*.0021;
            float n=tex2D(_Wear,uv).r*.68+tex2D(_Wear,uv*1.84+_Time.y*.00042).r*.32;
            float scatter=saturate(dot(d,_SunVector.xyz));
            float3 storm=lerp(_Zenith.rgb,_Cloud.rgb,smoothstep(.11,.92,n));
            float3 sky=lerp(_Haze.rgb,storm,smoothstep(.015,.67,d.y));
            float veil=lerp(.24,.84,smoothstep(.19,.6,n));
            sky+=float3(1,.746,.515)*veil*(.27*pow(scatter,7)+.38*pow(scatter,55)+.67*pow(scatter,230));
            sky+=float3(1,.87,.64)*smoothstep(.99919,.9995,scatter)*veil;
            return half4(sky,1);
        }
        ENDCG
    }}
}
