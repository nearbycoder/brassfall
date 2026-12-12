Shader "Brassfall/Weathered"
{
    Properties {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Glow ("Emission",Float) = 0
        _Finish ("World, equipment, armor or concrete",Float)=0
        _Panel ("Panel",Vector)=(0,0,0,0)
        _Breach ("Damage",Float)=0
        _Serial ("Number",Float)=1
    }
    SubShader { Tags { "RenderType"="Opaque" }
    Pass {
        Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        struct app { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; };
        struct data {
            float4 p:SV_POSITION; half4 col:COLOR;
            float3 world:TEXCOORD0; float3 local:TEXCOORD1;
            float3 n:TEXCOORD2; float2 uv:TEXCOORD3;
        };
        float4 _Tint, _Haze, _Filter, _Panel, _SunVector, _FlashPos, _Target;
        float _Glow, _Finish, _Breach, _Serial, _Flash, _Radius;
        float4x4 _ShadowFrame;
        sampler2D _Wear;
        data vert(app v) {
            data o;
            o.p=UnityObjectToClipPos(v.vertex);
            o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.local=v.vertex.xyz;
            o.n=UnityObjectToWorldNormal(v.normal);
            float3 a=abs(v.normal);
            o.uv=a.x>a.y && a.x>a.z?v.vertex.zy:(a.y>a.z?v.vertex.xz:v.vertex.xy);
            o.col=v.color*_Tint;
            return o;
        }
        float rect(float2 p,float2 center,float2 size){
            float2 d=abs(p-center)-size;return 1-smoothstep(-.005,.005,max(d.x,d.y));
        }
        float stencil(float2 p, float d) {
            if(any(abs(p-.5)>.5))return 0;
            float x=p.x, y=p.y;
            float col=d==1?step(.46,x)*step(x,.78):step(abs(x-.5),.46)*step(.19,abs(x-.5));
            float bar=step(abs(x-.5),.43)*step(.027,abs(x-.5));
            float top=(d!=1 && d!=4)?step(.84,y):0;
            float mid=(d!=0 && d!=1 && d!=7)?step(abs(y-.5),.075):0;
            float bottom=(d!=1 && d!=4 && d!=7)?step(y,.16):0;
            float side=d==1 || (x<.5?(y>.5?d!=2 && d!=3 && d!=7:d==0 || d==2 || d==6 || d==8):
                       (y>.5?d!=5 && d!=6:d!=2));
            float chamfer=step(abs(x-.5)+abs(y-.5)*1.6,1.16);
            return saturate(col*side+bar*(top+mid+bottom))*chamfer;
        }
        half4 frag(data i):SV_Target {
            float3 n=normalize(i.n);
            float3 eye=normalize(_WorldSpaceCameraPos.xyz-i.world);
            float3 l=_SunVector.xyz;
            float dist=distance(_WorldSpaceCameraPos.xyz,i.world);
            float2 uv=i.uv*(_Finish==1?2.2:(_Finish==2?.64:.136))+_Panel.xy*.33;
            float4 m=tex2D(_Wear,uv);
            float4 fine=tex2D(_Wear,uv*3.07+.29);
            float3 paint=i.col.rgb;
            float rough=m.r*.6+fine.g*.4;
            float wear=saturate((.3-m.r)*2.7+m.b*1.8+fine.b*.34);
            float ao=1;
            float3 heat=0;
            float3 rust=float3(.34,.179,.092);
            if(_Finish==2){
                float2 st=(i.local.xy+_Panel.xy)/5+.5;
                float4 weld=tex2D(_Wear,st+_Serial*.237);
                float2 edge=abs(i.local.xy)*2;
                ao=.59+.41*smoothstep(.0,.28,1-max(edge.x,edge.y));
                float2 tag=(st-float2(.065,.634))/float2(.150,.271);
                float digit=stencil(tag,floor(_Serial/10))+stencil(tag-float2(1,0),fmod(_Serial,10));
                float stripe=step(.067,st.y)*step(st.y,.137)*step(.04,st.x)*step(st.x,.96);
                float warn=step(.46,frac((st.x-st.y*.62)*14));
                float ink=rect(st,float2(.843,.835),float2(.097,.036));
                float bars=step(.32,frac(132*st.x))*step(.28,frac(85*st.x));
                float unchipped=smoothstep(.18,.38,m.r+fine.g*.21-wear*.38);
                paint*=.7+_Panel.z*.28;
                paint=lerp(paint,float3(.88,.824,.68),saturate(digit+ink*bars)*unchipped);
                paint=lerp(paint,lerp(float3(.09,.085,.079),float3(.89,.38,.069),warn),stripe*unchipped);
                float2 cuts=abs(st-.5);
                float border=max(cuts.x,cuts.y);
                paint=lerp(paint,float3(.76,.31,.052),rect(float2(border,0),float2(.489,0),float2(.004,.5))*unchipped);
                float split=smoothstep(.0,.18,_Breach*.98+.06-weld.r*.81);
                float crack=1-smoothstep(.022,.13,weld.a);
                float crackHeat=1-smoothstep(.005,.06,weld.a);
                heat+=float3(1,.255,.046)*(crack*.59+crackHeat*1.46+max(0,.49-weld.a)*.46)*split;
                ao*=1-.45*split*(1-smoothstep(.08,.39,weld.a));
                ao*=.70+.3*smoothstep(.0,.6,st.y);
                float2 delta=st-_Target.xy;
                float rho=length(delta);
                heat+=float3(1,.211,.04)*exp(-rho*19)*(.82+_Flash*.3);
                heat+=float3(1,.415,.12)*_Flash*exp(-length(st-_FlashPos.xy)*16);
            }
            float fres=pow(1-saturate(dot(eye,n)),3);
            float lit=saturate(dot(n,l));
            float3 h=normalize(l+eye);
            float gloss=pow(saturate(dot(n,h)),18+rough*32);
            float3 light=float3(.53,.60,.665)+.16*n.y+lit*float3(.82,.745,.601);
            float nick=saturate((1-i.col.a)*(1.24+fine.r*.35-m.r*.7)+wear*.8);
            paint=lerp(paint,rust,saturate((.315-m.r)*2+fine.b*.2)*.75);
            paint=lerp(paint,float3(.6,.594,.558),nick*.78);
            float grain=(m.g-.5)*.12+(fine.r-.5)*.18;
            paint*=.65+m.r*.53+grain;
            float3 color=paint*light+(.22*gloss+fres*.052)*(.57+rough);
            if(_Finish==1){
                // Cool sky reflection and warm intermittent bounce on first-person metal.
                color+=float3(.118,.143,.162)*pow(saturate(n.y*.73+.27),3)*(.42+rough);
                color+=float3(1,.43,.13)*_Flash*.29*saturate(i.local.z+.20);
                color+=float3(.24,.231,.20)*nick*.38;
            }
            if(_Finish==3){
                float4 fissure=tex2D(_Wear,i.world.xz*.048);
                float wet=smoothstep(.48,.67,m.r*.5+fissure.r*.52);
                float shadow=0;
                float2 rel=mul(_ShadowFrame,float4(i.world,1)).xz;
                float edge=max(abs(rel.x),abs(rel.y))-_Radius;
                if(_Radius>.01){
                    shadow=(1-smoothstep(-.02,.58,edge))*.73;
                    shadow+=.21*exp(-max(0,edge)*.42);
                }
                float scar=(1-smoothstep(.003,.08,fissure.a))*smoothstep(.34,.62,fine.r);
                color=paint*(.42+.39*fissure.r+fine.g*.24);
                color*=1-scar*.81;
                color=lerp(color,color*.64+_Haze.rgb*(.057+.24*fres),wet);
                color*=1-saturate(shadow);
                color+=float3(1,.28,.033)*exp(-abs(edge)*3.6)*.5*step(.01,_Radius);
                color*=1-.39*smoothstep(15,26,length(i.world.xz));
            }
            color*=lerp(_Filter.rgb,1,.17);
            color*=ao;
            color=lerp(color,i.col.rgb*(1.09+.10*fine.r),saturate(_Glow));
            color+=heat;
            float fog=1-exp(-max(0,dist-12)*.017);
            color=lerp(color,_Haze.rgb,fog*.94);
            return half4(color,1);
        }
        ENDCG
    }}
}
