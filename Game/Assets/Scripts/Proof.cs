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
        bool proof,clean;
        string folder;
        void StartProof()
        {
            folder=Environment.GetEnvironmentVariable("BRASS_PROOF");
            if(string.IsNullOrEmpty(folder))return;
            proof=true;Application.runInBackground=true; audioOn=false;
            SetRecord(new Record());hasSave=false;
            StartCoroutine(Captures());
        }
        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var photo=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder,name+".png"),photo.EncodeToPNG());Destroy(photo);
        }
        IEnumerator Captures()
        {
            for(int i=0;i<14;i++)yield return null;
            yield return Shot("title");
            clean=true;SetGun(2,true);
            arm.localPosition=new V(.435f,-.16f,.73f);
            arm.localRotation=Quaternion.Euler(-17,-61,-10);
            lens.transform.rotation=Quaternion.Euler(-5,-17,0);
            yield return Shot("hero");
            arm.localPosition=new V(.52f,-.11f,.795f);
            arm.localRotation=Quaternion.Euler(-22,-60,-8);
            yield return Shot("banner");
            clean=false;currentGun=-1;Show(Page.Play);
            for(int i=0;i<6;i++)
            {
                SetGun(i,true);clean=true;
                lens.clearFlags=CameraClearFlags.SolidColor;lens.backgroundColor=Art.Hex("14212b");lens.cullingMask=0;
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
                    intro=0;DrawView(0);
                    if(first){yield return Shot("debrief");first=false;}
                    Advance(0);
                    if(G.State==Phase.Draft)
                    {
                        if(!draftShot){yield return Shot("draft");draftShot=true;}
                        Advance(0);
                    }
                }
                if(G.Ticks>240000){Debug.LogError("Proof stalled");Application.Quit(5);yield break;}
                for(int i=0;i<90 && Live;i++)
                {
                    if(G.Ticks%180==0 || G.RoundTicks==0)
                        foreach(int j in new[]{0,1,3,5,4,2,6,7})while(record.Command(j)){}
                    var p=G.State==Phase.Interlock?G.Lock(G.Links):G.Mark;
                    bool show=G.RoundTicks>110 && G.Level!=lastLevel && G.State==Phase.Active && G.Rest==0 && G.Reload==0;
                    bool look=show || G.Ticks%23==0;
                    if(G.RoundTicks<155)DrawView(1f/30);
                    if(look)
                    {
                        spin=G.Level==1?0:(G.Level*11)%90;
                        DrawView(.05f);
                        V dir=deck.InverseTransformDirection(At(p)-lens.transform.position);
                        yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
                        pitch=-Mathf.Atan2(dir.y,new Vector2(dir.x,dir.z).magnitude)*Mathf.Rad2Deg+Mathf.Atan2(.95f,distance-2.55f)*Mathf.Rad2Deg;
                        DrawView(.06f);pointer=new V(Screen.width/2,Screen.height/2);
                        p=Sight(pointer);
                    }
                    record.Tick(p.X,p.Y,true,true);
                    if(show && kick==1 && Live)
                    {
                        lastLevel=G.Level;DrawView(.012f);
                        yield return Shot("stage"+G.Level.ToString("00"));
                        if(!shopShot){page=Page.Workshop;yield return Shot("shop");page=Page.Play;shopShot=true;}
                    }
                    if(!lockShot && G.State==Phase.Interlock)
                    {
                        yaw=pitch=0;DrawView(.2f);yield return Shot("locks");lockShot=true;
                    }
                }
                DrawView(.22f);yield return null;
            }
            Debug.Log("PROOF COMPLETE "+G.Ticks+" ticks "+G.Shots+" shots");
            yield return Shot("complete");
            Application.Quit();
        }
        void CaptureTick(){}
    }
}
#endif
