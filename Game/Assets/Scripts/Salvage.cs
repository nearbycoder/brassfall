using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static Brassfall.RangeRun;

namespace Brassfall
{
    public partial class Session
    {
        Transform salvage,canister,signalRing,glow;
        V launch,landingSpot;
        int dropTick=-1;
        const float PickupRadius=1.3f;
        static readonly Color SignalGreen=Art.Hex("8ff3ce");
        void BuildSalvage()
        {
            salvage=Art.Group("Salvage");
            var steel=new Geometry();var lights=new Geometry();var ring=new Geometry();
            const string paint="348576",emit="71ffcf";
            // A ribbed pressure can with a lifting hoop, brass clamps and an illuminated collar.
            steel.Stack(V.down*.33f,.275f,.66f,paint);
            for(int i=-1;i<=1;i+=2)
            {
                steel.Stack(V.up*(.307f*i-.045f),.32f,.09f,"282b28");
                steel.Box(V.up*(.34f*i),new V(.46f,.027f,.46f),"535550");
                lights.Stack(V.up*(.208f*i-.024f),.29f,.048f,emit);
                steel.Box(new V(.15f*i,.397f,0),new V(.045f,.12f,.06f),"dcc089");
            }
            steel.Box(V.up*.46f,new V(.34f,.05f,.06f),"dfc699");
            steel.Box(V.up*.364f,new V(.37f,.025f,.36f),"272823");
            for(int i=0;i<8;i++)
            {
                float a=45*i;
                V outwards=Q.Euler(0,a,0)*V.forward;
                steel.Box(outwards*.287f,new V(.048f,.68f,.055f),i%2==0?"c79146":"343832",a);
                lights.Box(outwards*.28f+V.up*.03f,new V(.143f,.128f,.028f),emit,a);
            }
            for(int i=0;i<36;i++)
            {
                float a=10*i;
                V d=Q.Euler(0,a,0)*V.forward;
                if(i%9!=8)ring.Box(d*.85f,new V(.135f,.012f,.042f),emit,a);
                if(i%9==4)ring.Box(d*.72f,new V(.14f,.012f,.088f),emit,a);
            }
            canister=Art.Show(steel.Build("Recovered alloy"),salvage,Art.Paint());
            Art.Show(lights.Build("Charge strips"),canister,Art.Paint("ffffff",true));
            signalRing=Art.Show(ring.Build("Retrieval zone"),salvage,Art.Paint("ffffff",true));
            var shadow=Art.Sprite(salvage,Art.Haze("050503",.95f));
            shadow.localRotation=Q.Euler(90,0,0);shadow.localPosition=V.up*.044f;shadow.localScale=V.one*1.5f;
            glow=Art.Sprite(canister,Art.Haze("36ffbd",.62f,true));
            salvage.gameObject.SetActive(false);
        }
        bool ClearLanding(V p)
        {
            // Allow the full lateral travel of the reactor before the pickup expires.
            float travel=G.Level==1?0:105*Mathf.Min(unit,.029f);
            return Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.z))<Wall-1
                && (Mathf.Abs(p.x)>BodyRadius+travel+.9f || Mathf.Abs(p.z)>BodyRadius+.9f)
                && !NearTower(p);
        }
        V ChooseLanding()
        {
            V origin=new V(feet.x,0,feet.z);
            V toward=new V(anchor.x-origin.x,0,anchor.z-origin.z).normalized;
            int sign=(G.Level+G.Layer)%2==0?1:-1;
            // Prefer a short diagonal run in view, swapping shoulders on each plate.
            float angle=38*sign;
            for(int i=0;i<36;i++)
            {
                float offset=(i+1)/2*10*(i%2==1?-1:1);
                V dir=Q.Euler(0,angle+offset,0)*toward;
                V p=origin+dir*6.4f;
                if(!ClearLanding(p))continue;
                bool clear=true;
                for(int j=1;j<=6;j++){
                    V t=origin+dir*j;
                    if(NearTower(t) || Mathf.Max(Mathf.Abs(t.x-anchor.x),Mathf.Abs(t.z))<BodyRadius){clear=false;break;}
                }
                if(clear)return p;
            }
            // A player backed against a tower may have to round it first.
            for(int i=0;i<36;i++){
                V p=origin+Q.Euler(0,i*10,0)*toward*6.4f;
                if(ClearLanding(p))return p;
            }
            return V.back*(BodyRadius+4);
        }
        void DrawSalvage(bool title)
        {
            bool visible=!title && G.SalvageTicks>0 && G.State==Phase.Active;
            if(salvage.gameObject.activeSelf!=visible)salvage.gameObject.SetActive(visible);
            if(!visible)return;
            int age=SalvageLife-G.SalvageTicks;
            if(dropTick!=G.Ticks-age)
            {
                dropTick=G.Ticks-age;
                landingSpot=ChooseLanding();
                salvage.position=landingSpot;
                launch=At(G.Mark,nearSide);
                if(age==0)Sample("Equip",.42f);
            }
            float u=Mathf.Clamp01(age/(float)FlightTicks),t=age/(float)Hz;
            float pulse=motion?Mathf.Sin(t*6):0;
            V end=landingSpot+V.up*(.50f+pulse*.05f);
            canister.position=motion?V.Lerp(launch,end,u)+V.up*(7*u*(1-u)):end;
            canister.rotation=motion?Q.Euler(360*u,76*t,0):Q.identity;
            signalRing.localPosition=V.up*.059f;
            signalRing.localScale=V.one*(1+.065f*pulse);
            glow.rotation=lens.transform.rotation;
            glow.localScale=V.one*(1.6f+.18f*pulse);
        }
        // Unity validates proximity. Replays check the layer, time window and single claim.
        bool RecoverAtFeet()
        {
            if(!G.Landed || dropTick!=G.Ticks-(SalvageLife-G.SalvageTicks))return false;
            V delta=feet-landingSpot;
            if(delta.x*delta.x+delta.z*delta.z>PickupRadius*PickupRadius)return false;
            if(!record.Command(Record.Collect))return false;
            salvage.gameObject.SetActive(false);
            SaveRun();
            return true;
        }
        void SalvageHud()
        {
            if(!salvage.gameObject.activeSelf || !Live || G.SalvageTicks==0)return;
            V vector=landingSpot-feet;vector.y=0;
            float meters=vector.magnitude;
            V dot=Ui(landingSpot+V.up*1.04f);
            float pad=mobile?inset+214:inset+93;
            bool off=dot.z<=0 || dot.x<pad || dot.x>w-pad || dot.y<137 || dot.y>485;
            if(off)
            {
                // A bearing relative to the player's heading still works when looking straight up.
                V d=Q.Euler(0,-yaw,0)*vector;
                float angle=Mathf.Atan2(d.x,d.z);
                float dx=Mathf.Min(mid-pad,335);
                dot=new V(mid+Mathf.Sin(angle)*dx,323-Mathf.Cos(angle)*155);
                if(d.z<0 && Mathf.Abs(d.x)<2)dot.x+=dx*.59f;
                var frame=GUI.matrix;
                Pivot(angle*Mathf.Rad2Deg-90,new Vector2(dot.x,dot.y));
                Shadow(dot.x,dot.y-20,">",32,SignalGreen);
                GUI.matrix=frame;
                dot.y-=61;
            }
            else dot.y-=44;
            if(Mathf.Abs(dot.x-mid)<102 && Mathf.Abs(dot.y-340)<50)dot.y=253;
            float x=dot.x-79,y=dot.y;
            Color tint=G.SalvageTicks<3*Hz?Brass:SignalGreen;
            Print(ribbon,x,y,162,43,Shade);
            Box(x+5,y+6,2,28,tint);
            Txt(x+14,y+1,109,32,"SALVAGE  "+Mathf.CeilToInt(meters)+"m",17,tint);
            Right(x+148,y+1,45,32,Mathf.CeilToInt(G.SalvageTicks/(float)Hz)+"s",16,Paper);
            Bar(x+14,y+33,134,3,G.SalvageTicks/(float)SalvageLife,tint);
            if(showHints && !off && G.Recovered==0)Shadow(dot.x,y-27,"RUN TO COLLECT   +$"+Fmt(G.SalvageValue),17,Paper);
        }
    }
}
