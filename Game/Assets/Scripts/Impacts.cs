using System;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace Brassfall
{
    public partial class Session
    {
        struct Hit
        {
            public V at;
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
                at=at,text=text,tint=tint,size=size,damage=damage,count=1,life=.75f,side=hitSide,tick=G.Ticks
            };
        }
        void AgeHits(float delta)
        {
            for(int i=0;i<hits.Length;i++)if(hits[i].life>0){
                hits[i].age+=delta;
                if(hits[i].age>=hits[i].life)hits[i]=default;
            }
        }
        void DrawHits()
        {
            if(!showNumbers || Event.current.type!=EventType.Repaint)return;
            for(int j=0;j<hits.Length;j++)
            {
                var h=hits[j];if(h.life<=0)continue;
                V v=Ui(h.at);float line=v.y-h.age*102-52;
                if(v.z>0 && line>74 && line<635)Shadow(v.x+(j%2==0?-48:48),line,h.text,h.size,h.tint,ital);
            }
        }
    }
}
