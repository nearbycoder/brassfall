using System;
using UnityEngine;
using V=UnityEngine.Vector3;
using static Brassfall.RangeRun;

namespace Brassfall
{
    public partial class Session
    {
        static readonly Color Gold=Art.Hex("ffbd20"), Mint=Art.Hex("61f4d2"), Paper=Art.Hex("edf2ee"),
            Ink=Art.Hex("101b24"), Slate=Art.Hex("21313e"), Pale=Art.Hex("a8bec9"), Coral=Art.Hex("ff6642"),
            Shade=new Color(.028f,.064f,.095f,.86f);
        GUIStyle type;
        Texture2D gradient;
        Font titleFont,bold,body,ital;
        float w,mid,inset;
        void SetupType()
        {
            gradient=new Texture2D(256,1,TextureFormat.RGBA32,false);
            gradient.wrapMode=TextureWrapMode.Clamp;
            for(int i=0;i<256;i++) gradient.SetPixel(i,0,new Color(.025f,.064f,.093f,.99f*(1-Mathf.SmoothStep(0,1,(i-28)/222f))));
            gradient.Apply();
            titleFont=Resources.Load<Font>("Type/Anton-Regular");
            bold=Resources.Load<Font>("Type/BarlowCondensed-ExtraBold");
            body=Resources.Load<Font>("Type/Barlow-SemiBold");
            ital=Resources.Load<Font>("Type/BarlowCondensed-BoldItalic");
        }
        static string Fmt(double n)
        {
            if(n<1000)return Math.Round(n).ToString("0");
            int k=Math.Min(6,(int)Math.Floor(Math.Log10(n)/3));
            return (n/Math.Pow(1000,k)).ToString("0.##")+new[]{"","K","M","B","T","Q","Qi"}[k];
        }
        void Box(float x,float y,float width,float height,Color c)
        {
            GUI.color=c;
            GUI.DrawTexture(new Rect(x,y,width,height),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        void Txt(float x,float y,float width,float height,string text,int size,Color color,Font font=null,TextAnchor anchor=TextAnchor.MiddleLeft)
        {
            type.alignment=anchor;type.font=font??bold;type.fontSize=size;type.normal.textColor=color;
            GUI.Label(new Rect(x,y,width,height),text,type);
        }
        void Center(float x,float y,float width,float height,string text,int size,Color color,Font font=null)=>
            Txt(x-width*.5f,y,width,height,text,size,color,font,TextAnchor.MiddleCenter);
        void Right(float x,float y,float width,float height,string text,int size,Color color,Font font=null)=>
            Txt(x-width,y,width,height,text,size,color,font,TextAnchor.MiddleRight);
        void Shadow(float x,float y,string s,int size,Color c,Font font=null)
        {
            Center(x+1,y+2,540,size+8,s,size,Ink,font);Center(x,y,540,size+8,s,size,c,font);
        }
        void Bar(float x,float y,float width,float height,float frac,Color c)
        {
            Box(x,y,width,height,Slate); Box(x,y,width*Mathf.Clamp01(frac),height,c);
        }
        void Stripes(float x,float y,float height,Color c)
        {
            var m=GUI.matrix;
            GUIUtility.RotateAroundPivot(21,new Vector2(x,y));
            for(int i=0;i<3;i++)Box(x+i*height*.32f,y-i*height*.12f,height*.194f,height,c);
            GUI.matrix=m;
        }
        bool Button(float x,float y,float width,float height,string text,bool primary=false,int fs=21,bool enabled=true)
        {
            var rect=new Rect(x,y,width,height);
            bool hot=enabled && rect.Contains(UnityEngine.Event.current.mousePosition) && Cursor.visible;
            Box(x,y,width,height,enabled?(primary?(hot?Paper:Gold):(hot?Art.Hex("395361"):Slate)):Slate);
            if(!primary)Box(x,y+height-2,width,2,hot?Gold:Art.Hex("334854"));
            Center(x+width/2,y-1,width,height,text,fs,enabled?(primary?Ink:Paper):Pale);
            return enabled && GUI.Button(rect,GUIContent.none,GUIStyle.none);
        }
        void OnGUI()
        {
            if(UnityEngine.Event.current.type==EventType.Layout)return;
#if BRASS_CAPTURE
            if(proof && clean)return;
#endif
            if(type==null)type=new GUIStyle{clipping=TextClipping.Clip};
            float s=Screen.height/720f;
            w=Screen.width/s;mid=w/2;
            inset=Mathf.Max(24f,Screen.safeArea.xMin/s+10f);
            GUI.matrix=Matrix4x4.Scale(new V(s,s,1));
            if(w<930)
            {
                Box(0,0,w,720,Ink);Center(mid,315,w,80,"ROTATE TO LANDSCAPE",Mathf.Min(33,(int)w/14),Gold);return;
            }
            switch(page)
            {
                case Page.Title: Title();break;
                case Page.Play:
                    if(Live || intro>0)Hud();
                    else if(G.State==Phase.Draft)Draft();
                    else Debrief();
                    break;
                case Page.Workshop:Shop();break;
                case Page.Locker:Locker();break;
                case Page.Pause:Paused();break;
                case Page.Guide:Guide();break;
                case Page.Reset:
                    Panel(560,290);Center(mid,253,530,54,"RESET CAMPAIGN?",43,Paper,titleFont);
                    Center(mid,320,524,42,"This replaces your current save and all unlocks.",19,Pale,body);
                    if(Button(mid-245,401,230,59,"CANCEL"))Show(back);
                    if(Button(mid+15,401,230,59,"START OVER",true))
                    { SetRecord(new Record());hasSave=true;SaveRun();Show(Page.Play); }
                    break;
            }
            if(saveError)Center(mid,674,750,39,"SAVE ERROR   /   CHECK STORAGE",19,Coral);
            GUI.matrix=Matrix4x4.identity;
        }
        void Title()
        {
            float x=Mathf.Max(inset+18,w*.065f);
            GUI.DrawTexture(new Rect(0,0,w*.68f,720),gradient);
            Stripes(x+9,111,24,Gold);
            Txt(x+44,101,500,44,"RANGE COMMAND     /     01",20,Gold);
            Txt(x,142,660,155,"BRASSFALL",Math.Min(133,(int)(w*.108f)),Paper,titleFont);
            Txt(x+5,306,550,40,"BREAK THE CORE.   BUILD YOUR ARSENAL.",24,Paper,ital);
            if(Button(x+5,394,318,65,hasSave?(G.State==Phase.Complete?"CAMPAIGN REPORT":"RESUME    /    "+G.Level.ToString("00")):"START CAMPAIGN     +",true,26))
                Show(Page.Play);
            if(Button(x+5,470,318,52,"FIELD MANUAL")){back=Page.Title;Show(Page.Guide);}
            if(hasSave && Button(x+5,533,318,52,"NEW CAMPAIGN")){back=page;Show(Page.Reset);}
            Txt(x+5,649,580,36,"V 1.0.0      /      NEARBYCODER",16,Pale);
        }
        void Hud()
        {
            float x=inset;
            Box(x,22,179,63,Shade);Box(x,22,4,63,Gold);
            Txt(x+16,23,150,23,"CREDITS",15,Pale);
            Txt(x+16,39,160,42,"$"+Fmt(G.Cash),30,Gold);
            Box(mid-214,19,428,81,Shade);
            Txt(mid-198,23,305,30,"STAGE "+G.Level.ToString("00")+"   /   "+Zones[G.Zone].ToUpper(),21,Paper);
            Right(mid+198,23,124,30,Classes[(G.Level-1)%5].ToUpper(),18,Gold);
            Bar(mid-198,59,396,9,(float)(G.Hp/G.MaxHp),G.Boss?Coral:Gold);
            for(int i=1;i<G.Layers;i++)Box(mid-198+i*396f/G.Layers-1,58,3,12,Ink);
            Txt(mid-198,70,260,26,Fmt(G.Hp)+" / "+Fmt(G.MaxHp),16,Paper,body);
            Right(mid+198,70,175,26,"MARKS   "+Math.Min(G.Bulls,G.Required)+" / "+G.Required,16,Mint);
            if(Direct)
            {
                if(Button(w-x-139,22,83,46,"ARMORY",false,17))Show(Page.Locker);
                if(Button(w-x-48,22,48,46,"II"))Pause();
            }
            else Right(w-x,18,180,34,"[ ESC ]   PAUSE",17,Ink);
            if(G.Streak>1)
            {
                Box(w-x-162,86,162,60,Shade);
                Right(w-x-12,91,144,46,G.Streak+"  STREAK",30,Gold,ital);
            }
            bool link=G.State==Phase.Interlock;
            if(link)
            {
                Shadow(mid,109,"SHOOT THE LOCKS IN ORDER",25,Gold);
                Bar(mid-84,147,168,6,(float)G.Hold/G.LockTime,Mint);
                for(int j=G.Links;j<G.LinkCount;j++)
                {
                    V v=Ui(locks[j].position);
                    if(v.z>0)Shadow(v.x,v.y-17,(j+1).ToString(),25,j==G.Links?Gold:Paper);
                }
            }
            else if(G.State==Phase.Clear)Shadow(mid,230,"CORE DOWN",66,Gold,titleFont);
            else if(G.Event>=0)Shadow(mid,111,EventNames[G.Event].ToUpper()+"   "+(G.Forecast/30+1)+"s",24,Gold,ital);
            if(!link && Live && G.HasCache)
            {
                V p=Ui(cache.position); if(p.z>0)Shadow(p.x,p.y-55,G.Jackpot?"AIRSTRIKE":"+ SUPPLY",17,G.Jackpot?Gold:Mint);
            }
            for(int j=0;j<hits.Length;j++)
            {
                var h=hits[j];if(h.age<=0)continue;
                V v=Ui(h.at);if(v.z>0)Shadow(v.x,v.y-(.8f-h.age)*94-34,h.text,h.size,h.color,ital);
            }
            if(G.Airstrike && Live)Shadow(mid,500,"AIRSTRIKE READY   /   HIT A MARK",20,Gold);
            if(!mobile && Live)
            {
                V p=Direct?pointer*(720f/Screen.height):new V(mid,360);
                Cross(p.x,720-p.y,impactTimer>0?critical?Gold:Mint:Paper);
            }
            float ax=w-x-211;
            Box(ax,610,211,85,Shade);
            Txt(ax+14,612,194,27,(G.Gun+1).ToString("00")+"  /  "+Guns[G.Gun].ToUpper(),20,Pale);
            Txt(ax+12,634,193,46,link?"FREE FIRE":G.Reload>0?"RELOADING":G.Unlimited?"UNLIMITED":G.Ammo.ToString("00")+"  /  "+G.Capacity,link||G.Reload>0||G.Unlimited?28:36,Paper);
            Bar(ax+13,681,185,5,G.Reload>0?1-(float)G.Reload/G.ReloadTime:(float)G.Ammo/G.Capacity,Gold);
            if(Direct && GUI.Button(new Rect(ax,610,211,85),GUIContent.none,GUIStyle.none))record.Command(11);
            bool affordable=false;
            for(int i=0;i<8;i++)affordable|=G.CanBuy(i);
            if(Button(x,630,195,65,(Direct?"":"[ TAB ]   ")+"UPGRADES"+(affordable?"  +":""),affordable,21))Show(Page.Workshop);
            Box(mid-147,637,294,58,Shade);
            Center(mid,639,280,33,G.Fury>0?"OVERDRIVE   /   "+(G.Fury/30+1)+"s":(auto?"AUTO":"[ SPACE ]")+"   /   OVERDRIVE  "+G.Meter+"%",19,G.Fury>0?Gold:Paper);
            Bar(mid-131,676,262,7,G.Fury>0?(float)G.Fury/G.FuryDuration:G.Meter/100f,Mint);
            if(Direct && GUI.Button(new Rect(mid-147,637,294,58),GUIContent.none,GUIStyle.none))drive=true;
            if(mobile){Box(x,434,128,65,Shade);Center(x+64,434,126,65,"<       >",32,Paper);}
            if(!link && Live && G.Level==1 && G.Layer==0)
                Shadow(mid,566,Direct?"HOLD ON THE BULLSEYE TO FIRE":"HOLD LMB TO FIRE   /   AIM AT THE BULLSEYE",21,Paper);
            else if(!link && Live && G.Hp<=G.MaxHp*(G.Layers-G.Layer-1)/G.Layers+1 && G.Bulls<G.Required)Shadow(mid,566,"ARMOR LOCKED   /   HIT THE BULLSEYE",21,Gold);
            else if(!link && Live && G.Level==1 && G.Layer==1)Shadow(mid,566,"SHOOT SUPPLY DRONES FOR CASH AND A REFILL",21,Paper);
        }
        V Ui(V p){V v=lens.WorldToScreenPoint(p);return new V(v.x*720/Screen.height,720-v.y*720/Screen.height,v.z);}
        void Cross(float x,float y,Color c)
        {
            var old=GUI.matrix;
            if(impactTimer>0)GUIUtility.RotateAroundPivot(45,new Vector2(x,y));
            for(int j=0;j<4;j++)
            {
                GUIUtility.RotateAroundPivot(90,new Vector2(x,y));
                Box(x-2,y+6,4,12,Ink);Box(x-1,y+7,2,10,c);
            }
            GUI.matrix=old;Box(x-1.5f,y-1.5f,3,3,c);
        }
        void Panel(float width,float height)
        {
            Box(0,0,w,720,new Color(.02f,.045f,.071f,.65f));
            Box(mid-width/2,360-height/2,width,height,Ink);
            Box(mid-width/2,360-height/2,width,4,Gold);
        }
        void Header(string text,string sub)
        {
            Stripes(mid-390,82,25,Gold);Txt(mid-349,61,485,66,text,40,Paper,titleFont);
            Right(mid+399,74,322,48,sub,25,Gold);
        }
        void Shop()
        {
            Panel(863,632);Header("UPGRADES","$"+Fmt(G.Cash));
            for(int i=0;i<8;i++)
            {
                float x=mid-404+(i%2)*411,y=149+(i/2)*99;
                Box(x,y,397,87,Slate);
                bool can=G.CanBuy(i),open=G.Level>=Unlock[i],full=G.Rank[i]>=G.Limit(i);
                Txt(x+14,y+7,260,36,Parts[i].ToUpper()+"   "+G.Rank[i]+"/"+G.Limit(i),23,open?Paper:Pale);
                Txt(x+14,y+43,254,31,Descriptions[i],16,Pale,body);
                if(Button(x+268,y+16,117,54,!open?"STAGE "+Unlock[i]:full?"MAX":"$"+Fmt(G.Cost(i)),can,19,can))
                {record.Command(i);SaveRun();}
            }
            Txt(mid-402,554,560,30,"DAMAGE  "+Fmt(G.Power)+"      /      RATE  "+G.Tempo+"      /      MARK  x"+G.Focus.ToString("0.0"),20,Mint);
            Txt(mid-402,589,564,37,"Clear more stages to raise rank limits.",17,Pale,body);
            if(Button(mid+199,570,202,63,"BACK",true))Show(Page.Play);
        }
        void Locker()
        {
            Panel(863,632);Header("ARMORY","STAGE "+G.Level.ToString("00"));
            for(int i=0;i<6;i++)
            {
                int j=i;float x=mid-401+(i%2)*411,y=145+(i/2)*121;
                bool open=j<=G.MaxGun;
                Box(x,y,392,109,j==previewGun?Art.Hex("364d59"):Slate);
                Txt(x+15,y+7,270,37,(i+1).ToString("00")+"  "+Guns[j].ToUpper(),26,open?Paper:Pale);
                Txt(x+15,y+43,230,29,RangeRun.Types[j],17,Pale,body);
                Txt(x+15,y+71,318,28,open?(G.Gun==j?"EQUIPPED":"AVAILABLE"):"UNLOCKS AT STAGE "+Issue[i],16,open?Mint:Pale);
                if(open && G.Gun!=j && Button(x+266,y+28,111,52,"EQUIP",true,19,G.State==Phase.Active && G.Reload==0))
                { if(record.Command(12+j)){SaveRun();Show(Page.Play);} }
            }
            Txt(mid-395,522,780,40,G.Reload>0 || G.State!=Phase.Active?"Finish the reload or lock sequence to change guns.":"Switch from the range with keys 1 through 6.",19,Pale,body);
            if(Button(mid+198,573,201,60,"BACK",true))Show(Page.Play);
        }
        void Draft()
        {
            Panel(864,428);HeaderDraft();
            for(int i=0;i<3;i++)
            {
                float x=mid-405+i*275;int j=G.Zone*3+i;
                Box(x,287,259,241,Slate);
                Txt(x+15,302,233,35,"0"+(i+1),21,Gold,ital);
                Center(x+129,343,250,43,Perks[j].ToUpper(),28,Paper);
                Center(x+129,393,250,35,PerkText[j],16,Pale,body);
                if(Button(x+16,454,227,54,"SELECT",true)){Advance(i);return;}
            }
        }
        void HeaderDraft()
        {
            Center(mid,174,815,64,"PICK A FIELD PERK",43,Gold,titleFont);
            Center(mid,235,815,34,"Your choice stays with you for the rest of the campaign.",18,Paper,body);
        }
        void Debrief()
        {
            bool done=G.State==Phase.Complete;
            Panel(764,458);
            Center(mid,166,710,43,done?"30  /  30     +     ALL SECTORS CLEAR":Zones[G.Zone].ToUpper()+"     /     STAGE "+G.Level.ToString("00"),23,Gold);
            Center(mid,215,710,88,done?"RANGE MASTER":"CORE DESTROYED",59,Paper,titleFont);
            Center(mid,319,735,48,"$"+Fmt(G.Earned)+"  EARNED     /     "+G.Best+"  BEST STREAK     /     "+(G.Ticks/1800)+"m "+(G.Ticks/30%60)+"s",22,Mint);
            int unlock=Array.IndexOf(Issue,G.Level+1);
            Center(mid,384,700,43,done?"All six weapons secured. Start a new campaign from the menu.":unlock>0?"NEXT UNLOCK   /   "+Guns[unlock].ToUpper()+"     +     "+RangeRun.Types[unlock].ToUpper():G.Level==30?"The last Citadel is down.":"Stage time   /   "+G.RoundTicks/30+"s",20,Paper,body);
            if(done)
            {
                if(Button(mid-139,471,278,65,"MAIN MENU",true))Show(Page.Title);
                return;
            }
            if(Button(mid-320,471,306,65,"UPGRADES"))Show(Page.Workshop);
            if(Button(mid+14,471,306,65,G.Level==30?"FINISH":G.Boss?"CHOOSE PERK":"NEXT STAGE   +",true))Advance(0);
        }
        void Toggle(float y,string label,string key,ref bool value)
        {
            if(Button(mid-266,y,532,48,label+"     /     "+(value?"ON":"OFF"),false,19))
            { value=!value;PlayerPrefs.SetInt(key,value?1:0);PlayerPrefs.Save(); }
        }
        void Paused()
        {
            Panel(605,638);Center(mid,64,540,65,"RANGE PAUSED",42,Paper,titleFont);
            if(Button(mid-266,149,532,57,"RESUME",true))Show(Page.Play);
            Toggle(218,"SOUND","sound",ref audioOn);Toggle(274,"CAMERA KICK","motion",ref motion);
            Toggle(330,"AUTO OVERDRIVE","automatic",ref auto);
            if(!mobile)Toggle(386,"CURSOR AIM","point",ref pointMode);
            if(Button(mid-266,443,532,48,"LOOK SPEED    /    "+sensitivity.ToString("0.0")))
            {
                sensitivity=sensitivity>2.3f?.6f:sensitivity+.3f;PlayerPrefs.SetFloat("sensitivity",sensitivity);
            }
            if(Button(mid-266,507,532,49,"FIELD MANUAL")){back=page;Show(Page.Guide);}
            if(Button(mid-266,570,532,58,"SAVE AND RETURN TO TITLE")){SaveRun();Show(Page.Title);}
        }
        void Guide()
        {
            Panel(864,595);Header("FIELD MANUAL","RANGE COMMAND");
            string[] tips={
                "Hold fire on moving rings. Each armor layer needs a minimum number of marks.",
                "When armor closes, shoot the numbered locks in order. Lock shots are free.",
                "Shoot drones for ammo and cash. Orange drones add an airstrike to your next mark.",
                "Open upgrades during combat. Buy Impact first, then boost fire rate and capacity.",
                "Overdrive doubles damage and gives free shots. It triggers automatically by default.",
                "Every fifth core is a Citadel. Clear it to enter the next sector and choose a perk.",
                "Mouse   Aim   /   LMB   Fire   /   RMB   Zoom   /   WASD   Move   /   F   Center",
                "Tab   Upgrades   /   Q   Armory   /   R   Reload   /   Space   Overdrive   /   Esc   Pause",
                "Touch   Hold to fire, tap the magazine to reload, use the left arrows to circle."
            };
            for(int i=0;i<tips.Length;i++)Txt(mid-395,146+i*43,799,40,tips[i],18,i<6?Paper:Mint,body);
            if(Button(mid+185,561,213,61,"BACK",true))Show(back);
        }
    }
}
