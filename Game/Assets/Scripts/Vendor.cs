using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static Brassfall.RangeRun;

namespace Brassfall
{
    public partial class Session
    {
        static readonly V ConsolePoint=new V(ConsoleX,0,ConsoleZ);
        static readonly V Cabinet=new V(MachineX,0,MachineZ);
        static readonly Bounds cabinetHull=new Bounds(Cabinet+V.up*1.47f,new V(1.80f,2.94f,1.50f));
        static bool NearMachine(V p)=>Mathf.Abs(p.x-MachineX)<1.68f && Mathf.Abs(p.z-MachineZ)<1.53f;
        static float MachineDepth(Ray ray)
        {
            Q inverse=Q.Euler(0,19,0);
            var local=new Ray(Cabinet+inverse*(ray.origin-Cabinet),inverse*ray.direction);
            return cabinetHull.IntersectRay(local,out float depth)?depth:float.PositiveInfinity;
        }
        bool InRange=>CanReach(feet.x,feet.z);
        bool AtMachine=>InRange && G.State==Phase.Active;
        bool Serving=>page==Page.Workshop && AtMachine && G.AtVendor;
        float MachineDistance=>new Vector2(feet.x-ConsoleX,feet.z-ConsoleZ).magnitude;
        int guideUntil;
        bool Guiding=>G.Ticks<guideUntil;
        float chipUntil;
        bool TryArrival()
        {
            if(!Guiding || !AtMachine)return false;
            Show(Page.Workshop);
            return Serving;
        }
        Transform cabinet,beacon,beaconGlow,pathLights;
        Renderer signLamp;
        readonly TextMesh[] product=new TextMesh[3],price=new TextMesh[3];
        readonly Renderer[] windowLights=new Renderer[3];
        int stockVersion=-1,stockCash=-1;
        bool lastNearby;
        Material labelPaint;
        TextMesh Letter(string text,Font font,Color color,V pos,float scale,TextAnchor origin)
        {
            var t=Art.Group("Enamel lettering",cabinet);
            t.localPosition=pos;
            var label=t.gameObject.AddComponent<TextMesh>();
            label.anchor=origin;label.alignment=origin==TextAnchor.MiddleCenter?TextAlignment.Center:TextAlignment.Left;
            label.font=font;label.fontSize=64;label.characterSize=scale/6.4f;
            label.color=color;label.text=text;
            var r=t.GetComponent<Renderer>();
            if(!labelPaint)labelPaint=new Material(Resources.Load<Shader>("Sign"));
            labelPaint.mainTexture=font.material.mainTexture;
            r.sharedMaterial=labelPaint;
            return label;
        }
        void BuildVendor()
        {
            BuildRoute();
            cabinet=Art.Group("The exchange");
            cabinet.position=Cabinet;cabinet.rotation=Q.Euler(0,-19,0);
            Art.Model("vendor",cabinet).GetComponent<Renderer>().sharedMaterial=Art.Paint("ffffff",false,5);
            var letters=Letter("UPGRADES",bold,Brass,new V(0,2.72f,-.502f),.353f,TextAnchor.MiddleCenter);
            ScaleLabel(letters,1.48f);
            for(int i=0;i<3;i++){
                float y=2.011f-i*.39f;
                Letter("0"+(i+1),bold,Paper,new V(-.477f,y+.006f,-.667f),.178f,TextAnchor.MiddleCenter);
                product[i]=Letter("",bold,Paper,new V(-.29f,y+.064f,-.636f),.113f,TextAnchor.MiddleLeft);
                price[i]=Letter("",bold,SignalGreen,new V(-.29f,y-.063f,-.636f),.089f,TextAnchor.MiddleLeft);
                windowLights[i]=Art.Block(cabinet,new V(.523f,y+.024f,-.695f),new V(.062f,.065f,.016f),"81f9d3",true).GetComponent<Renderer>();
            }
            var lights=new Geometry();
            for(int s=-1;s<=1;s+=2)
            {
                lights.Box(new V(.791f*s,1.641f,-.591f),new V(.024f,.977f,.021f),"ffb549");
                lights.Box(new V(.776f*s,2.712f,-.501f),new V(.036f,.219f,.019f),"ffb549");
            }
            lights.Box(new V(-.18f,.876f,-.704f),new V(.698f,.012f,.018f),"91eed8");
            Art.Show(lights.Build("Warm cathodes"),cabinet,Art.Paint("ffffff",true));
            beacon=Art.Group("Available stock",cabinet);
            beacon.localPosition=new V(.672f,3.138f,-.2f);
            var glass=new Geometry();glass.Stack(new V(0,-.083f,0),.088f,.185f,"ffffff");
            signLamp=Art.Show(glass.Build("Signal lens"),beacon,Art.Paint("ff8d36",true)).GetComponent<Renderer>();
            beaconGlow=Art.Sprite(beacon,Art.Haze("55ffb4",.69f,true));
            var baseShadow=Art.Sprite(cabinet,Art.Haze("080803",.94f));
            baseShadow.localRotation=Q.Euler(90,0,0);baseShadow.localScale=new V(3.64f,2.77f,1);
            baseShadow.localPosition=V.up*.042f;
            var landing=new Geometry();
            for(int i=0;i<64;i++){
                var d=Q.Euler(0,360*i/64f,0)*V.forward;
                if(d.z>.335f || i%8==7)continue;
                landing.Box(ConsolePoint+d*ServiceRadius+V.up*.041f,new V(.157f,.012f,i%4==0?.131f:.054f),
                    "90ffd9",360*i/64f);
            }
            var station=Art.Group("Machine apron");
            Art.Show(landing.Build("Counter radius"),station,Art.Paint("ffffff",true));
            // Inlaid chevrons lead from the firing pad to the counter.
            var track=new Geometry();
            V step=new V(.32f,0,PadZ-5.45f)-ConsolePoint;
            float yawTo=Mathf.Atan2(step.x,step.z)*Mathf.Rad2Deg;
            for(int i=0;i<5;i++){
                V p=ConsolePoint+step.normalized*(2.47f+i*.48f)+V.up*.051f;
                for(int s=-1;s<=1;s+=2)
                    track.Box(p+Q.Euler(0,yawTo,0)*V.right*(.13f*s),new V(.316f,.013f,.061f),
                        i==0?"ffbd50":"fff4bd",yawTo-31*s);
            }
            pathLights=Art.Show(track.Build("Route"),station,Art.Paint("f4bc65",true));
            station.SetParent(cabinet,true);
        }
        static void ScaleLabel(TextMesh label,float width)
        {
            // Text is measured along the label's own axis, independent of yaw.
            var t=label.transform;
            t.localScale=V.one;
            float size=label.GetComponent<Renderer>().localBounds.size.x;
            if(size>width)t.localScale=new V(width/size,1,1);
        }
        void ShowWindow(int i,string name,string cost,bool ready)
        {
            product[i].text=name.ToUpperInvariant();
            price[i].text=cost;
            ScaleLabel(product[i],.721f);ScaleLabel(price[i],.721f);
            price[i].color=ready?SignalGreen:Brass;
            windowLights[i].sharedMaterial=Art.Paint(ready?"83ffd0":"ff9934",true);
        }
        void DrawVendor(bool title,float time)
        {
            FollowRoute(title);
            if(cabinet.gameObject.activeSelf==title)cabinet.gameObject.SetActive(!title);
            if(title)return;
            if(labelPaint.mainTexture!=bold.material.mainTexture)labelPaint.mainTexture=bold.material.mainTexture;
            int version=G.Growth*100000+G.Gun*10000+G.Mode*1000+G.Fitted;
            int priceKey=G.Ranks*10000+(G.NextRank+1)*100+G.Stock;
            if(stockVersion!=version || stockCash!=priceKey){
                stockVersion=version;stockCash=priceKey;
                int rank=G.NextRank,first=G.Suggest(0),second=G.Suggest(1,0,first);
                ShowWindow(0,rank>=0?Parts[rank]:"MAX RANK",rank>=0?"$"+Fmt(G.Cost(rank)):"COMPLETE",G.CanBuy(rank));
                for(int i=1;i<=2;i++){
                    int id=i==1?first:second;
                    ShowWindow(i,id<0?"SOLD OUT":Designs[id].Name,id<0?"COMPLETE":"1 CHIP",id>=0 && G.Chips>0);
                }
                bool ready=G.Stock>0 || G.Chips>0 || G.PendingPerks>0;
                signLamp.sharedMaterial=Art.Paint(ready?"72ffbd":"ff9037",true);
                beaconGlow.gameObject.SetActive(ready && flashes);
            }
            beaconGlow.rotation=lens.transform.rotation;
            beaconGlow.localScale=V.one*(motion?.81f+.17f*Mathf.Cos(time*6):.8f);
            pathLights.gameObject.SetActive(!InRange && !Guiding);
            if(InRange!=lastNearby){
                lastNearby=InRange;
                if(InRange && page==Page.Play){if(Guiding)notice=null;Sample("Link",.36f);}
            }
        }
        void LocateVendor()
        {
            FindPath();
            float meters=float.IsInfinity(distanceTo[0])?MachineDistance:distanceTo[0];
            guideUntil=G.Ticks+Mathf.CeilToInt(Hz*Mathf.Max(12,5+meters/4.5f));
            findCore=false;
            LookAt(nextCorner[0]==1?ConsolePoint+V.up*1.52f:waypoint+V.up*.66f);
            if(!showHints)Announce("WALK TO THE LIT COUNTER",SignalGreen);
        }
    }
}
