using UnityEngine;
using V=UnityEngine.Vector3;

namespace Brassfall
{
    public partial class Session
    {
        // At a layer break the two outside seams unzip from the floor up.
        float crackTime;
        int crackSide,crackRow;
        float chimneyClock;
        void Crown(float dt,float damage)
        {
            if(!G.Boss || !motion || dt<=0 || particleAmount<=0 || G.State!=Phase.Active || page!=Page.Play)return;
            chimneyClock+=dt*particleAmount*(7+30*damage);
            while(chimneyClock>=1){
                chimneyClock--;
                V start=anchor+sideTurn[nearSide]*new V(Pick(-.36f,.36f),.608f,-.42f)*edge;
                float scale=ThrowScale;
                V up=(V.up*Pick(2.2f,5.4f)+V.right*Pick(-1.3f,1.3f)+V.forward*Pick(-1,1))*scale;
                Emit(GrainKind.Ember,start,up,scale*Pick(.062f,.174f),Pick(.68f,1.73f),HotSpark);
                if(Pick(0,1)<.36f)
                    Emit(GrainKind.Smoke,start,up*.55f,scale*1.47f,2.36f,new Color(.16f,.13f,.12f,.77f));
            }
        }
        static readonly Color[] residue={
            new Color(.51f,.43f,.29f,.54f),new Color(.88f,.59f,.31f,.65f),
            new Color(.79f,.9f,1,.72f),new Color(.42f,.53f,.69f,.59f),
            new Color(.29f,.18f,.14f,.77f),new Color(.56f,.65f,.58f,.57f)
        };
        void YardBurst(V point,V normal)
        {
            if(!motion || particleAmount<=0)return;
            int yard=G.Zone;
            float scale=ThrowScale;
            int count=Mathf.RoundToInt(particleAmount*55);
            for(int i=0;i<count;i++){
                V dir=V.Cross(normal,V.up)*Pick(-1,1)+normal*Pick(.11f,.77f)+V.up*Pick(-.86f,1.05f);
                V at=point+dir*scale*Pick(.2f,.91f);
                V velocity=dir*Pick(2.2f,6.8f)*scale;
                // Ash, dust, ice, blue arcs, fire and pale signal fragments.
                switch(yard){
                    case 0:Emit(GrainKind.Chip,at,velocity,scale*.031f,1.1f,residue[0]);break;
                    case 1:if(i%4==0)Emit(GrainKind.Smoke,at,velocity*.56f,scale*1.23f,.92f,residue[1]);break;
                    case 2:Emit(GrainKind.Chip,at,velocity,scale*Pick(.034f,.1f),.84f,residue[2]);break;
                    case 3:Emit(GrainKind.Spark,at,velocity*2,scale*.066f,.43f,new Color(.24f,.7f,1));break;
                    case 4:Emit(GrainKind.Ember,at,velocity+V.up*4,scale*.16f,.95f,new Color(1,.24f,.02f));break;
                    default:Emit(GrainKind.Spark,at,velocity+V.up*scale*4,scale*.076f,.62f,new Color(.47f,1,.82f));break;
                }
            }
        }
        void ReleaseSteam()
        {
            if(!motion || particleAmount<=0)return;
            // Only the exposed sides vent. Direct the plumes toward the two free edges.
            for(int side=0;side<4;side++){
                if(!Facing(side))continue;
                V normal=sideTurn[side]*V.back;
                for(int i=-1;i<=1;i+=2){
                    V acrossFace=sideTurn[side]*V.right*i;
                    V seam=anchor-normal*front+acrossFace*edge*.45f;
                    int n=Mathf.CeilToInt(particleAmount*21);
                    for(int j=0;j<n;j++){
                        V source=seam+V.up*(Pick(-.45f,.45f)*edge);
                        V steam=acrossFace*Pick(1,4)+V.up*Pick(1,2)+normal*Pick(.42f,1.35f);
                        Emit(GrainKind.Smoke,source,steam*ThrowScale,ThrowScale*Pick(.41f,1.17f),Pick(.61f,1.24f),new Color(.84f,.89f,.88f,.62f));
                    }
                }
            }
        }
        // Ground effects expand in the horizontal plane, even if the player is above them.
        void FloorBlast()
        {
            if(!motion || particleAmount<=0)return;
            int n=Mathf.CeilToInt(125*particleAmount);
            for(int i=0;i<n;i++){
                float a=i*2.399963f;
                V dir=new V(Mathf.Cos(a),0,Mathf.Sin(a));
                V p=new V(anchor.x,.17f,anchor.z)+dir*(edge*.5f);
                V speed=dir*Pick(3,7)*ThrowScale+V.up*Pick(.27f,.92f);
                if(i%3==0)Emit(GrainKind.Smoke,p,speed*.82f,ThrowScale*Pick(.88f,1.72f),Pick(.8f,1.43f),residue[G.Zone]);
                Emit(GrainKind.Spark,p,speed*1.76f,.044f*ThrowScale,Pick(.28f,.67f),HotSpark);
            }
        }
        float debrisClock;
        void TrailWreckage(float dt)
        {
            if(!motion || particleAmount<=0 || dt<=0 || intro<=0 || G.State!=Phase.Clear || page!=Page.Play)return;
            debrisClock+=dt*particleAmount*30;
            if(debrisClock<1)return;
            debrisClock-=Mathf.Floor(debrisClock);
            foreach(var slab in wreck){
                if(slab.age<=0)continue;
                V corner=slab.item.position+slab.item.right*slab.item.localScale.x*.4f;
                V drift=slab.vel*.24f+V.up*Pick(-1,1);
                Emit(GrainKind.Ember,corner,drift,ThrowScale*Pick(.053f,.138f),Pick(.15f,.43f),HotSpark);
                if(Pick(0,1)<.14f)
                    Emit(GrainKind.Smoke,corner,drift*.5f,ThrowScale*Pick(.45f,.93f),.66f,new Color(.16f,.14f,.12f,.62f));
            }
        }
        // A Citadel sheds a second, delayed crown of sparks in the player's earned color.
        void CrownBreak()
        {
            if(!G.Boss || !motion || particleAmount<=0)return;
            for(int i=0;i<14;i++){
                float a=i*Mathf.PI/7;
                V ray=across*Mathf.Cos(a)+V.up*Mathf.Sin(a);
                V source=anchor-inward*(edge*.4f)+ray*(edge*.29f);
                Jet(source,ray,29,13,HitInk);
                if(i%2==0)Vent(source,-inward,2,ThrowScale*1.3f);
            }
        }
        int bursts;
        void Cascade(float dt)
        {
            if(dt<=0 || !motion || particleAmount<=0 || G.State!=Phase.Clear || intro<=0 || page!=Page.Play)return;
            float age=1.12f-intro;
            int n=Mathf.Min(25,1+(int)(age*48));
            while(bursts<n){
                // Visit each plate once. Adjacent eruptions are diagonally offset.
                if(bursts==10)CrownBreak();
                int i=(12+bursts++*7)%25;
                V origin=anchor+sideTurn[hitSide]*origins[i]*(edge/4.56f);
                Spray(origin,-inward,Mathf.RoundToInt(32*particleAmount),1.4f);
                Vent(origin,-inward,1,ThrowScale*1.47f);
                if(flashes)Emit(GrainKind.Ember,origin,V.up*.7f,Mathf.Min(5,edge*.23f),.27f,new Color(1,.36f,.05f,.57f));
            }
        }
        void OpenSeams()
        {
            crackTime=.44f;crackSide=hitSide;crackRow=0;
        }
        void Rupture(float dt)
        {
            if(crackTime<=0 || dt<=0 || page!=Page.Play)return;
            crackTime-=dt;
            if(!motion || particleAmount<=0){crackTime=0;return;}
            V normal=sideTurn[crackSide]*V.back;
            int rows=Mathf.Min(5,1+(int)((.44f-crackTime)/.088f));
            while(crackRow<rows){
                float y=(crackRow-2)*.2f;
                for(int i=-1;i<=1;i+=2){
                    V start=anchor+normal*(-front+.05f)+sideTurn[crackSide]*new V(.3f*i,y)*edge;
                    Spray(start,normal,Mathf.RoundToInt(31*particleAmount),.92f);
                    Vent(start,normal,1,ThrowScale);
                }
                crackRow++;
            }
        }
    }
}
