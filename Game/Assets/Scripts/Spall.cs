using UnityEngine;
using V=UnityEngine.Vector3;

namespace Brassfall
{
    public partial class Session
    {
        enum GrainKind { Spark, Chip, Ember, Smoke, Pulse }
        struct Grain
        {
            public V pos,vel;
            public float time,life,width,spin;
            public int bounces;
            public GrainKind kind;
            public Color tint;
        }
        const int GrainCapacity=4800;
        static readonly int[] AutoParticles={640,1500,3200,GrainCapacity};
        static readonly int[] Limits={0,640,1500,3200,GrainCapacity};
        int grainLimit;
        void UpdateLimit()
        {
            bool portable=Application.isMobilePlatform || Application.platform==RuntimePlatform.WebGLPlayer;
            grainLimit=particleLimit==0?Mathf.Min(AutoParticles[quality],portable?1500:GrainCapacity):Limits[particleLimit];
            grainCount=Mathf.Min(grainLimit,grainCount);
            if(replaceGrain>=grainLimit)replaceGrain=0;
        }
        readonly Grain[] grains=new Grain[GrainCapacity];
        SpallBatch batch;
        int grainCount,replaceGrain;
        void ResetDebris()
        {
            crackTime=wireClock=seamClock=chimneyClock=debrisClock=0;
            cutTick=-10;pulseTick=-99;
            System.Array.Clear(cuts,0,cuts.Length);
            cutHead=grainCount=replaceGrain=0;
            // Loading a worn face must not dislodge all old plates a second time.
            seenLayer=3*G.Growth+G.Skin;looseMask=0;
            double prior=3*(1-G.Integrity)-G.Skin;
            for(int i=0;i<25;i++)if((i*13+5)%25/25f<prior*.9f)looseMask|=1<<i;
        }
        uint dustSeed=724159;
        // Local randomness keeps effects independent of the yard and replay simulation.
        float Pick(float min,float max)
        {
            dustSeed^=dustSeed<<13;dustSeed^=dustSeed>>17;dustSeed^=dustSeed<<5;
            return min+(max-min)*(dustSeed&0xffffff)/16777216f;
        }
        void Emit(GrainKind kind,V p,V speed,float width,float life,Color tint)
        {
            if(particleAmount<=0 || kind==GrainKind.Smoke && !smokeOn || kind==GrainKind.Chip && !metalOn)return;
            if(!motion){
                if(kind!=GrainKind.Spark || Pick(0,1)>.19f)return;
                life=Mathf.Min(life,.22f);speed*=.55f;
            }
            int i;
            if(grainCount<grainLimit)i=grainCount++;
            else{
                i=replaceGrain;
                if(++replaceGrain==grainLimit)replaceGrain=0;
            }
            grains[i]=new Grain{kind=kind,pos=p,vel=speed,width=width,life=life,tint=tint,spin=Pick(0,6.28f)};
        }
        static readonly Color HotSpark=new Color(1,.66f,.18f);
        float ThrowScale=>Mathf.Clamp(.31f+.29f*Mathf.Sqrt(edge)+edge*.04f,.53f,3.45f);
        void Spray(V at,V normal,int count,float force)
        {
            V x=V.Cross(normal,V.up).normalized;
            V y=V.Cross(x,normal);
            float scale=ThrowScale;
            float width=Mathf.Clamp((eye-at).magnitude*.0022f,.022f,.113f);
            float angle=Pick(0,6.28f);
            for(int j=0;j<count;j++){
                angle+=2.4f+Pick(-.3f,.3f);
                V side=x*Mathf.Cos(angle)+y*Mathf.Sin(angle);
                V dir=side+normal*Pick(.17f,.95f)+V.up*.18f;
                V velocity=dir*(Pick(2,9)*scale*force);
                if(j%4==0){
                    Emit(GrainKind.Ember,at+side*scale*.11f,velocity*Pick(.48f,1.23f),
                         width*Pick(1.7f,3.75f),Pick(.46f,1.17f),HotSpark);
                }
                Emit(GrainKind.Spark,at+side*(.04f*scale),velocity,width*Pick(.59f,1.56f),Pick(.22f,.69f),new Color(1,Pick(.34f,.87f),Pick(.08f,.27f)));
            }
        }
        int skidBudget;
        void Skid(V point,V speed)
        {
            if(skidBudget<=0 || !motion)return;
            skidBudget--;
            for(int i=0;i<3;i++){
                V skid=new V(speed.x*.43f+Pick(-2,2),Pick(.38f,1.55f),speed.z*.43f+Pick(-2,2));
                Emit(GrainKind.Spark,point,skid,Pick(.016f,.045f),Pick(.09f,.31f),HotSpark);
            }
        }
        void StepGrains(float dt,bool title)
        {
            if(title || particleAmount<=0){grainCount=0;return;}
            if(dt<=0)return;
            skidBudget=6;
            for(int i=grainCount-1;i>=0;i--){
                ref Grain g=ref grains[i];
                g.time+=dt;
                if(g.time>=g.life){
                    grains[i]=grains[--grainCount];
                    continue;
                }
                if(g.kind==GrainKind.Pulse)continue;
                if(g.kind==GrainKind.Smoke){
                    g.vel*=1/(1+dt*1.7f);
                    g.vel.y+=dt*1.46f;
                    g.vel.x+=dt*Mathf.Cos(g.spin+g.time*5);
                    g.pos+=g.vel*dt;
                    continue;
                }
                if(g.bounces>0 && g.vel.sqrMagnitude<.00001f)continue;
                g.vel*=1/(1+dt*1.22f);
                g.vel.y-=dt*(g.kind==GrainKind.Ember?5:13);
                g.pos+=g.vel*dt;
                float floor=.042f+g.width*.32f;
                if(g.pos.y<floor && g.vel.y<0){
                    g.pos.y=floor;
                    if(g.kind==GrainKind.Chip && g.bounces==0 && g.vel.y< -3 && grainCount+3<grainLimit)
                        Skid(g.pos,g.vel);
                    g.vel=new V(g.vel.x*.71f,-g.vel.y*(g.kind==GrainKind.Chip?.33f:.49f),g.vel.z*.71f);
                    if(++g.bounces>=3 || g.vel.y<.57f){
                        g.vel=V.zero;
                        g.life=Mathf.Min(g.life,g.time+.15f);
                    }
                }
            }
        }
        void Fragments(V at,V normal,int count,bool large)
        {
            float scale=ThrowScale;
            V right=V.Cross(normal,V.up).normalized;
            for(int j=0;j<count;j++){
                V dir=right*Pick(-1,1)+normal*Pick(.15f,.87f)+V.up*Pick(-.51f,1.17f);
                float size=scale*Pick(.017f,.07f)*(large?2.15f:1);
                V start=at;
                if(large)start+=(right*Pick(-.42f,.42f)+V.up*Pick(-.42f,.42f))*edge;
                Color metal=j%4==0?new Color(.65f,.44f,.22f):new Color(.31f,.285f,.24f);
                Emit(GrainKind.Chip,start,dir*(scale*Pick(2,large?9:5)),size,Pick(.51f,1.34f),metal);
            }
        }
        void Vent(V at,V normal,int count,float size)
        {
            V side=V.Cross(normal,V.up).normalized;
            for(int i=0;i<count;i++){
                V rise=V.up*Pick(.48f,1.9f)+side*Pick(-1.55f,1.55f)+normal*Pick(.35f,1.4f);
                Color smoke=i%2==0?new Color(.23f,.19f,.15f,.38f):new Color(.66f,.56f,.47f,.27f);
                Emit(GrainKind.Smoke,at+normal*.12f,rise*size,Pick(.62f,1.14f)*size,Pick(.56f,1.5f),smoke);
            }
        }
        int pulseTick=-99;
        void CriticalWave(V at)
        {
            if(particleAmount<=0 || !flashes || !motion || G.Ticks-pulseTick<6)return;
            pulseTick=G.Ticks;
            Emit(GrainKind.Pulse,at-inward*.026f,-inward,Mathf.Min(edge,ThrowScale*1.26f),.27f,HitInk);
        }
        void DrawGrain(ref Grain g,V view)
        {
            float depth=V.Dot(camForward,view);
            if(depth<.07f)return;
            float margin=g.kind==GrainKind.Smoke || g.kind==GrainKind.Pulse?2*g.width:1.2f+g.width;
            if(Mathf.Abs(V.Dot(view,camRight))>halfWidth*depth+margin ||
                Mathf.Abs(V.Dot(view,camUp))>halfHeight*depth+margin)return;
            float age=g.time/g.life;
            float d2=view.sqrMagnitude;
            if(d2<.19f || g.kind==GrainKind.Smoke && !smokeOn || g.kind==GrainKind.Chip && !metalOn)return;
            var tint=g.tint;
            if(!flashes && (g.kind==GrainKind.Spark || g.kind==GrainKind.Ember))tint.a*=.44f;
            tint.a*=Mathf.Clamp01((1-age)*3)*Mathf.Clamp01((d2-.19f)*.43f);

            // Fade the centers of large fragments crossing the sight. Leave their outer arcs intact.
            if(g.kind!=GrainKind.Pulse && G.State==Phase.Active){
                float aimDistance=(view-sightDirection*V.Dot(view,sightDirection)).sqrMagnitude;
                float radius=depth*halfHeight*.12f;
                float clear=Mathf.Clamp01(aimDistance/(radius*radius));
                tint.a*=.13f+.87f*clear;
            }
            if(g.kind==GrainKind.Pulse){
                float radius=g.width*(.11f+Mathf.Sqrt(age));
                tint.a*=(1-age);
                batch.Quad(g.pos,V.Cross(g.vel,V.up)*radius,V.up*radius,tint,4);
                return;
            }
            if(g.kind==GrainKind.Smoke){
                float a=g.spin+age*(g.spin-3)*.42f;
                float size=Mathf.Min(g.width*(.42f+age),Mathf.Sqrt(d2)*.21f);
                V x=camRight*Mathf.Cos(a)+camUp*Mathf.Sin(a);
                V y=camUp*Mathf.Cos(a)-camRight*Mathf.Sin(a);
                tint.a*=Mathf.Clamp01(age*8)*(1-age);
                batch.Quad(g.pos,x*size,y*size,tint,3);
                return;
            }
            if(g.kind==GrainKind.Ember){
                tint.g*=1-age*.86f;tint.b*=1-age;
                tint.a*=.87f+.13f*Mathf.Cos(g.spin*5+g.time*21);
                float radius=g.width*(1-age*.64f);
                batch.Quad(g.pos,camRight*radius,camUp*radius,tint,2);
                return;
            }
            if(g.kind==GrainKind.Chip){
                float angle=g.spin+g.time*(6+g.spin*3);
                V side=camRight*Mathf.Cos(angle)+camUp*Mathf.Sin(angle);
                V down=V.Cross(side,view.normalized);
                float facet=Mathf.Sin(angle*1.53f);
                float scale=g.width*Mathf.Clamp01((1-age)*6);
                float light=.48f+.6f*Mathf.Max(0,facet);
                tint.r*=light;tint.g*=light;tint.b*=light;
                batch.Quad(g.pos,side*scale,down*(scale*(.21f+.56f*Mathf.Abs(facet))),tint,1);
                return;
            }
            tint.g*=1-.7f*age;tint.b*=1-age;
            V half=g.vel*(.003f+.002f*g.spin)*(1-.5f*age);
            V axis=V.Cross(half,view).normalized*(g.width*3.65f);
            batch.Quad(g.pos-half,half,axis,tint,0);
        }
        V camRight,camUp,camForward,sightDirection;
        float halfWidth,halfHeight;
        void DrawGrains()
        {
            camRight=lens.transform.right;camUp=lens.transform.up;camForward=lens.transform.forward;
            sightDirection=Direct?lens.ScreenPointToRay(pointer).direction:camForward;
            halfHeight=Mathf.Tan(lens.fieldOfView*Mathf.Deg2Rad*.5f);
            halfWidth=halfHeight*lens.aspect;
            for(int i=0;i<grainCount;i++){
                ref Grain g=ref grains[i];
                DrawGrain(ref g,g.pos-eye);
            }
            batch.Submit();
        }
    }
}
