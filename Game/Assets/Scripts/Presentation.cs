using System;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using R=UnityEngine.Random;

namespace Brassfall
{
    public partial class Session : MonoBehaviour
    {
        // Height and distance in world meters. Only the reactor grows with rank.
        float edge,unit,front,propDepth;
        V eye,anchor;
        Q neutral;
        static readonly Q[] sideTurn={Q.identity,Q.Euler(0,90,0),Q.Euler(0,180,0),Q.Euler(0,270,0)};
        readonly Transform[] marks=new Transform[4],twins=new Transform[4];
        int nearSide,hitSide;
        Transform mark=>marks[nearSide];
        V inward=>Face(hitSide)*V.forward;
        V across=>Face(hitSide)*V.right;
        Transform haze,glare,flare,smoulder;
        readonly Transform[] impacts=new Transform[56];
        int scorch;
        V flashUV;
        bool bareWeapon;
        Camera lens,hands;
        Scenery world;
        static readonly float[] Impulse={1.3f,.66f,.94f,1.65f,1.85f,.54f};
        Transform rotor,chargeLight;
        float roll;
        readonly Transform[] paths=new Transform[10];
        readonly float[] pathAge=new float[10];
        int pathCursor;
        readonly Transform[] line=new Transform[13];
        readonly Particle[] wreck=new Particle[25];
        Transform fins,deck,core,arm,weapon,cache,flash,droneRay;
        readonly Transform[] tiles=new Transform[100];
        V[] origins=new V[25];
        Material plates;
        readonly Transform[] impellers=new Transform[2];
        int currentGun=-1,zone=-1;
        float kick,glint,shake,bob,aim;
        float impactTimer, intro, supportTime;
        bool critical;
        string[] palette={"f6f4e7","e5c090","dfe8ee","cae0e5","d29f82","bdd2bd"};
        class Particle
        {
            public Transform item; public V vel; public float age,life; public V size;
        }
        float trailing=1;
        void CreateView()
        {
            QualitySettings.vSyncCount=0; QualitySettings.antiAliasing=Application.isMobilePlatform?2:4;
            Application.targetFrameRate=Application.isMobilePlatform?60:120;
            lens=Art.Group("Range camera").gameObject.AddComponent<Camera>();
            lens.nearClipPlane=.05f;lens.farClipPlane=245;lens.cullingMask=~(1<<8);
            lens.gameObject.AddComponent<AudioListener>();
            hands=Art.Group("First person",lens.transform).gameObject.AddComponent<Camera>();
            hands.depth=2;hands.nearClipPlane=.025f;hands.farClipPlane=4;
            hands.fieldOfView=54;hands.clearFlags=CameraClearFlags.Depth;hands.cullingMask=1<<8;
            world=new Scenery();
            arm=Art.Group("Equipment",hands.transform);
            deck=Art.Group("Yard origin");
            core=Art.Group("Reactor",deck);
            Art.Block(core,V.zero,new V(4.37f,4.37f,4.35f),"ac3111",true);
            plates=new Material(Art.Paint("ffffff",false,2));
            var props=new MaterialPropertyBlock();
            for(int i=0;i<25;i++)
            {
                var p=new V((i%5-2)*.911f,(i/5-2)*.911f,-2.19f);
                var t=Art.Show(Art.Load("tile"),core,plates);
                origins[i]=t.localPosition=p;t.localScale=V.one*.911f;
                tiles[i]=t;
                var chunk=Art.Show(Art.Load("tile"),null,Art.Paint("cebda1"));
                chunk.gameObject.SetActive(false);
                wreck[i]=new Particle{item=chunk};
                props.SetVector("_Panel",new Vector4(i%5-2,i/5-2,((i*31)%11)*.1f,0));
                t.GetComponent<Renderer>().SetPropertyBlock(props);
                for(int s=1;s<4;s++)
                {
                    var side=Art.Show(Art.Load("tile"),core,plates);
                    tiles[i+25*s]=side;side.localRotation=sideTurn[s];side.localPosition=side.localRotation*p;
                    side.localScale=t.localScale;
                    side.GetComponent<Renderer>().SetPropertyBlock(props);
                }
            }
            for(int j=0;j<4;j++)
            for(int i=0;i<4;i++)
            {
                var t=Art.Model("brace",core);
                t.localRotation=sideTurn[j]*Q.Euler(0,0,i*90);
                t.localPosition=t.localRotation*new V(-2.262f,-2.262f,-2.35f);
            }
            for(int i=-1;i<=1;i+=2)
            {
                Art.Block(core,new V(0,2.23f*i,0),new V(4.55f,.11f,4.6f),"20211f");
                Art.Block(core,new V(0,2.302f*i,0),new V(4.28f,.044f,4.25f),"ac3814",true);
            }
            fins=Art.Group("Citadel",core);
            for(int i=0;i<4;i++)
            {
                // Crown the Citadel above all four lanes. Keep every vertical face exposed.
                var wing=Art.Group("Shield",fins);wing.localRotation=sideTurn[i];
                var crown=Art.Model("crown",wing);
                crown.localPosition=new V(0,2.56f,-1.34f);
                crown.GetComponent<Renderer>().sharedMaterial=Art.Paint("ffffff",false,5);
                marks[i]=Art.Model("mark",deck,0,true);
                twins[i]=Art.Model("mark",deck,0,true);
            }
            cache=Art.Model("cache",deck);
            for(int i=0;i<2;i++){
                var fan=impellers[i]=Art.Model("fan",cache);
                fan.localPosition=new V(i==0?-.929f:.929f,.271f,0);
            }
            for(int i=0;i<impacts.Length;i++)
            {
                var spot=Art.Sprite(core,Art.Haze("050504",.97f,true));spot.gameObject.SetActive(false);impacts[i]=spot;
            }
            haze=Art.Sprite(null,Art.Haze("918471",.66f));
            glare=Art.Sprite(null,Art.Haze("fe4719",.95f,true));
            smoulder=Art.Sprite(null,Art.Haze("ff5510",.82f,true));
            flare=Art.Sprite(arm,Art.Haze("ff983f",.86f,true),8);
            flash=Art.Group("Flash",arm);
            for(int i=0;i<6;i++)
            {
                Transform beam=Art.Block(flash,V.zero,new V(.035f,.036f,.37f),"ffce39",true,8);
                beam.localRotation=Q.Euler(0,i*29,i*27);
            }
            Art.Block(flash,V.zero,V.one*.129f,"fff9b1",true,8);
            for(int i=0;i<paths.Length;i++){
                paths[i]=Art.Block(null,V.zero,V.one,"ffcd36",true);
                paths[i].gameObject.SetActive(false);
            }
            droneRay=Art.Block(null,V.zero,V.one,"ffa441",true);
            for(int i=0;i<line.Length;i++)
                line[i]=Art.Block(null,V.zero,V.one,"ffac43",true);
            UpdateLimit();batch=new SpallBatch(GrainCapacity);
            BuildSalvage();BuildVendor();BuildCradle();
            SoundSetup();
        }
        void SetGun(int n,bool bare=false)
        {
            bareWeapon=bare;
            if(weapon) Destroy(weapon.gameObject);
            currentGun=n;
            weapon=Art.Model("gun"+n,arm,8);
            if(n==5)
            {
                rotor=Art.Group("Flywheel",weapon);
                rotor.localPosition=new V(0,.009f,.60f);
                for(int j=0;j<12;j++){
                    Q ring=Q.Euler(0,0,j*30);
                    Art.Block(rotor,ring*V.up*.103f,new V(.036f,.015f,.096f),j%3==0?"ff6b29":"4a4843",j%3==0,8).localRotation=ring;
                }
            }
            if(n==4)chargeLight=Art.Sprite(weapon,Art.Haze("77cfef",.89f,true),8);
            if(!bare)
            {
                var cloth=Art.Paint("ffffff",false,4);
                Art.Model("grip",weapon,8).GetComponent<Renderer>().sharedMaterial=cloth;
                if(n>0)
                {
                    var left=Art.Model("support",weapon,8);
                    left.GetComponent<Renderer>().sharedMaterial=cloth;
                    left.localPosition=new V(-.013f,-.014f,n==1?.303f:.387f);
                }
            }
            flare.GetComponent<Renderer>().sharedMaterial=Art.Haze(Glows[n],.88f,true);
            flash.localPosition=new V(0,.008f,new[]{.42f,.66f,.83f,.9f,1.06f,.88f}[n]);
        }
        // All four vertical faces share one logical damage map. The yard never turns in play.
        V At(Point p,int side)=>anchor+Face(side)*new V((p.X-G.Center.X)*unit,(p.Y-G.Center.Y)*unit,front);
        bool Facing(int side)=>V.Dot(eye-anchor,Face(side)*V.forward)<front;
        float PropScale=>Mathf.Min(.00139f,Screen.width/(float)Screen.height*.00089f)*.59f;
        V Prop(Point p)=>eye+neutral*new V(p.X*PropScale*propDepth*1.48f,p.Y*PropScale*propDepth*1.45f,propDepth);
        static bool Intersects(Ray r,Transform t,float radius)
        {
            Plane plane=new Plane(t.forward,t.position);
            return plane.Raycast(r,out float d) && (r.GetPoint(d)-t.position).sqrMagnitude<=radius*radius;
        }
        // Keep the real ray contact separate from the input token. A shot
        // just outside a capped mark must still dent that exact panel.
        Point? panelOffset;
        Point Sight(V pixel)
        {
            panelOffset=null;
            Ray r=lens.ScreenPointToRay(pixel);
            hitSide=nearSide;
            if(G.State!=Phase.Active)return new Point(999,999);
            float obstacle=MachineDepth(r);
            if(G.HasCache && obstacle>V.Distance(r.origin,cache.position) && Intersects(r,cache,cache.localScale.x*.97f))return G.Cache;
            // Only accept a front-facing panel. Never score a ray through the backside.
            V local=V.zero;
            float nearest=float.PositiveInfinity;
            for(int i=0;i<4;i++)
            {
                if(!Facing(i))continue;
                float radius=marks[i].localScale.x*1.08f;
                if(obstacle>V.Distance(r.origin,marks[i].position) && Intersects(r,marks[i],radius)){hitSide=i;return G.Mark;}
                if(G.Twin && obstacle>V.Distance(r.origin,twins[i].position) && Intersects(r,twins[i],radius)){hitSide=i;return G.Other;}
                Q inverse=Q.Inverse(Face(i));
                V direction=inverse*r.direction;
                if(direction.z<=0)continue;
                V start=inverse*(r.origin-anchor);
                float depth=(front-start.z)/direction.z;
                if(depth<0 || depth>=nearest || depth>obstacle)continue;
                V uv=(start+depth*direction)/unit;
                if(Mathf.Max(Mathf.Abs(uv.x),Mathf.Abs(uv.y))>153)continue;
                local=uv;nearest=depth;hitSide=i;
            }
            if(float.IsInfinity(nearest))return new Point(999,999);
            int x=Mathf.RoundToInt(local.x)+G.Center.X,y=Mathf.RoundToInt(local.y)+G.Center.Y;
            panelOffset=new Point(x-G.Center.X,y-G.Center.Y);
            // Avoid counting the old simulation radius after the visible marker has been capped.
            if(G.Mark.Near(x,y,G.AimRadius+9) || (G.Twin && G.Other.Near(x,y,G.AimRadius+9))
              || (G.HasCache && G.Cache.Near(x,y,78)))return G.Center;
            return new Point(x,y);
        }
        void Frame(bool title,float t)
        {
            edge=title?10.7f:LiveEdge();
            float scale=edge/4.56f;
            unit=edge/306f;
            deck.rotation=title && motion?Q.Euler(0,Mathf.Sin(t*.23f)*4,0):Q.identity;
            front=-2.43f*scale;
            float bobbing=motion?.033f*Mathf.Sin(G.Ticks*.073f):0;
            float height=Mathf.Max(1.36f,.514f*edge+.23f);
            padCenter=new V(0,height,RangeRun.PadZ-front);
            anchor=title?new V(0,.512f*edge,0):padCenter+offset+V.up*bobbing;
            cubeTurn=title?Q.Euler(0,16,0):Q.Euler(tilt);
            core.localScale=V.one*scale;
            core.localPosition=anchor;
            core.localRotation=cubeTurn;
            var cam=lens.transform;
            if(title)
            {
                eye=deck.TransformPoint(new V(0,EyeHeight,front-15));
                cam.SetPositionAndRotation(eye,deck.rotation*Q.Euler(-13,-13,0));
                lens.fieldOfView=57;
            }
            else
            {
                if(!spawned)Spawn();
                Constrain();
                float step=motion?Mathf.Sin(bob)*.045f*pace-.096f*Mathf.Sin(landing*Mathf.PI):0;
                eye=feet+V.up*(EyeHeight+step);
                V delta=Q.Inverse(cubeTurn)*(eye-anchor);
                nearSide=Mathf.Abs(delta.x)>Mathf.Abs(delta.z)?(delta.x>0?3:1):(delta.z>0?2:0);
                V focus=At(G.Mark,nearSide);
                if(findCore){LookAt(focus);findCore=false;}
                // The drone stays near the target as the player looks around.
                // Aim the formation through the center of the silhouette, smoothly around corners.
                float extent=Mathf.Max(Mathf.Abs(delta.x),Mathf.Abs(delta.z));
                float gap=Mathf.Max(.23f,extent+front);
                propDepth=Mathf.Min(gap*.54f,5.1f);
                float k=gap/Mathf.Max(.001f,extent);
                neutral=cubeTurn*Q.LookRotation(new V(-delta.x*k,-delta.y,-delta.z*k));
                float jitter=motion?shake*.22f*cameraShake:0;
                cam.SetPositionAndRotation(eye,Q.Euler(pitch-jitter,yaw,Mathf.Sin(33*t)*jitter));
                lens.fieldOfView=Mathf.Lerp(fov+runBlend*4,43,aim);
            }
            world.Animate(cam,t);
            DrawVendor(title,t);DrawCradle(title);
            Shader.SetGlobalMatrix("_ShadowFrame",core.worldToLocalMatrix);
            Shader.SetGlobalFloat("_Radius",title || G.State==Phase.Active?2.28f:0);
            Shader.SetGlobalFloat("_Flash",flashes?kick:0);
            Shader.SetGlobalVector("_FlashPos",flashUV);
            float spill=!title && motion && flashes && particleAmount>0?Mathf.Clamp01(intro/BurstSeconds):0;
            Shader.SetGlobalVector("_Afterglow",new Vector4(anchor.x,anchor.z,edge*.51f,spill));
            Shader.SetGlobalVector("_Target",title?new V(-1,-1):new V(.5f+(G.Mark.X-G.Center.X)/306f,.5f+(G.Mark.Y-G.Center.Y)/306f));
            plates.SetFloat("_Serial",G.Growth);
            plates.SetColor("_SkinColor",ShellColor);
        }
        void DrawView(float dt)
        {
            float t=Time.unscaledTime;
            bool title=page==Page.Title || page==Page.Starter || ((page==Page.Settings || page==Page.Guide || page==Page.Reset || page==Page.Map) && back==Page.Title);
            int z=title && !hasSave?0:G.Zone;
            if(zone!=z){zone=z;world.Set(zone);}
            int gun=title && !hasSave?2:G.Gun;
            if(currentGun!=gun || bareWeapon!=title)SetGun(gun,title);
            if(!title && page!=Page.Play)dt=0;
            kick=Mathf.MoveTowards(kick,0,dt*9);shake=Mathf.MoveTowards(shake,0,dt*6);
            glint=Mathf.MoveTowards(glint,0,dt*7);
            impactTimer=Mathf.Max(0,impactTimer-dt);
            intro=Mathf.Max(0,intro-dt);
            if(!title)Suspension(dt);
            Frame(title,t);
            DrawSalvage(title);
            if(title)
            {
                // The title is a live portrait of the saved yard and issued item.
                float breathe=motion?Mathf.Sin(t*1.46f)*.009f:0;
                arm.localPosition=gun==0?new V(.335f,-.032f+breathe,.545f):
                    new V(.374f,-.114f+breathe,gun==4?.84f:.77f);
                arm.localRotation=Q.Euler(-19,-52,-6);
            }
            else
            {
                float r=G.Reload>0?Mathf.Sin(Mathf.PI*G.Reload/G.ReloadTime):0;
                float k=kick*(motion?1:.17f)*Impulse[gun];
                if(gun==5 && rotor){
                    roll=Mathf.Repeat(roll+G.Spin*dt*16,360);
                    rotor.localRotation=Q.Euler(0,0,roll);
                }
                if(gun==4 && chargeLight){
                    chargeLight.localPosition=flash.localPosition;
                    chargeLight.rotation=lens.transform.rotation;
                    chargeLight.localScale=V.one*G.Charge*.004f;
                }
                float a=gun==0?.604f:.73f;
                float lower=gun==0?.027f:.113f;
                arm.localPosition=V.Lerp(new V(.304f+.01f*pace*Mathf.Sin(bob*.5f),-.233f-lower+.006f*pace*Mathf.Cos(bob),a),new V(.205f,-.215f-lower,.59f),aim)
                    +new V(-.052f*r,-.16f*r+.019f*k,-.058f*k);
                if(motion)
                    arm.localPosition+=new V(.016f*pace*Mathf.Sin(.5f*bob),-.052f*runBlend-.003f*lift,-.025f*runBlend)*(1-aim);
                arm.localRotation=Q.Euler(-6-2*k+19*r,-12+5*aim-14*r,-4-32*r-8*runBlend+k*(gun==1 && G.VolleyLeft>0?-5f:2.1f));
                // Ease the foreground model away before it covers a low touch target.
                if(Direct)
                {
                    V focus=lens.WorldToViewportPoint(At(G.Mark,nearSide));
                    float clear=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,.55f,focus.x))
                              * Mathf.SmoothStep(0,1,Mathf.InverseLerp(.58f,.32f,focus.y));
                    arm.localPosition+=new V(.29f,-.42f,0)*clear;
                }
            }
            flash.gameObject.SetActive(flashes && kick>.69f && !title);
            flash.localScale=V.one*(.19f+kick*.14f);
            flare.localPosition=flash.localPosition;
            flare.localScale=V.one*(kick*.46f);
            flare.rotation=lens.transform.rotation;
            flare.gameObject.SetActive(flashes && !title && kick>.1f);
            haze.gameObject.SetActive(!title && glint>.04f && particleAmount>0 && smokeOn && motion);
            haze.rotation=lens.transform.rotation;haze.localScale=V.one*Mathf.Min(4,edge*.28f)*(1-glint);
            glare.gameObject.SetActive(flashes && !title && glint>.1f);
            glare.rotation=haze.rotation;glare.localScale=V.one*glint*Mathf.Min(4,edge*.32f);
            smoulder.position=deck.TransformPoint(new V(anchor.x,.22f,anchor.z)+(title?Q.identity:Face(nearSide))*V.forward*(front-.09f));
            smoulder.rotation=haze.rotation;smoulder.localScale=new V(edge*1.26f,.86f,1);
            smoulder.gameObject.SetActive(title || Live);
            flash.localRotation=Q.Euler(0,0,t*990);
            for(int i=0;i<paths.Length;i++)
            {
                if(pathAge[i]<=0)continue;
                pathAge[i]-=dt;
                if(pathAge[i]<=0 || title)paths[i].gameObject.SetActive(false);
            }
            supportTime=Mathf.Max(0,supportTime-dt);
            droneRay.gameObject.SetActive(supportTime>0 && !title);
            bool gone=G.State==Phase.Shatter || G.State==Phase.Complete;
            core.gameObject.SetActive(title||!gone);
            fins.gameObject.SetActive(G.Boss && (!title || hasSave));
            fins.localScale=V.one*(motion?1+.036f*Mathf.Sin(t*2):1);
            fins.localRotation=Q.identity;
            plates.SetColor("_Tint",Color.Lerp(Art.Hex(palette[zone]),new Color(1.58f,1.36f,1.1f),flashes?glint*.107f:0));
            double damage=title?0:Math.Max(0,3*(1-G.Integrity)-G.Skin);
            plates.SetFloat("_Breach",title?.67f:(float)damage);
            Breathe(dt,(float)damage);
            Crown(dt,(float)damage);
            if(!title && seenLayer!=3*G.Growth+G.Skin){seenLayer=3*G.Growth+G.Skin;looseMask=0;}
            for(int i=0;i<25;i++)
            {
                float loose=(i*13+5)%25/25f;
                V p=origins[i]; float shift=loose<damage*.9f?.055f:0;
                if(!title && shift>0)Loosen(i);
                V at=p+new V(p.x*.028f,p.y*.028f,-1)*shift;
                Q rotation=Q.Euler(shift*48,shift*37,shift*18);
                for(int side=0;side<4;side++)MovePlate(side,i,at,rotation,.911f-shift*.92f);
            }
            for(int side=0;side<4;side++)
            {
                bool visible=!gone && !title && Facing(side);
                Transform primary=marks[side],secondary=twins[side];
                primary.gameObject.SetActive(visible);
                secondary.gameObject.SetActive(visible && G.Twin);
                if(!visible)continue;
                primary.position=At(G.Mark,side);secondary.position=At(G.Other,side);
                float range=V.Distance(eye,At(G.Center,side));
                float assist=1+.68f*(G.AimRadius/(39f-G.Zone)-1);
                float size=Mathf.Clamp(unit*G.AimRadius,Mathf.Min(edge*.186f,.34f)*assist,Mathf.Max(.73f,range*.106f)*assist);
                primary.rotation=secondary.rotation=Face(side)*(motion?Q.Euler(0,0,12*t+kick*7):Q.identity);
                primary.localScale=secondary.localScale=V.one*size*(motion?1+.036f*Mathf.Sin(7*t):1);
            }
            FaultLine(dt);
            cache.gameObject.SetActive(!title && !gone && G.HasCache);
            cache.GetComponent<Renderer>().sharedMaterial=G.Jackpot?Art.Paint("ff702b",true):Art.Paint();
            cache.position=Prop(G.Cache);
            cache.rotation=neutral*(motion?Q.Euler(13,Mathf.Sin(t*3)*17,Mathf.Cos(t*2)*9):Q.Euler(13,0,0));
            if(cache.gameObject.activeSelf)
                for(int i=0;i<2;i++)impellers[i].localRotation=Q.Euler(0,motion?t*(i==0?720:-720):0,0);
            float factor=propDepth*PropScale;
            cache.localScale=V.one*factor*82;
            float hp=(float)G.Integrity;
            trailing=Mathf.Max(hp,Mathf.MoveTowards(trailing,hp,dt*.077f));
            AgeHits(dt);
            Rupture(dt);
            Cascade(dt);
            TrailWreckage(dt);
            StepGrains(dt,title);
            foreach(var f in wreck)
            {
                if(f.age<=0)continue;
                f.age-=dt;
                if(f.age<=0 || title || !motion || particleAmount<=0){
                    f.age=0;f.item.gameObject.SetActive(false);continue;
                }
                f.vel.y-=dt*(17+edge*.89f);
                f.item.position+=dt*f.vel;
                f.item.Rotate(dt*134,dt*f.vel.x*19,dt*52);
                f.item.localScale=f.size*Mathf.Clamp01(f.age*2);
                if(f.item.position.y<.12f+f.item.localScale.x*.38f)
                {
                    f.item.position+=V.up*(.12f+f.item.localScale.x*.38f-f.item.position.y);
                    if(f.vel.y< -3 && particleAmount>0)Skid(f.item.position,f.vel);
                    f.vel=new V(f.vel.x*.56f,Mathf.Abs(f.vel.y)*.29f,f.vel.z*.56f);
                }
            }
        }
        void FaultLine(float dt)
        {
            bool live=G.Window>0 && G.State==Phase.Active && page==Page.Play;
            foreach(var piece in line)if(piece.gameObject.activeSelf!=live)piece.gameObject.SetActive(live);
            if(!live)return;
            V ahead=Face(nearSide)*V.forward;
            V last=At(new Point(G.Previous.X+G.Center.X,G.Previous.Y+G.Center.Y),nearSide)-ahead*unit*1.6f;
            V target=At(G.Mark,nearSide)-ahead*unit*1.6f;
            Fuse(last,target,-ahead,dt);
            V source=last, normal=V.Cross(ahead,(target-source).normalized);
            for(int i=0;i<line.Length;i++)
            {
                float t=(i+1f)/line.Length;
                float off=Mathf.Sin(i*43+G.Level)*Mathf.Sin(t*Mathf.PI)*unit*9;
                V next=V.Lerp(source,target,t)+normal*off;
                if((next-last).sqrMagnitude>.0000001f)RayFX(line[i],last,next,unit*(G.Bridges==2?1.8f:.99f));
                else line[i].localScale=V.zero;
                line[i].GetComponent<Renderer>().sharedMaterial=Art.Paint(i==((G.LinkWindow-G.Window)/2)%line.Length?"fffdda":G.Bridges==2?"ff6327":"ffb442",true);
                last=next;
            }
        }
        static void RayFX(Transform tr,V a,V b,float width)
        {
            tr.position=(a+b)*.5f;tr.localScale=new V(width,width,(a-b).magnitude);tr.rotation=Q.LookRotation(b-a);
        }
        // Drones are close to the player. Keep those sparks short and off the next target.
        void PropBurst(V at,Color tint,int count)
        {
            if(particleAmount<=0)return;
            float size=Mathf.Max(.02f,propDepth*.07f);
            int n=Mathf.RoundToInt(count*particleAmount);
            for(int i=0;i<n;i++){
                float a=i*2.4f;
                V dir=neutral*new V(Mathf.Cos(a),Mathf.Sin(a),Pick(-.23f,.15f));
                Emit(i%3==0?GrainKind.Ember:GrainKind.Spark,at+dir*size*.36f,
                    dir*(size*Pick(2,9)),size*Pick(.027f,.09f),Pick(.11f,.35f),tint);
            }
        }
        void Shatter(V at,int count,bool big)
        {
            if(particleAmount<=0)return;
            Spray(at,-inward,Mathf.RoundToInt(count*particleAmount*6),big?1.55f:1);
            count=Mathf.RoundToInt(count*particleAmount*1.24f);
            if(count>0 && (big || G.Hits%3==0))
                Vent(at,-inward,big?6:2,ThrowScale*(big?1.57f:.8f));
            Fragments(at,-inward,Mathf.CeilToInt(count*.7f),big && count>35);
        }
        void Effects(Cue c,Point pos,double amount)
        {
            if(c==Cue.Salvage)
            {
                Sample("Cache",.78f);
                Shatter(landingSpot+V.up*.55f,22,false);
                Announce("SALVAGE   +$"+Fmt(amount),SignalGreen);
                return;
            }
            if(c==Cue.Shed){SkinBreak();return;}
            if(c==Cue.Grow){Grow();return;}
            if(c==Cue.Chip){Sample("Cache",.42f);chipUntil=Time.unscaledTime+1.72f;return;}
            Sound(c);
            if(c==Cue.Shot && panelOffset.HasValue)
                pos=new Point(G.Center.X+panelOffset.Value.X,G.Center.Y+panelOffset.Value.Y);
            V p=c==Cue.Cache?Prop(pos):At(pos,hitSide);
            if(c==Cue.Miss)p=eye+lens.ScreenPointToRay(pointer).direction*28;
            if(c==Cue.Clear)Array.Clear(cuts,0,cuts.Length);
            if(c==Cue.Clear)foreach(var spot in impacts)spot.gameObject.SetActive(false);
            if(c==Cue.Shot || c==Cue.Bull || c==Cue.Miss || c==Cue.Cache)
            {
                kick=1;shake=.4f;
                bool fan=G.Gun==3 && amount>=0 && c!=Cue.Cache && c!=Cue.Miss;
                int branches=fan?5:1;
                for(int i=0;i<branches;i++)
                {
                    int slot=pathCursor++%paths.Length;
                    var ray=paths[slot];
                    ray.gameObject.SetActive(true);
                    ray.GetComponent<Renderer>().sharedMaterial=Art.Paint(Glows[G.Gun],true);
                    pathAge[slot]=G.Gun==4?.125f:G.Gun==1?.068f:.048f;
                    int dx=RangeRun.Fan[i];
                    var end=p+unit*(across*dx+cubeTurn*V.up*(Math.Abs(dx)/5));
                    RayFX(ray,flash.position,end,G.Gun==4?.022f:fan?.005f:.008f);
                    if(i>0 && Math.Abs(pos.X+dx-G.Center.X)<=153 && Math.Abs(pos.Y+Math.Abs(dx)/5-G.Center.Y)<=153)
                    {
                        Shatter(end,5,false);
                        if(motion)Jet(end,across*(dx/62f)+V.up*.87f,18,9,HotSpark);
                    }
                }
                if((c==Cue.Bull || c==Cue.Shot) && amount>0 && G.Drone>0 && G.Hits%5==0){
                    RayFX(droneRay,p+V.up*6+across*4,p,.04f);
                    supportTime=.082f;
                }
                if(c==Cue.Miss)return;
                if((c==Cue.Bull || c==Cue.Shot) && amount>=0){
                    KickCube(pos,c==Cue.Bull);
                    if(G.LastPulse && motion) {
                        Emit(GrainKind.Pulse,p-inward*.03f,-inward,Mathf.Min(edge,ThrowScale*1.63f),.33f,SignalGreen);
                        Jet(p,across+V.up,14,10,SignalGreen);Jet(p,-across+V.up,14,10,SignalGreen);
                    }
                    var spot=impacts[scorch++%impacts.Length];
                    V dent=new V((pos.X-G.Center.X)*4.56f/306f+R.Range(-.13f,.13f),(pos.Y-G.Center.Y)*4.56f/306f+R.Range(-.13f,.13f),-2.395f);
                    spot.localRotation=sideTurn[hitSide];spot.localPosition=spot.localRotation*dent;
                    spot.localScale=V.one*R.Range(.32f,.79f);
                    spot.gameObject.SetActive(true);flashUV=new V(.5f+dent.x/4.56f,.5f+dent.y/4.56f);
                }
                glare.position=haze.position=p-inward*.18f;
                glint=.8f;impactTimer=.12f;critical=c==Cue.Bull;
                if(amount>0 && c!=Cue.Cache)Signature(p);
                if(critical && amount>0){CriticalWave(p);BurnCut(p);}
                if(c==Cue.Cache)PropBurst(p,SignalGreen,54);
                else Shatter(p,critical?8:3,false);
                if(c==Cue.Cache)Pop(p,"+$"+Fmt(amount),Mint,26);
                else if(amount>0)Pop(p,Amount(amount),critical?Gold:Color.white,critical?29:20,amount);
                else if(amount==0 && G.Hits%5==0)Pop(p,"HIT THE MARK",Gold,20);
            }
            if(c==Cue.Fault){
                shake=.8f;
                YardBurst(p,-inward);Shatter(p,28,true);faultTick=G.Ticks;
            }
            if(c==Cue.Strike){shake=1;Shatter(p,55,true);strikeTick=G.Ticks;}
            if(c==Cue.Clear){
                shake=1;
                Shatter(p,130,true);
                intro=BurstSeconds;bursts=0;debrisClock=0;FloorBlast();
                ScatterPlates(true);
                FinishHit(true);
            }
        }
    }
}
