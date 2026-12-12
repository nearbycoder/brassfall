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
            public string text;
            public Color tint;
            public float age,life;
            public int size,count,side,tick;
            public double damage;
        }
        readonly Hit[] hits=new Hit[16];
        int ticker;
        static string Amount(double value)=>value>0 && value<1?"<1":Fmt(value);
        void Pop(V at,string text,Color tint,int size,double damage=0)
        {
            if(!showNumbers)return;
            bool burst=damage>0 && G.Tempo>=8;
            if(burst && ticker>0){
                ref Hit last=ref hits[(ticker-1)%hits.Length];
                if(last.life>0 && last.damage>0 && G.Ticks-last.tick<6 && last.side==hitSide){
                    last.damage+=damage;last.count++;last.text=Amount(last.damage);
                    last.tint=tint;last.size=Math.Max(size,last.size);
                    return;
                }
            }
            hits[ticker++%hits.Length]=new Hit{
                origin=lens.WorldToViewportPoint(at),text=text,tint=tint,size=size,damage=damage,count=1,life=.75f,side=hitSide,tick=G.Ticks
            };
        }
        void AgeHits(float delta)
        {
            for(int i=0;i<hits.Length;i++)if(hits[i].life>0){
                hits[i].age+=delta;
                if(hits[i].age>=hits[i].life)hits[i]=default;
            }
        }
        void DrawHit(Hit h,float x,float y,float u,int sign)
        {
            float enter=motion?Mathf.Clamp01(u*8):1;
            float size=motion?.62f+.38f*enter+.36f*Mathf.Sin(enter*Mathf.PI):1;
            var tint=h.tint;tint.a=Mathf.Clamp01((1-u)*3);
            var old=GUI.matrix;
            GUI.matrix*=Matrix4x4.TRS(new V(x,y),Quaternion.Euler(0,0,motion?sign*9*(1-u):0),V.one*size);
            Shadow(0,-h.size*.5f,h.text,h.size,tint,ital);
            GUI.matrix=old;
        }
        void DrawHits()
        {
            if(!showNumbers || Event.current.type!=EventType.Repaint)return;
            for(int j=0;j<hits.Length;j++)
            {
                var h=hits[j];if(h.life<=0)continue;
                if(h.origin.z<=0)continue;
                float u=h.age/h.life;
                int sign=j%2==0?-1:1;
                // Inherit the impact's screen position once. A quick turn cannot drag old hits across the sight.
                float x=h.origin.x*w+sign*(motion?42+117*u:108);
                float y=(1-h.origin.y)*720-(motion?28+u*(253-162*u):99);
                DrawHit(h,x,y,u,sign);
            }
        }
    }
}
