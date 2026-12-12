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
        Texture2D dial;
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
        void TargetPanel(float x)
        {
            float hw=Mathf.Min(242,w*.218f),start=mid-hw,end=mid+hw;
            Color face=G.Boss?Coral:Brass;
            Icon(Mark.Core,start-4,15,32,face);
            Txt(start+33,12,hw+9,36,"CORE "+G.Level.ToString("00")+"    /    "+Zones[G.Zone].ToUpper(),21,Paper);
            Right(end,14,173,33,Classes[(G.Level-1)%5].ToUpper()+"    "+edge.ToString("0.0")+" M",17,Ivory);
            float hp=(float)(G.Hp/G.MaxHp),span=(hw*2+4)/G.Layers;
            for(int i=0;i<G.Layers;i++){
                float at=start+i*span;
                Box(at-1,48,span-2,11,Carbon);
                Box(at,49,span-4,8,Rule);
                Box(at,49,(span-4)*Mathf.Clamp01(trailing*G.Layers-i),8,Paper);
                Box(at,49,(span-4)*Mathf.Clamp01(hp*G.Layers-i),8,face);
            }
            Txt(start,58,hw+56,25,Fmt(G.Hp)+"  /  "+Fmt(G.MaxHp)+" HP",15,Paper,body);
            Color marksTint=G.Bulls>=G.Required?SignalGreen:Ivory;
            Icon(Mark.Damage,end-116,61,20,marksTint);
            Right(end,58,97,25,"MARKS   "+Math.Min(G.Bulls,G.Required)+"/"+G.Required,16,marksTint);
            Icon(Mark.Wallet,x-2,25,31,Brass);
            Txt(x+36,16,177,45,"$"+Fmt(G.Cash),29,Paper,titleFont);
            if(Buttons){
                Box(w-x-147,18,92,46,Carbon);
                Center(w-x-101,17,92,46,"ARMORY",18,Paper);
                Box(w-x-47,18,47,46,Carbon);
                Icon(Mark.Pause,w-x-39,26,30,Ivory);
                if(Press(new Rect(w-x-147,18,92,46)))Show(Page.Locker);
                if(Press(new Rect(w-x-47,18,47,46)))Pause();
            }
            else{
                Hotkey(w-x-46,21,45,usingPad?"MENU":"ESC",Ivory);
                Right(w-x-57,17,82,32,"PAUSE",16,Pale);
            }
            if(showStreak && G.Streak>1){
                float y=Buttons?72:53;
                Color color=G.Streak>=40?SignalGreen:Brass;
                float endX=w-x;
                float lift=motion?kick*2:0;
                SideFade(endX-201,y,212,63,true);
                Icon(Mark.Streak,endX-35,y-lift,34,color);
                Right(endX-38,y-4-lift,156,38,G.Streak+" STREAK",27,color,ital);
                Right(endX,y+28,180,23,"+"+(100*G.ChainBonus).ToString("0.#")+"% DMG   /   "+(G.Streak>=40?"MAX":G.Streak+"/40"),16,Paper);
                float left=(float)G.StreakLeft/G.StreakLife;
                Box(endX-140,y+55,140,3,Rule);
                Box(endX-left*140,y+55,140*left,3,G.StreakLeft<18?Coral:color);
            }
        }
    }
}
