using System;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace Brassfall
{
    public partial class Session
    {
        // The pad is the stationary collision envelope. Its suspension and all
        // four target planes share a pose, independent of weapon camera recoil.
        V padCenter,shiftSpeed,twistSpeed,offset,tilt;
        Q cubeTurn;
        float peel,assembly,hitCompress;
        const float BurstSeconds=(float)RangeRun.BurstTicks/RangeRun.Hz;
        const float PeelDuration=.34f,AssemblyDuration=.46f;
        static readonly string[] coatings={
            "e26732","329dba","eed466","b6484e","63c6a0","8681c5",
            "d3d4bd","3a72b5","fb9c31","5bad78","d06894","79becd"
        };
        static readonly string[] finishNames={
            "Cinder","Lagoon","Brass","Oxide","Jade","Iris",
            "Bone","Cobalt","Saffron","Fern","Garnet","Glacier"
        };
        static int Finish(int growth,int skin)=>((growth-1)*5+skin)%coatings.Length;
        int coating=>Finish(G.Growth,G.Skin);
        Color ShellColor=>Art.Hex(coatings[coating]);
        Q Face(int side)=>cubeTurn*sideTurn[side];
        struct Ripple { public V at; public float time,force; public int side; }
        readonly Ripple[] waves=new Ripple[6];
        int waveIndex;
        void Settle()
        {
            cubeTurn=Q.identity;
            shiftSpeed=twistSpeed=offset=tilt=V.zero;
            hitCompress=peel=assembly=0;
            Array.Clear(waves,0,waves.Length);
        }
        void KickCube(Point hit,bool bull)
        {
            if(!motion)return;
            // Impact direction is inward. An eccentric hit applies torque
            // about the center of mass, with less leverage on large cubes.
            float x=(hit.X-G.Center.X)/153f,y=(hit.Y-G.Center.Y)/153f;
            float force=Impulse[G.Gun]*(bull?1.18f:1)*(G.LastPulse?1.24f:1);
            float phase=G.Hits*2.39996f;
            float mass=1/(1+.17f*edge);
            V bias=across*(.32f*Mathf.Cos(phase)-x*.31f)+V.up*(.31f+.24f*Mathf.Sin(phase)-.26f*y);
            V torque=V.Cross(Face(hitSide)*new V(x,y,0),inward);
            shiftSpeed=V.ClampMagnitude(shiftSpeed+(inward+bias)*(2.5f*force*(1+.053f*edge)),6+.21f*edge);
            twistSpeed=V.ClampMagnitude(twistSpeed+mass*force*(torque*142+across*27
                        +inward*(58*Mathf.Cos(phase))+V.up*(34*Mathf.Sin(phase))),290*mass);
            waves[waveIndex++%waves.Length]=new Ripple{
                at=new V(x,y,0)*2.28f,time=.325f,force=Mathf.Min(1.7f,force),side=hitSide
            };
            hitCompress=Mathf.Min(.095f,hitCompress+.044f*force);
        }
        static void Rebound(ref V value,ref V speed,float k,float drag,float dt)
        {
            speed-=(value*k+speed*drag)*dt;
            value+=speed*dt;
        }
        void Suspension(float dt)
        {
            if(!motion){if(hitCompress>0 || tilt!=V.zero || assembly+peel>0 || offset!=V.zero)Settle();return;}
            if(dt<=0)return;
            // Keep the same response envelope at 30, 60 and 120 fps.
            int n=Mathf.CeilToInt(dt*180);
            for(int i=0;i<n;i++){
                Rebound(ref offset,ref shiftSpeed,683,15,dt/n);
                Rebound(ref tilt,ref twistSpeed,536,13.2f,dt/n);
            }
            tilt=V.ClampMagnitude(tilt,6.8f/(1+.21f*edge));
            offset=V.ClampMagnitude(offset,Mathf.Min(.32f,.11f+.021f*edge));
            hitCompress=Mathf.MoveTowards(hitCompress,0,dt*.58f);
            peel=Mathf.Max(0,peel-dt);
            assembly=Mathf.Max(0,assembly-dt);
            for(int i=0;i<waves.Length;i++)if(waves[i].time>0)waves[i].time-=dt;
        }
        void MovePlate(int side,int index,V at,Q rotation,float size)
        {
            float wave=0;
            if(motion)for(int j=0;j<waves.Length;j++){
                ref Ripple r=ref waves[j];
                if(r.time<=0 || r.side!=side)continue;
                V d=origins[index]-r.at;
                float age=.325f-r.time-.041f*Mathf.Sqrt(d.x*d.x+d.y*d.y);
                if(age>=0 && age<.18f)wave+=Mathf.Sin(34.9066f*age)*(1-age/.18f)*r.force;
            }
            if(wave!=0){
                wave=Mathf.Clamp(wave,-.45f,1.28f);
                at.z+=.115f*wave;
                rotation*=Q.Euler(8*wave,((index&1)==0?6:-6)*wave,2*wave);
            }
            Transform tile=tiles[index+side*25];
            tile.localPosition=sideTurn[side]*at;
            tile.localRotation=sideTurn[side]*rotation;
            tile.localScale=V.one*size;
        }
        static float HeightFor(int growth)
        {
            float n=growth-1;
            return .86f+n*.123f+n*n*.0025f;
        }
        float LiveEdge()
        {
            float shell=1-.177f*G.Skin;
            if(motion && peel>0)shell+=.177f*Mathf.SmoothStep(0,1,peel/PeelDuration);
            if(motion && assembly>0){
                float t=1-assembly/AssemblyDuration;
                shell*=1-Mathf.Pow(1-t,3)*(.83f-2.7f*t);
            }
            return HeightFor(G.Growth)*shell;
        }
        void ScatterPlates(bool broken)
        {
            if(!motion || particleAmount<=0)return;
            int old=Finish(G.Growth,broken?G.Skin:Math.Max(0,G.Skin-1));
            var coat=Art.Paint(coatings[old]);
            for(int i=0;i<wreck.Length;i++){
                var f=wreck[i];
                var source=tiles[i+25*hitSide];
                f.item.SetPositionAndRotation(source.position,source.rotation);
                f.item.GetComponent<Renderer>().sharedMaterial=coat;
                f.item.gameObject.SetActive(true);
                f.age=broken?Pick(.6f,.91f):Pick(.34f,.59f);
                f.item.localScale=f.size=V.one*edge*(broken?.182f:.159f);
                float lateral=origins[i].x*Pick(1.4f,2.8f);
                float rise=origins[i].y*1.05f+Pick(1.2f,4.4f);
                f.vel=Face(hitSide)*new V(lateral,rise,Pick(-2.74f,-.39f))*(.57f+edge*.155f);
            }
        }
        void SkinBreak()
        {
            Array.Clear(cuts,0,cuts.Length);
            foreach(var spot in impacts)spot.gameObject.SetActive(false);
            Sample("Open",.69f);
            OpenSeams();ReleaseSteam();ScatterPlates(false);
            if(motion){
                peel=PeelDuration;
                twistSpeed+=inward*(G.Skin==1?115:-115)/(1+.16f*edge);
                shiftSpeed+=V.up*2.45f;
            }
            Pop(At(G.Center,hitSide),finishNames[coating].ToUpperInvariant(),ShellColor,24);
        }
        void Grow()
        {
            Settle();
            if(motion)assembly=AssemblyDuration;
            trailing=1;intro=0;stampUntil=0;
            Sample("Link",.63f);
            for(int i=3;i<RangeRun.Issue.Length;i++)
                if(G.Growth==RangeRun.Issue[i]){
                    unseenGun=i;
                    Announce(RangeRun.Guns[i].ToUpperInvariant()+"  /  NOW AVAILABLE",SignalGreen);
                }
            if(G.Growth%RangeRun.ShiftSize==1)Announce("FREE PERK   /   VISIT THE VENDOR",SignalGreen);
        }
    }
}
