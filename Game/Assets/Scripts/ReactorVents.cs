using UnityEngine;
using V=UnityEngine.Vector3;

namespace Brassfall
{
    public partial class Session
    {
        float seamClock,wireClock;
        void Fuse(V a,V b,V normal,float dt)
        {
            if(!motion || particleAmount<=0 || dt<=0)return;
            float sweep=1f-(float)G.Window/G.LinkWindow;
            V source=V.Lerp(a,b,Mathf.Repeat(3*sweep,1));
            V cross=V.Cross(normal,(b-a).normalized);
            wireClock+=dt*particleAmount*(G.Bridges==2?224:104);
            while(wireClock>=1){
                wireClock--;
                V speed=(normal*Pick(.41f,1.42f)+cross*Pick(-3,3))*ThrowScale;
                Emit(GrainKind.Spark,source,speed,.052f*ThrowScale,Pick(.09f,.29f),G.Bridges==2?Coral:HotSpark);
            }
        }
        // Keep a few glowing cuts attached to the moving face after the mark jumps away.
        struct Cut { public V local;public int face;public float life,carry; }
        readonly Cut[] cuts=new Cut[8];
        int cutHead,cutTick=-10;
        // Narrow jets complement the broad spray. Each one originates on the actual hit face.
        void Jet(V source,V direction,int n,float force,Color tint)
        {
            float scale=ThrowScale;
            V fan=V.Cross(direction,-inward);
            V center=direction-inward*.38f;
            float w=Mathf.Clamp((eye-source).magnitude*.0022f,.021f,.095f);
            int count=Mathf.RoundToInt(particleAmount*n);
            for(int i=0;i<count;i++){
                V launch=(center+fan*Pick(-.22f,.22f)-inward*Pick(-.29f,.35f))*Pick(.33f,1)*force*scale;
                Emit(GrainKind.Spark,source,launch,w*Pick(.91f,1.97f),Pick(.12f,.38f),tint);
            }
        }
        void Signature(V point)
        {
            if(!motion || particleAmount<=0)return;
            V right=across;
            switch(G.Gun){
                case 0:
                    if(!G.Perfect || !critical)return;
                    // Four points answer a well-timed tap.
                    for(int i=0;i<4;i++){
                        float a=.48f+i*Mathf.PI*.5f;
                        Jet(point,right*Mathf.Cos(a)+V.up*Mathf.Sin(a),16,12,HitInk);
                    }
                    break;
                case 1:
                    Jet(point,(G.VolleyLeft>0?-right:right)+V.up*.62f,17,9,HotSpark);
                    break;
                case 5:
                    // The cutting stream traces a helix as the flywheel gathers speed.
                    float turn=G.Shots*.41f;
                    V blade=right*Mathf.Cos(turn)+V.up*Mathf.Sin(turn);
                    Jet(point+blade*(ThrowScale*.14f),blade,G.FullSpin?15:7,5+G.Spin*.15f,new Color(1,.28f,.06f));
                    if(G.FullSpin)Jet(point,-blade,7,8,HotSpark);
                    break;
                case 4:
                    // The corona scales continuously from an early release to a full charge.
                    float strength=G.LastCharge/120f;
                    int spokes=G.LastCharge==120?10:5;
                    for(int i=0;i<spokes;i++){
                        float phi=i*Mathf.PI*2/spokes+.1f;
                        V outflow=right*Mathf.Cos(phi)+V.up*Mathf.Sin(phi);
                        Jet(point+outflow*(strength*.18f*ThrowScale),outflow,10,6+strength*10,new Color(.36f,.86f,1));
                    }
                    break;
                case 3:
                    if(G.Fragments==5){
                        Jet(point,V.up,25,11,HotSpark);
                        Fragments(point,-inward,Mathf.RoundToInt(particleAmount*14),false);
                    }
                    break;
                case 2:
                    float angle=G.VolleyLeft*2.0944f+1.57f;
                    Jet(point,right*Mathf.Cos(angle)+V.up*Mathf.Sin(angle),G.VolleyLeft==0?28:11,11,HitInk);
                    break;
            }
        }
        void BurnCut(V point)
        {
            if(G.Ticks-cutTick<5 || !motion || particleAmount<=0)return;
            cutTick=G.Ticks;
            cuts[cutHead++%cuts.Length]=new Cut{local=core.InverseTransformPoint(point),face=hitSide,life=1.33f};
        }
        void Shed(float dt)
        {
            for(int i=0;i<cuts.Length;i++){
                ref Cut cut=ref cuts[i];
                if(cut.life<=0)continue;
                cut.life-=dt;
                cut.carry+=dt*cut.life*particleAmount*18;
                V normal=Face(cut.face)*V.back;
                V p=core.TransformPoint(cut.local)+normal*.04f;
                while(cut.carry>=1){
                    cut.carry--;
                    float t=Pick(.04f,.23f)*ThrowScale;
                    V flow=normal*Pick(.36f,.94f)+V.down*Pick(.24f,1.67f);
                    Emit(GrainKind.Ember,p+Face(cut.face)*V.right*Pick(-t,t),flow,Pick(.032f,.074f)*ThrowScale,Pick(.4f,1.23f),HotSpark);
                }
            }
        }
        int looseMask,seenLayer=-1;
        void Loosen(int index)
        {
            int bit=1<<index;
            if((looseMask&bit)!=0)return;
            looseMask|=bit;
            if(!motion || particleAmount<=0 || G.State!=Phase.Active || page!=Page.Play)return;
            int face=nearSide;
            V normal=Face(face)*V.back;
            V corner=origins[index]+new V(index%2==0?.43f:-.43f,index%3==0?.43f:-.43f,-.27f);
            V source=anchor+Face(face)*corner*(edge/4.56f);
            Spray(source,normal,Mathf.RoundToInt(27*particleAmount),.74f);
            Fragments(source,normal,Mathf.RoundToInt(6*particleAmount),false);
            Vent(source,normal,1,ThrowScale*.86f);
        }
        // Seams follow the five-by-five armor grid. Particles leave it in world space.
        void Breathe(float dt,float damage)
        {
            if(!motion || particleAmount<=0 || dt<=0 || G.State!=Phase.Active || page!=Page.Play)return;
            Shed(dt);
            seamClock+=dt*damage*damage*particleAmount*75;
            while(seamClock>=1){
                seamClock--;
                int face=nearSide;
                V normal=Face(face)*V.back;
                float seam=(Mathf.Floor(Pick(0,4))-1.5f)*.2f;
                V point=new V(seam,Pick(-.48f,.48f));
                if(Pick(0,1)>.5f)point=new V(point.y,point.x);
                V source=anchor+normal*(-front+.025f)+Face(face)*point*edge;
                float scale=ThrowScale;
                V speed=(V.up*Pick(.71f,2.4f)+normal*Pick(.33f,1.87f)+Face(face)*V.right*Pick(-.69f,.69f))*scale;
                Emit(GrainKind.Ember,source,speed,Pick(.025f,.074f)*scale,Pick(.61f,1.42f),HotSpark);
                if(Pick(0,1)<.12f)Vent(source,normal,1,scale*.68f);
            }
        }
    }
}
