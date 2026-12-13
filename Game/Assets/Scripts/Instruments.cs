using System;
using UnityEngine;
using V=UnityEngine.Vector3;
using static Brassfall.RangeRun;

namespace Brassfall
{
    public partial class Session
    {
        enum Mark { Core,Wallet,Drive,Tool,Pin,Next,Settings,Manual,Sound,Video,Input,Hud,Effects,Damage,
            Pad,Lock,Check,Streak,Fault,Drone,Trend,Play,New,Pause,Ammo,Time,Compass,Back,Sheet,Double,Full,Star }
        Texture2D dial,insignia;
        void Icon(Mark icon,float x,float y,float side,Color tint)
        {
            int n=(int)icon;
            GUI.color=tint;
            GUI.DrawTextureWithTexCoords(new Rect(x,y,side,side),dial,new Rect((n%8)/8f,.75f-(n/8)*.25f,.125f,.25f));
            GUI.color=Color.white;
        }
        static readonly Color Mist=new Color(1,.96f,.84f,.32f),Carbon=new Color(.05f,.05f,.04f,.76f);
        void Hotkey(float x,float y,float span,string key,Color tint)
        {
            Box(x,y,span,23,Carbon);Box(x,y+22,span,2,tint);
            Center(x+span/2,y-1,span,23,key,15,tint);
        }
        void SideFade(float x,float y,float width,float height,bool reverse=false)
        {
            GUI.DrawTextureWithTexCoords(new Rect(x,y,width,height),gradient,reverse?new Rect(1,0,-1,1):new Rect(0,0,1,1));
        }
        void Magazine(float right)
        {
            float x=right-190;
            bool free=G.Unlimited;
            float fill=free?1:G.Reload>0?1-(float)G.Reload/G.ReloadTime:(float)G.Ammo/G.Capacity;
            Color lit=free?SignalGreen:G.Reload>0?Ivory:fill<=.25f?Coral:Brass;
            if(FocusHud){
                SideFade(right-201,636,232,70,true);
                Icon(Mark.Ammo,right-148,653,29,lit);
                Right(right,644,115,47,free?"FREE":G.Reload>0?"RELOAD":G.Ammo+" / "+G.Capacity,25,lit,titleFont);
                Bar(right-145,689,145,4,fill,lit);
                if(Buttons && Press(new Rect(right-211,605,218,95)))record.Command(11);
                return;
            }
            GUI.color=new Color(1,1,1,.69f);
            SideFade(x-63,598,w-x+63,122,true);
            GUI.color=Color.white;
            Icon(Mark.Ammo,x-3,607,24,lit);
            Txt(x+24,602,98,32,Guns[G.Gun].ToUpper(),20,Paper);
            Right(right,602,90,32,Modes[G.Gun],16,lit);
            if(free || G.Reload>0){
                string state=free?"UNLIMITED":"RELOADING";
                Right(right,628,204,54,state,31,free?SignalGreen:Paper,titleFont);
            }
            else{
                Right(right-69,622,127,61,G.Ammo.ToString("00"),48,fill<=.25f?Coral:Paper,titleFont);
                var matrix=GUI.matrix;
                Pivot(18,new Vector2(right-57,652));
                Box(right-58,636,2,36,Mist);
                GUI.matrix=matrix;
                Txt(right-47,640,58,41,G.Capacity.ToString("00"),25,Ivory);
            }
            int ticks=Math.Min(20,G.Capacity);
            float step=187f/ticks;
            for(int i=0;i<ticks;i++){
                float amount=Mathf.Clamp01(fill*ticks-i);
                var m=GUI.matrix;
                Vector2 at=new Vector2(x+i*step+3,689);
                Pivot(14,at);
                Box(at.x,at.y-5,step-2,10,Rule);
                Box(at.x,at.y-5,amount*(step-2),10,lit);
                GUI.matrix=m;
            }
            if(G.Gun==4 || G.Gun==5){
                bool ready=G.FullSpin || G.CanRelease;
                Bar(x,596,190,3,G.Gun==4?G.Charge/120f:G.Spin/45f,ready?SignalGreen:Accent);
                if(ready && showHints && !mobile)Right(right,561,196,31,G.FullSpin?"FULL SPIN   +19%":"RELEASE READY",17,SignalGreen);
            }
            if(Buttons && Press(new Rect(right-211,605,218,95)))record.Command(11);
        }
        void Flywheel()
        {
            bool active=G.Fury>0,ready=G.Meter>=100;
            float fraction=active?(float)G.Fury/G.FuryDuration:G.Meter/100f;
            Color energy=active?Brass:ready?SignalGreen:Ivory;
            float y=662;
            Vector2 center=new Vector2(mid,y);
            Pad(center,37,Carbon);
            Pad(center,28,Rule);
            Pad(center,26,Ink);
            var frame=GUI.matrix;
            for(int i=0;i<33;i++){
                GUI.matrix=frame;
                Pivot(-136+i*8.5f,center);
                bool full=i+.5f<=33*fraction;
                Box(mid-1.65f,y-37,3.3f,full?8:6,full?active?Coral:Brass:Rule);
            }
            GUI.matrix=frame;
            Icon(Mark.Drive,mid-15,y-23,30,energy);
            Center(mid,y+4,66,24,active?(G.Perk(13)?"3x":"2x"):G.Meter+"%",16,energy);
            if(FocusHud && !ready && !active){
                if(Buttons && Press(new Rect(mid-141,627,282,75)))drive=true;
                return;
            }
            Right(mid-48,y-14,130,27,"OVERDRIVE",17,Paper);
            Txt(mid+48,y-14,114,27,active?(G.Fury+29)/30+"s LEFT":auto?"AUTO":usingPad?"D-PAD RIGHT":Buttons?"TAP":"E   ACTIVATE",17,energy);
            Box(mid-127,y+15,78,2,Mist);Box(mid+48,y+15,76,2,Mist);
            if(Buttons && Press(new Rect(mid-141,627,282,75)))drive=true;
        }
        void WorkshopPrompt(float x)
        {
            bool guiding=Guiding;
            bool flashChip=Time.unscaledTime<chipUntil;
            int slot=G.Pinned>=0 && G.Available(G.Pinned)?G.Pinned:G.NextRank;
            bool ready=G.Chips>0 || G.Stock>0 || G.PendingPerks>0;
            if(!FocusHud || ready || guiding){
                float y=565;
                SideFade(0,y,x+237,61);
                Icon(Mark.Core,x,y+2,24,flashChip?Brass:Teal);
                Txt(x+31,y-1,87,28,G.Chips+(G.Chips==1?" CHIP":" CHIPS"),18,flashChip?Brass:Teal);
                Right(x+201,y-1,94,28,G.PendingPerks>0?"FREE PERK":G.Stock+" READY",17,G.PendingPerks>0?Brass:Paper);
                string part=slot<0?"MAX RANKS":Parts[slot].ToUpper();
                if(!flashChip && G.Pinned==slot && slot>=0)Icon(Mark.Pin,x+101,y+28,18,Teal);
                Txt(x+1,y+24,117,25,flashChip?"+1 CHIP":part,16,flashChip?SignalGreen:Ivory);
                if(slot>=0)Right(x+202,y+24,88,25,"$"+Fmt(G.Cost(slot)),16,G.CanBuy(slot)?SignalGreen:Paper);
                Bar(x,y+51,201,4,(float)G.ChipProgress,G.Dropped==G.DropsThisCube?Brass:Teal);
            }
            bool highlight=AtMachine || ready || guiding;
            Color fg=highlight?Ink:Paper;
            Print(ribbon,x,631,204,61,AtMachine?SignalGreen:highlight?Brass:Carbon);
            if(InRange)Icon(Mark.Tool,x+9,647,29,Ink);
            else{
                var old=GUI.matrix;
                Vector3 d=(Guiding?waypoint:ConsolePoint)-feet;
                float bearing=Mathf.DeltaAngle(yaw,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg);
                Pivot(bearing-90,new Vector2(x+23,661));
                Icon(Mark.Double,x+10,648,26,fg);
                GUI.matrix=old;
            }
            Txt(x+44,633,115,34,AtMachine?"UPGRADE":"VENDOR",21,fg);
            Txt(x+44,661,139,25,AtMachine?"OPEN SHOP":MachineDistance.ToString("0.0")+" M",15,fg);
            if(Buttons)Icon(AtMachine?Mark.Next:Mark.Compass,x+155,647,29,fg);
            else Hotkey(x+149,649,38,usingPad?"UP":"TAB",Paper);
            if(Buttons && Press(new Rect(x,560,204,133)))Show(Page.Workshop);
        }
        void ComboPanel(float x)
        {
            if(G.State!=Phase.Active)return;
            bool fault=G.Bridges>0 || G.Window>0;
            float y=66;
            if(!FocusHud){
                Icon(shelfArt[G.Mode],x,y,25,Teal);
                Txt(x+31,y-2,126,28,Sections[G.Mode+6].ToUpper(),17,Ivory);
                Right(x+160,y-2,70,28,G.ModeCharge+" / "+G.ModeMax,16,Teal);
                Bar(x+31,y+26,129,3,(float)G.ModeCharge/G.ModeMax,Teal);
                y+=38;
            }
            if(fault){
                SideFade(0,y,x+204,49);
                Icon(Mark.Fault,x,y+3,25,Brass);
                Txt(x+31,y,150,30,G.Window>0?(G.Bridges==2?"LINK FOR FAULT":"LINK NEXT MARK"):"FAULT   "+G.Bridges+" / 3",16,Paper);
                for(int i=0;i<3;i++){
                    Box(x+31+i*41,y+32,37,4,i<G.Bridges?Brass:Rule);
                    if(i==G.Bridges && G.Window>0)Box(x+31+i*41,y+32,37f*G.Window/G.LinkWindow,4,Coral);
                }
                y+=50;
            }
            if(FocusHud)return;
            if(G.Drone>0 && showHints){
                SideFade(0,y,x+204,36);
                Icon(Mark.Drone,x,y+5,25,Teal);
                Txt(x+31,y+1,97,32,"SUPPORT +"+G.Drone,15,Paper);
                for(int i=0;i<5;i++)Box(x+120+i*8,y+12,5,11,i<G.Hits%5?Teal:i==4?Gold:Rule);
                y+=36;
            }
            if(G.HeatBonus>0){
                SideFade(0,y,x+204,35);
                Icon(Mark.Streak,x,y+4,24,Brass);
                Txt(x+31,y,147,32,"HEAT   +"+G.HeatBonus+"% DMG",16,Brass);
            }
        }
        void SectionTitle(Mark icon,float x,string name)
        {
            Icon(icon,x,77,39,Brass);
            Txt(x+53,65,372,62,name,43,Paper,titleFont);
        }
        void ListHighlight(Rect rect,bool active)
        {
            if(!active && !Hot(rect))return;
            Box(rect.x,rect.y,rect.width,rect.height,active?Art.Hex("382c20"):Metal);
            Box(rect.x,rect.y+2,4,rect.height-4,active?Gold:Pale);
        }
        void Plot(float x,float y,float width,float height,Color line,Color target)
        {
            for(int i=0;i<=width;i+=20)Box(x+i,y,1,height,line);
            for(int i=0;i<=height;i+=20)Box(x,y+i,width,1,line);
            for(int i=0;i<4;i++){
                float a=x+(i%2)*width,b=y+(i/2)*height;
                Box(a-5,b,11,1,target);Box(a,b-5,1,11,target);
            }
        }
        void Compare(float x,Mark icon,string label,double value,double equipped)
        {
            Icon(icon,x,514,22,Brass);
            Txt(x+29,509,122,32,label,16,Pale);
            Txt(x+28,533,100,34,value<100?value.ToString("0.##"):Fmt(value),24,Paper);
            if(value==equipped)return;
            var matrix=GUI.matrix;
            Pivot(value>equipped?0:90,new Vector2(x+123,550));
            Icon(Mark.Trend,x+110,537,26,value>equipped?Teal:Gold);
            GUI.matrix=matrix;
        }
        void TargetPanel(float x)
        {
            float hw=Mathf.Min(242,w*.218f),start=mid-hw,end=mid+hw;
            Color face=Color.Lerp(ShellColor,Paper,.13f);
            Icon(Mark.Core,start-4,15,32,face);
            Txt(start+33,12,hw+5,36,"CUBE "+G.Growth.ToString("000")+"  /  102",21,Paper);
            Right(end,14,183,33,finishNames[coating].ToUpper()+"    "+edge.ToString("0.0")+" M",18,face);
            float hp=(float)G.Integrity,span=(hw*2+4)/3;
            for(int i=0;i<3;i++){
                float at=start+i*span;
                Color layer=Color.Lerp(Art.Hex(coatings[Finish(G.Growth,2-i)]),Paper,.1f);
                Box(at-1,48,span-2,12,Carbon);
                Box(at,49,span-4,9,Rule);
                Box(at,49,(span-4)*Mathf.Clamp01(trailing*3-i),9,Paper);
                Box(at,49,(span-4)*Mathf.Clamp01(hp*3-i),9,layer);
            }
            string value=Fmt(Math.Ceiling(G.CubeHp))+"  /  "+Fmt(Math.Ceiling(G.CubeMax))+" HP";
            Txt(start+1,60,hw+56,25,value,15,Ink,body);
            Txt(start,58,hw+56,25,value,15,Paper,body);
            Color marksTint=G.Bulls>=G.Required?SignalGreen:Ivory;
            Icon(Mark.Damage,end-95,61,20,marksTint);
            Right(end,58,97,25,"MARKS   "+Math.Min(G.Bulls,G.Required)+"/"+G.Required,16,marksTint);
            Icon(Mark.Wallet,x-2,25,31,Brass);
            Txt(x+36,16,177,45,"$"+Fmt(G.Cash),29,Paper,titleFont);
            if(Buttons){
                Box(w-x-147,18,92,46,HasNewGun?SignalGreen:Carbon);
                Center(w-x-101,17,92,46,"ARMORY",18,HasNewGun?Ink:Paper);
                Box(w-x-47,18,47,46,Carbon);
                Icon(Mark.Pause,w-x-39,26,30,Ivory);
                if(Press(new Rect(w-x-147,18,92,46)))Show(Page.Locker);
                if(Press(new Rect(w-x-47,18,47,46)))Pause();
            }
            else{
                Hotkey(w-x-46,21,45,usingPad?"MENU":"ESC",Ivory);
                if(HasNewGun){
                    Hotkey(w-x-178,21,30,usingPad?"Y":"Q",SignalGreen);
                    Right(w-x-59,17,86,32,"ARMORY",16,SignalGreen);
                }else Right(w-x-57,17,82,32,"PAUSE",16,Pale);
            }
            if(showStreak && G.Streak>1){
                float y=Buttons?72:53;
                Color color=G.Streak>=G.ChainCap?SignalGreen:Brass;
                float endX=w-x;
                float lift=motion?kick*2:0;
                if(FocusHud){
                    Icon(Mark.Streak,endX-27,y,27,color);
                    Right(endX-33,y-2,92,31,G.Streak+"x",21,color,ital);
                    return;
                }
                SideFade(endX-201,y,212,63,true);
                Icon(Mark.Streak,endX-35,y-lift,34,color);
                Right(endX-38,y-4-lift,156,38,G.Streak+" STREAK",27,color,ital);
                Right(endX,y+28,180,23,"+"+(100*G.ChainBonus).ToString("0.#")+"% DMG   /   "+(G.Streak>=G.ChainCap?"MAX":G.Streak+"/"+G.ChainCap),16,Paper);
                float left=(float)G.StreakLeft/G.StreakLife;
                Box(endX-140,y+55,140,3,Rule);
                Box(endX-left*140,y+55,140*left,3,G.StreakLeft<18?Coral:color);
            }
        }
    }
}
