using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using Touches=UnityEngine.InputSystem.EnhancedTouch.Touch;
using V=UnityEngine.Vector3;

namespace Brassfall
{
    public partial class Session : MonoBehaviour
    {
        enum Page {Title, Starter, Play, Workshop, Pause, Guide, Reset, Locker, Settings, Map, Loadout}
        Page page,back;
        Record record;
        RangeRun G=>record.Game;
        bool motion,audioOn,auto,pointMode,drive,saveError,hasSave;
        bool mobile=>!usingPad && (Application.isMobilePlatform || touchSeen);
        bool touchSeen, pendingFire;
        float sensitivity,accum,saveTimer;
        string path;
        V pointer;
        int previewGun,unseenGun=-1;
        bool HasNewGun=>unseenGun>=0 && unseenGun!=G.Gun;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartGame(){new GameObject("Brassfall").AddComponent<Session>();}
        void Awake()
        {
            UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.Enable();
            path=Path.Combine(Application.persistentDataPath,"sortie.dat");
            audioOn=PlayerPrefs.GetInt("sound",1)==1;
            motion=PlayerPrefs.GetInt("motion",1)==1;
            auto=PlayerPrefs.GetInt("automatic",1)==1;
            pointMode=PlayerPrefs.GetInt("cursorAim",0)==1;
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
            record=r;G.OnCue=Effects;ResetDebris();Settle();
            intro=accum=chipUntil=purchaseGlow=0;guideUntil=0;stockVersion=-1;
            unseenGun=G.MaxGun>2 && G.Gun<G.MaxGun && (G.Growth<=5 || G.Fitted==0)?G.MaxGun:-1;
            trailing=(float)G.Integrity;lastNearby=false;
            foreach(var f in wreck){f.age=0;f.item.gameObject.SetActive(false);}
            spawned=false;panelOffset=null;dropTick=-1;kick=glint=aim=0;notice=null;stampUntil=0;supportTime=0;
            Array.Clear(hits,0,hits.Length);ticker=0;strikeTick=faultTick=-1;
            foreach(var spot in impacts)spot.gameObject.SetActive(false);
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
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void BrassCapture();
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern int BrassPointer();
        bool webCaptured;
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
        bool Live=>G.State==Phase.Active || G.State==Phase.Shatter;
        void Show(Page next)
        {
            if(next==Page.Workshop){
                if(page!=Page.Play || !Live)return;
                if(!InRange){LocateVendor();return;}
                if(!AtMachine || !record.Visit(feet.x,feet.z))return;
                OpenVendor();
            }
            if(page==Page.Workshop && next!=page){
                G.Leave();EndVisit();SaveRun();
                if(next==Page.Play)findCore=true;
            }
            if(next==Page.Locker && G.State!=Phase.Active)return;
            if(page==Page.Locker && next!=page)unseenGun=-1;
            if(page==Page.Settings && next!=page)StoreOptions();
            if(next!=Page.Play)guideUntil=0;
            if(next==Page.Workshop || next==Page.Locker)SaveRun();
            opened=Time.unscaledTime;
            page=next;
            if(page==Page.Play && Live)keyboardMenu=false;
            ResetFocus();
            CapturePointer();
            ClearHands();
            drive=pendingFire=false;
            if(next==Page.Loadout)OpenLoadout();
            if(next==Page.Locker)previewGun=HasNewGun?unseenGun:G.Gun;
        }
        void CapturePointer()
        {
            bool playing=page==Page.Play && Live;
            Cursor.lockState=playing && freeLook?CursorLockMode.Locked:CursorLockMode.None;
#if UNITY_WEBGL && !UNITY_EDITOR
            webCaptured=false;
            if(playing && freeLook)BrassCapture();
#endif
            Cursor.visible=!playing && !usingPad;
        }
        void StartOrResume()=>Show(hasSave?Page.Play:Page.Starter);
        void ResetCampaign()=>Show(Page.Starter);
        void StartWith(int gun)
        {
            if(page!=Page.Starter || gun<0 || gun>2)return;
            SetRecord(new Record());
            if(gun!=0)record.Command(12+gun);
            hasSave=true;SaveRun();Show(Page.Play);
        }
        void SwitchGun(int id)
        {
            if(id>=0 && id<=G.MaxGun && record.Command(12+id)){
                if(id==unseenGun)unseenGun=-1;
                SaveRun();
            }
        }
        static bool Pressed(Key key)=>Keyboard.current!=null && Keyboard.current[key].wasPressedThisFrame;
        void LateUpdate()
        {
            DrawGrains();
            UpdateAudio();
        }
        void Update()
        {
#if BRASS_CAPTURE
            if(proof && !testingPad)return;
#endif
            if(Touches.activeTouches.Count>0 && !touchSeen){
                touchSeen=true;Cursor.lockState=CursorLockMode.None;
            }
            ReadPad();ReadMenuKeys();
            bool esc=Pressed(Key.Escape) || Down(KeyPad.East) || Down(KeyPad.Menu);
#if UNITY_WEBGL && !UNITY_EDITOR
            if(page==Page.Play && Live && freeLook)
            {
                bool captured=BrassPointer()==1;
                if(webCaptured && !captured)esc=true;
                webCaptured=captured;
            }
#endif
            bool shop=Pressed(Key.Tab) || Pressed(Key.U) || (page==Page.Play && Pressed(Key.X));
            bool locker=Pressed(Key.Q) || Down(KeyPad.North);
            shop|=Down(KeyPad.View) || (page==Page.Play && Live && (Down(KeyPad.Up) || Down(KeyPad.Down)));
            bool enter=Pressed(Key.Enter);
            if(MenuFocus && !(page==Page.Play && Live) && !esc && !shop && !locker)
            {
                PadMenu();
                DrawView(Mathf.Min(.067f,Time.unscaledDeltaTime));
                return;
            }
            if(page==Page.Title){if(enter || Down(KeyPad.Menu))StartOrResume();}
            else if(page==Page.Play)
            {
                if(Live)
                {
                    if(esc)Pause();
                    else if(shop)Show(Page.Workshop);
                    else if(locker)Show(Page.Locker);
                }
                else if(G.State==Phase.Complete && esc)Show(Page.Title);
            }
            else if(esc || (page==Page.Workshop && shop) || (page==Page.Locker && locker))
            {
                if(page==Page.Starter)Show(Page.Title);
                else if(page==Page.Loadout)Show(Page.Pause);
                else if(page==Page.Guide || page==Page.Reset || page==Page.Settings || page==Page.Map)Show(back);
                else Show(Page.Play);
            }
            float dt=Mathf.Min(.067f,Time.unscaledDeltaTime);
            if(page==Page.Play && Live)
            {
                if(!spawned)DrawView(0);
                PlayInput(dt,out bool fire);
                if(fire || pendingFire || findCore)guideUntil=0;
                if(TryArrival()){DrawView(0);return;}
                if(Pressed(Key.R))record.Command(11);
                for(int i=0;i<6;i++)if(Pressed((Key)((int)Key.Digit1+i)))SwitchGun(i);
                DrawView(dt);
                Point p=Sight(pointer);
                int orders=G.OrderMask,growth=G.Growth;
                accum+=dt;
                while(accum>=1f/30 && Live)
                {
                    accum-=1f/30;
                    record.Tick(p.X,p.Y,fire||pendingFire,drive||auto);drive=pendingFire=false;
                }
                if(Live)RecoverAtFeet();
                if(G.Growth==growth)CheckOrders(orders);else SaveRun();
                if(!Live){Show(Page.Play);SaveRun();Sample("Victory",.9f);}
                if((saveTimer+=dt)>15)SaveRun();
            }
            else DrawView(dt);
        }
    }
}
