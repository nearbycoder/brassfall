using UnityEngine;
using V=UnityEngine.Vector3;

namespace Brassfall
{
    public partial class Session
    {
        enum GrainKind { Spark }
        struct Grain
        {
            public V pos,vel;
            public float time,life,width,spin;
            public GrainKind kind;
            public Color tint;
        }
        const int GrainCapacity=3200;
        readonly Grain[] grains=new Grain[GrainCapacity];
        SpallBatch batch;
        int grainCount,replaceGrain;
        uint dustSeed=724159;
        // Local randomness keeps effects independent of the yard and replay simulation.
        float Pick(float min,float max)
        {
            dustSeed^=dustSeed<<13;dustSeed^=dustSeed>>17;dustSeed^=dustSeed<<5;
            return min+(max-min)*(dustSeed&0xffffff)/16777216f;
        }
        void Emit(GrainKind kind,V p,V speed,float width,float life,Color tint)
        {
            int i=grainCount<GrainCapacity?grainCount++:replaceGrain++%GrainCapacity;
            grains[i]=new Grain{kind=kind,pos=p,vel=speed,width=width,life=life,tint=tint,spin=Pick(0,6.28f)};
        }
        static readonly Color HotSpark=new Color(1,.66f,.18f);
        float ThrowScale=>Mathf.Clamp(.8f+edge*.078f,1,3.45f);
        void Spray(V at,V normal,int count,float force)
        {
            V x=V.Cross(normal,V.up).normalized;
            V y=V.Cross(x,normal);
            float scale=ThrowScale;
            float width=Mathf.Clamp((eye-at).magnitude*.0013f,.014f,.074f);
            float angle=Pick(0,6.28f);
            for(int j=0;j<count;j++){
                angle+=2.4f+Pick(-.3f,.3f);
                V side=x*Mathf.Cos(angle)+y*Mathf.Sin(angle);
                V dir=side+normal*Pick(.17f,.95f)+V.up*.18f;
                V velocity=dir*(Pick(2,9)*scale*force);
                Emit(GrainKind.Spark,at+side*(.04f*scale),velocity,width*Pick(.59f,1.56f),Pick(.22f,.69f),new Color(1,Pick(.34f,.87f),Pick(.08f,.27f)));
            }
        }
        void StepGrains(float dt,bool title)
        {
            if(title || particleAmount<=0){grainCount=0;return;}
            if(dt<=0)return;
            for(int i=grainCount-1;i>=0;i--){
                ref Grain g=ref grains[i];
                g.time+=dt;
                if(g.time>=g.life){
                    grains[i]=grains[--grainCount];
                    continue;
                }
                g.vel*=1/(1+dt*1.22f);
                g.vel.y-=dt*13;
                g.pos+=g.vel*dt;
            }
        }
        void DrawGrain(ref Grain g,V view)
        {
            float age=g.time/g.life;
            var tint=g.tint;
            tint.a*=Mathf.Clamp01((1-age)*3);
            tint.g*=1-.7f*age;
            tint.b*=1-age;
            V half=g.vel*(.003f+.002f*g.spin)*(1-.5f*age);
            V axis=V.Cross(half,view).normalized*(g.width*3.65f);
            batch.Quad(g.pos-half,half,axis,tint,0);
        }
        void DrawGrains()
        {
            for(int i=0;i<grainCount;i++){
                ref Grain g=ref grains[i];
                DrawGrain(ref g,g.pos-eye);
            }
            batch.Submit();
        }
    }
}
