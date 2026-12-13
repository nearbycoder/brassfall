using System;
using UnityEngine;
using V=UnityEngine.Vector3;
using static Brassfall.RangeRun;

namespace Brassfall
{
    public partial class Session
    {
        void Catalog(float x)
        {
            if(shelfList){
                for(int i=0;i<Shelves;i++){
                    float left=x+i%3*273,y=188+i/3*67;
                    Rect card=new Rect(left,y,264,60);
                    int count=G.ShelfCount(i);
                    bool open=G.Unlocked(i*12);
                    Box(left,y,264,60,Hot(card)?Rule:i==shelf?Art.Hex("473526"):Metal);
                    if(i<6)Silhouette(i,left+8,y+16,57,open?Ivory:Pale);
                    else Icon(shelfArt[i-6],left+20,y+12,36,dyes[i%6]);
                    Txt(left+76,y+3,125,31,Sections[i].ToUpper(),20,open?Paper:Pale);
                    Txt(left+76,y+30,131,21,open?Scope(i):"CUBE "+Issue[i],15,Pale);
                    if(open)Right(left+249,y+4,69,51,count+"/12",18,count==12?Teal:Ivory);
                    else Icon(Mark.Lock,left+218,y+16,28,Rule);
                    if(MenuFocus && selection==i)FocusFrame(card);
                    if(Press(card)){SetShelf(i);return;}
                }
                return;
            }
            if(Button(x,187,56,48,"<",false,26)){SetShelf(shelf-1);return;}
            if(Button(x+756,187,56,48,">",false,26)){SetShelf(shelf+1);return;}
            if(Press(new Rect(x+66,187,680,48))){shelfList=true;selection=shelf;return;}
            Center(mid,183,674,54,(shelf+1).ToString("00")+"   /   "+Sections[shelf].ToUpper()+"     ·     "+G.ShelfCount(shelf)+" OF 12",25,Brass);
            for(int i=0;i<ShelfSize;i++){
                int id=shelf*12+i;
                float left=x+i/6*226,y=251+i%6*55;
                Rect row=new Rect(left,y,216,49);
                bool picked=selection==i;
                bool fitted=G.Owns(id);
                Box(left,y,216,49,Metal);
                ListHighlight(row,picked);
                if(fitted || !G.Unlocked(id))Icon(fitted?Mark.Check:Mark.Lock,left+10,y+13,23,fitted?SignalGreen:Pale);
                else Txt(left+10,y,27,49,(i+1).ToString("00"),15,Rule);
                Txt(left+40,y,173,49,Designs[id].Name.ToUpper(),19,picked?Brass:fitted?SignalGreen:Paper);
                if(picked && MenuFocus)FocusFrame(row);
                if(Press(row)){selection=i;paperTime=Time.unscaledTime;}
            }
            int chosen=shelf*12+selection;
            float r=x+461;
            var saved=GUI.matrix;
            GUI.matrix*=Matrix4x4.Translate(new V(14*(1-Settle(paperTime,8)),0));
            Print(chit,r,248,352,335,Ivory);
            Txt(r+20,259,177,26,"MOD   #"+(chosen+1).ToString("000"),16,Slate);
            Right(r+330,259,186,26,Status(shelf),16,printsInk[1]);
            Box(r+19,288,312,1,Slate);
            Plot(r+34,301,284,67,new Color(.14f,.13f,.08f,.17f),Rule);
            Badge(shelf,r+176,335,93,printsInk[shelf%3]);
            Center(r+176,383,327,43,Designs[chosen].Name.ToUpper(),26,Ink,titleFont);
            Caption(r+23,424,306,66,Designs[chosen].Text,18,Slate,true);
            if(page==Page.Loadout){
                string status=G.ActiveMod(chosen)?"ACTIVE":G.Owns(chosen)?"FITTED   /   STORED":!G.Unlocked(chosen)?"AT CUBE "+Issue[shelf]:"NOT FITTED";
                Box(r+17,513,317,52,Slate);
                Center(r+176,513,302,52,status,19,G.Owns(chosen)?Teal:Ivory);
                GUI.matrix=saved;
                return;
            }
            string label=G.Owns(chosen)?"FITTED":!G.Unlocked(chosen)?"AT CUBE "+Issue[shelf]:G.CanFit(chosen)?"FIT   /   1 CHIP":"NEED 1 CHIP";
            if(Button(r+17,513,317,52,label,G.CanFit(chosen),19,G.CanFit(chosen),
                G.Owns(chosen)?Mark.Check:G.Unlocked(chosen)?Mark.Core:Mark.Lock))FitDesign(chosen);
            GUI.matrix=saved;
        }
        void Ranks(float x)
        {
            Txt(x+4,175,170,29,"ALL WEAPONS",15,Teal);
            Center(x+212,175,76,29,"RANK",15,Pale);
            Right(x+389,175,118,29,"COST",15,Pale);
            for(int j=0;j<Parts.Length;j++){
                float y=205+j*48;
                var area=new Rect(x-3,y,402,46);
                if(Press(area)){selectedPart=j;purchaseGlow=0;paperTime=Time.unscaledTime;}
                bool picked=selectedPart==j,full=G.Rank[j]>=G.Limit(j);
                ListHighlight(area,picked);
                Box(x,y+46,395,1,Metal);
                if(MenuFocus && picked)FocusFrame(area);
                Print(diagrams[j],x+4,y+5,36,36,picked?Brass:Ivory);
                Txt(x+49,y,131,45,Parts[j].ToUpper(),20,picked?Brass:Paper);
                Center(x+212,y+1,82,29,G.Rank[j]+" / "+G.Limit(j),17,full?Teal:Paper);
                for(int k=0;k<12;k++){
                    float frac=Mathf.Clamp01(12f*G.Rank[j]/G.Limit(j)-k);
                    Box(x+171+7*k,y+31,5,4,Rule);
                    if(frac>0)Box(x+171+7*k,y+31,5*frac,4,full?Teal:Brass);
                }
                if(j==G.Pinned)Icon(Mark.Pin,x+265,y+10,23,Teal);
                if(full)Icon(Mark.Check,x+352,y+10,25,Teal);
                else Right(x+388,y+1,102,43,"$"+Fmt(G.Cost(j)),19,G.CanBuy(j)?Teal:Pale);
            }
            int i=selectedPart;
            float r=x+428;
            bool maxed=G.Rank[i]>=G.Limit(i),ready=G.CanBuy(i);
            bool sold=i==lastFitted && purchaseGlow>Time.unscaledTime;
            var parent=GUI.matrix;
            float step=1-Settle(paperTime,6);
            GUI.matrix*=Matrix4x4.Translate(new V(30*step,9*step,0));
            Pivot(-.65f+step*3,new Vector2(r+182,375));
            Print(chit,r+5,193,386,396,Art.Hex("846341"));
            Print(chit,r,188,386,396,Ivory);
            Txt(r+22,198,170,30,"ORDER   /   BF–0"+(i+1),16,Slate);
            Right(r+361,198,175,30,"RANK  "+G.Rank[i].ToString("00"),16,Slate);
            Box(r+23,227,339,2,Slate);
            Center(r+193,229,348,50,Parts[i].ToUpper(),33,Ink,titleFont);
            Plot(r+39,284,308,92,new Color(.14f,.12f,.08f,.15f),Rule);
            Print(diagrams[i],r+140,278,106,106,Slate);
            if(i==G.Pinned)Icon(Mark.Pin,r+52,295,31,printsInk[1]);
            var flat=GUI.matrix;
            if(sold && motion){
                float zoom=1+Mathf.Clamp01((purchaseGlow-Time.unscaledTime-.67f)*6)*.3f;
                GUIUtility.ScaleAroundPivot(Vector2.one*zoom,new Vector2(r+307,314));
            }
            Stamp(r+256,303,99,33,sold?"FITTED":maxed?"MAX RANK":"MK   "+(G.Rank[i]+1).ToString("00"),sold?printsInk[1]:printsInk[0]);
            GUI.matrix=flat;
            Center(r+193,384,356,33,Descriptions[i],18,Slate,body);
            Box(r+23,421,340,1,Slate);
            Txt(r+23,424,144,42,metrics[i],16,Slate);
            if(maxed)Right(r+358,424,178,42,Stat(i,0),24,Ink);
            else{
                Right(r+225,424,84,42,Stat(i,0),20,Rule);
                Icon(Mark.Next,r+236,433,25,Ink);
                Right(r+357,424,95,42,Stat(i,1),23,Ink);
                float frac=Mathf.Clamp01((float)(G.Cash/G.Cost(i)));
                Bar(r+23,472,231,6,frac,ready?printsInk[1]:Rust);
                Right(r+363,460,115,28,ready?"FUNDED":Mathf.FloorToInt(frac*100)+"% SAVED",16,Slate);
            }
            for(int j=0;j<24;j++)Box(r+17+15*j,498,8,1,Rule);
            string caption=maxed?"FULLY FITTED":ready?"INSTALL   /   $"+Fmt(G.Cost(i)):"NEED $"+Fmt(G.Cost(i)-G.Cash)+" MORE";
            if(Button(r+20,511,345,54,caption,ready,20,ready,maxed?Mark.Check:ready?Mark.Tool:Mark.Wallet))InstallPart(i);
            GUI.matrix=parent;
        }
    }
}
