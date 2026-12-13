using System;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace Brassfall
{
    public partial class Session
    {
        struct Hit
        {
            public V origin;
            public bool marked,special,finish,supported;
            public string text;
            public Color tint;
            public float age,life;
            public int size,count,side,tick,gun;
            public string tag;
            public float pulse;
            public double damage;
        }
        readonly Hit[] hits=new Hit[16];
        int ticker;
        int faultTick=-1,strikeTick=-1;
        static string Amount(double value)=>value>0 && value<1?"<1":Fmt(value);
        string HitTag(bool marked,int count)
        {
            if(G.Ticks==strikeTick)return G.Ticks==faultTick?"STRIKE + FAULT":"AIRSTRIKE";
            if(G.Ticks==faultTick)return "FAULT  +12";
            if(G.LastPulse)return "PULSE";
            if(marked && G.Perfect)return "PERFECT";
            if(G.Gun==4 && G.LastCharge==120)return marked?"FULL CRIT":"CHARGED";
            if(G.Gun==3 && G.Fragments==5)return marked?"FAN CRIT":"FULL FAN";
            if(count>1)return (marked?"CRIT  ":"HITS  ")+"x"+count;
            return marked?"CRIT":null;
        }
        void Pop(V at,string text,Color tint,int size,double damage=0)
        {
            if(!showNumbers)return;
            double gate=G.MaxHp*(G.Layers-1-G.Layer)/G.Layers;
            bool closing=damage>0 && G.Bulls>=G.Required && G.Hp<=gate+.01;
            bool special=damage>0 && (G.LastPulse || G.Ticks==faultTick || G.Ticks==strikeTick);
            bool support=damage>0 && G.Drone>0 && G.Hits%5==0;
            bool totals=hitStyle==2;
            bool volley=G.Gun==1 || G.Gun==2;
            bool burst=damage>0 && (totals || volley || G.Tempo>=6 || G.Fury>0 || G.Event==2);
            if(!closing && !special && burst && ticker>0){
                ref Hit last=ref hits[(ticker-1)%hits.Length];
                int interval=totals?14:volley?10:G.Gun==5?9:7;
                bool followUp=totals || !volley || G.VolleyLeft<G.Gun;
                if(!last.special && last.life>0 && last.damage>0 && last.gun==G.Gun && last.side==hitSide &&
                    G.Ticks-last.tick<interval && followUp){
                    last.damage+=damage;last.count++;last.text=Amount(last.damage);
                    last.supported|=support;last.marked|=critical;last.tint=last.marked?Gold:tint;
                    last.tag=HitTag(last.marked,last.count);last.pulse=.095f;
                    return;
                }
            }
            hits[ticker++%hits.Length]=new Hit{
                origin=lens.WorldToViewportPoint(at),marked=damage>0 && critical,special=special,supported=support,
                text=text,tint=tint,size=size,damage=damage,gun=G.Gun,tag=damage>0?HitTag(critical,1):null,
                count=1,life=burst?.625f:.82f,side=hitSide,tick=G.Ticks
            };
        }
        void FinishHit(bool clear)
        {
            if(ticker==0)return;
            int last=(ticker-1)%hits.Length;
            for(int i=0;i<hits.Length;i++)if(i!=last)hits[i]=default;
            ref Hit hit=ref hits[last];
            if(hit.tick!=G.Ticks || hit.life<=0 || hit.damage<=0){hit=default;return;}
            hit.finish=hit.special=hit.marked=true;
            hit.age=0;hit.life=clear?1.05f:.53f;
            hit.tag=clear?"FINISHER":"ARMOR BREAK";
        }
        void AgeHits(float delta)
        {
            for(int i=0;i<hits.Length;i++)if(hits[i].life>0){
                hits[i].age+=delta;hits[i].pulse=Mathf.Max(0,hits[i].pulse-delta);
                if(hits[i].age>=hits[i].life)hits[i]=default;
            }
        }
        void Splinters(float t,int sign,int letters)
        {
            var saved=GUI.matrix;
            int n=Mathf.CeilToInt(11*particleAmount);
            for(int i=0;i<n;i++){
                float angle=i*137.51f+sign*19;
                GUI.matrix=saved*Matrix4x4.Rotate(Quaternion.Euler(0,0,angle));
                float length=(i%3==0?24:13)*(1-t*t);
                float radius=20+Mathf.Min(letters,6)*3+(23+i%4*7)*Mathf.Sqrt(t);
                var col=i%2==0?HitInk:Paper;col.a=1-t*t;
                Box(radius,0,length,i%3==0?4:2,col);
                if(i%3==0)Box(radius+length+4,0,4,3,col);
            }
            GUI.matrix=saved;
        }
        void Shockwave(float u)
        {
            float t=Mathf.Sqrt(u);
            var before=GUI.matrix;
            var hot=HitInk;hot.a=.88f*(1-u);
            int n=Mathf.CeilToInt(36*particleAmount);
            for(int j=0;j<n;j++){
                GUI.matrix=before*Matrix4x4.Rotate(Quaternion.Euler(0,0,j*360f/n));
                float start=56+t*(59+(j*17)%26);
                Box(start,-1.5f,(j%3==0?39:18)*(1-u),3,hot);
                Box(start+9,4,4,1.6f,hot);
            }
            GUI.matrix=before;
        }
        void DrawHit(Hit h,float x,float y,float u,int sign,bool preview=false)
        {
            float enter=motion?Mathf.Clamp01(u*8):1;
            float size=motion?.62f+.38f*enter+.36f*Mathf.Sin(enter*Mathf.PI)+h.pulse*1.35f:1;
            bool compact=hitStyle==1;
            size=hitScale*(compact?.74f:size);
            if(preview)size=Mathf.Min(1.02f,size*.78f);
            var tint=h.tint;tint.a=Mathf.Clamp01((1-u)*3);
            if(compact && h.tag!=null && h.damage>0 && !h.special && h.count>1)h.tag="x"+h.count;
            var old=GUI.matrix;
            GUI.matrix*=Matrix4x4.TRS(new V(x,y),Quaternion.Euler(0,0,motion && !compact?sign*9*(1-u):0),V.one*size);
            if(h.marked && !compact && hitSparks && motion && particleAmount>0 && u<.45f){
                if(h.finish)Shockwave(u/.45f);
                else if(preview){
                    var previewFrame=GUI.matrix;
                    GUI.matrix*=Matrix4x4.Scale(new V(1,.45f,1));
                    Splinters(u/.45f,sign,h.text.Length);
                    GUI.matrix=previewFrame;
                }
                else Splinters(u/.45f,sign,h.text.Length);
            }
            int pixels=h.damage>0?(h.special?48:h.marked?39:30):h.size;
            Color ink=new Color(.074f,.036f,.022f,tint.a);
            Color fire=shadows[InkIndex];fire.a=tint.a;
            float height=pixels*1.5f;
            void Label(float dx,float dy,Color color)=>Center(dx,dy-height*.5f,275,height,h.text,pixels,color,titleFont);
            Label(-2,-2,ink);Label(2,-2,ink);Label(-2,3,ink);Label(2,3,ink);
            if(h.marked){
                Label(0,4,fire);
                var face=HitInk;
                if(h.special)face=Color.Lerp(face,Color.white,.68f);
                face.a=tint.a;tint=face;
            }
            if(hitTags && h.tag!=null){
                // A crisp backing keeps small labels legible in snow, over a flare and against the sun.
                if(!h.special){
                    float span=Mathf.Max(49,10+h.tag.Length*9);
                    Color paper=ink;paper.a*=.76f;
                    Box(-span*.5f,-height*.5f-14,span,20,paper);
                }
                if(h.special){
                    var back=ink;back.a*=.91f;
                    Print(ribbon,-69,-height*.5f-16,140,25,back);
                    Box(-67,-height*.5f-12,4,16,fire);
                }
                Center(0,-height*.5f-15,174,24,h.tag,18,ink,ital);
                Center(0,-height*.5f-17,174,24,h.tag,18,tint,ital);
            }
            if(hitTags && !compact && h.supported && !h.special){
                // Light the corners only on totals that actually include a fifth-hit drone bonus.
                Color tip=new Color(.55f,1,.83f,tint.a);
                float d=Mathf.Min(88,10+h.text.Length*pixels*.223f);
                for(int side=-1;side<=1;side+=2){
                    float x0=side*d;
                    Box(x0-6,6,12,5,ink);
                    Box(x0-5,7,10,3,tip);
                    Box(x0-4,13,8,3,tip);
                }
            }
            Label(0,0,tint);
            GUI.matrix=old;
        }
        // Place the newest hits first. Keep the crosshair and the top and bottom HUD clear.
        readonly Rect[] occupied=new Rect[4];
        int occupiedCount;
        Rect supplyLabel;
        bool Place(ref float x,ref float y,Hit hit,int sign)
        {
            float radius=hit.special?109:hit.damage>0?86:111;
            float scale=hitScale*(hitStyle==1?.74f:1);
            radius*=scale;
            float half=(hitTags && hit.tag!=null?48:32)*scale;
            float cx=Direct?pointer.x/pixelScale:mid,cy=Direct?720-pointer.y/pixelScale:360;
            bool rightEdge=cx>w-inset-2*radius-40;
            if(rightEdge || cx<inset+2*radius+40)sign=rightEdge?-1:1;
            for(int pass=0;pass<8;pass++){
                float tx=Mathf.Clamp(x+sign*(pass/3)*(radius*2+9),inset+radius,w-inset-radius);
                float ty=Mathf.Clamp(y-(pass%3)*97,178+half,mobile?400:528);
                if(pass==7){tx=Mathf.Clamp(cx-sign*(radius+48),inset+radius,w-inset-radius);ty=285;}
                if(Mathf.Abs(tx-cx)<radius+34 && !hit.finish)
                    tx=Mathf.Clamp(cx+sign*(radius+34),inset+radius,w-inset-radius);
                var area=new Rect(tx-radius,ty-half,2*radius,2*half);
                if(!hit.finish && (area.y<194 && area.xMax>w-inset-187 || area.y<233 && area.x<inset+162))continue;
                bool clear=hit.finish || !(area.Overlaps(supplyLabel) || area.Overlaps(new Rect(cx-30,cy-30,60,60)));
                for(int i=0;i<occupiedCount && clear;i++)if(area.Overlaps(occupied[i]))clear=false;
                if(clear){occupied[occupiedCount++]=area;x=tx;y=ty;return true;}
            }
            return false;
        }
        void DrawHits()
        {
            if(!showNumbers || Event.current.type!=EventType.Repaint)return;
            occupiedCount=0;
            int max=hitStyle==2?2:mobile?3:4;
            for(int age=0;age<Math.Min(ticker,hits.Length) && occupiedCount<max;age++)
            {
                int j=(ticker-1-age)%hits.Length;
                var h=hits[j];if(h.life<=0)continue;
                if(h.origin.z<=0 && !h.finish)continue;
                float u=h.age/h.life;
                int sign=j%2==0?-1:1;
                // Inherit the impact's screen position once. A quick turn cannot drag old hits across the sight.
                float x=h.origin.x*w+sign*(motion && hitStyle!=1?107+70*u:120);
                float y=(1-h.origin.y)*720-(motion && hitStyle!=1?53+u*(217-146*u):99);
                if(hitStyle==1 && !h.finish && h.damage>0)y=(1-h.origin.y)*720-72;
                if(h.finish && G.State==Phase.Shatter){x=mid;y=407-(motion?u*36:0);}
                if(Place(ref x,ref y,h,sign))DrawHit(h,x,y,u,sign);
            }
        }
    }
}
