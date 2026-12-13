using UnityEngine;
using Touches=UnityEngine.InputSystem.EnhancedTouch.Touch;
using UnityEngine.InputSystem;

namespace Brassfall
{
    public partial class Session
    {
        // Standard gamepad positions, shared by the browser and native adapters.
        enum KeyPad { South,East,West,North,LB,RB,LT,RT,View,Menu,LS,RS,Up,Down,Left,Right }
        struct PadFrame
        {
            public int keys;
            public Vector2 move,look;
            public void Set(KeyPad key,bool down){if(down)keys|=1<<(int)key;}
            public bool Held(KeyPad key)=>(keys & (1<<(int)key))!=0;
        }
        PadFrame pad;
        bool usingPad,padInvert,padOnline;
        Vector2 rawMove,rawLook;
        float padSpeed,padDead,padZoom,nextRepeat;
        int padPressed,menuRow,repeatAxis,adjust,openingAxis;
        bool Down(KeyPad key)=>(padPressed & (1<<(int)key))!=0;
        bool keyboardMenu;
        bool MenuFocus=>usingPad || keyboardMenu;
        bool Focused(int row)=>MenuFocus && menuRow==row;
        int KeyAxis()
        {
            var keys=Keyboard.current;
            if(keys==null)return 0;
            return keys.upArrowKey.isPressed?-1:keys.downArrowKey.isPressed?1:
                keys.leftArrowKey.isPressed?-2:keys.rightArrowKey.isPressed?2:0;
        }
        void ReadMenuKeys()
        {
            if(usingPad || (page==Page.Play && Live) || Touches.activeTouches.Count>0){
                keyboardMenu=false;return;
            }
            if(Mouse.current!=null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.delta.ReadValue().sqrMagnitude>4))
                keyboardMenu=false;
            if(KeyAxis()!=0 || Pressed(Key.Enter) || Pressed(Key.NumpadEnter) ||
                ((page==Page.Workshop || page==Page.Loadout || page==Page.Settings) && (Pressed(Key.PageUp) || Pressed(Key.PageDown))) ||
                ((page==Page.Workshop || page==Page.Loadout) && Pressed(Key.X)))keyboardMenu=true;
        }
        Vector2 Stick(Vector2 raw)
        {
            float length=raw.magnitude;
            return length<=padDead?Vector2.zero:raw*(Mathf.InverseLerp(padDead,1,length)/length);
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern int BrassReadPad([System.Runtime.InteropServices.Out]float[] sticks);
        readonly float[] sticks=new float[4];
#else
        Gamepad activePad;
#endif
        bool SamplePad(out PadFrame state)
        {
            state=default;
#if UNITY_WEBGL && !UNITY_EDITOR
            int mask=BrassReadPad(sticks);
            if(mask<0)return false;
            state.keys=mask;
            state.move=Stick(rawMove=new Vector2(sticks[0],-sticks[1]));
            state.look=Stick(rawLook=new Vector2(sticks[2],-sticks[3]));
#else
            if(activePad!=null && (!activePad.added || !activePad.enabled)){
                activePad=null;
                if(usingPad)return false;
            }
            var p=Gamepad.current;
            if(p==null || !p.enabled)return false;
            activePad=p;
            state.move=Stick(rawMove=p.leftStick.ReadUnprocessedValue());
            state.look=Stick(rawLook=p.rightStick.ReadUnprocessedValue());
            state.Set(KeyPad.South,p.buttonSouth.isPressed);state.Set(KeyPad.East,p.buttonEast.isPressed);
            state.Set(KeyPad.West,p.buttonWest.isPressed);state.Set(KeyPad.North,p.buttonNorth.isPressed);
            state.Set(KeyPad.LB,p.leftShoulder.isPressed);state.Set(KeyPad.RB,p.rightShoulder.isPressed);
            state.Set(KeyPad.LT,p.leftTrigger.ReadValue()>.24f);state.Set(KeyPad.RT,p.rightTrigger.ReadValue()>.24f);
            state.Set(KeyPad.View,p.selectButton.isPressed);state.Set(KeyPad.Menu,p.startButton.isPressed);
            state.Set(KeyPad.LS,p.leftStickButton.isPressed);state.Set(KeyPad.RS,p.rightStickButton.isPressed);
            state.Set(KeyPad.Up,p.dpad.up.isPressed);state.Set(KeyPad.Down,p.dpad.down.isPressed);
            state.Set(KeyPad.Left,p.dpad.left.isPressed);state.Set(KeyPad.Right,p.dpad.right.isPressed);
#endif
            return true;
        }
        void PadMode(bool enabled)
        {
            if(usingPad==enabled)return;
            usingPad=enabled;ClearHands();pendingFire=false;repeatAxis=0;
            CapturePointer();
        }
        void ReadPad()
        {
            int last=pad.keys;
            bool connected=padOnline=SamplePad(out pad);
            padPressed=pad.keys & ~last;
            if(!connected && usingPad){Pause();PadMode(false);}
            bool mouseMoved=usingPad && Mouse.current!=null && Mouse.current.delta.ReadValue().sqrMagnitude>4;
            bool clicked=Mouse.current!=null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame);
            if((mouseMoved && page!=Page.Play) || Touches.activeTouches.Count>0 || clicked ||
                (Keyboard.current!=null && Keyboard.current.anyKey.wasPressedThisFrame))PadMode(false);
            else if(padPressed!=0 || pad.look.sqrMagnitude>.01f || pad.move.sqrMagnitude>.01f)PadMode(true);
            if(!usingPad)padPressed=0;
        }
        void PadPlay(float dt,out bool fire)
        {
            bool zoom=pad.Held(KeyPad.LT);
            fire=pad.Held(KeyPad.RT);
            pendingFire|=Down(KeyPad.RT);
            float rate=dt*196*padSpeed*(zoom?padZoom:1)*Mathf.Lerp(.26f,1,pad.look.magnitude);
            yaw=Mathf.Repeat(yaw+pad.look.x*rate+180,360)-180;
            pitch=Mathf.Clamp(pitch-pad.look.y*rate*.81f*(padInvert?-1:1),-89,89);
            if(Down(KeyPad.RS))findCore=true;
            if(Down(KeyPad.Right))drive=true;
            if(Down(KeyPad.West))record.Command(11);
            int cycle=Down(KeyPad.RB)?1:Down(KeyPad.LB)?-1:0;
            if(cycle!=0 && G.MaxGun>0)SwitchGun((G.Gun+cycle+G.MaxGun+1)%(G.MaxGun+1));
            Walk(pad.move,pad.Held(KeyPad.LS),Down(KeyPad.South),zoom,dt);
        }
        static int Wrap(int value,int count)=>(value+count)%count;
        void ResetFocus()
        {
            // Holding Up to enter the workshop must not move selection on the next frame.
            openingAxis=MenuFocus?Direction():0;
            repeatAxis=adjust=0;
            menuRow=page==Page.Map?G.Zone:0;
        }
        int Direction()
        {
            if(keyboardMenu)return KeyAxis();
            int axis=pad.Held(KeyPad.Up)?-1:pad.Held(KeyPad.Down)?1:pad.Held(KeyPad.Left)?-2:pad.Held(KeyPad.Right)?2:0;
            if(axis==0){
                Vector2 d=pad.move;
                if(Mathf.Abs(d.y)>.48f && Mathf.Abs(d.y)>=Mathf.Abs(d.x))axis=d.y>0?-1:1;
                else if(Mathf.Abs(d.x)>.48f)axis=d.x>0?2:-2;
            }
            return axis;
        }
        int Navigate()
        {
            int axis=Direction();
            if(openingAxis!=0 && axis==openingAxis)return 0;
            openingAxis=0;
            bool first=repeatAxis!=axis;
            repeatAxis=axis;
            if(axis==0 || (!first && Time.unscaledTime<nextRepeat))return 0;
            nextRepeat=Time.unscaledTime+(first?.33f:.12f);
            return axis;
        }
        // Menu input is consumed once per update, independently of IMGUI repaint frequency.
        void PadMenu()
        {
            int step=Navigate();
            int dir=System.Math.Sign(step);
            bool accept=keyboardMenu?Pressed(Key.Enter)||Pressed(Key.NumpadEnter):Down(KeyPad.South);
            bool alternate=keyboardMenu?(page==Page.Workshop || page==Page.Loadout) && Pressed(Key.X):Down(KeyPad.West);
            int shoulder=Down(KeyPad.RB)?1:Down(KeyPad.LB)?-1:0;
            if(keyboardMenu && (page==Page.Settings || page==Page.Loadout || page==Page.Workshop))shoulder=Pressed(Key.PageDown)?1:Pressed(Key.PageUp)?-1:0;
            if(usingPad && page==Page.Locker)rollView+=pad.look.x*Time.unscaledDeltaTime*150;
            if(page==Page.Locker && ((keyboardMenu && Pressed(Key.R)) || Down(KeyPad.RS)))rollView=0;
            if(keyboardMenu && page==Page.Locker && Mathf.Abs(step)==2){
                rollView+=dir*15;return;
            }
            if(dir==0 && !accept && shoulder==0 && !alternate)return;
            Sample("Click",.43f,true);
            switch(page)
            {
                case Page.Title:
                    menuRow=Wrap(menuRow+dir,hasSave?5:4);
                    if(accept){back=page;if(menuRow==0)StartOrResume();else Show(menuRow==1?Page.Guide:menuRow==2?Page.Settings:menuRow==3?Page.Map:Page.Reset);}
                    break;
                case Page.Starter:
                    menuRow=Wrap(menuRow+dir,3);
                    if(accept)StartWith(menuRow);
                    break;
                case Page.Pause:
                    menuRow=Wrap(menuRow+dir,6);
                    if(accept){
                        back=page;
                        if(menuRow==5)SaveRun();
                        Show(menuRow==0?Page.Play:menuRow==1?Page.Loadout:menuRow==2?Page.Settings:
                            menuRow==3?Page.Guide:menuRow==4?Page.Map:Page.Title);
                    }
                    break;
                case Page.Loadout:
                    LoadoutInput(step,shoulder,accept,alternate);
                    break;
                case Page.Map:
                    menuRow=Wrap(menuRow+dir,RangeRun.Zones.Length);
                    if(accept)Show(back);
                    break;
                case Page.Guide:
                    menuRow=Wrap(menuRow+dir,lessons.Length);
                    if(accept)Show(back);
                    break;
                case Page.Reset:
                    if(Mathf.Abs(step)==2)menuRow=1-menuRow;
                    if(accept){if(menuRow==0)Show(back);else ResetCampaign();}
                    break;
                case Page.Play:
                    if(accept && G.State==Phase.Complete)Show(Page.Title);
                    break;
                case Page.Workshop:
                    ShopInput(step,shoulder,accept,alternate);
                    break;
                case Page.Locker:
                    previewGun=Wrap(previewGun+(shoulder!=0?shoulder:dir),6);
                    if(accept)EquipPreview();
                    break;
                case Page.Settings:
                    if(shoulder!=0){tab=Wrap(tab+shoulder,tabs.Length);menuRow=0;adjust=0;break;}
                    if(alternate){ResetTab();break;}
                    if(Mathf.Abs(step)==1){
                        do menuRow=Wrap(menuRow+dir,7);while(!HasSetting(menuRow));
                    }
                    if(Mathf.Abs(step)==2 || accept)adjust=accept?1:dir;
                    break;
            }
        }
        void FocusFrame(Rect r)
        {
            Box(r.x-6,r.y+4,4,r.height-8,SignalGreen);
            Box(r.xMax+2,r.y+4,4,r.height-8,SignalGreen);
            for(int i=0;i<2;i++){
                float top=i==0?r.y+4:r.yMax-7;
                Box(r.x-6,top,11,3,SignalGreen);Box(r.xMax-5,top,11,3,SignalGreen);
            }
        }
        void PadGuide()
        {
            if(page==Page.Title || page==Page.Pause)return;
            if(page==Page.Loadout){
                string keys=keyboardMenu?"PGUP / PGDN    TAB":"LB / RB    TAB";
                if(loadTab==1)keys+=keyboardMenu?"        ARROWS    BROWSE":"        D-PAD    BROWSE";
                if(loadTab==2)keys+=keyboardMenu?"        ENTER    SHELVES":"        A    SHELVES";
                Shadow(mid,678,keys+(keyboardMenu?"        ESC    BACK":"        B    BACK"),16,SignalGreen);
                return;
            }
            if(page==Page.Workshop){
                string extra=shopTab==0?"RESHUFFLE":shopTab==1?"PIN":shopTab==2?"NEXT SHELF":"";
                string helpKeys=keyboardMenu?"PGUP / PGDN   TAB      ENTER   SELECT":"LB / RB   TAB      A   SELECT";
                Shadow(mid,678,helpKeys+(extra!=""?"      X   "+extra:"")+(keyboardMenu?"      ESC   LEAVE":"      B   LEAVE"),16,SignalGreen);return;
            }
            if(keyboardMenu){
                string actions=page==Page.Settings?"PGUP / PGDN    TAB        LEFT / RIGHT    EDIT":
                    page==Page.Locker?"LEFT / RIGHT    TURN        R    RESET        ENTER    EQUIP":"ENTER    SELECT";
                Shadow(mid,678,"ARROWS    MOVE        "+actions+(page==Page.Play?"":"        ESC    BACK"),16,SignalGreen);
                return;
            }
            string help=page==Page.Locker?"A    EQUIP        R STICK    TURN        RS    RESET        B    BACK":
                page==Page.Settings?"LB   RB    TAB       LEFT   RIGHT    EDIT       X    RESET TAB       B    SAVE & BACK":
                page==Page.Guide?"B    BACK":page==Page.Play?"A    SELECT":"A    SELECT       B    BACK";
            Shadow(mid,678,help,16,SignalGreen);
        }
    }
}
