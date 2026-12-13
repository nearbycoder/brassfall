#if BRASS_CAPTURE
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using TouchPhase=UnityEngine.InputSystem.TouchPhase;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static Brassfall.RangeRun;

namespace Brassfall
{
    public partial class Session
    {
        const float FrameStep=1f/Hz;
        static readonly int[] priorities={0,1,3,5,4,2,6,7};
        int visits;
        void FitStock()
        {
            Check(Serving,"attempt to buy away from exchange");
            visits++;
            int before=G.Ranks+G.Fitted;
            while(G.FirstPerk>=0)TakePerk(0);
            if(scenario!="opening" && G.Mode!=1 && visits==4)SetSpecialty(1);
            SelectTab(0);
            while(G.Chips>0){
                int col=G.Fitted%3;
                if(offer[col]<0)col=Array.FindIndex(offer,m=>m>=0);
                Check(col>=0,"stock exhausted with "+G.Chips+" chips");
                int prior=G.Chips;
                FitDesign(offer[col]);
                Check(G.Chips<prior,"purchase failed");
            }
            SelectTab(1);
            foreach(int part in priorities)while(InstallPart(part)){}
            Check(G.Ranks+G.Fitted>=before,"lost ranks");
            Show(Page.Play);DrawView(0);
            Check(!G.AtVendor && !InstallPart(G.NextRank),"vendor still open");
        }
        void MoveTo(V destination)
        {
            V delta=destination-feet;
            V local=Q.Euler(0,-yaw,0)*delta;
            Vector2 input=Vector2.ClampMagnitude(new Vector2(local.x,local.z)*2.2f,1);
            if(mobile){
                Vector2 center=MovePad;
                Finger(9,TouchPhase.Began,center,Vector2.zero);
                Finger(9,TouchPhase.Moved,center+new Vector2(input.x,-input.y)*95,Vector2.zero);
                input=new Vector2(stick.x,-stick.y);
                Finger(9,TouchPhase.Ended,center,Vector2.zero);
            }
            Walk(input,delta.sqrMagnitude>1,false,false,FrameStep);
        }
        Point AimPoint(V worldPoint)
        {
            if(mobile){
                float y=yaw,p=pitch;
                LookAt(worldPoint);
                Vector2 delta=new Vector2(Mathf.DeltaAngle(y,yaw),(p-pitch)*(invert?-1:1));
                pitch=p;yaw=y;
                swipe=Vector2.zero;
                Finger(11,TouchPhase.Began,FirePad,Vector2.zero);
                Finger(11,TouchPhase.Moved,FirePad,new Vector2(delta.x,-delta.y)/(.148f*sensitivity));
                Turn(swipe,false);
                Finger(11,TouchPhase.Ended,FirePad,Vector2.zero);
                pendingFire=false;
            }else LookAt(worldPoint);
            lens.transform.rotation=Q.Euler(pitch,yaw,0);
            pointer=screenCenter;
            return Sight(pointer);
        }
        void VerifyRoute()
        {
            V position=feet,oldVelocity=velocity;
            float rotation=yaw,elevation=pitch;
            float outer=BodyRadius+2.8f;
            float longest=0;
            int routes=0;
            for(int i=0;i<16;i++){
                V from=OnFloor(padCenter)+Q.Euler(0,i*22.5f,0)*V.back*(outer*1.4f);
                feet=from;Constrain();
                V start=feet;velocity=V.zero;
                if(InRange)continue;
                LocateVendor();int steps=0;
                while(!AtMachine && steps<900){
                    if(steps%6==0)FindPath();
                    MoveTo(waypoint);
                    steps++;
                }
                Check(AtMachine,"unreachable counter from "+start+" to "+waypoint+" at "+feet);
                longest=Mathf.Max(longest,steps/30f);
                routes++;
            }
            Debug.Log("ROUTES VERIFIED "+routes+" at cube "+G.Growth+" longest "+longest+"s");
            feet=position;velocity=oldVelocity;guideUntil=0;pitch=elevation;yaw=rotation;lift=pace=landing=runBlend=0;
        }
        void SaveMoment()
        {
            if(Flag("SCENES")!="1")return;
            File.WriteAllBytes(Path.Combine(folder,"start"+G.Growth.ToString("000")+".dat"),record.Save());
        }
        IEnumerator RunYard()
        {
            Show(Page.Starter);StartWith(2);DrawView(0);
            Check(!InRange && G.MaxGun==2 && !InstallPart(0),"invalid spawn");
            int lastVisit=0,firstVisit=0,breaks=0,peels=0,projected=0,misses=0;
            int walking=0,blocked=0,firstFive=0;
            int[] fired=new int[6];
            // A committed burst or charged release can finish during a walk.
            // Count actual simulation events throughout the run, including travel.
            int releasedSheds=0;
            bool walkingNow=false;
            G.OnCue+=(cue,at,value)=>{
                if(cue==Cue.Shed){
                    peels++;
                    if(walkingNow)releasedSheds++;
                    Check(peels==(G.Growth-1)*2+G.Skin,"missed a skin at "+G.Growth);
                }else if(cue==Cue.Clear){
                    breaks++;
                    Check(G.Bulls>=G.Required && breaks==G.Growth && peels==breaks*2,"early growth");
                    if(breaks==5)firstFive=G.Ticks;
                    if(breaks%17==0)Debug.Log("SHIFT "+G.Zone+" / "+breaks+" broken at "+G.Ticks+" ticks");
                }
            };
            int quarters=0;
            V route=ConsolePoint+new V(.62f,0,-1.09f);
            SaveMoment();
            while(G.State!=Phase.Complete){
                Check(G.Ticks<360000,"bot timeout at "+G.Growth+" / "+G.Ticks);
                bool active=G.State==Phase.Active;
                if(active && !Guiding && (G.Growth<6 || G.GrowthTicks==1)){
                    int goal=G.Growth<=5?G.MaxGun:(G.Growth/4)%6;
                    if(goal!=G.Gun)SwitchGun(goal);
                }
                bool want=active && (Guiding || (G.Stock+G.Chips+G.PendingPerks>0 &&
                    (G.Ticks-lastVisit>=(visits==0?7:22)*Hz || G.Growth==GrowthCount)));
                walkingNow=want;
                if(want){
                    if(!Guiding)Show(Page.Workshop);
                    if(!Serving){
                        Check(page==Page.Play && !G.AtVendor && !InstallPart(G.NextRank),"remote purchase");
                        MoveTo(route);walking++;
                        TryArrival();
                    }
                    if(Serving){
                        lastVisit=G.Ticks;blocked=0;
                        if(firstVisit==0){firstVisit=G.Ticks;yield return Shot("walked");}
                        if(visits==3)yield return Shot("merchant");
                        if(G.PendingPerks>0 && G.Zone==1)yield return Shot("choice");
                        FitStock();
                        continue;
                    }
                    Check(++blocked<180,"cannot reach counter from "+feet+" to "+route);
                    DrawView(0);
                    var release=Sight(screenCenter);
                    int count=G.Shots;
                    record.Tick(release.X,release.Y,false,true);
                    if(G.Shots>count)fired[G.Gun]++;
                }else if(active){
                    float back=Mathf.Min(22,5.65f+edge*.43f);
                    V post=new V(.53f+Mathf.Sin(G.Ticks*.009f)*.84f,0,PadZ-back);
                    MoveTo(post);
                    bool pickup=G.HasCache && G.Ticks%93==1;
                    Point p=AimPoint(pickup?cache.position:mark.position);
                    projected++;
                    if(p.X==999)misses++;
                    int prior=G.Shots,group=G.Level,orders=G.OrderMask;
                    int gun=G.Gun;
                    record.Tick(p.X,p.Y,true,true);
                    if(G.Shots>prior)fired[gun]++;
                    if(G.Level==group)CheckOrders(orders);
                    Check(G.State!=Phase.Interlock && G.State!=Phase.Clear && G.State!=Phase.Draft,"old interruption");
                }else{
                    V before=feet;
                    record.Tick(0,0,false,true);
                    if(G.State==Phase.Active)Check(V.Distance(before,feet)<.01f,"spawn reset");
                }
                DrawView(FrameStep);
                if(G.State==Phase.Active && G.GrowthTicks==0)SaveMoment();
                if(scenario=="walk" && G.Growth>=6)break;
                if(G.State==Phase.Active && G.Growth>quarters && (G.Growth%17==0 || G.Growth%17==6 || G.Growth<=5) &&
                    G.GrowthTicks>20 && kick>.5f && G.Reload==0){
                    quarters=G.Growth;
                    yield return Shot("cube"+G.Growth.ToString("000"));
                }
                if(G.Ticks%180==0)yield return null;
            }
            byte[] bytes=record.Save();
            var replay=Record.Read(bytes);
            Check(replay!=null && replay.Game.Ticks==G.Ticks && replay.Game.Hp==G.Hp && replay.Game.Cash==G.Cash &&
                replay.Game.Fitted==G.Fitted && G.Ranks==replay.Game.Ranks && G.Stamps==replay.Game.Stamps,"yard save did not replay");
            File.WriteAllBytes(Path.Combine(folder,"completed.dat"),bytes);
            Debug.Log("WALK VERIFIED first visit "+firstVisit/30f+"s, five cubes "+firstFive/30f+
                "s, visits "+visits+", travel ticks "+walking+", projected "+projected+" rays, misses "+misses+
                ", shots per item "+string.Join("/",fired)+", ranks "+G.Ranks+", mods "+G.Fitted+", breaks "+breaks+
                ", sheds "+peels+" ("+releasedSheds+" on approach), minutes "+G.Ticks/1800f);
            Check(firstVisit>7*Hz && firstVisit<25*Hz && firstFive<150*Hz && misses<projected/30+1,"input pacing");
            if(scenario=="run"){
                Check(G.State==Phase.Complete && breaks==102 && peels==204 && G.Ranks==144 && G.Fitted==216 &&
                    Array.TrueForAll(fired,i=>i>0),"incomplete run");
                Show(Page.Play);yield return Shot("complete");
            }
            Debug.Log((mobile?"DIRECT":"PROOF")+" COMPLETE "+G.Growth+" / "+G.Ticks);
            Application.Quit();
        }
        IEnumerator MapTest()
        {
            Show(Page.Starter);StartWith(0);
            string dir=Flag("INPUT");
            foreach(int n in new[]{1,12,24,36,51,69,82,91,101,102}){
                SetRecord(Record.Read(File.ReadAllBytes(Path.Combine(dir,"start"+n.ToString("000")+".dat"))));
                Show(Page.Play);DrawView(0);
                VerifyRoute();
                if(n==1 || n==102){
                    feet=OnFloor(padCenter)+V.forward*(BodyRadius+3);
                    DrawView(0);LocateVendor();DrawView(0);
                    yield return Shot("guide"+n);
                    guideUntil=0;
                }
            }
            Application.Quit();
        }
        IEnumerator ImpactTrial()
        {
            Show(Page.Starter);StartWith(0);DrawView(0);
            bool original=motion;
            Point a=AimPoint(At(G.Mark,0));
            Check(a.Near(G.Mark.X,G.Mark.Y,1),"reticle");
            motion=false;
            record.Tick(a.X,a.Y,true,true);DrawView(FrameStep);
            Check(tilt.sqrMagnitude==0 && offset.sqrMagnitude==0,"reduced motion hit");
            motion=original;
            for(int j=0;j<46;j++){record.Tick(999,999,false,false);DrawView(FrameStep);}
            record.Tick(999,999,true,true);DrawView(FrameStep);
            Check(G.Hits==1 && tilt.sqrMagnitude==0 && offset.sqrMagnitude==0,"miss applied force");
            for(int j=0;j<16;j++){record.Tick(999,999,false,false);DrawView(FrameStep);}
            Check(G.State==Phase.Active,"unexpected break");
            float maxOffset=0,maxTwist=0;
            int skin=0;
            yield return Shot("before");
            for(int j=0;j<1800 && G.Growth<=2;j++){
                var p=AimPoint(mark.position);
                if(G.State==Phase.Active)Check(p.Near(G.Mark.X,G.Mark.Y,2),"detached reticle tick "+G.Ticks);
                record.Tick(p.X,p.Y,j==0 || j>32,true);
                DrawView(FrameStep);
                if(j==2)yield return Shot("apex");
                if(j==30){
                    Check(offset.magnitude<.002f && tilt.magnitude<.08f,"unsettled suspension");
                    yield return Shot("settled");
                }
                maxOffset=Math.Max(maxOffset,offset.magnitude);maxTwist=Math.Max(maxTwist,tilt.magnitude);
                if(G.Skin!=skin && G.State==Phase.Active){
                    skin=G.Skin;
                    yield return Shot("skin"+G.Growth+"-"+skin);
                }
                if(G.State==Phase.Shatter && G.Rest==11)yield return Shot("burst"+G.Growth);
                if(G.State==Phase.Active && G.Growth==2 && G.GrowthTicks>=20){yield return Shot("next");break;}
                if(j%90==0)yield return null;
            }
            Check(G.Growth==2 && (!motion || maxOffset>.028f && maxTwist>1) &&
                (motion || maxOffset==0 && maxTwist==0),"hit response");
            Debug.Log("IMPACT VERIFIED motion="+motion+" peak "+maxOffset+" m, "+maxTwist+" degrees");
            Application.Quit();
        }
    }
}
#endif
