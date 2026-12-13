using UnityEngine;

namespace Brassfall
{
    public partial class Session
    {
        float master,musicVolume,effectsVolume,uiVolume;
        bool invert,showNumbers,showHints,flashes,showSight,showStreak;
        float crossScale,particleAmount,aimSpeed,fov,cameraShake;
        int sightTint,hitStyle,hitInk,hudLayout;
        bool FocusHud=>hudLayout==1;
        static readonly string[] hudNames={"Standard","Focus"};
        // Index zero follows the most recent unlock. The other entries pin a specific ink.
        static readonly string[] inks={"Newest","Furnace","Verdigris","Glacier","Foxglove","Blood orange","Volt","Daybreak","Black star"};
        static readonly Color[] hues={Art.Hex("ffcf40"),Art.Hex("84ffd4"),Art.Hex("8feaff"),Art.Hex("efc1ff"),Art.Hex("ff926c"),Art.Hex("d8ff66"),Art.Hex("fff4b6"),Art.Hex("fff8fe")};
        static readonly Color[] shadows={Art.Hex("e03606"),Art.Hex("097562"),Art.Hex("1964be"),Art.Hex("8426ce"),Art.Hex("aa152f"),Art.Hex("40760f"),Art.Hex("fc752c"),Art.Hex("ed3786")};
        int InkIndex=>hitInk==0?G.InkTier:Mathf.Min(hitInk-1,G.InkTier);
        Color HitInk=>hues[InkIndex];
        float hitScale;
        bool hitTags,hitSparks,showOrders,smokeOn,metalOn;
        static readonly string[] layouts={"Burst","Compact","Totals"};
        static readonly string[] colors={"Chalk","Amber","Mint","Cyan"};
        Color SightTint=>sightTint==0?Paper:sightTint==1?Gold:sightTint==2?Teal:Art.Hex("87d7ff");
        int tab,quality,resolution,limit,edges,particleLimit;
        static readonly string[] particleLimits={"Automatic","640","1,500","3,200","4,800"};
        bool fullscreen,precipitation,vsync,videoDirty;
        static readonly string[] presets={"Performance","Balanced","High","Ultra"};
        static readonly string[] screens={"Native","720p","1080p","2K  /  1440p","4K  /  2160p"};
        static readonly string[] rates={"30 FPS","60 FPS","90 FPS","120 FPS","Uncapped"};
        static readonly string[] samples={"Off","2x MSAA","4x MSAA","8x MSAA"};
        static readonly int[] heights={0,720,1080,1440,2160};
        static readonly int[] frames={30,60,90,120,-1};
        static readonly int[] multisample={0,2,4,8};
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void BrassPixels(int height);
#endif
        void ApplyVideo(bool resize)
        {
            QualitySettings.antiAliasing=multisample[edges];
            QualitySettings.vSyncCount=vsync?1:0;
            Application.targetFrameRate=frames[limit];
            QualitySettings.anisotropicFiltering=quality>1?AnisotropicFiltering.ForceEnable:AnisotropicFiltering.Enable;
            world.Weather=precipitation;
            world.Density=.25f+.25f*quality;UpdateLimit();
            if(!resize)return;
            videoDirty=false;
            int h=heights[resolution];
#if UNITY_WEBGL && !UNITY_EDITOR
            BrassPixels(h);
#elif UNITY_STANDALONE && !UNITY_EDITOR
            var display=Screen.mainWindowDisplayInfo;
            int width=h==0?display.width:h*16/9;
            int height=h==0?display.height:h;
            if(!fullscreen && h==0){width=Mathf.RoundToInt(width*.82f);height=Mathf.RoundToInt(height*.82f);}
            Screen.SetResolution(width,height,fullscreen?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
#elif !UNITY_EDITOR
            float ratio=(float)Screen.width/Screen.height;
            if(h==0)h=Mathf.Min(Display.main.systemHeight,Display.main.systemWidth);
            Screen.SetResolution(Mathf.RoundToInt(h*ratio),h,true);
#endif
        }
        void VideoPage()
        {
            if(Choose(0,"Quality",ref quality,presets))
            {
                edges=quality;precipitation=quality>0;particleAmount=.28f+.24f*quality;
                ApplyVideo(false);
            }
            if(Choose(1,"Resolution",ref resolution,screens))videoDirty=true;
#if UNITY_STANDALONE
            bool was=fullscreen;
            Switch(2,"Borderless fullscreen",ref fullscreen);
            if(was!=fullscreen)videoDirty=true;
            Switch(5,"Vertical sync",ref vsync);
#else
            Row(2,"Display");
            Right(left+511,258,266,55,Application.platform==RuntimePlatform.WebGLPlayer?"BROWSER":"DEVICE",18,Pale);
#endif
            Choose(3,"Anti-aliasing",ref edges,samples);
            Choose(4,"Frame limit",ref limit,rates);
            Switch(6,"Weather",ref precipitation);
            ApplyVideo(false);
            Txt(left,545,516,29,"RENDERING   /   "+Screen.width+" × "+Screen.height+(videoDirty?"      •      APPLY TO RESIZE":""),16,Brass);
            if(videoDirty && Button(left,581,214,58,"APPLY VIDEO",true,icon:Mark.Video))ApplyVideo(true);
        }
        static readonly string[] tabs={"Audio","Video","Controls","HUD","Effects","Damage","Gamepad"};
        float left=>mid-120;
        void LoadOptions()
        {
            cameraShake=Mathf.Clamp(PlayerPrefs.GetFloat("cameraShake",1),0,1.25f);
            leftFire=PlayerPrefs.GetInt("leftFire",0)==1;
            padSpeed=Mathf.Clamp(PlayerPrefs.GetFloat("padSpeed",1),.3f,2.3f);
            padDead=Mathf.Clamp(PlayerPrefs.GetFloat("padDead",.16f),.04f,.4f);
            padZoom=Mathf.Clamp(PlayerPrefs.GetFloat("padZoom",.48f),.1f,1);
            padInvert=PlayerPrefs.GetInt("padInvert",0)==1;
            invert=PlayerPrefs.GetInt("invert",0)==1;
            hitInk=Mathf.Clamp(PlayerPrefs.GetInt("hitInk",0),0,inks.Length-1);
            hitStyle=Mathf.Clamp(PlayerPrefs.GetInt("hitStyle",0),0,2);
            hitScale=Mathf.Clamp(PlayerPrefs.GetFloat("hitScale",1),.75f,1.35f);
            hitTags=PlayerPrefs.GetInt("hitTags",1)==1;
            hitSparks=PlayerPrefs.GetInt("hitSparks",1)==1;
            hudLayout=Mathf.Clamp(PlayerPrefs.GetInt("hudLayout",0),0,1);
            showNumbers=PlayerPrefs.GetInt("numbers",1)==1;
            showHints=PlayerPrefs.GetInt("hints",1)==1;
            showOrders=PlayerPrefs.GetInt("showOrders",1)==1;
            showStreak=PlayerPrefs.GetInt("streak",1)==1;
            flashes=PlayerPrefs.GetInt("flash",1)==1;
            showSight=PlayerPrefs.GetInt("sight",1)==1;
            crossScale=PlayerPrefs.GetFloat("crossScale",1);
            particleAmount=Mathf.Clamp01(PlayerPrefs.GetFloat("debris",.78f));
            smokeOn=PlayerPrefs.GetInt("clouds",1)==1;
            metalOn=PlayerPrefs.GetInt("flakes",1)==1;
            particleLimit=Mathf.Clamp(PlayerPrefs.GetInt("particleLimit",0),0,particleLimits.Length-1);
            fov=Mathf.Clamp(PlayerPrefs.GetFloat("fieldOfView",66),52,90);
            aimSpeed=PlayerPrefs.GetFloat("aimSpeed",.66f);
            sightTint=PlayerPrefs.GetInt("tint",0);
            quality=Mathf.Clamp(PlayerPrefs.GetInt("quality",mobile?1:2),0,3);
            edges=Mathf.Clamp(PlayerPrefs.GetInt("aa",quality),0,3);
            resolution=Mathf.Clamp(PlayerPrefs.GetInt("pixels",0),0,4);
            limit=Mathf.Clamp(PlayerPrefs.GetInt("fps",mobile?1:3),0,4);
            fullscreen=PlayerPrefs.GetInt("full",0)==1;
            precipitation=PlayerPrefs.GetInt("weather",1)==1;
            vsync=PlayerPrefs.GetInt("vsync",0)==1;
            master=PlayerPrefs.GetFloat("master",.8f);
            musicVolume=PlayerPrefs.GetFloat("music",.52f);
            effectsVolume=PlayerPrefs.GetFloat("effects",.8f);
            uiVolume=PlayerPrefs.GetFloat("interface",.68f);
        }
        void StoreOptions()
        {
#if BRASS_CAPTURE
            if(proof)return;
#endif
            if(videoDirty)ApplyVideo(true);
            PlayerPrefs.SetInt("leftFire",leftFire?1:0);
            PlayerPrefs.SetFloat("padSpeed",padSpeed);
            PlayerPrefs.SetFloat("padDead",padDead);
            PlayerPrefs.SetFloat("padZoom",padZoom);
            PlayerPrefs.SetInt("padInvert",padInvert?1:0);
            PlayerPrefs.SetInt("invert",invert?1:0);
            PlayerPrefs.SetInt("hitInk",hitInk);
            PlayerPrefs.SetInt("hitStyle",hitStyle);
            PlayerPrefs.SetFloat("hitScale",hitScale);
            PlayerPrefs.SetInt("hitTags",hitTags?1:0);
            PlayerPrefs.SetInt("hitSparks",hitSparks?1:0);
            PlayerPrefs.SetInt("hudLayout",hudLayout);
            PlayerPrefs.SetInt("numbers",showNumbers?1:0);
            PlayerPrefs.SetInt("hints",showHints?1:0);
            PlayerPrefs.SetInt("showOrders",showOrders?1:0);
            PlayerPrefs.SetInt("streak",showStreak?1:0);
            PlayerPrefs.SetInt("flash",flashes?1:0);
            PlayerPrefs.SetInt("sight",showSight?1:0);
            PlayerPrefs.SetFloat("crossScale",crossScale);
            PlayerPrefs.SetFloat("debris",particleAmount);
            PlayerPrefs.SetFloat("cameraShake",cameraShake);
            PlayerPrefs.SetInt("particleLimit",particleLimit);
            PlayerPrefs.SetInt("clouds",smokeOn?1:0);
            PlayerPrefs.SetInt("flakes",metalOn?1:0);
            PlayerPrefs.SetFloat("aimSpeed",aimSpeed);
            PlayerPrefs.SetInt("tint",sightTint);
            PlayerPrefs.SetInt("quality",quality);
            PlayerPrefs.SetInt("aa",edges);
            PlayerPrefs.SetInt("pixels",resolution);
            PlayerPrefs.SetInt("fps",limit);
            PlayerPrefs.SetInt("full",fullscreen?1:0);
            PlayerPrefs.SetInt("vsync",vsync?1:0);
            PlayerPrefs.SetInt("weather",precipitation?1:0);
            PlayerPrefs.SetFloat("master",master);
            PlayerPrefs.SetFloat("music",musicVolume);
            PlayerPrefs.SetFloat("effects",effectsVolume);
            PlayerPrefs.SetFloat("interface",uiVolume);
            PlayerPrefs.SetInt("sound",audioOn?1:0);
            PlayerPrefs.SetInt("motion",motion?1:0);
            PlayerPrefs.SetInt("automatic",auto?1:0);
            PlayerPrefs.SetFloat("fieldOfView",fov);
            PlayerPrefs.SetInt("cursorAim",pointMode?1:0);
            PlayerPrefs.SetFloat("sensitivity",sensitivity);
            PlayerPrefs.Save();
        }
        bool HasSetting(int i)
        {
            switch(tab){
                case 0:return i<5;
                case 1:
#if UNITY_STANDALONE
                    return true;
#else
                    return i!=2 && i!=5;
#endif
                case 2:return i<7;
                case 3:return i<7;
                case 4:return i<7;
                case 5:return i<6;
                default:return i<4;
            }
        }
        int EditSetting(int i)
        {
            if(!Focused(i) || Event.current.type!=EventType.Repaint)return 0;
            int step=adjust;adjust=0;return step;
        }
        void Row(int i,string name)
        {
            float y=144+i*57;
            var area=new Rect(left-9,y,535,54);
            if(Focused(i)||Hot(area))Box(area.x,y,535,54,Metal);
            if(Focused(i))FocusFrame(area);
            Txt(left,y,226,54,name,19,Paper,body);
            Box(left,y+55,519,1,Metal);
        }
        void Switch(int i,string name,ref bool value)
        {
            Row(i,name);float y=144+i*57;
            var area=new Rect(left,y,520,55);
            if(Press(area) || EditSetting(i)!=0)value=!value;
            var knob=new Vector2(left+(value?502:468),y+27);
            Right(left+433,y,83,54,value?"ON":"OFF",17,value?Teal:Pale);
            Color track=value?Art.Hex("346357"):Rule;
            Box(left+468,y+15,34,24,track);
            Pad(new Vector2(left+468,y+27),12,track);Pad(new Vector2(left+502,y+27),12,track);
            Pad(knob,13,Hot(area)?Brass:value?Teal:Paper);
            if(value)Icon(Mark.Check,knob.x-10,knob.y-10,20,Ink);
            else Box(knob.x-6,knob.y-1,12,2,Slate);
        }
        void Slide(int i,string name,ref float value,float low=0,float high=1,string suffix="%")
        {
            Row(i,name);float y=144+i*57,x=left+225,span=211;
            var area=new Rect(x-13,y,span+26,54);
            var ev=UnityEngine.Event.current;
            int id=GUIUtility.GetControlID(FocusType.Passive,area);
            if(ev.type==EventType.MouseDown && area.Contains(ev.mousePosition))GUIUtility.hotControl=id;
            if(GUIUtility.hotControl==id)
            {
                if(ev.type==EventType.MouseDrag || ev.type==EventType.MouseDown){
                    value=Mathf.Lerp(low,high,(ev.mousePosition.x-x)/span);
                    ev.Use();
                }
                if(ev.type==EventType.MouseUp){GUIUtility.hotControl=0;ev.Use();}
            }
            float increment=suffix=="°"?1:suffix=="x"?.05f:.02f;
            value=Mathf.Clamp(value+EditSetting(i)*increment,low,high);
            float f=Mathf.InverseLerp(low,high,value);
            for(int j=0;j<25;j++)Box(x+span*j/25,y+19,span/25-2,16,(j+.45f)/25<=f?Brass:Rule);
            var dialPoint=new Vector2(x+f*span,y+27);
            Pad(dialPoint,12,Ink);Pad(dialPoint,10,Hot(area)?Brass:Paper);Pad(dialPoint,4,Ink);
            string number=suffix=="%"?Mathf.RoundToInt(value*100)+"%":value.ToString(suffix=="°"?"0":"0.00")+suffix;
            Right(left+516,y,78,54,number,18,Brass);
        }
        bool Choose(int i,string name,ref int index,string[] options,int count=0)
        {
            Row(i,name);float y=144+i*57;
            bool prev=Press(new Rect(left+211,y,65,54));
            bool next=Press(new Rect(left+276,y,244,54));
            int change=EditSetting(i);prev|=change<0;next|=change>0;
            if(count==0)count=options.Length;
            if(prev||next)index=(index+count+(prev?-1:1))%count;
            Icon(Mark.Back,left+230,y+15,24,Brass);
            Center(left+366,y,187,54,options[index],18,Ivory);
            Icon(Mark.Next,left+479,y+15,24,Brass);
            return prev||next;
        }
        void Settings()
        {
            Panel(900,638);
            float x=mid-403;
            SectionTitle(Mark.Settings,x,"SETTINGS");
            Right(mid+399,76,333,43,tabs[tab].ToUpper(),22,Brass);
            for(int i=0;i<tabs.Length;i++)Box(mid+398-(6-i)*17,119,13,3,i==tab?Brass:Rule);
            Box(x,132,805,1,Rule);
            Box(x+251,150,1,408,Metal);
            for(int i=0;i<tabs.Length;i++)
            {
                float y=148+i*59;
                var area=new Rect(x-7,y,242,56);
                if(Press(area)){tab=i;menuRow=0;adjust=0;}
                bool current=tab==i;
                ListHighlight(area,current);
                Icon((Mark)((int)Mark.Sound+i),x+11,y+14,28,current?Brass:Pale);
                Txt(x+58,y,150,56,tabs[i].ToUpper(),21,current?Brass:Paper);
                if(current)Icon(Mark.Next,x+197,y+16,24,Brass);
            }
            if(tab==0)
            {
                Slide(0,"Master",ref master);
                Slide(1,"Music",ref musicVolume);
                Slide(2,"Sound effects",ref effectsVolume);
                Slide(3,"Interface",ref uiVolume);
                Switch(4,"Sound enabled",ref audioOn);
                var track=desks[activeDeck];
                bool loaded=track && track.clip;
                bool audible=loaded && audioOn && master*musicVolume>0 && track.isPlaying;
                float time=loaded?track.time:0,duration=loaded?track.clip.length:0;
                Landscape(G.Zone,left,460,168,79);
                Txt(left+188,452,332,29,(audible?"NOW PLAYING":"SHIFT SOUNDTRACK")+"     /     0"+(G.Zone+1),15,Brass);
                Txt(left+188,478,331,46,Songs[G.Zone].ToUpper(),26,Paper,titleFont);
                if(loaded)Right(left+519,452,143,29,ClockText(time)+"  /  "+ClockText(duration),15,Pale);
                Bar(left+189,533,330,4,duration>0?time/duration:0,Teal);
            }
            else if(tab==1)VideoPage();
            else if(tab==2)
            {
                if(!mobile)Switch(0,"Cursor aim",ref pointMode);
                else Switch(0,"Left-handed touch",ref leftFire);
                Slide(1,mobile?"Swipe speed":"Mouse look speed",ref sensitivity,.3f,3f,"x");
                Slide(2,"Zoom sensitivity",ref aimSpeed,.1f,1);
                Switch(3,"Invert vertical look",ref invert);
                Switch(4,"Auto overdrive",ref auto);
                Slide(5,"Vertical field of view",ref fov,52,90,"°");
                Slide(6,"Camera shake",ref cameraShake,0,1.25f);
                Txt(left,544,520,31,mobile?"Drag FIRE to turn while shooting. Push past the ring to run.":
                    Direct?"Drag with the right button to turn. F faces the core.":"Shift runs. Space jumps. F faces the core. E triggers overdrive.",17,Pale,body);
            }
            else if(tab==3)
            {
                Switch(0,"Crosshair",ref showSight);
                Choose(1,"Crosshair color",ref sightTint,colors);
                Slide(2,"Crosshair size",ref crossScale,.6f,1.8f,"x");
                Choose(3,"HUD layout",ref hudLayout,hudNames);
                Switch(4,"Tutorial hints",ref showHints);
                Switch(5,"Streak counter",ref showStreak);
                Switch(6,"Work order tracker",ref showOrders);
                if(showSight)Cross(left+178,171,SightTint);
                for(int i=0;i<4;i++){
                    var at=new Vector2(left+161+i*19,228);
                    if(i==sightTint)Pad(at,9,Paper);
                    Pad(at,7,Ink);Pad(at,5,i==0?Paper:i==1?Gold:i==2?Teal:Art.Hex("87d7ff"));
                }
                if(FocusHud)Txt(left,584,270,48,"Fewer labels during combat",16,Teal,body);
            }
            else if(tab==5)
            {
                Switch(0,"Damage numbers",ref showNumbers);
                Choose(1,"Number style",ref hitStyle,layouts);
                Slide(2,"Number size",ref hitScale,.75f,1.35f,"x");
                Switch(3,"Hit labels",ref hitTags);
                Switch(4,"Burst particles",ref hitSparks);
                int total=G.InkTier+2;
                if(hitInk>=total)hitInk=0;
                Choose(5,"Critical ink",ref hitInk,inks,total);
                Txt(left,490,240,33,showNumbers?inks[InkIndex+1].ToUpper():"NUMBERS HIDDEN",18,HitInk);
                Txt(left,522,238,30,G.Stamps==90?"ALL INKS FILED":"NEXT INK    /    "+G.Stamps+" OF "+G.NextInk+" STAMPS",15,Pale);
                if(showNumbers && Event.current.type==EventType.Repaint){
                    var hit=new Hit{marked=true,text="12.8K",tag=hitStyle==2?"CRIT  x8":"CRIT",damage=12800,tint=Gold};
                    float t=motion?Mathf.Repeat(Time.unscaledTime-opened,1.5f):.25f;
                    DrawHit(hit,left+366,540,Mathf.Min(.64f,t),-1,true);
                }
            }
            else if(tab==6)
            {
                Slide(0,"Stick look speed",ref padSpeed,.3f,2.3f,"x");
                Slide(1,"Zoom speed",ref padZoom,.1f,1);
                Slide(2,"Stick dead zone",ref padDead,.04f,.4f);
                Switch(3,"Invert stick look",ref padInvert);
                StickMeter(new Vector2(left+48,454),rawMove,"LS");
                StickMeter(new Vector2(left+167,454),rawLook,"RS");
                Txt(left+246,389,276,36,padOnline?"CONTROLLER CONNECTED":"NO CONTROLLER",18,padOnline?Teal:Pale);
                Txt(left+246,427,279,32,"Orange ring   /   Dead zone",17,Ivory,body);
                Txt(left+246,462,279,32,"LS    MOVE        RS    LOOK",18,Paper);
                Txt(left+246,497,279,32,"LT    ZOOM        RT    FIRE",18,Paper);
            }
            else
            {
                Slide(0,"Impact particles",ref particleAmount);
                Switch(1,"World and menu motion",ref motion);
                Switch(2,"Flash effects",ref flashes);
                Switch(3,"Weather",ref precipitation);
                world.Weather=precipitation;
                if(Choose(4,"Particle limit",ref particleLimit,particleLimits))UpdateLimit();
                Switch(5,"Smoke and steam",ref smokeOn);
                Switch(6,"Metal fragments",ref metalOn);
                if(particleLimit==0)Center(left+365,414,187,16,grainLimit+" MAX",12,Teal);
            }
            if(Button(x,579,210,56,"RESET TAB",false,18,icon:Mark.New))
                ResetTab();
            if(Button(mid+167,581,237,58,"SAVE & BACK",true,icon:Mark.Check))Show(back);
        }
        void ResetTab()
        {
            switch(tab){
                case 0:master=.8f;musicVolume=.52f;effectsVolume=.8f;uiVolume=.68f;audioOn=true;break;
                case 1:quality=edges=mobile?1:2;resolution=0;limit=mobile?1:3;vsync=fullscreen=false;precipitation=videoDirty=true;break;
                case 2:fov=66;cameraShake=1;leftFire=pointMode=false;invert=false;auto=true;sensitivity=1.2f;aimSpeed=.66f;break;
                case 3:hudLayout=0;showOrders=showSight=showHints=showStreak=true;crossScale=1;sightTint=0;break;
                case 5:hitInk=hitStyle=0;hitScale=1;showNumbers=hitTags=hitSparks=true;break;
                case 6:padSpeed=1;padDead=.16f;padZoom=.48f;padInvert=false;break;
                default:smokeOn=metalOn=true;particleLimit=0;UpdateLimit();particleAmount=.78f;motion=flashes=precipitation=true;world.Weather=true;break;
            }
        }
    }
}
