using System;
using UnityEngine;
using V=UnityEngine.Vector3;
using static Brassfall.RangeRun;

namespace Brassfall
{
    public partial class Session
    {
        static readonly Color Gold=Art.Hex("ff993a"), Mint=Art.Hex("e9d6aa"), Paper=Art.Hex("f3ecdf"),
            Ink=Art.Hex("141512"), Slate=Art.Hex("302f2b"), Pale=Art.Hex("bdb9ad"), Coral=Art.Hex("ff5922"),
            Shade=new Color(.047f,.048f,.043f,.87f);
        GUIStyle type;
        Texture2D ribbon,plate,chit;
        readonly Texture2D[] diagrams=new Texture2D[8];
        static readonly Color Rust=Art.Hex("ea6028"),Brass=Art.Hex("ffad49"),Metal=Art.Hex("292925"),
            Ivory=Art.Hex("eddfbb"),Rule=Art.Hex("585449"),Teal=Art.Hex("94d5bd");
        Texture2D gradient,wordmark,patina,falloff;
        Font titleFont,bold,body,ital;
        float w,mid,inset,pixelScale;
        float paperTime,opened;
        float Settle(float start,float speed=6)
        {
            if(!motion)return 1;
            float t=Mathf.Clamp01((Time.unscaledTime-start)*speed);
            return 1-(1-t)*(1-t)*(1-t);
        }
        void SetupType()
        {
            ribbon=Resources.Load<Texture2D>("Type/Ribbon");
            plate=Resources.Load<Texture2D>("Type/Plate");
            chit=Resources.Load<Texture2D>("Type/Chit");
            for(int i=0;i<8;i++)diagrams[i]=Resources.Load<Texture2D>("Type/Diagram"+i);
            gradient=new Texture2D(256,1,TextureFormat.RGBA32,false);
            gradient.wrapMode=TextureWrapMode.Clamp;
            for(int i=0;i<256;i++) gradient.SetPixel(i,0,new Color(.046f,.044f,.037f,.99f*(1-Mathf.SmoothStep(0,1,(i-28)/222f))));
            gradient.Apply();
            wordmark=Resources.Load<Texture2D>("Type/Wordmark");
            patina=new Texture2D(256,128,TextureFormat.RGBA32,false);
            byte[] samples=Resources.Load<TextAsset>("wear").bytes;
            for(int y=0;y<128;y++)for(int x=0;x<256;x++)
            {
                int i=(y*1024+x)*4;
                float lum=Mathf.Clamp01(.92f+.0009f*samples[i]-.00073f*samples[i+1]-.0013f*samples[i+2]);
                patina.SetPixel(x,y,new Color(lum,lum,lum,1));
            }
            patina.Apply();
            falloff=new Texture2D(1,128,TextureFormat.RGBA32,false);
            falloff.wrapMode=TextureWrapMode.Clamp;
            for(int i=0;i<128;i++)falloff.SetPixel(0,i,new Color(.016f,.014f,.012f,.84f*Mathf.Pow(i/127f,1.82f)));
            falloff.Apply();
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
            GUI.DrawTexture(new Rect(x,y,width,height),height>25 && width>40?patina:Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        void Txt(float x,float y,float width,float height,string text,int size,Color color,Font font=null,TextAnchor anchor=TextAnchor.MiddleLeft)
        {
            // Lay out in design units, but rasterize glyphs at the actual output resolution.
            float s=pixelScale;
            type.alignment=anchor;type.font=font??bold;
            type.fontSize=Mathf.RoundToInt(size*s);type.normal.textColor=color;
            var original=GUI.matrix;
            GUI.matrix=original*Matrix4x4.Scale(new V(1/s,1/s,1));
            GUI.Label(new Rect(Mathf.Round(x*s),Mathf.Round(y*s),Mathf.Ceil(width*s),Mathf.Ceil(height*s)),text,type);
            GUI.matrix=original;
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
        static void Pivot(float degrees,Vector2 center)
        {
            V pivot=new V(center.x,center.y,0);
            GUI.matrix=GUI.matrix*Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(Quaternion.Euler(0,0,degrees))*Matrix4x4.Translate(-pivot);
        }
        void Stripes(float x,float y,float height,Color c)
        {
            var m=GUI.matrix;
            Pivot(21,new Vector2(x,y));
            for(int i=0;i<3;i++)Box(x+i*height*.32f,y-i*height*.12f,height*.194f,height,c);
            GUI.matrix=m;
        }
        void Print(Texture texture,float x,float y,float width,float height,Color color)
        {
            GUI.color=color;GUI.DrawTexture(new Rect(x,y,width,height),texture);
            GUI.color=Color.white;
        }
        bool Press(Rect area,bool enabled=true)
        {
            bool pressed=GUI.Button(area,GUIContent.none,GUIStyle.none);
            if(enabled && pressed)Sample("Click",.52f,true);
            return enabled && pressed;
        }
        bool Hot(Rect area)=>!usingPad && Cursor.visible && area.Contains(UnityEngine.Event.current.mousePosition);
        bool Button(float x,float y,float width,float height,string text,bool primary=false,int fs=21,bool enabled=true)
        {
            var rect=new Rect(x,y,width,height);
            bool hot=enabled && Hot(rect);
            var face=enabled?(primary?(hot?Paper:Brass):(hot?Rule:Metal)):Metal;
            Print(ribbon,x,y+3,width,height,new Color(0,0,0,.4f));
            Print(ribbon,x,y,width,height,face);
            if(primary || hot)Box(x+4,y+height*.31f,3,height*.38f,primary?Rust:Brass);
            Center(x+width/2-2,y-1,width-8,height,text,fs,enabled?(primary?Ink:Paper):Pale);
            return Press(rect,enabled);
        }
        void Stamp(float x,float y,float width,float height,string text,Color color)
        {
            var old=GUI.matrix;
            Pivot(-6,new Vector2(x+width/2,y+height/2));
            Box(x,y,width,2,color);Box(x,y+height-2,width,2,color);
            Box(x,y,2,height,color);Box(x+width-2,y,2,height,color);
            Center(x+width/2,y,width,height,text,16,color);
            GUI.matrix=old;
        }
        void OnGUI()
        {
            if(UnityEngine.Event.current.type==EventType.Layout)return;
#if BRASS_CAPTURE
            if(proof && clean)return;
#endif
            if(type==null)type=new GUIStyle{clipping=TextClipping.Clip};
            float s=pixelScale=Screen.height/720f;
            w=Screen.width/s;mid=w/2;
            inset=Mathf.Max(24f,Screen.safeArea.xMin/s+10f);
            GUI.matrix=Matrix4x4.Scale(new V(s,s,1));
            if(w<930)
            {
                Box(0,0,w,720,Ink);Center(mid,315,w,80,"ROTATE TO LANDSCAPE",Mathf.Min(33,(int)w/14),Gold);return;
            }
            if(page!=Page.Title && page!=Page.Play)
                GUI.matrix*=Matrix4x4.Translate(new V(0,26*(1-Settle(opened)),0));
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
                case Page.Settings:Settings();break;
                case Page.Guide:Guide();break;
                case Page.Reset:
                    Panel(560,290);Center(mid,253,530,54,"RESET CAMPAIGN?",43,Paper,titleFont);
                    Center(mid,320,524,42,"This replaces your current save and all unlocks.",19,Pale,body);
                    if(usingPad)FocusFrame(new Rect(mid+(menuRow==0?-245:15),401,230,59));
                    if(Button(mid-245,401,230,59,"CANCEL"))Show(back);
                    if(Button(mid+15,401,230,59,"START OVER",true))
                    ResetCampaign();
                    break;
            }
            if(usingPad && !(page==Page.Play && (Live || intro>0)))PadGuide();
            if(saveError)Center(mid,674,750,39,"SAVE ERROR   /   CHECK STORAGE",19,Coral);
            GUI.matrix=Matrix4x4.identity;
        }
        bool MenuItem(float x,float y,string text,int index,bool main=false)
        {
            float slide=(1-Settle(opened+.034f*index))*(26+index*7);
            x-=slide;
            var rect=new Rect(x,y,344,main?65:52);
            bool hot=Hot(rect) || Focused(index-1);
            Color fg=main?Ink:hot?Gold:Paper;
            if(main)Print(ribbon,x,y,346,65,hot?Paper:Brass);
            else Box(x+8,y+51,310,1,Rule);
            Txt(x+18,y,41,rect.height,"0"+index,15,main?Ink:Pale);
            Txt(x+(hot?65:58),y,242,rect.height,text,main?25:22,fg);
            if(Focused(index-1))FocusFrame(rect);
            if(main || hot)Right(x+309,y,35,rect.height,">",26,fg);
            return Press(rect);
        }
        void Route(float x,float y,int stage)
        {
            for(int i=0;i<30;i++){
                float a=x+i*9+(i/5)*9;bool boss=i%5==4;
                Box(a,y-(boss?4:0),6,boss?21:13,i<stage-1?Ivory:i==stage-1?Brass:Rule);
            }
        }
        void Title()
        {
            float x=Mathf.Max(inset+18,w*.065f);
            GUI.DrawTexture(new Rect(0,0,w*.71f,720),gradient);
            x-=36*(1-Settle(opened));
            Stripes(x+9,86,24,Gold);
            Txt(x+45,76,500,43,"BLACK IRON      /      SHIFT  0"+(G.Zone+1),19,Gold);
            float size=Mathf.Min(623,w*.49f);
            GUI.DrawTexture(new Rect(x,137,size,size*326/1460),wordmark);
            Box(x+5,292,52,3,Rust);
            Txt(x+5,307,550,40,"BREAK THE CORE.   LEAVE A SCAR.",24,Paper,ital);
            if(MenuItem(x+5,384,hasSave?(G.State==Phase.Complete?"CAMPAIGN REPORT":"RESUME   /   "+G.Level.ToString("00")):"START CAMPAIGN",1,true))
                Show(Page.Play);
            if(MenuItem(x+5,457,"FIELD MANUAL",2)){back=Page.Title;Show(Page.Guide);}
            if(MenuItem(x+5,509,"SETTINGS",3)){back=Page.Title;Show(Page.Settings);}
            if(hasSave && MenuItem(x+5,561,"NEW CAMPAIGN",4)){back=page;Show(Page.Reset);}
            Txt(x+10,659,580,36,usingPad?"A    SELECT      /      LEFT STICK    MOVE":"V 1.5.0      /      NEARBYCODER",15,Pale);
            if(hasSave){
                float right=w-inset-341;
                Box(right-14,566,355,129,Shade);
                Color shade=hues[G.InkTier];
                for(int i=0;i<hues.Length;i++)Box(right+i*15,584,11,13,i<=G.InkTier?hues[i]:Rule);
                Right(right+312,574,183,32,G.Stamps+" / 90   STAMPS",17,shade);
                Box(right,609,311,1,Rule);
                Txt(right,618,280,30,Zones[G.Zone].ToUpper(),21,Paper);
                Right(right+312,618,118,30,G.Level.ToString("00")+" / 30",18,Gold);
                Route(right,662,G.Level);
            }
        }
        static readonly string[] Modes={"TAP","DOUBLE","BURST","FAN","CHARGE","SPIN"};
        static readonly string[] Tactics={
            "Tap for extra mark damage","A tap sends two hits","Steer a three-hit volley",
            "Five hits across the face","Hold to charge or release early","Hold for full speed"
        };
        static readonly string[] Glows={"ffbc61","9ed9d2","f3e1b3","ff8041","8fdaff","ff5027"};
        Color Accent=>Art.Hex(Glows[G.Gun]);
        void Hud()
        {
            float x=inset;
            GUI.DrawTexture(new Rect(0,0,w,166),falloff);
            GUI.DrawTextureWithTexCoords(new Rect(0,557,w,163),falloff,new Rect(0,1,1,-1));
            Stripes(x+7,28,14,Gold);
            Txt(x+34,18,189,31,"CREDITS",16,Paper);
            Txt(x,45,199,41,"$"+Fmt(G.Cash),32,Paper,titleFont);
            float hw=Mathf.Min(238,w*.219f);
            Print(ribbon,mid-hw-14,12,hw*2+38,62,Shade);
            Txt(mid-hw,16,hw*1.5f,24,"CORE "+G.Level.ToString("00")+"   /   "+Zones[G.Zone].ToUpper(),18,Paper);
            Right(mid+hw,16,136,24,edge.ToString("0.0")+" M   "+Classes[(G.Level-1)%5].ToUpper(),16,Gold);
            Bar(mid-hw,43,hw*2,6,trailing,Ivory);
            Box(mid-hw,43,hw*2*(float)(G.Hp/G.MaxHp),6,G.Boss?Coral:Gold);
            for(int i=1;i<G.Layers;i++)Box(mid-hw+i*hw*2/G.Layers-1,42,3,8,Ink);
            Txt(mid-hw,50,246,22,Fmt(G.Hp)+" / "+Fmt(G.MaxHp),15,Paper,body);
            Right(mid+hw,50,154,22,"MARKS   "+Math.Min(G.Bulls,G.Required)+" / "+G.Required,16,G.Bulls>=G.Required?Gold:Paper);
            if(Buttons)
            {
                if(Button(w-x-139,22,83,44,"ARMORY",false,17))Show(Page.Locker);
                if(Button(w-x-48,22,48,44,"II"))Pause();
            }
            else Right(w-x,18,180,34,usingPad?"MENU   /   PAUSE":"[ ESC ]   PAUSE",17,Paper);
            if(showStreak && G.Streak>1)
            {
                float sy=(Buttons?79:53)-(motion?kick*4:0);
                Right(w-x+1,sy+2,204,38,G.Streak+"  STREAK",29,Ink,ital);
                Color streakColor=G.Streak>=40?SignalGreen:Gold;
                Right(w-x,sy,204,38,G.Streak+"  STREAK",29,streakColor,ital);
                float bar=w-x-144;
                Print(ribbon,bar-9,sy+38,162,33,Shade);
                Txt(bar,sy+38,90,26,"+"+(100*G.ChainBonus).ToString("0.#")+"% DMG",16,streakColor);
                Right(w-x,sy+38,51,26,G.Streak>=40?"MAX":G.Streak+"/40",15,Paper);
                Bar(bar,sy+64,144,3,(float)G.StreakLeft/G.StreakLife,G.StreakLeft<18?Coral:streakColor);
            }
            bool link=G.State==Phase.Interlock;
            if(link)
            {
                Shadow(mid,85,"HOLD FIRE ON LOCK "+(G.Links+1)+"  /  "+G.LinkCount,21,Paper);
                Bar(mid-84,116,168,6,(float)G.Hold/G.LockTime,Mint);
                float step=168f/G.LinkCount;
                for(int j=0;j<G.LinkCount;j++){
                    float px=mid-84+j*step;
                    Box(px,126,step-3,5,j<G.Links?SignalGreen:j==G.Links?Gold:Shade);
                }
                for(int j=G.Links;j<G.LinkCount;j++)
                {
                    V v=Ui(locks[j].position);
                    if(j==G.Links && v.z>0)
                    {
                        var before=GUI.matrix;
                        for(int k=0;k<24;k++)
                        {
                            Box(v.x-2,v.y-51,4,8,k*G.LockTime<G.Hold*24?Gold:Ink);
                            Pivot(15,new Vector2(v.x,v.y));
                        }
                        GUI.matrix=before;
                    }
                    if(v.z>0){
                        if(j==G.Links+1 && showHints && G.Hold>0){
                            V last=Ui(locks[G.Links].position);
                            if(last.z>0)for(int k=2;k<=6;k++){
                                V dash=V.Lerp(last,v,k/8f);
                                Box(dash.x-2,dash.y-2,4,4,Ivory);
                            }
                        }
                        Shadow(v.x,v.y-17,(j+1).ToString(),25,j==G.Links?Gold:Paper);
                    }
                }
            }
            else if(G.State==Phase.Clear){
                float enter=motion?Mathf.Clamp01((1.12f-intro)*5):1;
                Shadow(mid,218+14*(1-enter),"CORE DOWN",Mathf.RoundToInt(62+10*Mathf.Sin(enter*Mathf.PI)),Gold,titleFont);
            }
            else if(G.Event>=0)Shadow(mid,602,EventNames[G.Event].ToUpper()+"   "+(G.Forecast/30+1)+"s",22,Gold,ital);
            if(Live)
            {
                V hint=Ui(link?locks[G.Links].position:mark.position);
                if(hint.z<=0 || hint.x<20 || hint.x>w-20 || hint.y<73 || hint.y>670)
                {
                    Vector2 direction=new Vector2(hint.x-mid,hint.y-360).normalized;
                    if(hint.z<=0)direction=hint.x>=mid?Vector2.left:Vector2.right;
                    Vector2 at=new Vector2(mid,360)+direction*Mathf.Min((mid-86)/(Mathf.Abs(direction.x)+.01f),223/(Mathf.Abs(direction.y)+.01f));
                    var old=GUI.matrix;
                    Pivot(Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg,at);
                    Shadow(at.x,at.y-24,">",38,Gold);
                    GUI.matrix=old;
                    if(showHints && hint.z<=0)Shadow(at.x-direction.x*55,at.y-12,usingPad?"RS   CORE":mobile?"FIND":"F   CORE",18,Paper);
                }
            }
            supplyLabel=default;
            if(!link && Live && G.HasCache)
            {
                V p=Ui(cache.position);
                if(p.z>0 && p.y>154 && p.y<630){
                    supplyLabel=new Rect(p.x-47,p.y-59,94,61);
                    Color tint=G.SupplyLeft<=45?Coral:G.Jackpot?Gold:Mint;
                    Shadow(p.x,p.y-58,G.Jackpot?"AIRSTRIKE":"+ SUPPLY",17,G.Jackpot?Gold:Mint);
                    Bar(p.x-36,p.y-29,72,3,(float)G.SupplyLeft/SupplyLife,tint);
                }
            }
            DrawHits();
            if(G.State==Phase.Active && (G.Bridges>0 || G.Window>0))
            {
                Box(x,95,142,44,Shade);
                Txt(x+9,98,126,22,G.Window>0?(G.Bridges==2?"LINK FOR FAULT":"LINK NEXT MARK"):"FAULT   "+G.Bridges+" / 3",15,Paper);
                if(G.Window>0)Bar(x,138,142,3,(float)G.Window/G.LinkWindow,Coral);
                for(int i=0;i<3;i++)Box(x+9+i*42,125,39,5,G.Bridges>i?Gold:Slate);
            }
            if(G.HeatBonus>0 && Live){
                Print(ribbon,x,150,158,36,Shade);
                Txt(x+9,150,149,36,"HEAT   /   +"+G.HeatBonus+"% DMG",17,Gold);
            }
            if(G.Drone>0 && Live && !link && showHints){
                float row=G.HeatBonus>0?192:151;
                Print(ribbon,x,row,142,42,Shade);
                Txt(x+9,row,124,25,"SUPPORT   +"+G.Drone,15,Teal);
                for(int i=0;i<5;i++)Box(x+9+25*i,row+28,21,4,i<G.Hits%5?Teal:i==4?Gold:Rule);
            }
            if(G.Airstrike && Live)Shadow(mid,500,"AIRSTRIKE READY   /   HIT A MARK",20,Gold);
            if(showSight && Live)
            {
                V p=Direct?pointer*(720f/Screen.height):new V(mid,360);
                Cross(p.x,720-p.y,impactTimer>0?critical?Gold:Mint:SightTint);
            }
            float ax=w-x-211;
            Print(ribbon,ax,610,213,85,Shade);Box(ax,610,3,85,Gold);
            Txt(ax+14,612,116,27,Guns[G.Gun].ToUpper(),20,Paper);
            Right(ax+198,612,80,27,Modes[G.Gun],18,Accent);
            if(!link && (G.Gun==4 || G.Gun==5))
            {
                bool ready=G.FullSpin || G.CanRelease;
                Bar(ax,603,211,5,G.Gun==4?G.Charge/120f:G.Spin/45f,ready?SignalGreen:Accent);
                if(ready && showHints && !mobile)Right(ax+198,570,196,31,G.FullSpin?"FULL SPIN   +19%":"RELEASE READY",17,SignalGreen);
            }
            Txt(ax+12,634,193,46,link?"FREE FIRE":G.Reload>0?"RELOADING":G.Unlimited?"UNLIMITED":G.Ammo.ToString("00")+"  /  "+G.Capacity,link||G.Reload>0||G.Unlimited?28:36,Paper);
            Bar(ax+13,680,185,6,G.Reload>0?1-(float)G.Reload/G.ReloadTime:(float)G.Ammo/G.Capacity,Gold);
            for(int i=1;i<16;i++)Box(ax+13+185f*i/16,679,2,8,Ink);
            if(Buttons && GUI.Button(new Rect(ax,610,211,85),GUIContent.none,GUIStyle.none))record.Command(11);
            double nextCost=double.PositiveInfinity;
            for(int i=0;i<8;i++)
                if(G.Level>=Unlock[i] && G.Rank[i]<G.Limit(i))nextCost=Math.Min(nextCost,G.Cost(i));
            bool affordable=G.Cash>=nextCost;
            if(G.Pinned>=0 && Live)
            {
                int part=G.Pinned;
                bool ready=G.CanBuy(part);
                float y=570;
                Print(ribbon,x,y,196,54,ready?Teal:Shade);
                Print(diagrams[part],x+9,y+6,35,35,ready?Ink:Teal);
                Txt(x+51,y+1,140,21,Parts[part].ToUpper(),16,ready?Ink:Paper);
                string prompt=usingPad?"D-PAD DOWN":Buttons?"TAP":"[ X ]";
                Txt(x+51,y+21,141,20,ready?prompt+"   FIT":"PINNED   $"+Fmt(G.Cost(part)),15,ready?Ink:Teal);
                Bar(x+9,y+44,174,3,(float)(G.Cash/G.Cost(part)),ready?Ink:Teal);
                if(Buttons && ready && Press(new Rect(x,y,195,54)))InstallPart(part);
            }
            else if(!affordable && !double.IsInfinity(nextCost) && Live)
            {
                Txt(x+7,588,190,30,"NEXT    /    $"+Fmt(nextCost),16,Ivory);
                Bar(x+6,616,176,4,(float)(G.Cash/nextCost),Gold);
            }
            if(Button(x,630,195,65,(usingPad?"UP   /   ":Buttons?"":"[ TAB ]   ")+"UPGRADES"+(affordable?"  +":""),affordable,21))Show(Page.Workshop);
            Print(ribbon,mid-152,637,310,58,G.Fury>0?Art.Hex("482316"):Shade);
            for(int i=0;i<2;i++)Stripes(mid+(i==0?-125:111),653,14,G.Fury>0?Gold:Pale);
            Center(mid,639,280,33,G.Fury>0?(G.Perk(13)?"3x":"2x")+"   OVERDRIVE   /   "+((G.Fury+29)/30)+"s":(auto?"AUTO":usingPad?"RIGHT":Buttons?"TAP":"[ E ]")+"   /   OVERDRIVE  "+G.Meter+"%",19,G.Fury>0?Gold:Paper);
            Bar(mid-131,676,262,6,G.Fury>0?(float)G.Fury/G.FuryDuration:G.Meter/100f,G.Fury>0?Coral:Gold);
            if(Buttons && GUI.Button(new Rect(mid-147,637,294,58),GUIContent.none,GUIStyle.none))drive=true;
            OrderHud();
            SalvageHud();
            NoticeHud();
            if(mobile && Live)ThumbPads();
#if UNITY_WEBGL && !UNITY_EDITOR
            if(freeLook && Live && !webCaptured && Time.unscaledTime-opened>.35f) {
                Shadow(mid,559,BrassPointer()<0?"DRAG RIGHT BUTTON TO LOOK   /   ESC   PAUSE":"CLICK TO CAPTURE MOUSE",20,Gold);
                return;
            }
#endif
            if(!showHints)return;
            if(!link && Live && G.Window>0 && G.Faults==0)
                Shadow(mid,566,"CHASE THE LINE   /   LINK THREE MARKS TO BREAK ARMOR",20,Gold);
            else if(!link && Live && G.Level==1 && G.Rank[0]==0 && G.CanBuy(0))
                Shadow(mid,559,G.Pinned==0?(usingPad?"D-PAD DOWN   /   FIT IMPACT":Buttons?"TAP IMPACT TO FIT":"[ X ]   FIT IMPACT"):"OPEN UPGRADES   /   INSTALL IMPACT",20,Gold);
            else if(!link && Live && G.Level==1 && G.Layer==0 && G.RoundTicks<535)
                Shadow(mid,559,G.RoundTicks<210?(usingPad?"LS   MOVE     /     RS   LOOK     /     A   JUMP     /     Y   ARMORY":mobile?"LEFT STICK   /   DRAG RIGHT TO LOOK":
                    Direct?"WASD   MOVE     /     DRAG RMB   LOOK     /     F   CENTER":"WASD   MOVE     /     SHIFT   RUN     /     SPACE   JUMP     /     F   CENTER"):
                    usingPad?"RT   FIRE     /     LT   ZOOM     /     X   RELOAD":mobile?"HOLD FIRE   /   DRAG TO AIM":"TAP ON GREEN FOR A STRONGER MARK HIT   /   HOLD TO REPEAT",mobile?18:20,Paper);
            else if(!link && Live && G.Hp<=G.MaxHp*(G.Layers-G.Layer-1)/G.Layers+1 && G.Bulls<G.Required)Shadow(mid,566,"ARMOR LOCKED   /   HIT THE BULLSEYE",21,Gold);
            else if(!link && Live && G.Level==1 && G.Layer==1)Shadow(mid,566,"SHOOT SUPPLY DRONES FOR CASH AND A REFILL",21,Paper);
        }
        Texture2D disc;
        void Pad(Vector2 center,float radius,Color shade)
        {
            if(!disc)
            {
                disc=new Texture2D(256,256,TextureFormat.RGBA32,true);
                for(int i=0;i<256;i++)for(int j=0;j<256;j++){
                    float distance=new Vector2(i-127.5f,j-127.5f).magnitude;
                    disc.SetPixel(i,j,new Color(1,1,1,Mathf.Clamp01(127.5f-distance)));
                }
                disc.Apply(true,true);
            }
            Print(disc,center.x-radius,center.y-radius,radius*2,radius*2,shade);
        }
        void ThumbButton(Vector2 center,float radius,string label,bool down)
        {
            Pad(center,radius,down?Gold:new Color(.94f,.88f,.71f,.48f));
            Pad(center,radius-2,down?Rust:new Color(.04f,.04f,.03f,.82f));
            Center(center.x,center.y-radius,2*radius,2*radius,label,radius>50?26:17,Paper);
        }
        void ThumbPads()
        {
            Vector2 center=moveFinger<0?new Vector2(inset+106,484):stickHome;
            Pad(center,83,new Color(.82f,.79f,.67f,.54f));
            Pad(center,81,new Color(.054f,.055f,.048f,.66f));
            for(int i=0;i<4;i++){
                var saved=GUI.matrix;
                Pivot(90*i,center);
                Box(center.x-8,center.y-73,16,3,Paper);
                GUI.matrix=saved;
            }
            Pad(center+stick*56,34,moveFinger<0?Pale:Gold);
            Pad(center+stick*56,29,Metal);
            if(stick.sqrMagnitude>1.12f)Shadow(center.x,center.y-121,"SPRINT",18,Gold);
            ThumbButton(FirePad,63,"FIRE",fireFinger>=0);
            ThumbButton(JumpPad,43,"JUMP",feet.y>0);
            ThumbButton(ZoomPad,39,"ZOOM",zoomTouch);
            ThumbButton(FindPad,39,"FIND",findCore);
        }
        V Ui(V p){V v=lens.WorldToScreenPoint(p);return new V(v.x*720/Screen.height,720-v.y*720/Screen.height,v.z);}
        void Cross(float x,float y,Color c)
        {
            var frame=GUI.matrix;
            GUI.matrix=frame*Matrix4x4.Translate(new V(x,y,0))*Matrix4x4.Scale(new V(crossScale,crossScale,1))*Matrix4x4.Translate(new V(-x,-y,0));
            var old=GUI.matrix;
            if(G.State==Phase.Active)
            {
                int n=G.Gun==1?2:G.Gun==2?3:G.Gun==3?5:0;
                for(int i=0;i<n;i++)
                {
                    float offset=(i-(n-1)*.5f)*(G.Gun==3?20:9);
                    Box(x+offset-3,y+24,6,3,G.VolleyLeft>i?Paper:Accent);
                }
                float f=G.Gun==4?G.Charge/120f:G.Gun==5?G.Spin/45f:0;
                if(f>0)for(int i=0;i<16;i++){
                    Pivot(22.5f,new Vector2(x,y));
                    bool ready=G.FullSpin || G.CanRelease;
                    Box(x-1,y+23,2,6,i<16*f?(ready?SignalGreen:Accent):Shade);
                    if(G.Gun==4 && i==4)Box(x-2,y+32,4,4,Paper);
                }
                GUI.matrix=old;
            }
            if(G.State==Phase.Active && (G.Gun==0 || G.Reload>0))
            {
                float f=(float)G.ReadyFraction;
                float r=G.Reload>0?20:16;
                Box(x-r-1,y+19,2*r+2,5,Ink);
                Color lit=G.Reload>0?Ivory:f>=1?SignalGreen:Gold;
                Box(x-r,y+20,2*r*f,3,lit);
            }
            if(G.State==Phase.Active && G.HitsToJump==1 && G.Window==0 && showHints)
            {
                // Vanes on the sight warn of the next relocation without revealing its direction.
                Box(x-21,y-22,13,3,Gold);Box(x+8,y-22,13,3,Gold);
                Box(x-21,y-22,3,9,Gold);Box(x+18,y-22,3,9,Gold);
            }
            if(impactTimer>0)Pivot(45,new Vector2(x,y));
            for(int j=0;j<4;j++)
            {
                Pivot(90,new Vector2(x,y));
                Box(x-2,y+6,4,12,Ink);Box(x-1,y+7,2,10,c);
            }
            GUI.matrix=old;Box(x-1.5f,y-1.5f,3,3,c);GUI.matrix=frame;
        }
        void Panel(float width,float height)
        {
            Box(0,0,w,720,new Color(.021f,.021f,.018f,.7f));
            Print(plate,mid-width/2+4,370-height/2,width,height,new Color(0,0,0,.57f));
            Print(plate,mid-width/2-2,358-height/2,width+4,height+4,Rule);
            Print(plate,mid-width/2,360-height/2,width,height,Ink);
            Box(mid-width/2+width*.057f,360-height/2,width*.19f,3,Gold);
            for(int i=0;i<4;i++)
            {
                float x=mid+(width*.5f-26)*(i%2==0?-1:1);
                float y=360+(height*.5f-26)*(i<2?-1:1);
                Box(x-3,y-3,6,6,Slate);Box(x-1,y-1,2,2,Pale);
            }
        }
        void Header(string text,string sub)
        {
            Stripes(mid-390,82,25,Gold);Txt(mid-349,61,485,66,text,40,Paper,titleFont);
            Right(mid+399,74,322,48,sub,25,Gold);
        }
        int selectedPart;
        float purchaseGlow;
        static readonly string[] metrics={"BASE POWER","TEMPO","MAGAZINE","MARK MULTIPLIER","PAYOUT","DRONE HITS","MARK RADIUS","OVERDRIVE"};
        string Stat(int part,int add)
        {
            switch(part){
                case 0:
                    double power=G.PowerAt(G.Rank[0]+add);
                    return power<100?power.ToString("0.##"):Fmt(power);
                case 1:return (G.Tempo+add).ToString();
                case 2:return (G.Capacity+5*add).ToString();
                case 3:return (G.Focus+add*.28*(G.Perk(5)?1.4:1)).ToString("0.00")+"x";
                case 4:return "+"+11*(G.Rank[4]+add)+"%";
                case 5:return (G.Drone+add).ToString();
                case 6:return (G.AimRadius+add).ToString();
                default:return ((G.FuryDuration+add*12)/30f).ToString("0.0")+" s";
            }
        }
        string notice;
        float noticeStart;
        Color noticeTint;
        void Announce(string message,Color color)
        {
            notice=message;noticeStart=Time.unscaledTime;noticeTint=color;
        }
        void NoticeHud()
        {
            if(notice==null || !Live)return;
            float age=Time.unscaledTime-noticeStart;
            if(age>2.25f){notice=null;return;}
            float y=134-(1-Settle(noticeStart,5))*28;
            var old=GUI.matrix;
            Pivot(-1.5f,new Vector2(mid,y+20));
            Print(ribbon,mid-162,y,326,44,Ink);
            Stripes(mid-144,y+12,16,noticeTint);
            Center(mid+9,y,276,44,notice,19,noticeTint,ital);
            Box(mid-155,y+42,310*(1-age/2.25f),2,noticeTint);
            GUI.matrix=old;
        }
        bool InstallPart(int i)
        {
            if(!G.CanBuy(i))return false;
            string before=Stat(i,0);
            if(!record.Command(i))return false;
            Announce(Parts[i].ToUpper()+"   MK "+G.Rank[i].ToString("00")+"     /     "+before+"  >  "+Stat(i,0),Gold);
            purchaseGlow=Time.unscaledTime+.83f;SaveRun();
            return true;
        }
        void PinPart(int i)
        {
            if(!record.Command(Record.PinBase+i))return;
            hasSave=true;SaveRun();
        }
        void Shop()
        {
            Panel(900,638);
            float x=mid-410,r=mid+18;
            Txt(x,67,385,62,"WORKSHOP",47,Paper,titleFont);
            Right(mid+409,69,375,49,"$"+Fmt(G.Cash),34,Brass,titleFont);
            Txt(x,126,245,22,"FIELD UPGRADES     /     ALL GUNS",15,Pale);
            Right(x+377,126,118,22,"COST",15,Pale);
            for(int j=0;j<8;j++)
            {
                float y=157+j*54;
                var rect=new Rect(x-9,y,399,51);
                if(Press(rect)){selectedPart=j;purchaseGlow=0;paperTime=Time.unscaledTime;}
                bool picked=selectedPart==j,full=G.Rank[j]>=G.Limit(j);
                bool open=G.Level>=Unlock[j],buy=G.CanBuy(j);
                if(picked || Hot(rect))Print(ribbon,x-10,y,405,51,picked?Brass:Metal);
                Box(x,y+52,379,1,Metal);
                if(j==G.Pinned)Box(x-6,y+8,4,34,picked?Ink:Teal);
                if(usingPad && picked)FocusFrame(rect);
                Color fg=picked?Ink:open?Paper:Pale;
                Print(diagrams[j],x+2,y+6,38,38,picked?Ink:open?Ivory:Rule);
                Txt(x+50,y+2,176,44,Parts[j].ToUpper(),21,fg);
                Right(x+238,y+3,80,43,open?G.Rank[j]+" / "+G.Limit(j):"–",16,picked?Ink:Pale);
                Right(x+375,y+3,124,43,!open?"CORE "+Unlock[j]:full?"MAX":"$"+Fmt(G.Cost(j)),19,picked?Ink:buy?Teal:Pale);
            }
            int i=selectedPart;
            bool available=G.Level>=Unlock[i],maxed=G.Rank[i]>=G.Limit(i);
            Color print=Art.Hex("312f27");
            var parent=GUI.matrix;
            float step=1-Settle(paperTime,5);
            GUI.matrix*=Matrix4x4.Translate(new V(50*step,12*step,0));
            Pivot(-.85f+step*4,new Vector2(r+190,373));
            Print(chit,r+4,136,397,489,Color.black);
            Print(chit,r,131,397,489,Ivory);
            Txt(r+25,145,230,27,"ORDER    /    BF–0"+(i+1),16,print);
            Right(r+370,145,174,27,"RANK   "+G.Rank[i].ToString("00"),16,print);
            Box(r+25,174,345,2,print);
            Center(r+198,178,350,54,Parts[i].ToUpper(),38,print,titleFont);
            Print(diagrams[i],r+116,237,165,165,print);
            Stamp(r+264,298,105,31,purchaseGlow>Time.unscaledTime?"FITTED":!available?"LOCKED":maxed?"MAX RANK":"MK   "+(G.Rank[i]+1).ToString("00"),Art.Hex("ab3b1f"));
            Center(r+198,402,350,31,Descriptions[i],18,print,body);
            Box(r+28,442,342,1,print);
            Txt(r+28,448,163,49,metrics[i],16,print);
            Right(r+366,449,202,46,Stat(i,0)+(maxed?"":"   >   "+Stat(i,1)),22,print);
            for(int j=0;j<24;j++)Box(r+17+15*j,510,8,1,print);
            string caption=!available?"UNLOCKS AT CORE "+Unlock[i]:maxed?"RANK LIMIT":G.CanBuy(i)?"INSTALL    /    $"+Fmt(G.Cost(i)):"NEED $"+Fmt(G.Cost(i)-G.Cash)+" MORE";
            if(Button(r+26,533,346,63,caption,G.CanBuy(i),21,G.CanBuy(i)))InstallPart(i);
            GUI.matrix=parent;
            if(Button(x,605,127,46,"BACK",false,18))Show(Page.Play);
            if(Button(x+144,605,237,46,G.Pinned==i?"UNPIN RANK":"PIN NEXT RANK",G.Pinned==i,18,G.Available(i)))PinPart(i);
        }
        Camera inspection;
        Transform exhibit;
        RenderTexture modelView;
        float rollView;
        int displayed=-1;
        void Inspect()
        {
            if(!inspection){
                inspection=Art.Group("Inspection").gameObject.AddComponent<Camera>();
                inspection.transform.position=new V(0,-280,0);
                inspection.nearClipPlane=.02f;inspection.farClipPlane=4;
                inspection.cullingMask=1<<9;inspection.orthographic=true;inspection.aspect=2f;
                inspection.clearFlags=CameraClearFlags.SolidColor;
                inspection.backgroundColor=new Color(0,0,0,0);
                inspection.enabled=false;
            }
            int res=Screen.height>=1600?2048:1024;
            if(!modelView || modelView.width!=res)
            {
                batch?.Release();
            if(modelView){modelView.Release();Destroy(modelView);}
                modelView=new RenderTexture(res,res/2,16,RenderTextureFormat.ARGB32);
                modelView.antiAliasing=SystemInfo.supportsMultisampledTextures!=0?2:1;
                inspection.targetTexture=modelView;
            }
            if(displayed!=previewGun)
            {
                if(exhibit){exhibit.gameObject.SetActive(false);Destroy(exhibit.gameObject);}
                displayed=previewGun;
                exhibit=Art.Model("gun"+displayed,inspection.transform,9);
                exhibit.GetComponent<Renderer>().sharedMaterial=Art.Paint("ffffff",false,1);
                rollView=0;
            }
            var mesh=exhibit.GetComponent<MeshFilter>().sharedMesh;
            float sway=motion?Mathf.Sin(Time.unscaledTime*.83f)*8:0;
            exhibit.localRotation=Quaternion.Euler(-8,-76+rollView+sway,-8);
            // Fit the whole rotated box in a 2:1 viewport, including tall and end-on silhouettes.
            var e=mesh.bounds.extents;
            var q=exhibit.localRotation;
            var a=q*(V.right*e.x);
            var b=q*(V.up*e.y);
            var c=q*(V.forward*e.z);
            float horizontal=Mathf.Abs(a.x)+Mathf.Abs(b.x)+Mathf.Abs(c.x);
            float vertical=Mathf.Abs(a.y)+Mathf.Abs(b.y)+Mathf.Abs(c.y);
            inspection.orthographicSize=1.09f*Mathf.Max(vertical,horizontal*.5f);
            exhibit.localPosition=V.forward*2-q*mesh.bounds.center;
            if(UnityEngine.Event.current.type==EventType.Repaint)inspection.Render();
        }
        void OnDestroy()
        {
            UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.Disable();
            batch?.Release();
            if(modelView){modelView.Release();Destroy(modelView);}
        }
        void Locker()
        {
            Panel(900,638);
            float x=mid-404,r=mid-96;
            Txt(x,64,460,67,"ARMORY",48,Paper,titleFont);
            Right(mid+392,82,400,35,(G.MaxGun+1)+" OF 6 ISSUED    /    CORE "+G.Level.ToString("00"),18,Brass);
            for(int i=0;i<6;i++)
            {
                float y=151+i*71;
                Rect row=new Rect(x-8,y,269,68);
                if(Press(row))previewGun=i;
                bool selected=previewGun==i;
                Color fg=selected?Ink:i<=G.MaxGun?Paper:Pale;
                if(selected || Hot(row))Print(ribbon,x-8,y,269,66,selected?Brass:Metal);
                Txt(x+5,y+8,43,48,(i+1).ToString("00"),17,selected?Ink:Pale);
                Txt(x+42,y+7,175,48,Guns[i].ToUpper(),26,fg);
                Right(x+234,y+7,93,48,i==G.Gun?"IN USE":i>G.MaxGun?"LV "+Issue[i]:"",15,selected?Ink:Teal);
                Box(x,y+68,247,1,Metal);
                if(usingPad && selected)FocusFrame(row);
            }
            int j=previewGun;
            Rect view=new Rect(r,175,502,251);
            if(UnityEngine.Event.current.type==EventType.MouseDrag && view.Contains(UnityEngine.Event.current.mousePosition))
                rollView+=UnityEngine.Event.current.delta.x*.75f;
            Inspect();
            for(int a=0;a<19;a++)Box(r+27*a,177,1,242,Metal);
            for(int a=0;a<10;a++)Box(r,177+27*a,499,1,Metal);
            GUI.DrawTexture(view,modelView);
            Txt(r,128,330,48,RangeRun.Types[j].ToUpper(),20,Pale);
            Right(r+490,131,160,42,usingPad?"R STICK TO TURN":"DRAG TO TURN",15,Pale);
            Txt(r,424,265,52,Guns[j].ToUpper(),36,Paper,titleFont);
            Right(r+490,429,213,43,Modes[j],25,Art.Hex(Glows[j]));
            Txt(r,475,494,38,Tactics[j]+".",22,Ivory,body);
            double power=G.BasePower(j,G.Rank[0]);
            Txt(r,518,494,34,"POWER  "+(power<100?power.ToString("0.##"):Fmt(power))+"    /    CAPACITY  "+G.CapacityFor(j)+"    /    TEMPO  "+G.TempoFor(j),17,Pale);
            if(Button(x,590,168,54,"BACK"))Show(Page.Play);
            bool ready=G.Reload==0 && G.State==Phase.Active;
            string action=j>G.MaxGun?"UNLOCKS AT CORE "+Issue[j]:j==G.Gun?"EQUIPPED":!ready?"BUSY":"EQUIP "+Guns[j].ToUpper();
            if(Button(r,578,497,63,action,j<=G.MaxGun && j!=G.Gun,21,ready && j<=G.MaxGun && j!=G.Gun))EquipPreview();
        }
        void EquipPreview()
        {
            if(previewGun<=G.MaxGun && previewGun!=G.Gun && G.Reload==0 && G.State==Phase.Active && record.Command(12+previewGun))
            {SaveRun();Show(Page.Play);}
        }
        void Draft()
        {
            Box(0,0,w,720,new Color(.02f,.018f,.015f,.78f));
            Center(mid,60,816,67,"CLAIM A FIELD PERK",47,Paper,titleFont);
            Center(mid,137,816,39,"Choose one for the rest of your campaign.",21,Gold,body);
            for(int i=0;i<3;i++)
            {
                int j=G.Zone*3+i;
                float x=mid-416+284*i,y=203+35*(1-Settle(opened+i*.06f));
                var old=GUI.matrix;
                Pivot((i-1)*2.6f,new Vector2(x+132,y+200));
                bool hover=Focused(i) || Hot(new Rect(x,y,265,411));
                if(hover && motion)y-=7;
                Print(chit,x+4,y+7,265,416,Ink);
                Print(chit,x,y,265,416,hover?Paper:Ivory);
                Txt(x+23,y+16,211,27,"FIELD ISSUE     /     "+(j+1).ToString("00"),16,Ink);
                Box(x+22,y+48,221,2,Rule);
                Print(diagrams[(j*3)%8],x+61,y+66,144,144,Ink);
                Center(x+132,y+222,256,42,Perks[j].ToUpper(),26,Ink,titleFont);
                Center(x+132,y+265,254,35,PerkText[j],15,Ink,body);
                for(int k=0;k<15;k++)Box(x+22+k*15,y+321,8,1,Ink);
                Print(ribbon,x+20,y+339,225,55,hover?Rust:Ink);
                Center(x+132,y+339,218,55,"SELECT",20,Paper);
                bool chosen=Press(new Rect(x,y,265,416));
                GUI.matrix=old;
                if(chosen){Advance(i);return;}
            }
        }
        void Debrief()
        {
            bool done=G.State==Phase.Complete;
            Panel(816,538);float x=mid-349;
            Txt(x,132,551,33,"SHIFT LOG    /    "+Zones[G.Zone].ToUpper(),20,Brass);
            Stamp(mid+205,145,144,40,done?"30 OF 30":"CORE   "+G.Level.ToString("00"),Teal);
            Txt(x,176,663,87,done?"YARD CLEARED":"CORE DOWN",66,Paper,titleFont);
            Route(x+2,276,G.Level);
            if(!done && G.InkTier>InkAt(G.Stamps-G.RoundStamps)){
                Print(ribbon,mid+42,191,303,51,Metal);
                Box(mid+49,200,5,31,hues[G.InkTier]);
                Center(mid+197,191,276,50,"INK FILED    /    "+inks[G.InkTier+1].ToUpper(),18,hues[G.InkTier]);
            }
            int unlock=Array.IndexOf(Issue,G.Level+1);
            string next=G.Level==30?"DEAD SIGNAL SILENCED":unlock>0?"NEXT    /    "+Guns[unlock].ToUpper()+"   +   "+Modes[unlock]:"NEXT    /    "+Zones[G.Level/5].ToUpper()+"   "+(G.Level+1).ToString("00");
            Right(mid+349,259,397,47,next,18,Gold);
            Box(x,320,695,2,Rule);
            int ticks=done?G.Ticks:G.RoundTicks;
            string[] labels={done?"TOTAL EARNED":"CORE EARNINGS","BEST STREAK",done?"SALVAGED":"SALVAGE FOUND",done?"TOTAL TIME":"CORE TIME"};
            string[] results={"$"+Fmt(done?G.Earned:G.RoundEarned),(done?G.Best:G.RoundBest).ToString(),(done?G.Recovered:G.RoundRecovered).ToString(),(ticks/1800)+"m "+(ticks/30%60)+"s"};
            for(int i=0;i<4;i++){
                float column=x+i*180;
                Txt(column,342,168,30,labels[i],16,Pale);
                Txt(column,372,168,58,results[i],32,Paper,titleFont);
            }
            Box(x,436,695,2,Rule);
            if(done){
                for(int i=0;i<hues.Length;i++)Box(x+4+i*12,459,9,16,i<=G.InkTier?hues[i]:Rule);
            }
            else for(int i=0;i<3;i++){
                float px=x+5+31*i;
                Box(px,456,23,22,Rule);
                Box(px+2,458,19,18,G.Stamped(i)?Teal:Ink);
                Center(px+11,453,22,27,(i+1).ToString(),16,G.Stamped(i)?Ink:Pale);
            }
            Txt(x+109,447,278,40,(done?inks[G.InkTier+1].ToUpper():"WORK ORDERS")+"    /    "+G.Stamps+" OF 90",18,Ivory);
            Right(mid+346,447,308,40,"BIGGEST HIT    /    "+Amount(done?G.BestHit:G.RoundPeak),19,Gold);
            if(done){
                if(Button(mid-157,504,314,66,"MAIN MENU",true))Show(Page.Title);
            }
            else{
                if(usingPad)FocusFrame(menuRow==0?new Rect(x,504,285,66):new Rect(mid-35,504,392,66));
                if(Button(x,504,285,66,"WORKSHOP"))Show(Page.Workshop);
                if(Button(mid-35,504,392,66,G.Level==30?"FINISH":G.Boss?"CHOOSE PERK":"NEXT CORE     >",true))Advance(0);
            }
        }
        // Use play ticks so checking a work order in the pause menu never consumes its reveal.
        int stampUntil,stampSlot;
        void CheckOrders(int previous)
        {
            int added=G.OrderMask & ~previous;
            if(added==0)return;
            stampUntil=G.Ticks+83;
            stampSlot=(added&4)!=0?2:(added&2)!=0?1:0;
            if(showOrders)Sample("Click",.48f,true);
        }
        void OrderHud()
        {
            if(!showOrders || G.State!=Phase.Active)return;
            bool earned=G.Ticks<stampUntil;
            int slot=earned?stampSlot:G.Overtime && !G.Stamped(2)?2:!G.Stamped(0)?0:!G.Stamped(1)?1:2;
            if(!earned && G.Stamped(slot))return;
            bool unlocked=earned && G.InkTier>InkAt(G.Stamps-1);
            int left=stampUntil-G.Ticks;
            float x=w-inset-180+(motion && earned?Mathf.Pow(Mathf.Max(0,left-74)/9f,2)*35:0);
            float y=Buttons?158:131;
            Print(ribbon,x-6,y,191,52,unlocked?hues[G.InkTier]:earned?Teal:Shade);
            Color text=earned?Ink:Ivory;
            Txt(x+6,y+1,171,24,earned?"STAMP  +1    /    "+G.Stamps+" OF 90":"ORDER  0"+(slot+1)+"   /   "+G.Progress(slot)+" OF "+G.OrderTarget(slot),15,earned?Ink:Teal);
            Txt(x+6,y+20,171,27,unlocked?"INK  /  "+inks[G.InkTier+1].ToUpper():G.OrderName(slot).ToUpper(),17,text);
            if(earned)Box(x,y+46,176f*left/83f,2,Ink);
            if(unlocked && motion && hitSparks && showNumbers && left>68){
                var before=GUI.matrix;
                GUI.matrix*=Matrix4x4.Translate(new V(x+13,y+28));
                Splinters((83-left)/15f,1,2);
                GUI.matrix=before;
            }
        }
        void WorkOrders(float x)
        {
            var matrix=GUI.matrix;
            float y=119+28*(1-Settle(opened));
            Pivot(2.5f,new Vector2(x+194,y+232));
            Print(chit,x+5,y+8,390,474,Ink);
            Print(chit,x,y,390,474,Ivory);
            Txt(x+27,y+19,255,35,"FIELD COPY   /   "+G.Level.ToString("00")+"–"+Classes[(G.Level-1)%5].ToUpper(),16,Rule);
            Stamp(x+261,y+29,98,36,G.Stamps+" / 90",Art.Hex("9f3118"));
            Txt(x+26,y+52,330,57,"WORK ORDERS",43,Ink,titleFont);
            for(int i=0;i<3;i++){
                float row=y+123+i*82;
                bool done=G.Stamped(i);
                int target=G.OrderTarget(i);
                int progress=Math.Min(target,G.Progress(i));
                Box(x+27,row-6,335,1,Rule);
                Print(diagrams[i==0?3:i==1?7:4],x+26,row+6,47,47,Ink);
                Txt(x+86,row+4,182,32,G.OrderName(i).ToUpper(),18,Ink);
                Right(x+360,row+4,84,32,done?"FILED":progress+" / "+target,18,done?Art.Hex("8f2611"):Ink);
                Box(x+86,row+43,272,5,Pale);
                Box(x+86,row+43,272f*progress/target,5,done?Art.Hex("ab3b1f"):Ink);
            }
            for(int j=0;j<24;j++)Box(x+27+j*14,y+367,8,1,Ink);
            Txt(x+27,y+383,329,32,G.Stamps<90?"NEXT INK    /    "+inks[G.InkTier+2].ToUpper()+"    AT "+G.NextInk:"ALL CRITICAL INKS FILED",18,Ink);
            Txt(x+27,y+415,330,30,G.Overtime?"Three drones replace one missed pickup.":"Optional. One stamp per order this core.",17,Rule,body);
            GUI.matrix=matrix;
        }
        void Paused()
        {
            float x=Mathf.Max(inset+25,w*.083f);
            Box(0,0,w,720,new Color(0,0,0,.38f));
            Print(gradient,0,0,w*.76f,720,Color.white);
            Stripes(x+6,84,24,Brass);
            Txt(x+44,75,420,40,"SHIFT   0"+(G.Zone+1)+"    /    "+Zones[G.Zone].ToUpper(),20,Brass);
            Txt(x,118,450,91,"PAUSED",79,Paper,titleFont);
            Route(x+4,238,G.Level);
            Txt(x+3,266,450,40,"CORE  "+G.Level.ToString("00")+"    /    "+Fmt(G.Hp)+" HP    /    $"+Fmt(G.Cash),20,Ivory);
            WorkOrders(Mathf.Min(w-inset-405,mid+89));
            if(usingPad)Txt(x+8,600,360,34,"A    SELECT      /      B    RESUME",16,SignalGreen);
            if(MenuItem(x,344,"RESUME",1,true))Show(Page.Play);
            if(MenuItem(x,416,"SETTINGS",2)){back=Page.Pause;Show(Page.Settings);}
            if(MenuItem(x,468,"FIELD MANUAL",3)){back=Page.Pause;Show(Page.Guide);}
            if(MenuItem(x,520,"SAVE AND RETURN TO TITLE",4)){SaveRun();Show(Page.Title);}
        }
        void Guide()
        {
            Panel(864,595);Header("FIELD MANUAL","RANGE COMMAND");
            string[] tips={
                "Follow the mark when it jumps. Link three jumps in time to trigger a fault.",
                "When armor closes, shoot the numbered locks in order. Lock shots are free.",
                "Shoot drones for ammo and cash. Orange drones add an airstrike to your next mark.",
                "Run to green salvage before it expires. Fit the pinned Impact rank for $796.",
                "Overdrive doubles damage and gives free shots. It triggers automatically by default.",
                "Pause to see work orders. Earn stamps to unlock colors in Settings > Damage.",
                "Every fifth core is a Citadel. The first five grant a permanent field perk.",
                usingPad?"LS   Move / Press to run      RS   Look / Press to center      A   Jump      Menu   Pause":mobile?"Move with the left stick. Push past the ring to sprint. Tap Jump to leap.":
                    "WASD   Move   /   Shift   Sprint   /   Space   Jump   /   F   Face core   /   Esc   Pause",
                usingPad?"RT   Fire     LT   Zoom     X   Reload     Y   Armory     LB / RB   Cycle     Right   Overdrive":mobile?"Drag on the right to look around. Hold and drag Fire to shoot while aiming.":
                    "Mouse   Look   /   LMB   Fire   /   RMB   Zoom   /   R   Reload   /   E   Overdrive",
                usingPad?"D-pad up   Workshop     X in shop   Pin rank     D-pad down   Fit rank     B   Back":mobile?"Find faces the nearest panel. Tap ammo to reload or the meter for overdrive.":
                    "Tab   Upgrades   /   Q   Armory   /   1–6   Equip   /   X   Fit pinned rank"
            };
            for(int i=0;i<tips.Length;i++)Txt(mid-395,146+i*40,799,38,tips[i],18,i<7?Paper:Mint,body);
            if(Button(mid+185,561,213,61,"BACK",true))Show(back);
        }
    }
}
