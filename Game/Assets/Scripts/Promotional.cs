#if BRASS_CAPTURE
using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static Brassfall.RangeRun;

namespace Brassfall
{
    public partial class Session
    {
        // Export only in the local test player. Each cut starts from the recorded
        // playthrough. The gallery and the reel use the same camera and simulation.
        readonly StringBuilder soundtrack=new StringBuilder();
        int frameNumber;
        IEnumerator Exposure(string stem,int index)
        {
            yield return new WaitForEndOfFrame();
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder,stem+index.ToString("0000")+".jpg"),image.EncodeToJPG(94));
            Destroy(image);
        }
        IEnumerator Covers()
        {
            Show(Page.Title);
            clean=true;hands.enabled=false;
            int length=scenario=="teaser"?2:240;
            foreach(int area in new[]{4,5,2,3,0,1}){
                world.Set(area);world.SettleWeather();
                for(int i=0;i<length;i++){
                    float t=(float)i/length;
                    float swing=Mathf.Sin(t*Mathf.PI*2),dolly=Mathf.Cos(t*Mathf.PI*2);
                    DrawView(FrameStep);
                    deck.rotation=Q.identity;
                    core.localRotation=Q.Euler(0,28+5*swing,0);
                    int cube=(area+1)*ShiftSize;
                    plates.SetFloat("_Serial",cube);
                    plates.SetFloat("_Breach",.7f);
                    plates.SetColor("_SkinColor",Art.Hex(coatings[Finish(cube,0)]));
                    plates.SetColor("_Tint",Art.Hex(palette[area]));
                    fins.gameObject.SetActive(true);
                    var target=marks[0];
                    target.gameObject.SetActive(true);
                    target.position=anchor+core.localRotation*new V(.69f,-.38f,front);
                    target.rotation=core.localRotation*Q.Euler(0,0,90*t);
                    target.localScale=V.one*1.39f;
                    var cam=lens.transform;
                    lens.fieldOfView=49;
                    cam.SetPositionAndRotation(new V(-1.8f+.85f*swing,.87f+.24f*dolly,-25.45f-.82f*dolly),Q.Euler(-15.7f,-15.3f,-3.5f));
                    world.Animate(cam,t*8);
                    Shader.SetGlobalMatrix("_ShadowFrame",core.worldToLocalMatrix);
                    Shader.SetGlobalVector("_SunVector",new V(-.337f,.36f,.91f).normalized);
                    yield return Exposure("yard"+area+"-",i);
                }
            }
        }
        void CueAt(string sound)=>soundtrack.AppendLine(frameNumber+" "+sound);
        void StartCut(int cube,int gun,int moment)
        {
            string file=Path.Combine(Flag("INPUT"),"start"+cube.ToString("000")+".dat");
            var start=Record.Read(File.ReadAllBytes(file));
            Check(start!=null && start.Game.Growth==cube,"invalid capture input "+file);
            SetRecord(start);Show(Page.Play);
            if(gun!=G.Gun)SwitchGun(gun);
            Check(G.Gun==gun,"unavailable item");
            if(moment>0 || cube==1){
                // Find the upcoming peel or shatter. Roll to a point just before
                // the change, then switch back to the live first-person camera.
                var probe=Record.Read(record.Save());
                var test=probe.Game;
                int n=0;
                while(test.State==Phase.Active && (cube==1?test.Chips==0:test.Skin<moment) && n<14000){
                    var p=test.Mark;
                    probe.Tick(p.X,p.Y,true,true);n++;
                }
                Check(n<14000,"expected skin change");
                G.OnCue=null;
                for(int j=0;j<n-(cube==1?57:28);j++)record.Tick(G.Mark.X,G.Mark.Y,true,true);
                G.OnCue=Effects;
            }
            DrawView(0);world.SettleWeather();
            feet=new V((cube%2==0?-.32f:.32f)*edge+.32f,0,PadZ-Mathf.Min(26,4.6f+edge*.79f));
            if(cube==1)feet=new V(.3f,0,PadZ-5.65f);
            findCore=true;DrawView(0);
            pointer=screenCenter;
            opened=Time.unscaledTime-1;
        }
        void ActionFrame(int shot,int length)
        {
            float side=G.Growth==1?.028f:G.Growth%2==0?.19f:-.19f;
            Walk(new Vector2(side*Mathf.Sin(Mathf.PI*shot/length),.095f*Mathf.Sin(shot*.07f)),false,false,false,FrameStep);
            DrawView(FrameStep);
            float oldYaw=yaw,oldPitch=pitch;
            LookAt(G.State==Phase.Active?mark.position:anchor);
            yaw=Mathf.LerpAngle(oldYaw,yaw,.27f);pitch=Mathf.Lerp(oldPitch,pitch,.27f);
            DrawView(0);
            Point p=Sight(pointer);
            int shots=G.Shots,skin=G.Skin,bulls=G.MarkHits,growth=G.Growth,orders=G.OrderMask;
            bool live=G.State==Phase.Active;
            record.Tick(p.X,p.Y,true,true);
            if(growth==G.Growth)CheckOrders(orders);
            if(G.Shots!=shots)CueAt(Guns[G.Gun]);
            if(G.MarkHits!=bulls && G.MarkHits%3==0)CueAt("Bull");
            if(live && G.State==Phase.Shatter)CueAt("Clear");
            else if(growth!=G.Growth)CueAt("Link");
            else if(G.Skin!=skin)CueAt("Open");
            DrawView(0);
        }
        IEnumerator Reel()
        {
            bool film=scenario=="film";
            foreach(var cut in new[]{
                new[]{1,2,0,125},new[]{2,1,3,92},new[]{17,4,1,88},new[]{32,3,2,66},
                new[]{49,0,1,66},new[]{67,5,1,73},new[]{82,2,2,64},new[]{100,5,3,86}}){
                int cube=cut[0],frames=cut[3];
                StartCut(cube,cut[1],cut[2]);
                int transition=-1,breakAt=-1;
                int before=G.Skin;
                bool action=false;
                if(frameNumber>0)CueAt("Equip");
                for(int i=0;i<frames;i++){
                    ActionFrame(i,frames);
                    if(transition<0 && G.Skin!=before && G.Growth==cube)transition=i;
                    if(breakAt<0 && G.State==Phase.Shatter)breakAt=i;
                    if(!film){
                        string tag=cube.ToString("000");
                        if(!action && kick>.6f && G.State==Phase.Active && i>=4){
                            action=true;yield return Shot("hit"+tag,false);
                        }
                        if(transition>=0 && i==transition+5)yield return Shot("shed"+tag,false);
                        if(breakAt>=0 && i==breakAt+8)yield return Shot("collapse"+tag,false);
                        if(breakAt>=0 && i==breakAt+33)yield return Shot("regrow"+tag,false);
                        if(i==frames-3)yield return Shot("last"+tag,false);
                    }else yield return Exposure("frame",frameNumber);
                    frameNumber++;
                }
                Debug.Log("CUT "+cube+" at "+frameNumber+" skin "+transition+" burst "+breakAt+" chips "+G.Chips);
                if(cube==1){
                    Check(!InRange && G.Chips>0,"opening purchase");
                    LocateVendor();
                    int served=-1;
                    for(int j=0;j<60;j++){
                        if(!Serving){
                            MoveTo(CounterStep);
                            if(!TryArrival())record.Tick(0,0,false,true);
                            else {served=j;CueAt("Click");}
                        }else if(j==served+18){
                            FitDesign(offer[0]);CueAt("Buy");
                        }
                        DrawView(FrameStep);
                        if(film)yield return Exposure("frame",frameNumber);
                        else if(j==7 || j==served+15 || j==served+20)yield return Shot("visit"+j,false);
                        frameNumber++;
                    }
                    Check(Serving && G.Fitted==1,"purchase at counter");
                    Show(Page.Play);
                }
            }
            File.WriteAllText(Path.Combine(folder,"cues.txt"),soundtrack.ToString());
            Check(frameNumber==720,"reel length "+frameNumber);
        }
        // Capture one uninterrupted first cube with the camera stationary.
        // Two render samples per simulation tick preserve the spring response.
        IEnumerator Closeup()
        {
            Time.captureFramerate=60;
            cameraShake=0;
            clean=true;
            Show(Page.Starter);StartWith(2);DrawView(0);
            feet=new V(.79f,0,PadZ-1.69f);aim=1;
            DrawView(0);world.SettleWeather();
            LookAt(padCenter);DrawView(0);
            hands.enabled=false;
            var locked=lens.transform.rotation;
            float kickDistance=0,angle=0;
            int skins=0;
            for(int t=0;t<1200 && (G.Growth==1 || G.GrowthTicks<34);t++){
                Point aimAt=t<36?new Point(G.Center.X-122,G.Center.Y+90):t<65?
                    new Point(G.Center.X+124,G.Center.Y-76):G.Mark;
                var pixel=lens.WorldToScreenPoint(At(aimAt,0));
                var p=Sight(pixel);
                int shots=G.Shots,skin=G.Skin,growth=G.Growth;
                bool live=G.State==Phase.Active;
                record.Tick(p.X,p.Y,growth==1 && (t==13 || t==40 || t>=67),true);
                if(G.Shots!=shots)CueAt(Guns[G.Gun]);
                if(live && G.State==Phase.Shatter)CueAt("Clear");
                else if(growth!=G.Growth)CueAt("Link");
                else if(G.Skin!=skin){CueAt("Open");skins++;}
                for(int sample=0;sample<2;sample++){
                    DrawView(.5f*FrameStep);
                    Check(Q.Angle(locked,lens.transform.rotation)<.08f,"close-up camera drift");
                    kickDistance=Mathf.Max(kickDistance,offset.magnitude);
                    angle=Mathf.Max(angle,tilt.magnitude);
                    yield return Exposure("frame",frameNumber++);
                }
            }
            File.WriteAllText(Path.Combine(folder,"cues.txt"),soundtrack.ToString());
            Check(G.Growth==2 && skins==2 && kickDistance>.04f && angle>2,"missing close-up motion");
            Debug.Log("CLOSEUP "+kickDistance+" m "+angle+" degrees, "+skins+" sheds");
        }
        IEnumerator Promo()
        {
            Time.captureFramerate=30;
            motion=true;precipitation=world.Weather=true;world.Density=1;
            particleAmount=1;particleLimit=4;UpdateLimit();
            smokeOn=metalOn=flashes=showNumbers=true;
            for(int j=0;j<6;j++)yield return null;
            if(scenario=="teaser" || scenario=="cover")yield return Covers();
            else if(scenario=="closeup")yield return Closeup();
            else yield return Reel();
            Debug.Log("PROMO COMPLETE "+scenario+" "+frameNumber);
            Application.Quit();
        }
    }
}
#endif
