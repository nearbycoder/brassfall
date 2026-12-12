using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace Brassfall
{
    public partial class Session : MonoBehaviour
    {
        enum Page {Title, Play, Workshop, Pause, Guide, Reset, Locker, Settings}
        Page page,back;
        Record record;
        RangeRun G=>record.Game;
        bool motion,audioOn,auto,pointMode,drive,saveError,hasSave;
        bool mobile=>Application.isMobilePlatform || touchSeen;
        bool touchSeen, pendingFire;
        float sensitivity,accum,saveTimer;
        string path;
        V pointer;
        int previewGun;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartGame(){new GameObject("Brassfall").AddComponent<Session>();}
        void Awake()
        {
            path=Path.Combine(Application.persistentDataPath,"sortie.dat");
            audioOn=PlayerPrefs.GetInt("sound",1)==1;
            motion=PlayerPrefs.GetInt("motion",1)==1;
            auto=PlayerPrefs.GetInt("automatic",1)==1;
            pointMode=PlayerPrefs.GetInt("point",Application.platform==RuntimePlatform.WebGLPlayer?1:0)==1;
            sensitivity=PlayerPrefs.GetFloat("sensitivity",1.2f);
            LoadOptions();
            SetupType(); CreateView();
#if BRASS_CAPTURE
            ApplyVideo(false);
#else
            ApplyVideo(resolution!=0 || fullscreen);
#endif
            Load();
            Show(Page.Title); DrawView(0);
#if BRASS_CAPTURE
            StartProof();
#endif
        }
        void Load()
        {
            foreach(var file in new[]{path,path+".bak"})
            {
                if(!File.Exists(file))continue;
                try { record=Record.Read(File.ReadAllBytes(file)); } catch(Exception){ record=null; }
                if(record!=null){hasSave=true;break;}
                saveError=true;
            }
            SetRecord(record??new Record());
        }
        void SetRecord(Record r)
        {
            record=r;G.OnCue=Effects;
            yaw=pitch=spin=kick=glint=aim=0;distance=1f;
            Array.Clear(hits,0,hits.Length);
            foreach(var spot in impacts)spot.gameObject.SetActive(false);
            foreach(var f in particles){f.age=0;f.item.gameObject.SetActive(false);}
        }
        void SaveRun()
        {
#if BRASS_CAPTURE
            if(proof)return;
#endif
            if(!hasSave && G.Ticks==0)return;
            try
            {
                File.WriteAllBytes(path+".tmp",record.Save());
                if(File.Exists(path))
                {
                    if(!saveError)File.Copy(path,path+".bak",true);
                    File.Delete(path);
                }
                File.Move(path+".tmp",path);
                saveError=false;hasSave=true;saveTimer=0;
#if UNITY_WEBGL && !UNITY_EDITOR
                SyncBrassfall();
#endif
            }
            catch(Exception e){saveError=true;Debug.LogWarning(e.Message);}
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void SyncBrassfall();
#endif
        void OnApplicationQuit()=>SaveRun();
        void OnApplicationPause(bool paused)
        {
            if(!paused)return;
#if BRASS_CAPTURE
            if(proof)return;
#endif
            if(page==Page.Play && Live)Pause();
            else if(page!=Page.Title)SaveRun();
            if(page==Page.Settings)StoreOptions();
        }
        void OnApplicationFocus(bool focused)
        {
#if BRASS_CAPTURE
            if(proof)return;
#endif
            if(!focused)Pause();
        }
        void Pause(){if(page==Page.Play && Live){Show(Page.Pause);SaveRun();}}
        bool Live=>G.State==Phase.Active || G.State==Phase.Interlock;
        bool Direct=>mobile || pointMode;
        void Show(Page next)
        {
            if(page==Page.Settings && next!=page)StoreOptions();
            if(next==Page.Workshop || next==Page.Locker)SaveRun();
            opened=Time.unscaledTime;
            page=next;
            bool playing=page==Page.Play && Live;
            Cursor.lockState=playing && !Direct?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!playing;
            if(!playing || Direct)yaw=pitch=0;
            drive=pendingFire=false;
            if(next==Page.Workshop && !G.CanBuy(selectedPart))
                for(int i=0;i<8;i++)if(G.CanBuy(i)){selectedPart=i;break;}
            if(next==Page.Locker)previewGun=G.Gun;
        }
        void Advance(int id)
        {
            if(!record.Command(8+id))return;
            yaw=pitch=aim=0;intro=0;SaveRun();Show(Page.Play);
            if(G.State==Phase.Complete)Sample("Victory",.9f);
        }
        void Update()
        {
#if BRASS_CAPTURE
            if(proof){CaptureTick();return;}
#endif
            if(Input.touchCount>0)touchSeen=true;
            bool esc=Input.GetKeyDown(KeyCode.Escape);
            bool shop=Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.U);
            bool enter=Input.GetKeyDown(KeyCode.Return);
            if(page==Page.Title && enter)Show(Page.Play);
            else if(page==Page.Play)
            {
                if(Live)
                {
                    if(esc)Pause();
                    else if(shop)Show(Page.Workshop);
                    else if(Input.GetKeyDown(KeyCode.Q))Show(Page.Locker);
                }
                else if(G.State==Phase.Clear && intro<=0)
                {
                    if(enter)Advance(0);
                    else if(shop)Show(Page.Workshop);
                }
                else if(G.State==Phase.Complete && esc)Show(Page.Title);
            }
            else if(esc || (page==Page.Workshop && shop) || (page==Page.Locker && Input.GetKeyDown(KeyCode.Q)))
            {
                if(page==Page.Guide || page==Page.Reset || page==Page.Settings)Show(back);
                else Show(Page.Play);
            }
            float dt=Mathf.Min(.067f,Time.unscaledDeltaTime);
            if(page==Page.Play && Live)
            {
                bool fire=Input.GetMouseButton(0), zoom=Input.GetMouseButton(1);
                pointer=Input.mousePosition;
                float horizontal=Input.GetAxisRaw("Horizontal"),forward=Input.GetAxisRaw("Vertical");
                if(Direct)
                {
                    float x=pointer.x/Screen.width,y=pointer.y/Screen.height;
                    if(x>.79f && (y<.187f || y>.86f) || x<.21f && y<.19f)fire=false;
                    if(mobile)
                    {
                        fire=false;
                        for(int i=0;i<Input.touchCount;i++)
                        {
                            var f=Input.GetTouch(i);
                            float fx=f.position.x/Screen.width,fy=f.position.y/Screen.height;
                            if(fx<.16f && fy<.45f && fy>.19f){horizontal=fx<.08f?-1:1;continue;}
                            if(fx>.79f && (fy<.19f || fy>.86f) || fx<.21f && fy<.19f)continue;
                            pointer=f.position;fire=true;
                        }
                    }
                }
                else
                {
                    pointer=new V(Screen.width*.5f,Screen.height*.5f);
                    float s=sensitivity*(zoom?aimSpeed:1);
                    yaw=Mathf.Clamp(yaw+Input.GetAxisRaw("Mouse X")*s,-54,54);
                    pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*s*(invert?-1:1),Mathf.Max(-64,rise-87),67);
                    if(Input.GetKeyDown(KeyCode.F))yaw=pitch=0;
                }
                if(Input.GetKeyDown(KeyCode.R))record.Command(11);
                for(int i=0;i<6;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))record.Command(12+i);
                if(Input.GetKeyDown(KeyCode.Space))drive=true;
                spin-=horizontal*dt*37;
                distance=Mathf.Clamp(distance-forward*dt*.54f,.48f,2.25f);
                bob+=dt*(Mathf.Abs(horizontal)+Mathf.Abs(forward))*11;
                aim=Mathf.MoveTowards(aim,zoom && !Direct?1:0,dt*7);
                DrawView(dt);
                Point p=Sight(pointer);
                if(fire && Input.GetMouseButtonDown(0))pendingFire=true;
                accum+=dt;
                while(accum>=1f/30 && Live)
                {
                    accum-=1f/30;
                    record.Tick(p.X,p.Y,fire||pendingFire,drive||auto);drive=pendingFire=false;
                }
                if(!Live){Show(Page.Play);SaveRun();}
                if((saveTimer+=dt)>15)SaveRun();
            }
            else DrawView(dt);
        }
    }
}
