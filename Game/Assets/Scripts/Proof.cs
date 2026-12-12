#if BRASS_CAPTURE
using UnityEngine;
using System;
using System.IO;
using System.Collections;
using V=UnityEngine.Vector3;
namespace Brassfall
{
    // Included only in a local QA build. All level transitions use ordinary recorded inputs.
    public partial class Session
    {
        bool proof,clean,verifyDirect,auditAudio;
        int projected,occluded,missed;
        string folder;
        void StartProof()
        {
            folder=Environment.GetEnvironmentVariable("BRASS_PROOF");
            if(string.IsNullOrEmpty(folder))return;
            proof=true;Application.runInBackground=true; audioOn=false;
            verifyDirect=Environment.GetEnvironmentVariable("BRASS_DIRECT")=="1";
            pointMode=false;touchSeen=verifyDirect;
            SetRecord(new Record());hasSave=false;
            StartCoroutine(Captures());
        }
        IEnumerator Shot(string name)
        {
            if(int.TryParse(Environment.GetEnvironmentVariable("BRASS_PASS"),out int pass))
            {
                // Short contact sheet for iterative runs. Simulate every tick and render the requested moments.
                int[] stage={1,3,6,10,14,19,5,10,19,14,19,21,24,27,30,1,6,11,16,21,26,5,9,13,20,23,27,28,29,30};
                if(name!="stage"+stage[pass-1].ToString("00") && name!="locks" && name!="title" && name!="complete" &&
                    name!="draft" && name!="collapse" && name!="shop" && name!="debrief" && name!="pause" && name!="armory" && !name.StartsWith("settings"))yield break;
            }
            yield return new WaitForEndOfFrame();
            var photo=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder,name+".png"),photo.EncodeToPNG());Destroy(photo);
        }
        IEnumerator Captures()
        {
            if(Environment.GetEnvironmentVariable("BRASS_AUDIO")=="1"){
                auditAudio=audioOn=true;
                foreach(string name in cues){
                    var clip=soundBank[name];
                    if(!clip || clip.samples==0){Debug.LogError("Missing "+name);Application.Quit(9);yield break;}
                    Sample(name,.12f);yield return null;
                }
                for(int zoneIndex=0;zoneIndex<6;zoneIndex++)
                {
                    var score=Resources.Load<AudioClip>("Sound/Shift"+zoneIndex);
                    if(!score || score.length<58){Debug.LogError("Missing score "+zoneIndex);Application.Quit(10);yield break;}
                    Debug.Log("Score "+zoneIndex+" duration "+score.length);
                }
                for(int f=0;f<100;f++)yield return null;
                var speaker=desks[activeDeck];
                if(!speaker.isPlaying || speaker.time<=0){Debug.LogError("Score did not advance");Application.Quit(11);yield break;}
                int initial=activeDeck;
                speaker.time=speaker.clip.length-3.5f;
                for(int f=0;f<20;f++)yield return null;
                if(initial==activeDeck || !desks[activeDeck].isPlaying || !desks[initial].isPlaying){
                    Debug.LogError("No score overlap");Application.Quit(12);yield break;
                }
                Debug.Log("MIX VERIFIED "+cues.Length+" effects and 6 songs with overlap");
                Application.Quit();yield break;
            }
            if(Environment.GetEnvironmentVariable("BRASS_HIRES")=="1"){
                foreach(int output in new[]{3,4})
                {
                    resolution=output;fullscreen=false;ApplyVideo(true);
                    for(int wait=0;wait<22;wait++)yield return null;
                    Debug.Log("OUTPUT "+heights[output]+" => "+Screen.width+" x "+Screen.height);
                    yield return Shot("hiTitle"+output);
                    page=Page.Play;DrawView(0);yield return Shot("hiPlay"+output);
                    page=Page.Workshop;yield return Shot("hiShop"+output);
                    page=Page.Settings;tab=1;yield return Shot("hiOptions"+output);
                    page=Page.Title;DrawView(0);
                }
                Application.Quit();yield break;
            }
            if(verifyDirect){Show(Page.Play);yield return VerifyTouch();yield break;}
            for(int i=0;i<14;i++)yield return null;
            yield return Shot("title");
            clean=true;SetGun(2,true);
            arm.localPosition=new V(.435f,-.16f,.73f);
            arm.localRotation=Quaternion.Euler(-17,-61,-10);
            lens.transform.rotation=Quaternion.Euler(-12,-16,0);
            yield return Shot("hero");
            arm.localPosition=new V(.52f,-.11f,.795f);
            arm.localRotation=Quaternion.Euler(-22,-60,-8);
            yield return Shot("banner");
            clean=false;currentGun=-1;Show(Page.Play);
            for(int i=0;i<6;i++)
            {
                SetGun(i,true);clean=true;
                lens.clearFlags=CameraClearFlags.SolidColor;lens.backgroundColor=Art.Hex("191a18");lens.cullingMask=0;
                arm.localPosition=new V(0,-.006f,i==0?.65f:1.06f);
                arm.localRotation=Quaternion.Euler(-8,-79,-6);
                arm.localPosition+=new V(i==0?.14f:.18f,0,0);
                yield return Shot("item"+i);
            }
            clean=false;currentGun=-1;lens.clearFlags=CameraClearFlags.Skybox;lens.cullingMask=~(1<<8);
            yield return VerifyWalk();
            SetRecord(new Record());Show(Page.Play);
            bool first=true, shopShot=false, lockShot=false,draftShot=false;
            int lastLevel=0;
            while(G.State!=Phase.Complete)
            {
                if(G.State==Phase.Clear)
                {
                    if(first && intro>0){
                        DrawView(.19f);yield return Shot("collapse");
                    }
                    intro=0;DrawView(0);
                    if(first){yield return Shot("debrief");first=false;}
                    Advance(0);
                    if(G.State==Phase.Draft)
                    {
                        if(!draftShot){opened=0;yield return Shot("draft");draftShot=true;}
                        Advance(0);
                    }
                }
                if(G.Ticks>300000){Debug.LogError("Proof stalled");Application.Quit(5);yield break;}
                for(int i=0;i<90 && Live;i++)
                {
                    if(G.Ticks%180==0 || G.RoundTicks==0)ShopBot();
                    bool show=G.RoundTicks>(G.Level==1?260:590) && (G.Level!=19 || G.Window>0) && G.Level!=lastLevel && G.State==Phase.Active && G.Rest==0 && G.Reload==0;
                    Patrol();
                    Point p=Sight(pointer);
                    projected++;
                    record.Tick(p.X,p.Y,true,true);
                    if(show && kick==1 && Live)
                    {
                        lastLevel=G.Level;DrawView(.012f);
                        if(G.Level==1||G.Level==10||G.Level==20||G.Level==30){
                            float px=pitch,py=yaw;findCore=true;
                            DrawView(0);yield return Shot("size"+G.Level);
                            pitch=px;yaw=py;DrawView(0);
                        }
                        yield return Shot("stage"+G.Level.ToString("00"));
                        if(!shopShot && G.Level>=3){page=Page.Workshop;yield return Shot("shop");page=Page.Pause;yield return Shot("pause");
                            page=Page.Settings;for(tab=0;tab<tabs.Length;tab++)yield return Shot("settings"+tab);
                            tab=0;page=Page.Play;shopShot=true;}
                    }
                    if(G.Level==1 && G.RoundTicks==900)yield return Shot("saving");
                    if(G.Level==1 && G.RoundTicks==144)
                    {
                        page=Page.Locker;
                        for(previewGun=0;previewGun<6;previewGun++)
                        {
                            yield return Shot("rack"+previewGun);
                            if(previewGun==2)yield return Shot("armory");
                        }
                        previewGun=G.Gun;page=Page.Play;
                    }
                    if(!lockShot && G.State==Phase.Interlock)
                    {
                        findCore=true;DrawView(.2f);yield return Shot("locks");lockShot=true;
                    }
                }
                DrawView(.22f);yield return null;
            }
            Debug.Log("PROOF COMPLETE "+G.Ticks+" ticks "+G.Shots+" shots "+projected+" projections "+meters+" meters "+laps+" laps "+purchases+" buys, last at "+lastPurchase/1800f+" min");
            if(laps<30 || purchases!=144 || lastPurchase<60*1800){Debug.LogError("Incomplete patrol or early economy");Application.Quit(13);yield break;}
            yield return Shot("complete");
            Application.Quit();
        }
        int purchases,lastPurchase;
        void ShopBot()
        {
            foreach(int j in new[]{0,1,3,5,4,2,6,7})
                while(record.Command(j))
                {
                    if(++purchases==1)Debug.Log("FIRST PURCHASE second "+G.Ticks/30);
                    lastPurchase=G.Ticks;
                }
        }
        int corner,laps;
        float meters;
        static readonly V[] corners={new V(1,0,-1),new V(1,0,1),new V(-1,0,1),new V(-1,0,-1)};
        Vector2 LocalMove(V target)
        {
            var d=Quaternion.Euler(0,-yaw,0)*(target-feet);
            return new Vector2(d.x,d.z).normalized;
        }
        void Patrol()
        {
            if(spawnLevel!=G.Level){DrawView(0);corner=0;}
            float radius=-front+6.5f+edge*.12f;
            if(V.Distance(feet,corners[corner]*radius)<.95f){
                corner=(corner+1)%4;
                if(corner==0)laps++;
            }
            Vector2 move=LocalMove(corners[corner]*radius);
            V last=feet;
            if(verifyDirect)
            {
                // Use two simultaneous fingers, including a moving fire thumb.
                Vector2 home=new Vector2(122,480);
                if(moveFinger<0)Finger(1,TouchPhase.Began,home,Vector2.zero);
                if(fireFinger<0)Finger(2,TouchPhase.Began,FirePad,Vector2.zero);
                Finger(1,TouchPhase.Moved,home+new Vector2(move.x,-move.y)*94,Vector2.zero);
                move=new Vector2(stick.x,-stick.y);
            }
            Walk(move,verifyDirect?stick.sqrMagnitude>1.12f:G.RoundTicks%240>165,G.RoundTicks%300==135,false,1f/30);
            meters+=V.Distance(last,feet);
            DrawView(1f/30);
            V target=G.State==Phase.Interlock?locks[G.Links].position:mark.position;
            if(verifyDirect)
            {
                V d=target-eye;
                float heading=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
                float elevation=-Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg;
                swipe=Vector2.zero;
                Finger(2,TouchPhase.Moved,FirePad,new Vector2(Mathf.DeltaAngle(yaw,heading),(elevation-pitch)*(invert?-1:1))/(.148f*sensitivity));
                Turn(swipe,false);
            }
            else LookAt(target);
            DrawView(0);pointer=screenCenter;
        }
        IEnumerator VerifyWalk()
        {
            DrawView(0);
            V start=feet;
            int errors=0;
            void Check(bool pass,string label){if(!pass){errors++;Debug.LogError("MOTION "+label);}}
            void Steps(Vector2 input,int count,bool run=false) {
                for(int j=0;j<count;j++)Walk(input,run,false,false,1f/30);
                DrawView(0);
            }
            yaw=pitch=0;
            Steps(Vector2.up,20);
            Check(feet.z>start.z+3 && Mathf.Abs(feet.x-start.x)<.01f,"forward");
            V before=feet;
            Steps(Vector2.left,18);
            Check(feet.x<before.x-2.7f && Mathf.Abs(yaw)<.001f,"strafe");
            Steps(Vector2.down,30,true);
            Check(feet.z<before.z-8,"backward sprint");
            before=feet;
            Steps(Vector2.one,30);
            Check(V.Distance(before,feet)<6.5f,"diagonal speed");
            Walk(Vector2.zero,false,true,false,1f/30);Steps(Vector2.zero,9);
            Check(feet.y>1,"jump");yield return Shot("jump");
            Steps(Vector2.zero,20);Check(feet.y==0,"land");
            Turn(new Vector2(540/sensitivity,0),false);DrawView(0);
            Check(Vector3.Dot(lens.transform.forward,V.back)>.999f,"turn around");
            yield return Shot("away");
            before=feet;Show(Page.Pause);DrawView(0);Show(Page.Play);DrawView(0);
            Check(feet==before && Vector3.Dot(lens.transform.forward,V.back)>.999f,"pause restores view");
            Steps(Vector2.up,120,true);Check(Mathf.Abs(feet.z+Wall)<.01f,"perimeter");
            before=feet;findCore=true;DrawView(0);Check(before==feet && lens.transform.forward.z>.95f,"find");
            for(int i=0;i<300;i++)Walk(LocalMove(anchor),true,false,false,1f/30);
            DrawView(0);
            Check(Mathf.Abs(feet.z+BodyRadius)<.01f,"core contact");
            findCore=true;DrawView(0);yield return Shot("close");
            int mask=0;
            for(int i=0;i<600;i++){
                Patrol();
                Point hit=Sight(pointer);
                Check(G.Mark.Near(hit.X,hit.Y,1),"ray on side "+nearSide);
                if((mask & 1<<nearSide)==0)yield return Shot("face"+nearSide);
                mask|=1<<nearSide;
            }
            Check(mask==15,"four sides");
            pointMode=true;
            pointer=lens.WorldToScreenPoint(mark.position);
            Point cursorHit=Sight(pointer);Check(G.Mark.Near(cursorHit.X,cursorHit.Y,1),"cursor aim");
            pointMode=false;
            Check(deck.rotation==Quaternion.identity && deck.position==V.zero,"fixed scene");
            if(errors>0){Application.Quit(14);yield break;}
            Debug.Log("WALK VERIFIED forward, back, strafe, sprint, jump, landing, free look, pause, recenter, collisions, four faces, cursor");
            corner=laps=0;meters=0;
        }
        IEnumerator VerifyTouch()
        {
            // No direct injection of simulated aim. Project visible geometry and raycast back.
            int last=0;
            while(G.State!=Phase.Complete)
            {
                if(G.State==Phase.Clear)
                {
                    Advance(0);if(G.State==Phase.Draft)Advance(0);
                }
                for(int i=0;i<120 && Live;i++)
                {
                    if(G.Ticks>300000){Debug.LogError("Touch bot stalled");Application.Quit(6);yield break;}
                    if(G.Ticks%180==0 || G.RoundTicks==0)ShopBot();
                    bool link=G.State==Phase.Interlock;
                    Patrol();
                    V center=lens.WorldToScreenPoint(link?locks[G.Links].position:mark.position);
                    float x=center.x/Screen.width,y=center.y/Screen.height;
                    bool blocked=center.z<=0 || Mathf.Abs(x-.5f)>.01f || Mathf.Abs(y-.5f)>.01f ||
                        OnButtons(new Vector2(x*frameWidth,(1-y)*720)) || fireFinger!=2;
                    if(blocked && ++occluded<12)Debug.LogWarning("Occluded "+G.Level+" @ "+x+" "+y);
                    Point hit=Sight(pointer);projected++;
                    var ideal=link?G.Lock(G.Links):G.Mark;
                    if(!ideal.Near(hit.X,hit.Y,1) && !(G.HasCache && G.Cache.Near(hit.X,hit.Y,1)))missed++;
                    record.Tick(hit.X,hit.Y,!blocked,true);
                    if(last!=G.Level && G.RoundTicks>=60)
                    {
                        last=G.Level;if(G.Level%10==0 || G.Level==1)yield return Shot("touch"+G.Level);
                    }
                }
                yield return null;
            }
            Debug.Log("DIRECT COMPLETE "+G.Ticks+" checks "+projected+" blocked "+occluded+" missed "+missed+" meters "+meters+" laps "+laps);
            Application.Quit(occluded+missed==0?0:3);
        }
        void CaptureTick(){}
    }
}
#endif
