using System;
using UnityEngine;
using static Brassfall.RangeRun;

namespace Brassfall
{
    public partial class Session
    {
        Texture2D prints;
        static readonly Color[] sectorInk={
            Art.Hex("ffb358"),Art.Hex("fc8a4d"),Art.Hex("a0dadc"),
            Art.Hex("abbff6"),Art.Hex("ff7553"),Art.Hex("c3d6ab")};
        void Landscape(int area,float x,float y,float width,float height)
        {
            float u=(area%2)*.5f,v=(2-area/2)/3f;
            float crop=Mathf.Min(1,8*height/(3*width));
            GUI.DrawTextureWithTexCoords(new Rect(x,y,width,height),prints,
                new Rect(u+.001f,v+(1-crop)/6+.001f,.498f,crop/3-.002f));
        }
        // The log describes changing weather and milestone rewards in the same yard.
        void CampaignMap()
        {
            Panel(900,638);float x=mid-401,r=mid-89;
            SectionTitle(Mark.Compass,x,"GROWTH LOG");
            int cleared=G.Cleared;
            Right(mid+401,76,270,42,cleared+" / 102   CUBES BROKEN",19,Teal);
            Box(x,132,802,1,Rule);
            for(int i=0;i<Zones.Length;i++){
                float y=150+i*69;
                var area=new Rect(x-7,y,277,66);
                if(Press(area))menuRow=i;
                bool current=menuRow==i;
                ListHighlight(area,current);
                Color tone=i>G.Zone?Pale:sectorInk[i];
                Icon(cleared>=(i+1)*ShiftSize?Mark.Check:i==G.Zone?Mark.Core:Mark.Lock,x+7,y+13,29,tone);
                Txt(x+49,y+5,202,34,Zones[i].ToUpper(),22,current?Brass:Paper);
                for(int k=0;k<ShiftSize;k++){
                    int index=i*ShiftSize+k+1;
                    Box(x+50+11*k,y+47,9,4,index<=cleared?tone:index==G.Growth?Gold:Rule);
                }
            }
            int z=menuRow;
            Landscape(z,r,154,490,169);
            Txt(r,331,322,49,Zones[z].ToUpper(),29,Paper,titleFont);
            Right(r+490,334,162,41,"SHIFT  0"+(z+1),19,sectorInk[z]);
            int start=z*ShiftSize+1,end=start+ShiftSize-1;
            for(int i=0;i<ShiftSize;i++){
                int cube=start+i;
                float col=r+i*29;
                Color tone=cube<=cleared?Teal:cube==G.Growth?Brass:Rule;
                float height=18+52*HeightFor(cube)/HeightFor(end);
                Box(col,452-height,23,height,tone);
                Box(col,452-height,23,4,Art.Hex(coatings[Finish(cube,0)]));
            }
            Txt(r,454,228,31,"CUBES  "+start+" – "+end,18,Paper);
            Right(r+490,454,224,31,HeightFor(start).ToString("0.0")+" TO "+HeightFor(end).ToString("0.0")+" M",17,Ivory);
            Box(r,489,490,1,Rule);
            int perk=z<5?G.PerksTaken[z]:-1;
            Icon(perk>=0?Mark.Check:Mark.Star,r,513,34,sectorInk[z]);
            Txt(r+50,502,440,30,perk>=0?Perks[perk].ToUpper():z==5?"FINAL BREAK":"PERK    /    CUBE "+end,20,Paper);
            Txt(r+50,533,440,33,perk>=0?PerkText[perk]:z==5?"Break the largest cube to finish the run.":cleared>=end?"Ready to claim at the vendor.":"Choose a free perk at the vendor after this shift.",17,Ivory,body);
            if(Button(mid+185,581,218,58,"BACK",true,icon:Mark.Back))Show(back);
        }
        void ConfirmRestart()
        {
            Panel(630,404);
            float x=mid-268;
            Icon(Mark.New,x,193,40,Coral);
            Txt(x+54,182,446,62,"REPLACE THIS RUN?",39,Paper,titleFont);
            Landscape(G.Zone,x,257,206,89);
            Txt(x+228,253,297,34,Zones[G.Zone].ToUpper(),23,Brass);
            Txt(x+228,287,297,27,"CUBE "+G.Growth.ToString("000")+"     /     "+Quantity(G.Stamps,"STAMP"),18,Ivory);
            Txt(x+228,317,297,27,G.MaxGun+1+" OF 6 ISSUED",18,Ivory);
            Txt(x,363,556,42,"Starting over erases this campaign and its unlocks.",19,Paper,body);
            if(MenuFocus)FocusFrame(new Rect(x+(menuRow==0?0:282),442,250,61));
            if(Button(x,442,250,61,"KEEP SAVE",true,icon:Mark.Check))Show(back);
            if(Button(x+282,442,250,61,"START OVER",icon:Mark.New))ResetCampaign();
        }
        void Clip(float x,float y)
        {
            Box(x+4,y+5,105,30,Carbon);
            Box(x,y,104,29,Slate);
            Box(x+2,y+3,100,6,Rule);
            Box(x+3,y+22,98,4,Pale);
            for(int i=0;i<2;i++)Pad(new Vector2(x+12+80*i,y+14),4,Ink);
        }
        static readonly string[] lessons={"The cube","The vendor","Drones","Salvage","Overdrive","Mods & modes","Milestones"};
        static readonly Mark[] subjects={Mark.Damage,Mark.Tool,Mark.Drone,Mark.Wallet,Mark.Drive,Mark.Sheet,Mark.Core};
        static readonly string[] advice={
            "Follow the mark. Each color is a smaller skin.",
            "Walk to the orange machine beside the pad.",
            "A supply drone carries ammo and cash. Orange",
            "Eight marks on one cube dislodge a canister.",
            "Double your damage and spend no ammo.",
            "Earn chips as you damage each cube. Fit mods",
            "Pick a perk every 17 cubes through cube 85."
        };
        static readonly string[] details={
            "Shatter all three to grow the next cube.",
            "Use cash for permanent ranks. Chips buy mods.",
            "drones add an airstrike to your next mark.",
            "Reach the green ring before time runs out.",
            "It starts automatically unless you turn it off.",
            "to a weapon, a mode or your whole collection.",
            "Extra orders earn stamps and damage colors."
        };
        static readonly string[] manualKeys={"WASD","MOUSE","LMB","RMB","R","SPACE","SHIFT","F","TAB","Q","E","1–6"};
        static readonly string[] manualPad={"LS","RS","RT","LT","X","A","LS CLICK","RS CLICK","UP","Y","RIGHT","LB / RB"};
        static readonly string[] manualTouch={"STICK","DRAG","FIRE","ZOOM","AMMO","JUMP","PUSH OUT","FIND","VENDOR","ARMORY","DIAL","ARMORY"};
        static readonly string[] actions={"Move","Look","Fire","Zoom","Reload","Jump","Sprint","Find mark","Find / shop","Armory","Overdrive","Switch"};
        void Guide()
        {
            Panel(900,638);float x=mid-402,rx=mid-109;
            SectionTitle(Mark.Manual,x,"FIELD MANUAL");
            Right(mid+402,77,323,41,usingPad?"GAMEPAD":mobile?"TOUCH":"MOUSE + KEYBOARD",20,Brass);
            Box(x,132,804,1,Rule);
            for(int i=0;i<lessons.Length;i++){
                float y=151+i*59;
                Rect area=new Rect(x-7,y,249,55);
                if(Press(area))menuRow=i;
                bool chosen=menuRow==i;
                ListHighlight(area,chosen);
                Icon(subjects[i],x+9,y+13,28,chosen?Brass:Pale);
                Txt(x+55,y,176,54,lessons[i].ToUpper(),20,chosen?Brass:Paper);
            }
            Color tone=menuRow==3?SignalGreen:Brass;
            Plot(rx,162,500,60,Metal,Rule);
            Icon(subjects[menuRow],rx+8,165,54,tone);
            Txt(rx+78,159,370,63,lessons[menuRow].ToUpper(),33,Paper,titleFont);
            Right(rx+493,170,89,38,(menuRow+1)+" / 7",17,Ivory);
            Txt(rx,238,516,35,advice[menuRow],19,Paper,body);
            Txt(rx,272,516,35,details[menuRow],19,Paper,body);
            Box(rx,325,500,1,Rule);
            var inputs=usingPad?manualPad:mobile?manualTouch:manualKeys;
            for(int i=0;i<actions.Length;i++){
                float at=rx+(i%2)*260,y=347+(i/2)*37;
                Hotkey(at,y,85,inputs[i],tone);
                Txt(at+99,y-4,140,30,actions[i],17,Paper,body);
            }
            if(Button(mid+185,581,218,58,"BACK",true,icon:Mark.Back))Show(back);
        }
        void StickMeter(Vector2 at,Vector2 raw,string label)
        {
            Vector2 value=padOnline?Vector2.ClampMagnitude(raw,1):Vector2.zero;
            Pad(at,42,Rule);Pad(at,40,Carbon);
            Box(at.x-36,at.y,72,1,Rule);Box(at.x,at.y-36,1,72,Rule);
            Pad(at,39*padDead,Art.Hex("c9783b"));Pad(at,Mathf.Max(.8f,39*padDead-1.5f),Ink);
            Pad(at+new Vector2(value.x,-value.y)*39,4.5f,value.magnitude>padDead?Teal:Paper);
            Center(at.x,at.y+43,116,29,label+"    "+(padOnline?Mathf.RoundToInt(value.magnitude*100)+"%":"—"),16,Paper);
        }
        string ClockText(float seconds)
        {
            int s=Mathf.Max(0,(int)seconds);
            return (s/60)+":"+(s%60).ToString("00");
        }
        Texture2D lineup;
        void Silhouette(int id,float x,float y,float width,Color tint)
        {
            GUI.color=tint;
            GUI.DrawTextureWithTexCoords(new Rect(x,y,width,width*.5f),lineup,
                new Rect((id%2)*.5f,(2-id/2)/3f,.5f,1f/3));
            GUI.color=Color.white;
        }
        void Seal(int perk,float x,float y,float size,Color color)
        {
            GUI.color=color;
            GUI.DrawTextureWithTexCoords(new Rect(x,y,size,size),insignia,
                new Rect((perk%4)*.25f,(3-perk/4)*.25f,.25f,.25f));
            GUI.color=Color.white;
        }
        static readonly string[] fields={"POWER","DRIVE","SUPPLY","DRONES","SPEED","MARKS","POWER","MARKS",
            "DRIVE","STREAK","SUPPLY","CASH","POWER","DRIVE","MARKS"};
        static readonly Color[] printsInk={Art.Hex("993823"),Art.Hex("214f52"),Art.Hex("493d61")};
        // Keep hints near the player's hands, outside the reticle and the active event.
        void Hint(Mark glyph,string copy,Color tone)
        {
            float y=mobile?580:552;
            float width=Mathf.Min(mobile?338:429,78+copy.Length*9);
            SideFade(mid-width*.72f,y,width*.72f,36,true);
            SideFade(mid,y,width*.72f,36);
            Icon(glyph,mid-width*.5f+6,y+6,24,tone);
            Center(mid+13,y,width-29,36,copy,mobile?17:19,tone);
        }
        void Coach()
        {
            if(!showHints || G.State!=Phase.Active)return;
            if(Guiding && !InRange){
                Hint(Mark.Compass,"WALK INTO THE RING TO OPEN",Teal);return;
            }
            if(G.CubeHp<=Math.Max(1.01,G.CubeMax*.000000011) && G.Bulls<G.Required){
                Hint(Mark.Damage,"HIT THE MARK TO BREAK THE CUBE",Brass);return;
            }
            if(HasNewGun && G.GrowthTicks<210 && G.GrowthTicks>51){
                Hint(Mark.Ammo,Guns[unseenGun].ToUpper()+(usingPad?"   /   Y TO VIEW":Buttons?"   /   TAP ARMORY":"   /   Q TO VIEW"),SignalGreen);return;
            }
            if(InRange){
                Hint(Mark.Tool,usingPad?"D-PAD UP   /   OPEN VENDOR":Buttons?"TAP UPGRADE TO OPEN THE SHOP":"TAB   /   OPEN VENDOR",Teal);return;
            }
            if(G.Ranks==0 && G.CanBuy(0) && G.Ticks<740){
                Hint(Mark.Tool,usingPad?"WALK TO VENDOR   /   UP TO LOCATE":Buttons?"TAP VENDOR   /   WALK TO SHOP":"WALK TO VENDOR   /   TAB TO LOCATE",Teal);
                return;
            }
            if(G.Window>0 && G.Faults==0){
                Hint(Mark.Fault,"LINK THREE MARKS TO OPEN A FAULT",Brass);return;
            }
            if(G.Growth>3 || FocusHud)return;
            if(G.Layer==1 && G.HasCache)Hint(Mark.Drone,"HIT THE DRONE FOR CASH AND AMMO",Paper);
            if(G.Layer!=0 || G.RoundTicks>=535)return;
            int stage=G.RoundTicks/180;
            if(stage==0)Hint(Mark.Compass,usingPad?"LS    MOVE         RS    LOOK":mobile?(leftFire?"MOVE RIGHT    /    LOOK LEFT":"MOVE LEFT    /    LOOK RIGHT"):
                Direct?"WASD    MOVE         DRAG RMB    LOOK":"WASD    MOVE         MOUSE    LOOK",Paper);
            else if(stage==1)Hint(Mark.Damage,usingPad?"RT    FIRE       LT    ZOOM       X    RELOAD":mobile?"HOLD FIRE AND DRAG TO AIM":
                "LMB    FIRE       RMB    ZOOM       R    RELOAD",Paper);
            else Hint(Mark.Time,"BREAK THREE SKINS TO GROW THE CUBE",Teal);
        }
        void Ticket(float x,float y)
        {
            var matrix=GUI.matrix;
            float rise=1-Settle(opened+.16f,4);
            y+=rise*36;
            Pivot(-2+rise*3,new Vector2(x+161,y+87));
            Print(chit,x+5,y+8,348,197,Carbon);
            Print(chit,x,y,348,197,Ivory);
            Landscape(G.Zone,x+15,y+14,318,88);
            Txt(x+18,y+106,203,36,Zones[G.Zone].ToUpper(),25,Ink,titleFont);
            Right(x+328,y+106,136,35,"CUBE "+G.Growth.ToString("000")+" / 102",18,Ink);
            for(int i=0;i<ShiftSize;i++){
                int cube=G.Zone*ShiftSize+i+1;
                Box(x+18+i*18.3f,y+146,15,7,cube<=G.Cleared?Ink:cube==G.Growth?Rust:Art.Hex("b8ab8a"));
            }
            Txt(x+18,y+157,250,27,hasSave?InventoryLine:"3 STARTERS    /    216 MODS",16,Slate);
            Silhouette(hasSave?G.Gun:0,x+264,y+155,61,Ink);
            GUI.matrix=matrix;
        }
    }
}
