#if BRASS_CAPTURE
using UnityEngine;
using TouchPhase=UnityEngine.InputSystem.TouchPhase;
using System;
using System.IO;
using InputSystem=UnityEngine.InputSystem.InputSystem;
using Gamepad=UnityEngine.InputSystem.Gamepad;
using GamepadButton=UnityEngine.InputSystem.LowLevel.GamepadButton;
using GamepadState=UnityEngine.InputSystem.LowLevel.GamepadState;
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
            if(Environment.GetEnvironmentVariable("BRASS_STRESS")=="1"){
                yield return StressParticles();yield break;
            }
            if(int.TryParse(Environment.GetEnvironmentVariable("BRASS_IMPACT"),out int pass) && pass>=1 && pass<=30)
            {yield return ImpactPass(pass);yield break;}
            string film=Environment.GetEnvironmentVariable("BRASS_FILM");
            if(!string.IsNullOrEmpty(film)){yield return Film(film);yield break;}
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
                weapon.GetComponent<Renderer>().sharedMaterial=Art.Paint("ffffff",false,6);
                arm.localPosition=new V(0,i==0?.106f:.023f,i==0?.74f:1.06f);
                arm.localRotation=Quaternion.Euler(-8,-79,-6);
                arm.localPosition+=new V(i==0?.088f:.141f,0,0);
                yield return Shot("item"+i);
            }
            clean=false;currentGun=-1;lens.clearFlags=CameraClearFlags.Skybox;lens.cullingMask=~(1<<8);
            yield return VerifyWalk();
            yield return VerifySalvage();
            SetRecord(new Record());hasSave=false;
            yield return VerifyPad();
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
                    int beforeOrders=G.OrderMask;
                    record.Tick(p.X,p.Y,true,true);
                    RecoverAtFeet();
                    CheckOrders(beforeOrders);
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
            Debug.Log("PROOF COMPLETE "+G.Ticks+" ticks "+G.Shots+" shots "+projected+" projections "+meters+" meters "+laps+" laps "+purchases+" buys, "+G.Recovered+" drops, last at "+lastPurchase/1800f+" min, stamps "+G.Stamps);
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
            Vector2 move=LocalMove(G.SalvageTicks>0 && salvage.gameObject.activeSelf?landingSpot:corners[corner]*radius);
            V last=feet;
            if(verifyDirect)
            {
                // Use two simultaneous fingers, including a moving fire thumb.
                Vector2 home=MovePad;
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
            leftFire=Environment.GetEnvironmentVariable("BRASS_LEFT")=="1";
            Debug.Log("TOUCH SIDE "+(leftFire?"LEFT":"RIGHT"));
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
                    RecoverAtFeet();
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
        IEnumerator Exposure(string stem,int i)
        {
            yield return new WaitForEndOfFrame();
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder,stem+i.ToString("0000")+".jpg"),shot.EncodeToJPG(94));
            Destroy(shot);
        }
        // Capture the cover as a slow dolly on the title set, then film a live run at 30 Hz.
        IEnumerator Film(string mode)
        {
            Time.captureFramerate=30;
            clean=true;motion=true;precipitation=world.Weather=true;
            world.Density=1;hands.enabled=false;
            for(int i=0;i<6;i++)yield return null;
            if(mode!="play"){
                foreach(int area in new[]{4,5,2,3,0,1}){
                    world.Set(area);
                    int length=mode=="test"?3:270;
                    for(int i=0;i<length;i++){
                        float t=mode=="test"?i*.25f:i/270f;
                        float swing=Mathf.Sin(t*Mathf.PI*2),dolly=Mathf.Cos(t*Mathf.PI*2);
                        DrawView(1f/30);
                        deck.rotation=Quaternion.identity;
                        core.localRotation=Quaternion.Euler(0,28+5*swing,0);
                        plates.SetFloat("_Serial",(area+1)*5);
                        plates.SetFloat("_Breach",.81f);
                        var target=marks[0];
                        target.gameObject.SetActive(true);
                        target.position=anchor+core.localRotation*new V(.69f,-.38f,front);
                        target.rotation=core.localRotation*Quaternion.Euler(0,0,90*t);
                        target.localScale=V.one*1.39f;
                        float distance=25.45f+dolly*.82f;
                        V at=new V(-1.8f+.85f*swing,.87f+.24f*dolly,-distance);
                        var cam=lens.transform;
                        lens.fieldOfView=49;
                        cam.SetPositionAndRotation(at,Quaternion.Euler(-15.7f,-15.3f,-3.5f));
                        world.Animate(cam,t*9);
                        Shader.SetGlobalMatrix("_ShadowFrame",core.worldToLocalMatrix);
                        Shader.SetGlobalVector("_SunVector",new V(-.337f,.36f,.91f).normalized);
                        yield return Exposure("yard"+area+"-",i);
                    }
                }
                if(mode=="test" || mode=="cover"){Application.Quit();yield break;}
            }
            clean=false;hands.enabled=true;
            Shader.SetGlobalVector("_SunVector",new V(-.52f,.394f,.87f).normalized);
            SetRecord(new Record());Show(Page.Play);zone=-1;pointer=screenCenter;
            int image=0,finalFirst=-1;G.OnCue=null;
            particleAmount=1;particleLimit=4;UpdateLimit();smokeOn=metalOn=flashes=showNumbers=true;
            var sounds=new System.Text.StringBuilder();
            while(G.State!=Phase.Complete && G.Ticks<250000)
            {
                if(G.State==Phase.Clear){
                    if(G.Level==30 && mode=="finale"){
                        sounds.AppendLine(image+" Clear");
                        for(int f=0;f<33;f++){
                            DrawView(1f/30);yield return Exposure("frame",image++);
                        }
                    }
                    Advance(0);
                    if(G.State==Phase.Draft)Advance(0);
                    continue;
                }
                if(G.Ticks%180==0 || G.RoundTicks==0)ShopBot();
                int level=G.Level,count=G.RoundTicks;
                bool recordScene=level==1 || level==3 || level==6 || level==10 || level==14 || level==17 || level==21 || level==30;
                int first=level==1?24:level==14?105:234;
                bool last=mode=="finale" && level==30;
                if(last){
                    if(finalFirst<0 && G.Hp/G.MaxHp<.048)finalFirst=count;
                    first=finalFirst;
                }
                if(!recordScene || first<0 || count<first || (!last && count>=first+90)){
                    G.OnCue=null;
                    var spot=G.State==Phase.Interlock?G.Lock(G.Links):G.Mark;
                    record.Tick(spot.X,spot.Y,true,true);
                    continue;
                }
                G.OnCue=Effects;
                if(count==first){
                    DrawView(0);feet.x=(level%2==0?-1:1)*(edge*.45f+1.2f);
                    feet.z-=edge*.27f;findCore=true;DrawView(0);
                    if(last){feet.x=-8;feet.z=-43;DrawView(0);}
                    LookAt(mark.position);
                }
                float strafe=level%2==0?.6f:-.6f;
                Walk(new Vector2(strafe,Mathf.Sin((count-first)*.07f)*.22f),false,false,false,1f/30);
                DrawView(1f/30);
                V target=G.State==Phase.Interlock?locks[G.Links].position:mark.position;
                float oldYaw=yaw,oldPitch=pitch;LookAt(target);
                yaw=Mathf.LerpAngle(oldYaw,yaw,.31f);pitch=Mathf.Lerp(oldPitch,pitch,.31f);
                DrawView(0);
                var aimAt=Sight(pointer);
                int shotsBefore=G.Shots,mask=G.OrderMask;
                record.Tick(aimAt.X,aimAt.Y,true,true);
                CheckOrders(mask);
                if(G.Shots!=shotsBefore)sounds.AppendLine(image+" "+RangeRun.Guns[G.Gun]);
                DrawView(0);
                yield return Exposure("frame",image++);
            }
            File.WriteAllText(Path.Combine(folder,"cues.txt"),sounds.ToString());
            Debug.Log("FILMED "+image+" frames");
            Application.Quit();
        }
        // One normal input log per iteration. Render selected combat windows, simulate the
        // remainder headlessly, and verify the final state by replaying the entire campaign.
        IEnumerator ImpactPass(int pass)
        {
            if(Environment.GetEnvironmentVariable("BRASS_UI")=="1"){
                motion=false;opened=0;
                Show(Page.Title);DrawView(0);yield return Shot("title");
                hasSave=true;DrawView(0);yield return Shot("rookTitle");
                hasSave=false;
                Show(Page.Play);DrawView(0);
                touchSeen=true;yield return Shot("touch");
                leftFire=true;yield return Shot("southpaw");
                Show(Page.Settings);tab=2;yield return Shot("mobileControls");
                leftFire=touchSeen=false;
                Show(Page.Workshop);selectedPart=0;yield return Shot("firstShop");
                keyboardMenu=true;yield return Shot("keys");keyboardMenu=false;
                Show(Page.Settings);
                for(tab=0;tab<tabs.Length;tab++)yield return Shot("settings"+tab);
                tab=0;Show(Page.Guide);yield return Shot("guide");
                touchSeen=true;menuRow=4;yield return Shot("touchGuide");touchSeen=false;
                Show(Page.Locker);
                for(int item=0;item<6;item++){
                    previewGun=item;yield return Shot("rack"+item);
                }
                previewGun=2;yield return Shot("rack");
                Show(Page.Reset);yield return Shot("confirm");
                Show(Page.Pause);yield return Shot("pause");
                Show(Page.Map);yield return Shot("map");
                int priorLevel=G.Level;menuRow=5;yield return Shot("ahead");
                if(G.Level!=priorLevel)throw new InvalidOperationException("Map changed progress");
                Show(Page.Play);
            }
            int[] focus={1,3,6,10,14,19,5,10,19,14,19,21,24,27,30,1,6,11,16,21,26,5,9,13,20,23,27,28,29,30};
            int stage=focus[pass-1],impacts=0,oldShown=0,active=0,peak=0;
            int[] samples=pass==14?new[]{1,stage,19,30,3,6}:pass==15?new[]{1,stage,19,30,10}:
                pass==16?new[]{1,stage,19,30,14}:new[]{1,stage,19,30};
            int highWater=0;bool leaking=false,ruptured=false,steamed=false;
            smokeOn=metalOn=true;quality=2;particleLimit=0;UpdateLimit();particleAmount=.78f;
            hitInk=0;showOrders=showNumbers=motion=showHints=showStreak=true;
            hitStyle=0;hitScale=1;hitTags=hitSparks=true;
            intro=0;Show(Page.Play);pointer=screenCenter;
            while(G.State!=Phase.Complete && G.Ticks<260000)
            {
                if(G.State==Phase.Clear)
                {
                    if(G.Level==stage){
                        for(int frame=0;frame<31;frame++){
                            DrawView(1f/30);highWater=Math.Max(highWater,grainCount);
                            if(frame==3)yield return Shot("finish");
                            if(frame==15)yield return Shot("fall");
                            if(frame==23)yield return Shot("ash");
                        }
                        intro=0;DrawView(0);yield return Shot("summary");
                    }
                    Advance(0);
                    if(G.State==Phase.Draft){
                        if(G.Level==5){opened=0;yield return Shot("draft");}
                        Advance(0);
                    }
                    continue;
                }
                int t=G.RoundTicks;
                if(t==0 || G.Ticks%180==0)ShopBot();
                bool render=Array.IndexOf(samples,G.Level)>=0 && (t<390 || G.Hp<G.MaxHp*.004 ||
                    G.Level==stage && !steamed && G.Hp<G.MaxHp*(1-.79/G.Layers));
                G.OnCue=render?Effects:null;
                Point p=G.State==Phase.Interlock?G.Lock(G.Links):G.Mark;
                if(render){
                    if(spawnLevel!=G.Level)DrawView(0);
                    LookAt(G.State==Phase.Interlock?locks[G.Links].position:mark.position);
                    DrawView(1f/30);pointer=screenCenter;p=Sight(pointer);
                }
                int hitsBefore=G.Hits,orders=G.OrderMask;
                double before=G.Hp;
                record.Tick(p.X,p.Y,true,true);
                if(G.Landed)record.Command(Record.Collect);
                CheckOrders(orders);
                if(G.Hits>hitsBefore && before>G.Hp){
                    impacts++;
                    if(G.Tempo<8 || G.Hits%4==0)oldShown++;
                }
                if(!render)continue;
                highWater=Math.Max(highWater,grainCount);
                active=0;foreach(var h in hits)if(h.life>0)active++;
                peak=Math.Max(active,peak);
                if(t==3 || t==68 || t==305 || t==153){
                    DrawView(0);yield return Shot("core"+G.Level+"-"+t);
                    if(G.Level==19 && t==305){
                        hudLayout=1;yield return Shot("focus");hudLayout=0;
                        motion=false;hitStyle=1;yield return Shot("compact");
                        hitStyle=2;hitScale=1.35f;yield return Shot("large");
                        hitStyle=0;hitScale=1;motion=true;page=Page.Settings;tab=5;opened=0;
                        yield return Shot("damage");tab=4;yield return Shot("effects");page=Page.Play;tab=0;
                    }
                }
                if(G.Level==stage && !leaking && G.Layer==0 && G.Hp<G.MaxHp*(1-.89/G.Layers)){
                    leaking=true;DrawView(0);yield return Shot("leaks");
                }
                if(G.Level==stage && !ruptured && G.State==Phase.Interlock){
                    ruptured=true;DrawView(.13f);yield return Shot("rupture");
                }
                if(G.Level==stage && !steamed && G.Layer==1 && G.Rest==3){
                    steamed=true;DrawView(0);yield return Shot("pressure");
                }
                if(G.Level==stage && t==211){
                    Show(Page.Locker);opened=0;yield return Shot("inspect");
                    Show(Page.Pause);opened=0;yield return Shot("orders");
                    Show(Page.Workshop);opened=paperTime=0;yield return Shot("workshop");
                    Show(Page.Play);DrawView(0);
                }
            }
            yield return Shot("report");
            hasSave=true;Show(Page.Title);DrawView(0);opened=0;yield return Shot("resume");
            Show(Page.Map);menuRow=3;opened=0;yield return Shot("past");
            var replay=Record.Read(record.Save());
            if(!batch.Ready || G.State!=Phase.Complete || replay==null || replay.Game.Stamps!=G.Stamps || replay.Game.BestHit!=G.BestHit || replay.Game.Shots!=G.Shots || replay.Game.Cash!=G.Cash ||
               replay.Game.State!=Phase.Complete || lastPurchase<60*1800 || purchases!=144){
                Debug.LogError("Incomplete impact run");Application.Quit(23);yield break;
            }
            Debug.Log("IMPACT COMPLETE stage "+stage+" ticks "+G.Ticks+" hits "+impacts+" old "+oldShown+" peak "+peak+" ranks "+purchases+" last "+lastPurchase+" grains "+highWater);
            Application.Quit();
        }
        // Deliberately overfill each budget. This is a renderer test, separate from the input-only runs.
        IEnumerator StressParticles()
        {
            Show(Page.Play);DrawView(0);motion=flashes=smokeOn=metalOn=true;
            particleAmount=1;
            foreach(int cap in new[]{1,2,3,4}){
                particleLimit=cap;UpdateLimit();grainCount=0;
                int peak=0,visible=0;
                var times=new double[100];
                var timer=new System.Diagnostics.Stopwatch();
                for(int i=0;i<120;i++){
                    timer.Restart();
                    V at=anchor+V.forward*front+new V(Mathf.Cos(i*.3f),Mathf.Sin(i*.3f))*.61f;
                    StepGrains(1f/60,false);
                    Shatter(at,22,false);Signature(at);
                    if(i%15==0)Shatter(at,52,true);
                    DrawGrains();
                    timer.Stop();
                    if(i>=20)times[i-20]=timer.Elapsed.TotalMilliseconds;
                    peak=Math.Max(peak,grainCount);visible=Math.Max(visible,batch.Visible);
                    if(grainCount>grainLimit || batch.Visible>grainCount){Debug.LogError("BAD BUDGET");Application.Quit(34);yield break;}
                    if(i==84)yield return Shot("stress"+grainLimit);
                    yield return null;
                }
                Array.Sort(times);
                Debug.Log("SPALL LIMIT "+grainLimit+" peak "+peak+" quads "+visible+" CPU median "+times[49].ToString("F3")+" ms p95 "+times[94].ToString("F3")+" ms");
                if(peak!=grainLimit || visible==0){Debug.LogError("BUDGET NOT REACHED");Application.Quit(35);yield break;}
            }
            particleAmount=0;StepGrains(1f/60,false);
            Shatter(anchor,130,true);DrawGrains();
            if(grainCount!=0 || batch.Visible!=0){Debug.LogError("OFF FAILED");Application.Quit(36);yield break;}
            yield return Shot("disabled");
            Debug.Log("SPALL VERIFIED empty mesh at zero and all budgets reached");
            Application.Quit();
        }
        bool testingPad;
        IEnumerator VerifyPad()
        {
            var device=InputSystem.AddDevice<Gamepad>();
            int errors=0;
            void Ensure(bool ok,string label){if(!ok){errors++;Debug.LogError("GAMEPAD "+label);}}
            IEnumerator Send(GamepadState input,int frames=1)
            {
                InputSystem.QueueStateEvent(device,input);
                for(int i=0;i<frames;i++)yield return null;
            }
            IEnumerator Tap(GamepadButton button)
            {
                yield return Send(new GamepadState(button));
                yield return Send(default);
            }
            testingPad=true;padDead=.16f;tab=0;Show(Page.Title);
            yield return Send(new GamepadState{rightStick=new Vector2(.08f,.09f)});
            Ensure(!usingPad,"drift");
            int prior=G.Level;
            for(int n=0;n<3;n++)yield return Tap(GamepadButton.DpadDown);
            yield return Tap(GamepadButton.South);
            yield return Tap(GamepadButton.DpadUp);
            Ensure(page==Page.Map && menuRow==5 && G.Level==prior,"map preview");
            yield return Tap(GamepadButton.East);
            Ensure(page==Page.Title && G.Level==prior,"map back");
            Debug.Log("MAP VERIFIED controller preview and return");
            yield return Tap(GamepadButton.DpadDown);
            yield return Tap(GamepadButton.DpadDown);
            yield return Tap(GamepadButton.South);
            Ensure(usingPad && page==Page.Settings,"title to settings");
            yield return Tap(GamepadButton.LeftShoulder);
            float old=padDead;
            yield return Tap(GamepadButton.DpadDown);
            yield return Tap(GamepadButton.DpadDown);
            yield return Tap(GamepadButton.DpadRight);
            Ensure(tab==6 && padDead>old,"settings edit");
            opened=0;yield return Shot("padSettings");
            padDead=old;
            yield return Tap(GamepadButton.LeftShoulder);
            yield return Tap(GamepadButton.DpadDown);
            int oldStyle=hitStyle;
            yield return Tap(GamepadButton.DpadRight);
            Ensure(tab==5 && hitStyle==(oldStyle+1)%3,"damage style");
            yield return Tap(GamepadButton.DpadUp);
            yield return Tap(GamepadButton.DpadUp);
            yield return Tap(GamepadButton.DpadRight);
            Ensure(menuRow==5 && hitInk<=G.InkTier+1,"earned inks");
            yield return Tap(GamepadButton.West);
            Ensure(hitInk==0 && hitStyle==0 && hitTags && hitSparks,"damage reset");
            yield return Tap(GamepadButton.LeftShoulder);
            int savedLimit=particleLimit;
            for(int j=0;j<4;j++)yield return Tap(GamepadButton.DpadDown);
            yield return Tap(GamepadButton.DpadRight);
            Ensure(tab==4 && particleLimit==(savedLimit+1)%particleLimits.Length,"particle budget");
            yield return Tap(GamepadButton.DpadDown);
            bool oldSmoke=smokeOn;
            yield return Tap(GamepadButton.South);
            Ensure(oldSmoke!=smokeOn,"smoke control");
            yield return Tap(GamepadButton.West);
            Ensure(smokeOn && metalOn && particleLimit==0,"effects reset");
            yield return Tap(GamepadButton.East);
            yield return Tap(GamepadButton.South);
            Ensure(page==Page.Play && !freeLook && !mobile,"enter yard");
            V before=feet;float heading=yaw;
            yield return Send(new GamepadState(GamepadButton.South,GamepadButton.LeftStick){
                leftStick=Vector2.right,rightStick=new Vector2(.8f,.02f),rightTrigger=1,leftTrigger=1},12);
            Ensure(feet.y>0 && (feet-before).magnitude>.05f && aim>0 && heading!=yaw && G.Shots>0,"paired sticks and triggers");
            yield return Shot("padPlay");
            yield return Send(new GamepadState(GamepadButton.DpadUp),8);
            yield return Send(default);
            Ensure(page==Page.Workshop && selectedPart==0,"held workshop shortcut");
            yield return Tap(GamepadButton.DpadDown);
            yield return Tap(GamepadButton.West);
            Ensure(page==Page.Workshop && G.Pinned==1,"pin");
            opened=paperTime=0;yield return Shot("padShop");
            yield return Tap(GamepadButton.East);
            yield return Tap(GamepadButton.North);
            yield return Tap(GamepadButton.DpadDown);
            Ensure(page==Page.Locker && previewGun==1,"armory");
            Ensure(batch.Ready,"particle batch after inspection");
            yield return Tap(GamepadButton.East);
            yield return Tap(GamepadButton.Start);
            Ensure(page==Page.Pause,"pause");
            yield return Tap(GamepadButton.South);
            Ensure(page==Page.Play,"resume");
            InputSystem.RemoveDevice(device);
            yield return null;yield return null;
            Ensure(page==Page.Pause && !usingPad,"disconnect");
            testingPad=false;tab=0;
            if(errors>0){Application.Quit(15);yield break;}
            Debug.Log("GAMEPAD VERIFIED settings, damage, particle limits, smoke, play, dead zone, sticks, jump, zoom, fire, pin, armory, pause, resume, disconnect");
        }
        IEnumerator VerifySalvage()
        {
            SetRecord(new Record());Show(Page.Play);DrawView(0);pointer=screenCenter;
            for(int i=0;i<900 && G.SalvageTicks==0;i++)
            {
                LookAt(mark.position);DrawView(1f/30);Point p=Sight(pointer);
                record.Tick(p.X,p.Y,true,true);
            }
            for(int i=0;i<RangeRun.FlightTicks;i++){DrawView(1f/30);record.Tick(0,0,false,false);}
            LookAt(landingSpot+V.up*.9f);DrawView(0);
            if(!G.Landed || RecoverAtFeet() || !ClearLanding(landingSpot)){Debug.LogError("SALVAGE invalid launch");Application.Quit(16);yield break;}
            yield return Shot("salvage");
            for(int i=0;i<65 && G.Recovered==0;i++)
            {
                Walk(LocalMove(landingSpot),false,false,false,1f/30);
                DrawView(1f/30);record.Tick(0,0,false,false);RecoverAtFeet();
            }
            if(G.Recovered!=1 || RecoverAtFeet()){Debug.LogError("SALVAGE pickup");Application.Quit(17);yield break;}
            LookAt(mark.position);DrawView(.1f);yield return Shot("salvaged");
            Debug.Log("SALVAGE VERIFIED range, walk to drop and single claim");
        }

    }
}
#endif
