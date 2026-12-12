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
            pointMode=verifyDirect;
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
                if(G.Ticks>240000){Debug.LogError("Proof stalled");Application.Quit(5);yield break;}
                for(int i=0;i<90 && Live;i++)
                {
                    if(G.Ticks%180==0 || G.RoundTicks==0)
                        foreach(int j in new[]{0,1,3,5,4,2,6,7})while(record.Command(j)){}
                    var p=G.State==Phase.Interlock?G.Lock(G.Links):G.Mark;
                    bool show=G.RoundTicks>110 && (G.Level!=19 || G.Window>0) && G.Level!=lastLevel && G.State==Phase.Active && G.Rest==0 && G.Reload==0;
                    spin=G.Level==1?0:(G.Level*11)%90;
                    DrawView(1f/30);
                    V dir=deck.InverseTransformDirection((G.State==Phase.Interlock?Prop(p):At(p))-lens.transform.position);
                    yaw=Mathf.Clamp(Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg-heading,-54,54);
                    pitch=Mathf.Clamp(-Mathf.Atan2(dir.y,new Vector2(dir.x,dir.z).magnitude)*Mathf.Rad2Deg+rise,Mathf.Max(-64,rise-87),67);
                    DrawView(0);pointer=new V(Screen.width/2,Screen.height/2);
                    p=Sight(pointer);
                    projected++;
                    record.Tick(p.X,p.Y,true,true);
                    if(show && kick==1 && Live)
                    {
                        lastLevel=G.Level;DrawView(.012f);
                        if(G.Level==1||G.Level==10||G.Level==20||G.Level==30){
                            float px=pitch,py=yaw;pitch=yaw=0;
                            DrawView(0);yield return Shot("size"+G.Level);
                            pitch=px;yaw=py;DrawView(0);
                        }
                        yield return Shot("stage"+G.Level.ToString("00"));
                        if(!shopShot && G.Level>=3){page=Page.Workshop;yield return Shot("shop");page=Page.Pause;yield return Shot("pause");
                            page=Page.Settings;for(tab=0;tab<tabs.Length;tab++)yield return Shot("settings"+tab);
                            tab=0;page=Page.Play;shopShot=true;}
                    }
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
                        yaw=pitch=0;DrawView(.2f);yield return Shot("locks");lockShot=true;
                    }
                }
                DrawView(.22f);yield return null;
            }
            Debug.Log("PROOF COMPLETE "+G.Ticks+" ticks "+G.Shots+" shots "+projected+" projections");
            yield return Shot("complete");
            Application.Quit();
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
                    if(G.Ticks>120000){Debug.LogError("Touch bot stalled");Application.Quit(6);yield break;}
                    if(G.Ticks%180==0 || G.RoundTicks==0)
                        foreach(int j in new[]{0,1,3,5,4,2,6,7})while(record.Command(j)){}
                    bool link=G.State==Phase.Interlock;
                    spin=G.Ticks*.55f;
                    distance=G.Ticks%240<120?.48f:2.25f;
                    DrawView(1f/30);
                    pointer=lens.WorldToScreenPoint(link?locks[G.Links].position:mark.position);
                    float x=pointer.x/Screen.width,y=pointer.y/Screen.height;
                    bool blocked=pointer.z<0 || x<0 || x>1 || y<0 || y>1 ||
                        (x>.79f && (y<.19f || y>.86f)) || x<.21f && y<.19f ||
                        (x<.16f && y>.19f && y<.45f) ||
                        (Mathf.Abs(x-.5f)<.24f && (y>.896f || y<.12f));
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
            Debug.Log("DIRECT COMPLETE "+G.Ticks+" checks "+projected+" blocked "+occluded+" missed "+missed);
            Application.Quit(occluded+missed==0?0:3);
        }
        void CaptureTick(){}
    }
}
#endif
