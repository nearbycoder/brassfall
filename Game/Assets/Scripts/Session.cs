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
        enum Page {Title, Play, Workshop, Pause, Guide, Reset, Locker, Settings}
        Page page,back;
        Record record;
        RangeRun G=>record.Game;
        bool motion,audioOn,auto,pointMode,drive,saveError,hasSave;
        bool mobile=>!usingPad && (Application.isMobilePlatform || touchSeen);
        bool touchSeen, pendingFire;
        float sensitivity,accum,saveTimer;
        string path;
        V pointer;
        int previewGun;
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
            crackTime=0;cutTick=-10;Array.Clear(cuts,0,cuts.Length);seenLayer=-1;seamClock=0;grainCount=0;pulseTick=-99;record=r;G.OnCue=Effects;
            spawnLevel=0;dropTick=-1;kick=glint=aim=0;notice=null;stampUntil=0;supportTime=0;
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
        bool Live=>G.State==Phase.Active || G.State==Phase.Interlock;
        void Show(Page next)
        {
            if(page==Page.Settings && next!=page)StoreOptions();
            if(next==Page.Workshop || next==Page.Locker)SaveRun();
            opened=Time.unscaledTime;
            page=next;
            ResetFocus();
            CapturePointer();
            ClearHands();
            drive=pendingFire=false;
            if(next==Page.Workshop && G.Pinned>=0)selectedPart=G.Pinned;
            else if(next==Page.Workshop && !G.CanBuy(selectedPart))
                for(int i=0;i<8;i++)if(G.CanBuy(i)){selectedPart=i;break;}
            if(next==Page.Locker)previewGun=G.Gun;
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
        void ResetCampaign()
        {
            SetRecord(new Record());hasSave=true;SaveRun();Show(Page.Play);
        }
        void Advance(int id)
        {
            if(!record.Command(8+id))return;
            crackTime=0;cutTick=-10;Array.Clear(cuts,0,cuts.Length);seenLayer=-1;seamClock=0;grainCount=0;stampUntil=0;intro=0;Array.Clear(hits,0,hits.Length);SaveRun();Show(Page.Play);
            if(G.State==Phase.Complete)Sample("Victory",.9f);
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
            ReadPad();
            bool esc=Pressed(Key.Escape) || Down(KeyPad.East) || Down(KeyPad.Menu);
#if UNITY_WEBGL && !UNITY_EDITOR
            if(page==Page.Play && Live && freeLook)
            {
                bool captured=BrassPointer()==1;
                if(webCaptured && !captured)esc=true;
                webCaptured=captured;
            }
#endif
            bool shop=Pressed(Key.Tab) || Pressed(Key.U);
            bool locker=Pressed(Key.Q) || Down(KeyPad.North);
            shop|=Down(KeyPad.View) || (page==Page.Play && Live && Down(KeyPad.Up));
            bool enter=Pressed(Key.Enter);
            if(usingPad && !(page==Page.Play && Live) && !esc && !shop && !locker)
            {
                PadMenu();
                DrawView(Mathf.Min(.067f,Time.unscaledDeltaTime));
                return;
            }
            if(page==Page.Title){if(enter || Down(KeyPad.Menu))Show(Page.Play);}
            else if(page==Page.Play)
            {
                if(Live)
                {
                    if(esc)Pause();
                    else if(shop)Show(Page.Workshop);
                    else if(locker)Show(Page.Locker);
                }
                else if(G.State==Phase.Clear && intro<=0)
                {
                    if(enter)Advance(0);
                    else if(shop)Show(Page.Workshop);
                }
                else if(G.State==Phase.Complete && esc)Show(Page.Title);
            }
            else if(esc || (page==Page.Workshop && shop) || (page==Page.Locker && locker))
            {
                if(page==Page.Guide || page==Page.Reset || page==Page.Settings)Show(back);
                else Show(Page.Play);
            }
            float dt=Mathf.Min(.067f,Time.unscaledDeltaTime);
            if(page==Page.Play && Live)
            {
                if(spawnLevel!=G.Level)DrawView(0);
                PlayInput(dt,out bool fire);
                if(Pressed(Key.X))InstallPart(G.Pinned);
                if(Pressed(Key.R))record.Command(11);
                for(int i=0;i<6;i++)if(Pressed((Key)((int)Key.Digit1+i)))record.Command(12+i);
                DrawView(dt);
                Point p=Sight(pointer);
                int orders=G.OrderMask;
                accum+=dt;
                while(accum>=1f/30 && Live)
                {
                    accum-=1f/30;
                    record.Tick(p.X,p.Y,fire||pendingFire,drive||auto);drive=pendingFire=false;
                }
                if(Live)RecoverAtFeet();
                CheckOrders(orders);
                if(!Live){Show(Page.Play);SaveRun();}
                if((saveTimer+=dt)>15)SaveRun();
            }
            else DrawView(dt);
        }
    }
}
