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
            lineup=Resources.Load<Texture2D>("Type/Lineup");
            prints=Resources.Load<Texture2D>("Type/Yards");
            dial=Resources.Load<Texture2D>("Type/Dial");
            insignia=Resources.Load<Texture2D>("Type/Insignia");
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
        bool Hot(Rect area)=>!MenuFocus && Cursor.visible && area.Contains(UnityEngine.Event.current.mousePosition);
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
                case Page.Map:CampaignMap();break;
                case Page.Reset:ConfirmRestart();break;
            }
            if(MenuFocus && !(page==Page.Play && (Live || intro>0)))PadGuide();
            if(saveError)Center(mid,674,750,39,"SAVE ERROR   /   CHECK STORAGE",19,Coral);
            GUI.matrix=Matrix4x4.identity;
        }
        bool MenuItem(float x,float y,string text,int index,Mark icon,bool main=false)
        {
            float slide=(1-Settle(opened+.034f*index))*(26+index*7);
            x-=slide;
            var rect=new Rect(x,y,344,main?65:52);
            bool hot=Hot(rect) || Focused(index-1);
            Color fg=main?Ink:hot?Gold:Paper;
            float cy=y+rect.height/2;
            if(main){
                Print(ribbon,x+3,y+5,350,65,Carbon);
                Print(ribbon,x,y,350,65,hot?Paper:Brass);
                Box(x+54,y+15,1,35,new Color(.13f,.11f,.09f,.45f));
            }
            else{
                SideFade(x,y,348,51);
                Box(x+10,y+51,301,1,hot?Brass:Mist);
            }
            Icon(icon,x+15,cy-13,26,main?Ink:hot?Brass:Ivory);
            Txt(x+(hot?69:64),y,243,rect.height,text,main?25:21,fg);
            if(Focused(index-1))FocusFrame(rect);
            if(main || hot){
                float nudge=motion?3*Mathf.Sin(Time.unscaledTime*5):0;
                Icon(main?Mark.Double:Mark.Next,x+302+nudge,cy-12,24,fg);
            }
            return Press(rect);
        }
        void Route(float x,float y,int stage)
        {
            for(int i=0;i<30;i++){
                float a=x+i*9+(i/5)*9;bool boss=i%5==4;
                Color tint=i<stage-1?Ivory:i==stage-1?Brass:Rule;
                if(boss)Icon(Mark.Core,a-3,y-2,17,tint);
                else Box(a,y,6,13,tint);
                if(i==stage-1)Box(a-1,y+17,boss?13:8,3,Brass);
            }
        }
        void Title()
        {
            float x=Mathf.Max(inset+18,w*.065f);
            GUI.DrawTexture(new Rect(0,0,w*.71f,720),gradient);
            x-=36*(1-Settle(opened));
            Icon(Mark.Core,x+3,69,41,Brass);
            Txt(x+57,68,390,43,Zones[G.Zone].ToUpper()+"     /     SHIFT  0"+(G.Zone+1),19,Brass);
            float size=Mathf.Min(620,w*.47f);
            GUI.DrawTexture(new Rect(x,137,size,size*326/1460),wordmark);
            Box(x+5,292,122*Settle(opened,2),3,sectorInk[G.Zone]);
            Txt(x+5,307,550,40,"SIX YARDS   /   THIRTY CORES",23,Paper,ital);
            if(MenuItem(x+5,384,hasSave?(G.State==Phase.Complete?"CAMPAIGN REPORT":"RESUME   /   "+G.Level.ToString("00")):"START CAMPAIGN",1,G.State==Phase.Complete?Mark.Sheet:Mark.Play,true))
                Show(Page.Play);
            if(MenuItem(x+5,457,"FIELD MANUAL",2,Mark.Manual)){back=Page.Title;Show(Page.Guide);}
            if(MenuItem(x+5,509,"SETTINGS",3,Mark.Settings)){back=Page.Title;Show(Page.Settings);}
            if(MenuItem(x+5,561,"CAMPAIGN MAP",4,Mark.Compass)){back=page;Show(Page.Map);}
            if(hasSave && MenuItem(x+5,613,"NEW CAMPAIGN",5,Mark.New)){back=page;Show(Page.Reset);}
            Txt(x+10,674,540,30,usingPad?"A    SELECT      /      LEFT STICK    MOVE":keyboardMenu?"ARROWS    MOVE      /      ENTER    SELECT":"V 1.7.0      /      NEARBYCODER",15,Pale);
            Ticket(w-inset-374,466);
            if(Press(new Rect(w-inset-374,466,348,197))){back=Page.Title;Show(Page.Map);}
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
            GUI.DrawTexture(new Rect(0,0,w,207),falloff);
            GUI.DrawTextureWithTexCoords(new Rect(0,500,w,220),falloff,new Rect(0,1,1,-1));
            TargetPanel(x);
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
            ComboPanel(x);
            if(G.Airstrike && Live)Shadow(mid,500,"AIRSTRIKE READY   /   HIT A MARK",20,Gold);
            if(showSight && Live)
            {
                V p=Direct?pointer*(720f/Screen.height):new V(mid,360);
                Cross(p.x,720-p.y,impactTimer>0?critical?Gold:Mint:SightTint);
            }
            if(!Live)return;
            Magazine(w-x,link);
            WorkshopPrompt(x);
            Flywheel();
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
        void ThumbButton(Vector2 center,float radius,string label,Mark icon,bool down)
        {
            bool fire=icon==Mark.Damage;
            Color active=fire?Gold:Teal;
            Color color=down?Ink:fire?Brass:Paper;
            Pad(center,radius,down||fire?active:Mist);
            Pad(center,radius-(fire?3:2),down?active:Carbon);
            if(fire){
                Pad(center,radius-7,new Color(.95f,.46f,.16f,.14f));
                var frame=GUI.matrix;
                for(int i=0;i<4;i++){
                    Pivot(90,center);
                    Box(center.x-2,center.y-radius,4,11,down?Ink:Brass);
                }
                GUI.matrix=frame;
            }
            float side=fire?48:28;
            var original=GUI.matrix;
            float y=center.y-(fire?11:9);
            if(icon==Mark.Double)Pivot(-90,new Vector2(center.x,y));
            Icon(icon,center.x-side*.5f,y-side*.5f,side,color);
            GUI.matrix=original;
            Center(center.x,center.y+(fire?13:4),radius*2,26,label,fire?22:16,down?Ink:Paper);
        }
        void ThumbPads()
        {
            Vector2 center=moveFinger<0?new Vector2(inset+106,484):stickHome;
            Pad(center,83,new Color(.82f,.79f,.67f,.54f));
            Pad(center,81,new Color(.054f,.055f,.048f,.66f));
            for(int i=0;i<4;i++){
                var saved=GUI.matrix;
                Pivot(90*i,center);
                Icon(Mark.Next,center.x+45,center.y-11,23,Pale);
                GUI.matrix=saved;
            }
            Pad(center+stick*56,34,moveFinger<0?Pale:Gold);
            Pad(center+stick*56,29,Metal);
            Icon(Mark.Compass,center.x+stick.x*56-17,center.y+stick.y*56-17,34,moveFinger<0?Ivory:Gold);
            if(stick.sqrMagnitude>1.12f)Shadow(center.x,center.y-121,"SPRINT",18,Gold);
            ThumbButton(FirePad,63,"FIRE",Mark.Damage,fireFinger>=0);
            ThumbButton(JumpPad,43,"JUMP",Mark.Double,feet.y>0);
            ThumbButton(ZoomPad,39,"ZOOM",Mark.Full,zoomTouch);
            ThumbButton(FindPad,39,"FIND",Mark.Compass,findCore);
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
        int selectedPart;
        float purchaseGlow;
        int lastFitted=-1;
        string NextStock(int part)
        {
            for(int next=G.Level+1;next<=Last;next++)
                if(LimitAt(part,next)>G.Rank[part])return "NEXT RANK AT CORE "+next;
            return "FULLY FITTED";
        }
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
            float y=85+(1-Settle(noticeStart,5))*12;
            if(G.State==Phase.Interlock)y=143;
            var old=GUI.matrix;
            GUI.matrix*=Matrix4x4.Translate(new V(mid,y));
            GUI.color=new Color(1,1,1,.91f);
            SideFade(-163,0,163,35,true);SideFade(0,0,163,35);
            GUI.color=Color.white;
            Center(0,0,308,34,notice,18,noticeTint,ital);
            float remaining=95*(1-age/2.25f);
            Box(-remaining,34,remaining*2,1,noticeTint);
            GUI.matrix=old;
        }
        bool InstallPart(int i)
        {
            if(!G.CanBuy(i))return false;
            string before=Stat(i,0);
            if(!record.Command(i))return false;
            Announce(Parts[i].ToUpper()+"   MK "+G.Rank[i].ToString("00")+"     /     "+before+"  >  "+Stat(i,0),Gold);
            lastFitted=i;purchaseGlow=Time.unscaledTime+.83f;SaveRun();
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
            SectionTitle(Mark.Tool,x,"WORKSHOP");
            Right(mid+409,69,375,49,"$"+Fmt(G.Cash),34,Brass,titleFont);
            int readyCount=0;
            for(int n=0;n<Parts.Length;n++)if(G.CanBuy(n))readyCount++;
            Txt(x+4,126,170,22,readyCount>0?readyCount+" READY TO FIT":"ALL WEAPONS",15,readyCount>0?Teal:Pale);
            Center(x+211,126,76,22,"RANK",15,Pale);
            Right(x+377,126,118,22,"COST",15,Pale);
            for(int j=0;j<8;j++)
            {
                float y=157+j*54;
                var rect=new Rect(x-9,y,399,51);
                if(Press(rect)){selectedPart=j;purchaseGlow=0;paperTime=Time.unscaledTime;}
                bool picked=selectedPart==j,full=G.Rank[j]>=G.Limit(j);
                bool open=G.Level>=Unlock[j],buy=G.CanBuy(j);
                ListHighlight(rect,picked);
                Box(x,y+52,379,1,Metal);
                if(MenuFocus && picked)FocusFrame(rect);
                Color fg=picked?Brass:open?Paper:Pale;
                Print(diagrams[j],x+1,y+5,40,40,picked?Brass:open?Ivory:Rule);
                Txt(x+49,y+1,131,48,Parts[j].ToUpper(),20,fg);
                if(open){
                    Center(x+211,y+1,82,33,G.Rank[j]+" / "+G.Limit(j),16,full?Teal:Paper);
                    int steps=Math.Min(G.Limit(j),12);
                    float interval=74f/steps;
                    for(int k=0;k<steps;k++)
                    {
                        float frac=Mathf.Clamp01((float)G.Rank[j]/G.Limit(j)*steps-k);
                        Box(x+174+interval*k,y+35,interval-2,4,Rule);
                        if(frac>0)Box(x+174+interval*k,y+35,(interval-2)*frac,4,full?Teal:Brass);
                    }
                    if(j==G.Pinned)Icon(Mark.Pin,x+254,y+15,22,Teal);
                    if(full)Icon(Mark.Check,x+351,y+11,28,Teal);
                    else Right(x+375,y+3,101,43,"$"+Fmt(G.Cost(j)),19,buy?Teal:Pale);
                }
                else{
                    Icon(Mark.Lock,x+200,y+13,23,Pale);
                    Right(x+375,y+3,114,43,"CORE "+Unlock[j],17,Pale);
                }
            }
            int i=selectedPart;
            bool available=G.Level>=Unlock[i],maxed=G.Rank[i]>=G.Limit(i);
            Color print=Art.Hex("312f27");
            var parent=GUI.matrix;
            float step=1-Settle(paperTime,5);
            GUI.matrix*=Matrix4x4.Translate(new V(50*step,12*step,0));
            Pivot(-.85f+step*4,new Vector2(r+190,373));
            var flat=GUI.matrix;
            Pivot(2.7f,new Vector2(r+197,383));
            Print(chit,r+5,141,397,489,Carbon);
            Print(chit,r+3,138,397,489,Art.Hex("8d7553"));
            GUI.matrix=flat;
            Print(chit,r+4,136,397,489,Color.black);
            Print(chit,r,131,397,489,Ivory);
            Txt(r+25,145,230,27,"ORDER    /    BF–0"+(i+1),16,print);
            Right(r+370,145,174,27,"RANK   "+G.Rank[i].ToString("00"),16,print);
            Box(r+25,174,345,2,print);
            Center(r+198,178,350,54,Parts[i].ToUpper(),38,print,titleFont);
            Plot(r+38,246,320,140,new Color(.14f,.12f,.08f,.12f),Rule);
            Print(diagrams[i],r+114,234,168,168,print);
            bool fitted=i==lastFitted && purchaseGlow>Time.unscaledTime;
            if(i==G.Pinned)Icon(Mark.Pin,r+49,260,39,Art.Hex("176957"));
            var stampPose=GUI.matrix;
            if(fitted && motion){
                float zoom=1+Mathf.Clamp01((purchaseGlow-Time.unscaledTime-.67f)*6)*.39f;
                GUIUtility.ScaleAroundPivot(Vector2.one*zoom,new Vector2(r+322,283));
            }
            Stamp(r+273,267,98,32,fitted?"FITTED":!available?"LOCKED":maxed?"MAX RANK":"MK   "+(G.Rank[i]+1).ToString("00"),fitted?Art.Hex("246353"):Art.Hex("ab3b1f"));
            GUI.matrix=stampPose;
            Center(r+198,395,350,31,Descriptions[i],18,print,body);
            Box(r+28,433,342,1,print);
            Txt(r+28,438,139,49,metrics[i],16,print);
            if(maxed)Right(r+366,437,176,49,Stat(i,0),25,print);
            else{
                Right(r+229,437,100,49,Stat(i,0),21,Rule);
                Icon(Mark.Next,r+237,449,26,print);
                Right(r+366,437,101,49,Stat(i,1),24,print);
            }
            if(available && !maxed){
                float funding=Mathf.Clamp01((float)(G.Cash/G.Cost(i)));
                Box(r+28,489,229,7,new Color(0,0,0,.21f));
                if(funding>0)Box(r+28,489,229*funding,7,G.CanBuy(i)?Art.Hex("246353"):Art.Hex("b85522"));
                Right(r+367,477,113,28,G.CanBuy(i)?"FUNDED":Mathf.FloorToInt(funding*100)+"% SAVED",16,print);
            }
            for(int j=0;j<24;j++)Box(r+17+15*j,510,8,1,print);
            string caption=!available?"UNLOCKS AT CORE "+Unlock[i]:maxed?NextStock(i):G.CanBuy(i)?"INSTALL    /    $"+Fmt(G.Cost(i)):"NEED $"+Fmt(G.Cost(i)-G.Cash)+" MORE";
            if(Button(r+26,533,346,63,caption,G.CanBuy(i),21,G.CanBuy(i)))InstallPart(i);
            GUI.matrix=parent;
            if(Button(x,605,127,46,"BACK",false,18))Show(Page.Play);
            if(Button(x+144,605,237,46,G.Pinned==i?"UNPIN RANK":"PIN NEXT RANK",false,18,G.Available(i)))PinPart(i);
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
                exhibit.GetComponent<Renderer>().sharedMaterial=Art.Paint("ffffff",false,6);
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
            inspection.orthographicSize=1.026f*Mathf.Max(vertical,horizontal*.5f);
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
            SectionTitle(Mark.Ammo,x,"ARMORY");
            Right(mid+392,82,400,35,(G.MaxGun+1)+" OF 6 ISSUED    /    CORE "+G.Level.ToString("00"),18,Brass);
            for(int i=0;i<6;i++)
            {
                float y=151+i*71;
                Rect row=new Rect(x-8,y,269,68);
                if(Press(row))previewGun=i;
                bool selected=previewGun==i;
                bool locked=i>G.MaxGun;
                Color fg=selected?Brass:locked?Pale:Paper;
                ListHighlight(row,selected);
                Silhouette(i,x+1,y+10,94,selected?Art.Hex(Glows[i]):locked?Pale:Ivory);
                Txt(x+106,y+3,125,38,Guns[i].ToUpper(),23,fg);
                Txt(x+106,y+34,124,26,i==G.Gun?"EQUIPPED":locked?"CORE "+Issue[i]:"AVAILABLE",15,locked?Pale:Teal);
                Icon(i==G.Gun?Mark.Check:locked?Mark.Lock:Mark.Next,x+221,y+20,24,i==G.Gun?Teal:fg);
                Box(x,y+68,247,1,Metal);
                if(MenuFocus && selected)FocusFrame(row);
            }
            int j=previewGun;
            Rect view=new Rect(r,175,502,251);
            if(UnityEngine.Event.current.type==EventType.MouseDrag && view.Contains(UnityEngine.Event.current.mousePosition))
                rollView+=UnityEngine.Event.current.delta.x*.75f;
            Inspect();
            Color accent=Art.Hex(Glows[j]);
            Plot(r,182,500,230,new Color(.9f,.85f,.72f,.079f),accent);
            for(int tick=0;tick<=40;tick++){
                float tx=r+tick*12.5f;
                Box(tx,182,1,tick%5==0?9:4,Rule);
                Box(tx,412-(tick%5==0?9:4),1,tick%5==0?9:4,Rule);
            }
            GUI.DrawTexture(view,modelView);
            Txt(r,128,328,48,RangeRun.Types[j].ToUpper(),20,Paper);
            Icon(Mark.New,r+365,142,20,Pale);
            Right(r+502,131,156,42,usingPad?"R STICK TO TURN":keyboardMenu?"ARROWS TO TURN":"DRAG TO TURN",16,Pale);
            Txt(r,418,265,52,Guns[j].ToUpper(),36,Paper,titleFont);
            Right(r+501,422,213,43,Modes[j],25,accent);
            Txt(r,465,494,38,Tactics[j]+".",20,Ivory,body);
            Compare(r,Mark.Damage,"POWER",G.BasePower(j,G.Rank[0]),G.PowerAt(G.Rank[0]));
            Compare(r+182,Mark.Ammo,"CAPACITY",G.CapacityFor(j),G.Capacity);
            Compare(r+362,Mark.Fault,"TEMPO",G.TempoFor(j),G.Tempo);
            if(Button(x,590,157,54,"BACK"))Show(Page.Play);
            if(Button(x+165,590,93,54,"RESET",false,17))rollView=0;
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
            Center(mid,28,816,30,Zones[G.Zone].ToUpper()+"    /    CITADEL "+(G.Zone+1)+" OF 5",18,sectorInk[G.Zone]);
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
                Color seal=printsInk[i];
                Box(x+16,y+16,233,36,seal);
                Txt(x+28,y+16,137,36,fields[j],18,Paper);
                Right(x+235,y+16,72,36,"BF  "+(j+1).ToString("00"),16,Paper);
                Seal(j,x+54,y+60,156,seal);
                if(hover){
                    Icon(Mark.Star,x+23,y+73,25,seal);
                    Icon(Mark.Star,x+217,y+73,25,seal);
                }
                Center(x+132,y+220,256,42,Perks[j].ToUpper(),28,Ink,titleFont);
                Center(x+132,y+268,254,35,PerkText[j],17,Ink,body);
                for(int k=0;k<15;k++)Box(x+22+k*15,y+321,8,1,Ink);
                Print(ribbon,x+20,y+339,225,55,hover?seal:Ink);
                Center(x+132,y+339,218,55,hover?"CLAIM PERK":"SELECT",20,Paper);
                bool chosen=Press(new Rect(x,y,265,416));
                GUI.matrix=old;
                if(chosen){Advance(i);return;}
            }
            for(int i=0;i<5;i++){
                float x=mid-100+50*i;
                int perk=G.PerksTaken[i];
                if(perk>=0)Seal(perk,x-18,641,36,sectorInk[i]);
                else{
                    Color tint=i==G.Zone?Brass:Rule;
                    Pad(new Vector2(x,659),14,tint);Pad(new Vector2(x,659),12,Ink);
                    Center(x,644,26,30,(i+1).ToString(),16,tint);
                }
            }
        }
        void Debrief()
        {
            bool done=G.State==Phase.Complete;
            Panel(816,538);float x=mid-349;
            Color tint=sectorInk[G.Zone];
            Txt(x,126,410,33,Zones[G.Zone].ToUpper()+"    /    CORE  "+G.Level.ToString("00"),20,tint);
            Txt(x,158,384,81,done?"YARD CLEARED":"CORE DOWN",done?55:64,Paper,titleFont);
            Landscape(G.Zone,mid+48,136,297,110);
            var matrix=GUI.matrix;
            Pivot(3,new Vector2(mid+276,238));
            Print(chit,mid+209,221,144,40,Ivory);
            Center(mid+280,221,138,39,done?"30 / 30 CLEARED":"SHIFT  0"+(G.Zone+1),17,Ink);
            GUI.matrix=matrix;
            Route(x+2,271,G.Level+1);
            if(!done && G.InkTier>InkAt(G.Stamps-G.RoundStamps)){
                Icon(Mark.Star,x,232,23,hues[G.InkTier]);
                Txt(x+31,231,283,26,"INK    /    "+inks[G.InkTier+1].ToUpper(),18,hues[G.InkTier]);
            }
            int unlock=Array.IndexOf(Issue,G.Level+1);
            string next=G.Level==30?"DEAD SIGNAL SILENCED":unlock>0?"NEW    /    "+Guns[unlock].ToUpper()+"   +   "+Modes[unlock]:"NEXT    /    "+Zones[G.Level/5].ToUpper()+"   "+(G.Level+1).ToString("00");
            if(unlock>0)Silhouette(unlock,mid+56,259,88,tint);
            Right(mid+349,261,309,44,next,18,tint);
            Box(x,320,695,2,Rule);
            int ticks=done?G.Ticks:G.RoundTicks;
            string[] labels={done?"TOTAL EARNED":"CORE EARNINGS","BEST STREAK",done?"SALVAGED":"SALVAGE FOUND",done?"TOTAL TIME":"CORE TIME"};
            string[] results={"$"+Fmt(done?G.Earned:G.RoundEarned),(done?G.Best:G.RoundBest).ToString(),(done?G.Recovered:G.RoundRecovered).ToString(),(ticks/1800)+"m "+(ticks/30%60)+"s"};
            for(int i=0;i<4;i++){
                float column=x+i*180;
                float rise=(1-Settle(opened+i*.045f,4))*12;
                Icon(i==0?Mark.Wallet:i==1?Mark.Streak:i==2?Mark.Core:Mark.Time,column,340,27,i==2?Teal:Brass);
                Txt(column+35,338,132,31,labels[i],16,Pale);
                Txt(column,368+rise,168,58,results[i],33,Paper,titleFont);
            }
            Box(x,436,695,2,Rule);
            if(done){
                for(int i=0;i<G.PerksTaken.Length;i++)
                    if(G.PerksTaken[i]>=0)Seal(G.PerksTaken[i],x+1+i*45,518,37,sectorInk[i]);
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
                if(Button(mid+34,504,314,66,"MAIN MENU",true))Show(Page.Title);
            }
            else{
                if(MenuFocus)FocusFrame(menuRow==0?new Rect(x,504,285,66):new Rect(mid-35,504,392,66));
                if(Button(x,504,285,66,"WORKSHOP"))Show(Page.Workshop);
                if(Button(mid-35,504,392,66,G.Level==30?"FINISH":G.Boss?"CHOOSE PERK":"NEXT CORE",true))Advance(0);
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
            if(!earned && (FocusHud || G.Stamped(slot)))return;
            bool unlocked=earned && G.InkTier>InkAt(G.Stamps-1);
            int left=stampUntil-G.Ticks;
            float x=w-inset-180+(motion && earned?Mathf.Pow(Mathf.Max(0,left-74)/9f,2)*35:0);
            float y=Buttons?158:131;
            if(!earned){
                SideFade(x-36,y,w-x+36,49,true);
                Icon(Mark.Sheet,w-inset-28,y+9,27,Teal);
                Right(w-inset-35,y,151,25,G.OrderName(slot).ToUpper(),16,Paper);
                Right(w-inset-35,y+20,150,23,"ORDER  0"+(slot+1)+"    "+G.Progress(slot)+"/"+G.OrderTarget(slot),15,Teal);
                return;
            }
            Print(ribbon,x-6,y,191,52,unlocked?hues[G.InkTier]:Teal);
            Color text=Ink;
            Txt(x+6,y+1,171,24,"STAMP  +1    /    "+G.Stamps+" OF 90",15,Ink);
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
            var tilt=GUI.matrix;
            Pivot(-6,new Vector2(x+181,y+225));
            Print(chit,x+4,y+7,390,474,Ink);
            Print(chit,x,y+2,389,473,Art.Hex("a47a46"));
            GUI.matrix=tilt;
            Print(chit,x+5,y+8,390,474,Carbon);
            Print(chit,x,y,390,474,Ivory);
            Clip(x+134,y-13);
            Txt(x+27,y+19,255,35,"FIELD COPY   /   "+G.Level.ToString("00")+"–"+Classes[(G.Level-1)%5].ToUpper(),16,Rule);
            Stamp(x+261,y+29,98,36,G.Stamps+" / 90",Art.Hex("9f3118"));
            Txt(x+26,y+52,330,57,"WORK ORDERS",43,Ink,titleFont);
            for(int i=0;i<3;i++){
                float row=y+123+i*82;
                bool done=G.Stamped(i);
                int target=G.OrderTarget(i);
                int progress=Math.Min(target,G.Progress(i));
                Box(x+27,row-6,335,1,Rule);
                Mark symbol=i==0?Mark.Streak:i==2?(G.Overtime?Mark.Drone:Mark.Wallet):
                    G.Level%5==2?Mark.Drone:G.Level%5==3?Mark.Drive:G.Level%5==4?Mark.Effects:Mark.Fault;
                Pad(new Vector2(x+49,row+29),24,done?Art.Hex("215846"):Ink);
                Icon(done?Mark.Check:symbol,x+34,row+14,30,Ivory);
                Txt(x+86,row+4,182,32,G.OrderName(i).ToUpper(),18,Ink);
                Right(x+360,row+4,84,32,done?"FILED":progress+" / "+target,18,done?Art.Hex("8f2611"):Ink);
                Box(x+86,row+43,272,5,Pale);
                Box(x+86,row+43,272f*progress/target,5,done?Art.Hex("ab3b1f"):Ink);
            }
            for(int j=0;j<24;j++)Box(x+27+j*14,y+367,8,1,Ink);
            for(int i=0;i<hues.Length;i++){
                Box(x+27+i*42,y+379,34,9,Ink);
                Box(x+29+i*42,y+381,30,5,i<=G.InkTier?hues[i]:Rule);
            }
            Txt(x+27,y+393,329,32,G.Stamps<90?"NEXT INK    /    "+inks[G.InkTier+2].ToUpper()+"    AT "+G.NextInk:"ALL CRITICAL INKS FILED",18,Ink);
            Txt(x+27,y+424,338,30,G.Overtime?"Three drones replace one missed pickup.":"Optional. One stamp per order this core.",17,Rule,body);
            GUI.matrix=matrix;
        }
        void Paused()
        {
            float x=Mathf.Max(inset+25,w*.083f);
            Box(0,0,w,720,new Color(0,0,0,.38f));
            Print(gradient,0,0,w*.76f,720,Color.white);
            Icon(Mark.Pause,x,79,32,Brass);
            Txt(x+44,75,420,40,"SHIFT   0"+(G.Zone+1)+"    /    "+Zones[G.Zone].ToUpper(),20,Brass);
            Txt(x,118,450,91,"PAUSED",79,Paper,titleFont);
            Route(x+4,238,G.Level);
            Icon(Mark.Core,x+2,273,25,Brass);
            Txt(x+36,266,240,40,"CORE  "+G.Level.ToString("00")+"     /     "+Fmt(G.Hp)+" HP",20,Paper);
            Icon(Mark.Wallet,x+217,273,25,Brass);
            Txt(x+250,266,160,40,"$"+Fmt(G.Cash),20,Ivory);
            WorkOrders(Mathf.Min(w-inset-405,mid+89));
            if(MenuFocus)Txt(x+8,642,360,34,usingPad?"A    SELECT      /      B    RESUME":"ENTER    SELECT      /      ESC    RESUME",16,SignalGreen);
            if(MenuItem(x,344,"RESUME",1,Mark.Play,true))Show(Page.Play);
            if(MenuItem(x,416,"SETTINGS",2,Mark.Settings)){back=Page.Pause;Show(Page.Settings);}
            if(MenuItem(x,468,"FIELD MANUAL",3,Mark.Manual)){back=Page.Pause;Show(Page.Guide);}
            if(MenuItem(x,520,"CAMPAIGN MAP",4,Mark.Compass)){back=page;Show(Page.Map);}
            if(MenuItem(x,572,"SAVE AND RETURN TO TITLE",5,Mark.Back)){SaveRun();Show(Page.Title);}
        }
    }
}
