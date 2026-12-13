#if BRASS_CAPTURE
using System;
using System.Collections;
using System.IO;
using System.Collections.Generic;
using TouchPhase=UnityEngine.InputSystem.TouchPhase;
using InputSystem=UnityEngine.InputSystem.InputSystem;
using Gamepad=UnityEngine.InputSystem.Gamepad;
using GamepadButton=UnityEngine.InputSystem.LowLevel.GamepadButton;
using GamepadState=UnityEngine.InputSystem.LowLevel.GamepadState;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static Brassfall.RangeRun;

namespace Brassfall
{
    // Included only in the local QA player. Never changes the player's save or settings.
    public partial class Session
    {
        bool proof,clean,auditAudio,testingPad;
        string folder,scenario;
        static string Flag(string name)=>Environment.GetEnvironmentVariable("BRASS_"+name);
        void StartProof()
        {
            folder=Flag("PROOF");
            if(string.IsNullOrEmpty(folder))return;
            Directory.CreateDirectory(folder);
            proof=true;Application.runInBackground=true;
            auditAudio=Flag("AUDIO")=="1";audioOn=auditAudio;
            pointMode=false;touchSeen=Flag("DIRECT")=="1";leftFire=Flag("LEFT")=="1";
            motion=Flag("STILL")!="1";
            auto=true;showHints=showOrders=showNumbers=true;
            scenario=Flag("TEST")??"run";
            SetRecord(new Record());hasSave=false;
            StartCoroutine(Captures());
        }
        void Check(bool result,string message)
        {
            if(result)return;
            Debug.LogError("PROOF ERROR "+message);
            Application.Quit(2);
            throw new InvalidOperationException(message);
        }
        IEnumerator Shot(string name,bool ease=true)
        {
            if(ease){opened=paperTime=swapTime=Time.unscaledTime-1;DrawView(0);}
            yield return new WaitForEndOfFrame();
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder,name+".png"),image.EncodeToPNG());
            Destroy(image);
        }
        IEnumerator Captures()
        {
            yield return null;
            yield return null;
            if(scenario=="run" || scenario=="walk"){yield return RunYard();yield break;}
            if(scenario=="closeup" || scenario=="cover" || scenario=="film" || scenario=="gallery" || scenario=="teaser"){yield return Promo();yield break;}
            if(scenario=="inventory"){yield return InventoryTest();yield break;}
            if(scenario=="opening"){yield return OpeningProfiles();yield break;}
            if(scenario=="rebound"){yield return ReboundTest();yield break;}
            if(scenario=="route"){yield return MapTest();yield break;}
            if(scenario=="pad"){yield return VerifyPad();Application.Quit();yield break;}
            if(scenario=="stress"){yield return StressParticles();yield break;}
            if(scenario=="audio"){yield return Listen();yield break;}
            if(scenario=="impact"){yield return ImpactTrial();yield break;}
            Show(Page.Title);
            yield return Shot("title");
            StartOrResume();
            yield return Shot("starter");
            StartWith(0);
            DrawView(0);
            bool direct=mobile;
            yield return Shot("first");
            Show(Page.Workshop);
            Check(page==Page.Play && !G.AtVendor,"remote purchase blocked");
            DrawView(0);
            yield return Shot("waypoint");
            V destination=ConsolePoint+new V(.78f,0,-1.30f);
            for(int i=0;i<30 && V.Distance(feet,destination)>.15f;i++){
                V v=Q.Euler(0,-yaw,0)*(destination-feet);
                Walk(new Vector2(v.x,v.z).normalized,false,false,false,1f/30);
                record.Tick(0,0,false,true);DrawView(1f/30);
            }
            Check(AtMachine,"could not walk to vendor");
            LookAt(Cabinet+V.up*1.6f);DrawView(0);
            yield return Shot("counter");
            findCore=true;DrawView(0);
            for(int i=0;i<332;i++){
                Point p=G.Mark;
                record.Tick(p.X,p.Y,true,true);
                DrawView(1f/30);
                if(i==2)yield return Shot("recoil");
                if(i==96)yield return Shot("hits");
            }
            DrawView(0);
            Show(Page.Workshop);
            Check(Serving,"serve at booth");
            for(int i=0;i<5;i++){SelectTab(i);yield return Shot(new[]{"picks","ranks","catalog","modes","perks"}[i]);}
            SelectTab(2);shelfList=true;
            yield return Shot("shelves");
            Show(Page.Play);Show(Page.Locker);
            yield return Shot("armory");
            Show(Page.Pause);
            yield return Shot("pause");
            back=Page.Pause;Show(Page.Map);
            yield return Shot("growth");
            Show(Page.Guide);
            yield return Shot("guide");
            Show(Page.Settings);
            for(tab=0;tab<tabs.Length;tab++)yield return Shot("settings"+tab);
            tab=0;Show(Page.Play);
            Debug.Log((direct?"DIRECT":"PROOF")+" COMPLETE "+G.Ticks);
            Application.Quit();
        }
        IEnumerator Listen()
        {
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
            Ensure(page==Page.Starter,"starter prompt");
            yield return Tap(GamepadButton.DpadRight);
            yield return Tap(GamepadButton.South);
            Ensure(page==Page.Play && G.Gun==1 && !freeLook && !mobile,"enter yard");
            V before=feet;float heading=yaw;
            yield return Send(new GamepadState(GamepadButton.South,GamepadButton.LeftStick){
                leftStick=Vector2.right,rightStick=new Vector2(.8f,.02f),rightTrigger=1,leftTrigger=1},12);
            Ensure(feet.y>0 && (feet-before).magnitude>.05f && aim>0 && heading!=yaw && G.Shots>0,"paired sticks and triggers");
            yield return Shot("padPlay");
            for(int j=0;j<480 && (G.Stock==0 || G.Chips==0);j++){
                var m=G.Mark;
                record.Tick(m.X,m.Y,true,true);
            }
            yield return Tap(GamepadButton.DpadUp);
            Ensure(page==Page.Play && Guiding && !InRange && !G.AtVendor,"locate without buying");
            int frames=0;
            while(page==Page.Play && frames++<240)yield return Send(new GamepadState{leftStick=Vector2.up});
            yield return Send(default);
            Ensure(Serving && shopTab==0,"arrived using stick");
            yield return Shot("padPicks");
            yield return Tap(GamepadButton.South);
            Ensure(G.Fitted==1,"controller fitted mod");
            yield return Tap(GamepadButton.RightShoulder);
            int beforeRanks=G.Ranks;
            yield return Tap(GamepadButton.South);
            Ensure(G.Ranks==beforeRanks+1,"controller bought rank");
            yield return Tap(GamepadButton.DpadDown);
            yield return Tap(GamepadButton.West);
            Ensure(page==Page.Workshop && G.Pinned==1,"pin");
            yield return Shot("padShop");
            yield return Tap(GamepadButton.RightShoulder);
            int beforeShelf=shelf;
            yield return Tap(GamepadButton.DpadRight);
            Ensure(shelf!=beforeShelf && shopTab==2,"browse catalog");
            yield return Tap(GamepadButton.RightShoulder);
            yield return Tap(GamepadButton.DpadDown);
            yield return Tap(GamepadButton.South);
            Ensure(G.Mode==1,"mode change");
            yield return Tap(GamepadButton.East);
            Ensure(!G.AtVendor,"leave");
            yield return Tap(GamepadButton.North);
            yield return Tap(GamepadButton.DpadDown);
            Ensure(page==Page.Locker && previewGun==2,"armory");
            Ensure(batch.Ready,"particle batch after inspection");
            yield return Tap(GamepadButton.East);
            yield return Tap(GamepadButton.Start);
            Ensure(page==Page.Pause,"pause");
            yield return Tap(GamepadButton.DpadDown);
            yield return Tap(GamepadButton.South);
            Ensure(page==Page.Loadout && loadTab==0 && !G.AtVendor,"loadout");
            yield return Tap(GamepadButton.RightShoulder);
            Ensure(activeCount==1 && loadTab==1,"active mods");
            yield return Tap(GamepadButton.RightShoulder);
            yield return Tap(GamepadButton.South);
            Ensure(!shelfList && loadTab==2 && G.Owns(shelf*12+selection),"read owned mod");
            yield return Tap(GamepadButton.South);
            Ensure(shelfList && !Serving,"back to inventory");
            yield return Tap(GamepadButton.East);
            Ensure(page==Page.Pause,"loadout back");
            yield return Tap(GamepadButton.South);
            Ensure(page==Page.Play,"resume");
            InputSystem.RemoveDevice(device);
            yield return null;yield return null;
            Ensure(page==Page.Pause && !usingPad,"disconnect");
            testingPad=false;tab=0;
            if(errors>0){Application.Quit(15);yield break;}
            Debug.Log("GAMEPAD VERIFIED settings, damage, particle limits, smoke, play, dead zone, sticks, jump, zoom, fire, arrival, mod, rank, pin, catalog, mode, armory, pause, loadout, resume, disconnect");
        }
    }
}
#endif
