using System;
using UnityEngine;
using V=UnityEngine.Vector3;
using static Brassfall.RangeRun;

namespace Brassfall
{
    public partial class Session
    {
        Texture2D catalog;
        static readonly string[] starterCopy={
            "Time each tap for a bigger hit on the mark.",
            "Each tap fires twice. Hold for a steady stream.",
            "Three hits per burst. Land the last on a mark."
        };
        static readonly Color[] dyes={Art.Hex("d7a649"),Art.Hex("6db8a8"),Art.Hex("acb78b"),
            Art.Hex("c66e49"),Art.Hex("8bb5ce"),Art.Hex("b67761")};
        static readonly Mark[] shelfArt={Mark.Drive,Mark.Compass,Mark.Wallet,Mark.Fault,Mark.Damage,Mark.Streak,
            Mark.Effects,Mark.Drone,Mark.Core,Mark.Time,Mark.New,Mark.Trend};
        static readonly string[] boothTabs={"PICKS","RANKS","CATALOG","MODES","PERKS"};
        int shopTab,shelf,selection,rollPicks,previousRanks,previousMods;
        bool shelfList;
        float swapTime,ticketUntil;
        string receipt;
        readonly int[] offer=new int[3];
        void Caption(float x,float y,float width,float height,string text,int size,Color color,bool center=false)
        {
            type.wordWrap=true;
            Txt(x,y,width,height,text,size,color,body,center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft);
            type.wordWrap=false;
        }
        void Specimen(int gun,float cx,float cy,float width)
        {
            var rect=new Rect(cx-width*.5f,cy-width*.25f,width,width*.5f);
            var uv=new Rect((gun%2)*.5f,(2-gun/2)/3f,.5f,1f/3);
            var saved=GUI.matrix;
            Pivot(-7,new Vector2(cx,cy));
            rect.y+=6;
            GUI.color=new Color(.03f,.026f,.014f,.44f);
            GUI.DrawTextureWithTexCoords(rect,catalog,uv);
            rect.y-=6;
            GUI.color=Color.white;
            GUI.DrawTextureWithTexCoords(rect,catalog,uv);
            GUI.matrix=saved;
        }
        void Starter()
        {
            Panel(900,638);
            float x=mid-408;
            SectionTitle(Mark.Ammo,x,"FIRST ISSUE");
            Right(mid+406,74,401,42,"CHOOSE YOUR STARTER",22,Brass,ital);
            Box(x,132,816,1,Rule);
            for(int i=0;i<3;i++){
                float left=x+277*i;
                bool focus=Focused(i);
                float y=163+25*(1-Settle(opened+.047f*i,5));
                var rect=new Rect(left,y,262,410);
                bool lit=focus || Hot(rect);
                if(lit)y-=4;
                Print(chit,left+3,y+6,262,406,Slate);
                Print(chit,left,y,262,406,lit?Paper:Ivory);
                Box(left+16,y+16,230,28,Ink);
                Txt(left+24,y+16,114,28,"BF   /   0"+(i+1),16,Paper);
                Right(left+237,y+16,98,28,Modes[i],16,dyes[i]);
                Box(left+16,y+44,230,141,dyes[i]);
                Plot(left+28,y+54,206,118,new Color(.1f,.08f,.03f,.13f),Ink);
                Specimen(i,left+131,y+115,236);
                Center(left+131,y+194,230,48,Guns[i].ToUpper(),36,Ink,titleFont);
                Caption(left+22,y+243,218,66,starterCopy[i],18,Slate,true);
                for(int dot=0;dot<18;dot++)Box(left+12+dot*13.6f,y+321,8,1,Rule);
                Print(ribbon,left+16,y+338,230,48,lit?Rust:Ink);
                Center(left+131,y+338,223,48,"TAKE "+Guns[i].ToUpper(),20,Paper);
                if(focus)FocusFrame(rect);
                if(Press(rect)){StartWith(i);return;}
            }
            if(Button(x,600,154,54,"BACK",icon:Mark.Back))Show(Page.Title);
            Txt(x+181,597,628,59,"Swap any time in the armory. Keep all your upgrades.",19,Ivory,body);
        }
        void OpenVendor()
        {
            notice=null;velocity=V.zero;previousRanks=G.Ranks;previousMods=G.Fitted;
            shelf=G.Gun;rollPicks=0;lastFitted=-1;purchaseGlow=ticketUntil=0;receipt=null;
            selectedPart=Math.Max(0,G.NextRank);
            StockPicks();
            SelectTab(G.PendingPerks>0?4:G.Chips>0?0:G.Stock>0?1:0);
        }
        void EndVisit()
        {
            int n=G.Ranks-previousRanks,m=G.Fitted-previousMods;
            if(n+m==0)return;
            string ranks=n==0?"":n+(n==1?" RANK":" RANKS");
            string mods=m==0?"":m+(m==1?" MOD":" MODS");
            Announce("FITTED    /    "+ranks+(n*m>0?"  +  ":"")+mods,SignalGreen);
        }
        void StockPicks()
        {
            offer[0]=G.Suggest(0,rollPicks);
            offer[1]=G.Suggest(1,rollPicks,offer[0]);
            offer[2]=G.Suggest(2,rollPicks,offer[0],offer[1]);
        }
        void Shuffle()
        {
            rollPicks=(rollPicks+1)%DesignCount;
            StockPicks();swapTime=Time.unscaledTime;
        }
        void SetShelf(int s)
        {
            shelfList=false;shelf=Wrap(s,Shelves);
            selection=0;
            bool reading=page==Page.Loadout;
            if(!reading || G.ShelfCount(shelf)>0)
                while(selection<11 && G.Owns(shelf*12+selection)!=reading)selection++;
            paperTime=Time.unscaledTime;
        }
        void SelectTab(int index)
        {
            shopTab=Wrap(index,5);shelfList=false;
            selection=shopTab==3?G.Mode:0;
            if(shopTab==2)SetShelf(shelf);
            paperTime=swapTime=Time.unscaledTime;
        }
        void ConfirmSale(string text)
        {
            receipt=text.ToUpperInvariant();
            ticketUntil=Time.unscaledTime+2.2f;
            SaveRun();
        }
        void FitDesign(int id)
        {
            if(!Serving || !G.CanFit(id) || !record.Command(Record.ModBase+id))return;
            ConfirmSale("FITTED   /   "+Designs[id].Name);
            // Leave the two unchosen cards in place, even when the shared
            // shelf rotates. A second tap always buys the card still visible.
            for(int i=0;i<3;i++)if(offer[i]==id)
                offer[i]=G.Suggest(i,rollPicks,offer[(i+1)%3],offer[(i+2)%3]);
            if(shopTab==0)swapTime=Time.unscaledTime;
            if(shopTab==2 && G.ShelfCount(shelf)<12)
                do selection=Wrap(selection+1,12);while(G.Owns(shelf*12+selection));
        }
        void SetSpecialty(int mode)
        {
            if(!Serving || !record.Command(Record.ModeBase+mode))return;
            ConfirmSale("ACTIVE   /   "+Sections[6+mode]);
            StockPicks();
        }
        void TakePerk(int index)
        {
            if(!Serving || G.FirstPerk<0 || index<0 || index>2)return;
            int id=G.FirstPerk*3+index;
            if(!record.Command(Record.PerkBase+id))return;
            ConfirmSale("CLAIMED   /   "+Perks[id]);
            swapTime=Time.unscaledTime;
        }
        void ShopInput(int step,int shoulder,bool accept,bool alternate)
        {
            if(!Serving)return;
            if(shoulder!=0){SelectTab(shopTab+shoulder);return;}
            int dir=Math.Sign(step);
            if(shopTab==0){
                selection=Wrap(selection+dir,3);
                if(alternate)Shuffle();
                else if(accept)FitDesign(offer[selection]);
            }else if(shopTab==1){
                if(dir!=0){selectedPart=Wrap(selectedPart+dir,8);purchaseGlow=0;paperTime=Time.unscaledTime;}
                if(alternate)PinPart(selectedPart);
                else if(accept)InstallPart(selectedPart);
            }else if(shopTab==2){
                if(alternate){SetShelf(shelf+1);return;}
                if(shelfList){
                    selection=Wrap(selection+dir*(Math.Abs(step)==1?3:1),Shelves);
                    if(accept)SetShelf(selection);
                }else if(Math.Abs(step)==2)SetShelf(shelf+dir);
                else if(accept)FitDesign(shelf*12+selection);
                else selection=Wrap(selection+dir,12);
            }else if(shopTab==3){
                selection=Wrap(selection+dir,4);
                if(accept)SetSpecialty(selection);
            }else{
                selection=Wrap(selection+dir,3);
                if(accept)TakePerk(selection);
            }
        }
        void Shop()
        {
            if(!Serving){Show(Page.Play);return;}
            Panel(900,638);
            float x=mid-406;
            Icon(Mark.Tool,x,63,38,Brass);
            Txt(x+51,54,350,56,"THE EXCHANGE",38,Paper,titleFont);
            Icon(Mark.Core,mid+28,69,30,SignalGreen);
            Txt(mid+66,58,125,49,G.Chips+(G.Chips==1?" CHIP":" CHIPS"),24,SignalGreen);
            Right(mid+405,54,211,55,"$"+Fmt(G.Cash),32,Brass,titleFont);
            for(int i=0;i<5;i++){
                float left=x+164*i;
                bool active=i==shopTab;
                var area=new Rect(left,121,155,50);
                Print(ribbon,left,121,155,50,active?Brass:Hot(area)?Rule:Metal);
                int count=i==0?G.Chips:i==1?G.Stock:i==4?G.PendingPerks:0;
                string tag=boothTabs[i]+(count>0?"   "+count:"");
                Center(left+77,120,144,50,tag,20,active?Ink:count>0?SignalGreen:Paper);
                if(Press(area)){SelectTab(i);return;}
            }
            switch(shopTab){
                case 0: Offers(x,false);break;
                case 1: Ranks(x);break;
                case 2: Catalog(x);break;
                case 3: Specialties(x);break;
                case 4: Offers(x,true);break;
            }
            Box(x,596,812,1,Rule);
            if(Button(x,608,137,49,"LEAVE",false,18,icon:Mark.Back)){Show(Page.Play);return;}
            if(shopTab==0 && Button(x+620,608,193,49,"RESHUFFLE",false,18,G.Fitted<DesignCount,Mark.New))Shuffle();
            if(shopTab==1 && Button(x+619,608,193,49,G.Pinned==selectedPart?"UNPIN":"PIN RANK",false,18,G.Available(selectedPart),Mark.Pin))PinPart(selectedPart);
            if(shopTab==2 && Button(x+619,608,193,49,shelfList?"BACK TO MOD":"ALL SHELVES",false,18,icon:Mark.Sheet)){
                if(shelfList)SetShelf(shelf);
                else {selection=shelf;shelfList=true;}
            }
            string footer=shopTab==0?G.Fitted+" / 216 FITTED    ·    ONE CHIP EACH":
                shopTab==1?G.Ranks+" / 144 RANKS    ·    ALL WEAPONS":
                shopTab==2?"EACH MOD ALSO ADDS 0.4% BASE POWER":
                shopTab==3?"SWITCH FOR FREE. YOUR MODS STAY FITTED.":"PERMANENT   /   ONE CHOICE PER SET";
            bool sold=Time.unscaledTime<ticketUntil;
            if(sold)Icon(Mark.Check,x+170,620,26,SignalGreen);
            Txt(x+(sold?205:167),606,445,53,sold?receipt:footer,18,sold?SignalGreen:Ivory);
        }
        void Badge(int group,float cx,float cy,float size,Color ink)
        {
            if(group<6){Specimen(group,cx,cy,size*1.66f);return;}
            var saved=GUI.matrix;
            for(int j=0;j<32;j++){
                float r=size*.46f;
                Box(cx-1.4f,cy-r,2.8f,j%4==0?r*.19f:r*.072f,ink);
                Pivot(11.25f,new Vector2(cx,cy));
            }
            GUI.matrix=saved;
            Icon(shelfArt[group-6],cx-size*.316f,cy-size*.316f,size*.632f,ink);
        }
        static string Scope(int shelf)=>shelf<6?"WEAPON":shelf<10?"MODE":"SHARED";
        string Status(int group)=>group<6?group==G.Gun?"CURRENT GUN":"ON "+Guns[group].ToUpper():
            group<10?group-6==G.Mode?"CURRENT MODE":"IN "+Sections[group].ToUpper():"ALL LOADOUTS";
        void Offers(float x,bool perks)
        {
            int set=G.FirstPerk;
            if(perks && set<0){PerkLedger(x);return;}
            Txt(x,177,804,36,perks?"SET 0"+(set+1)+"   /   PICK ONE PERMANENT PERK":
                G.Fitted==DesignCount?"ALL 216 MODS FITTED":G.Chips>0?"FIT A MOD    /    "+Guns[G.Gun].ToUpper()+"   +   "+Sections[6+G.Mode].ToUpper():"BREAK THROUGH THE CUBE TO EARN CHIPS",17,Ivory);
            for(int i=0;i<3;i++){
                int id=perks?set*3+i:offer[i];
                float left=x+i*275;
                float y=216+(1-Settle(swapTime+i*.043f,6))*16;
                if(id<0){Stamp(left+44,353,165,50,"SOLD OUT",Teal);continue;}
                int group=perks?0:id/12;
                string over=perks?fields[id]:Sections[group].ToUpper();
                string title=perks?Perks[id]:Designs[id].Name;
                string text=perks?PerkText[id]:Designs[id].Text;
                bool ready=perks || G.CanFit(id);
                var rect=new Rect(left,y,262,363);
                bool lit=MenuFocus && selection==i || ready && Hot(rect);
                var dye=printsInk[i];
                Print(chit,left+4,y+6,262,363,Slate);
                Print(chit,left,y,262,363,lit?Paper:Ivory);
                Print(ribbon,left+14,y+14,233,34,dye);
                Txt(left+25,y+13,153,35,over,18,Paper);
                Right(left+233,y+13,84,35,perks?"PERK":Scope(group),15,Paper);
                Plot(left+26,y+60,210,91,new Color(.16f,.13f,.07f,.12f),Rule);
                if(perks)Seal(id,left+80,y+54,103,dye);
                else Badge(group,left+131,y+105,117,dye);
                Center(left+131,y+156,243,41,title.ToUpper(),27,Ink,titleFont);
                Caption(left+17,y+196,228,68,text,17,Slate,true);
                Center(left+131,y+262,233,24,perks?"CHOOSE CAREFULLY":Status(group)+"   /   #"+(id+1).ToString("000"),15,dye);
                for(int k=0;k<20;k++)Box(left+13+12*k,y+291,7,1,Rule);
                Print(ribbon,left+16,y+303,230,45,lit && ready?Rust:ready?Ink:Rule);
                Center(left+129,y+302,219,45,perks?"CLAIM":ready?"FIT   /   1 CHIP":"NEED 1 CHIP",19,Paper);
                if(MenuFocus && selection==i)FocusFrame(rect);
                if(Press(rect,ready)){selection=i;if(perks)TakePerk(i);else FitDesign(id);return;}
            }
        }
        void PerkLedger(float x)
        {
            Txt(x,181,812,41,"EVERY 17 CUBES   /   CHOOSE ONE OF THREE PERKS AT THE COUNTER",18,Ivory);
            for(int i=0;i<5;i++){
                float y=232+i*71;
                int id=G.PerksTaken[i];
                int gate=(i+1)*ShiftSize;
                Box(x,y,812,64,Metal);
                if(id>=0)Seal(id,x+15,y+7,50,sectorInk[i]);
                else if(G.Cleared>=gate)Icon(Mark.Star,x+23,y+16,33,Brass);
                else Icon(Mark.Lock,x+23,y+16,33,Rule);
                Txt(x+87,y,108,64,"SET 0"+(i+1),19,Brass);
                Txt(x+199,y,219,64,id<0?"CUBE "+gate:Perks[id].ToUpper(),23,Paper);
                Txt(x+421,y,373,64,id>=0?PerkText[id]:G.Cleared>=gate?"Ready at the Exchange":
                    Quantity(gate-G.Cleared,"cube")+" to go",18,id>=0?SignalGreen:G.Cleared>=gate?Brass:Pale,body);
            }
        }
        string Specialty(int i)=>i==0?"Every "+G.BlitzPeriod+" hits trigger a pulse.":i==2?
                    "Loot empowers your next "+(G.Owns((int)Mod.Vault)?18:12)+" hits.":i==3?
                    "Boost the first "+G.SeismicLimit+" hits on each skin.":ModeDetails[i];
        void Specialties(float x)
        {
            Txt(x,178,810,43,"CHOOSE A PLAY STYLE    /    ONE MODE ACTIVE AT A TIME",17,Ivory);
            for(int i=0;i<4;i++){
                float y=226+91*i;
                bool active=G.Mode==i;
                var area=new Rect(x,y,812,82);
                Box(x,y,812,82,active?Art.Hex("223a31"):Hot(area)?Rule:Metal);
                Badge(6+i,x+50,y+41,78,dyes[i]);
                Txt(x+106,y+3,144,43,Sections[i+6].ToUpper(),24,Paper,titleFont);
                Txt(x+106,y+43,144,28,G.ShelfCount(i+6)+" / 12 MODS",16,active?Teal:Pale);
                Caption(x+267,y+5,378,72,Specialty(i),18,Ivory);
                Print(ribbon,x+666,y+17,129,47,active?SignalGreen:Ink);
                Center(x+730,y+17,119,46,active?"ACTIVE":"SELECT",18,active?Ink:Paper);
                if(MenuFocus && i==selection)FocusFrame(area);
                if(Press(area,!active)){selection=i;SetSpecialty(i);return;}
            }
        }
    }
}
