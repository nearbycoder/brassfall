using System;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using R=UnityEngine.Random;

namespace Brassfall
{
    public partial class Session : MonoBehaviour
    {
        const float Unit=.0148f;
        Camera lens,hands;
        Scenery world;
        Transform fins,deck,core,arm,weapon,mark,other,cache,flash,tracer,droneRay;
        Transform[] tiles=new Transform[25], locks=new Transform[6];
        V[] origins=new V[25];
        Material plates;
        int currentGun=-1,zone=-1;
        float kick,glint,shake,bob,aim,spin,distance=11.8f,yaw,pitch;
        float impactTimer, intro;
        bool critical;
        string[] palette={"ffffff","ffcf94","c3edff","bdb6ff","ffa076","87ffdc"};
        class Particle
        {
            public Transform item; public V vel; public float age,life; public V size;
        }
        readonly Particle[] particles=new Particle[172];
        int cursor;
        struct FloatText { public V at; public string text; public float age; public Color color; public int size; }
        readonly FloatText[] hits=new FloatText[32];
        int ticker;
        void CreateView()
        {
            QualitySettings.vSyncCount=0; QualitySettings.antiAliasing=Application.isMobilePlatform?2:4;
            Application.targetFrameRate=Application.isMobilePlatform?60:120;
            lens=Art.Group("Range camera").gameObject.AddComponent<Camera>();
            lens.nearClipPlane=.05f;lens.farClipPlane=155;lens.cullingMask=~(1<<8);
            lens.gameObject.AddComponent<AudioListener>();
            hands=Art.Group("First person",lens.transform).gameObject.AddComponent<Camera>();
            hands.depth=2;hands.nearClipPlane=.025f;hands.farClipPlane=4;
            hands.fieldOfView=54;hands.clearFlags=CameraClearFlags.Depth;hands.cullingMask=1<<8;
            world=new Scenery();
            arm=Art.Group("Equipment",hands.transform);
            deck=Art.Group("Tracking table"); deck.position=new V(0,2.97f,0);
            core=Art.Group("Reactor",deck);
            Art.Block(core,V.zero,new V(4.33f,4.33f,4.32f),"ee5619",true);
            plates=new Material(Art.Paint());
            for(int i=0;i<25;i++)
            {
                var p=new V((i%5-2)*.911f,(i/5-2)*.911f,-2.19f);
                var t=Art.Show(Art.Load("tile"),core,plates);
                origins[i]=t.localPosition=p;t.localScale=V.one*.911f;
                tiles[i]=t;
                for(int s=-1;s<=1;s+=2)
                {
                    var side=Art.Show(Art.Load("tile"),core,plates);
                    side.localRotation=Q.Euler(0,90*s,0);side.localPosition=side.localRotation*p;
                    side.localScale=t.localScale;
                }
            }
            for(int i=-1;i<=1;i+=2)
            {
                Art.Block(core,new V(0,2.23f*i,0),new V(4.55f,.11f,4.6f),"1a2a36");
                Art.Block(core,new V(0,2.302f*i,0),new V(4.28f,.044f,4.25f),"ffad18",true);
            }
            fins=Art.Group("Citadel",core);
            for(int i=0;i<4;i++)
            {
                var wing=Art.Group("Shield",fins);wing.localRotation=Q.Euler(0,0,90*i);
                Art.Block(wing,new V(0,2.56f,0),new V(3.64f,.52f,3.55f),"1d3140");
                Art.Block(wing,new V(0,2.56f,-1.81f),new V(3.46f,.26f,.11f),"ed4515",true);
                for(int j=-5;j<=5;j++)
                    Art.Block(wing,new V(.289f*j,2.56f,-1.92f),new V(.128f,.44f,.16f),"344b59").localRotation=Q.Euler(0,0,23);
            }
            mark=Art.Model("mark",deck,0,true);other=Art.Model("mark",deck,0,true);
            cache=Art.Model("cache",deck);cache.localScale=V.one*.80f;
            for(int i=0;i<6;i++){locks[i]=Art.Model("mark",deck,0,true);locks[i].localScale=V.one*.62f;}
            flash=Art.Group("Flash",arm);
            for(int i=0;i<6;i++)
            {
                Transform beam=Art.Block(flash,V.zero,new V(.035f,.036f,.37f),"ffce39",true,8);
                beam.localRotation=Q.Euler(0,i*29,i*27);
            }
            Art.Block(flash,V.zero,V.one*.129f,"fff9b1",true,8);
            tracer=Art.Block(null,V.zero,V.one,"ffcd36",true);
            droneRay=Art.Block(null,V.zero,V.one,"39f4fc",true);
            for(int i=0;i<particles.Length;i++)
            {
                var t=Art.Block(null,V.zero,V.one,"ffcb28",true);t.gameObject.SetActive(false);
                particles[i]=new Particle{item=t};
            }
            SoundSetup();
        }
        void SetGun(int n,bool bare=false)
        {
            if(weapon) Destroy(weapon.gameObject);
            currentGun=n;
            weapon=Art.Model("gun"+n,arm,8);
            if(!bare)
            {
                Art.Model("grip",weapon,8);
                if(n>0)
                {
                    var left=Art.Model("support",weapon,8);
                    left.localPosition=new V(-.013f,-.014f,n==1?.303f:.387f);
                }
            }
            flash.localPosition=new V(0,.008f,new[]{.42f,.66f,.83f,.9f,1.06f,.88f}[n]);
        }
        static V PlanePoint(Point p)=>new V(p.X*Unit,p.Y*Unit,-2.55f);
        V At(Point p)=>deck.TransformPoint(PlanePoint(p));
        Point Sight(V pixel)
        {
            Ray r=lens.ScreenPointToRay(pixel);
            Plane pl=new Plane(deck.forward,At(new Point(0,0)));
            if(!pl.Raycast(r,out float d))return new Point(999,999);
            V local=deck.InverseTransformPoint(r.GetPoint(d))/Unit;
            return new Point(Mathf.RoundToInt(local.x),Mathf.RoundToInt(local.y));
        }
        void DrawView(float dt)
        {
            float t=Time.unscaledTime;
            bool title=page==Page.Title;
            int z=title?0:G.Zone;
            if(zone!=z){zone=z;world.Set(zone);}
            int gun=title?2:G.Gun;
            if(currentGun!=gun)SetGun(gun,title);
            if(!title && page!=Page.Play)dt=0;
            kick=Mathf.MoveTowards(kick,0,dt*9);shake=Mathf.MoveTowards(shake,0,dt*6);
            glint=Mathf.MoveTowards(glint,0,dt*7);
            impactTimer=Mathf.Max(0,impactTimer-dt);
            intro=Mathf.Max(0,intro-dt);
            bool linking=G.State==Phase.Interlock && !title;
            float drift=title?Mathf.Sin(t*.3f)*5:spin;
            deck.rotation=Q.Euler(0,drift,0);
            var cam=lens.transform;
            cam.position=deck.TransformPoint(new V(0,-.95f+Mathf.Sin(bob)*.047f,title?-12.6f:-distance));
            float rise=Mathf.Atan2(.95f,distance-2.55f)*Mathf.Rad2Deg;
            float jitter=motion?shake*.37f:0;
            cam.rotation=deck.rotation*Q.Euler(-rise+(title?0:pitch)-jitter,title?-13:yaw,Mathf.Sin(33*t)*jitter);
            lens.fieldOfView=title?58:Mathf.Lerp(60,43,aim);
            if(title)
            {
                arm.localPosition=new V(.29f,-.16f+Mathf.Sin(t*1.46f)*.009f,.77f);
                arm.localRotation=Q.Euler(-19,-52,-6);
            }
            else
            {
                float r=G.Reload>0?Mathf.Sin(Mathf.PI*G.Reload/G.ReloadTime):0;
                float k=kick*(motion?1:.17f);
                float a=gun==0?.545f:.645f;
                float lower=gun==0?0:.085f;
                arm.localPosition=V.Lerp(new V(.304f+.01f*Mathf.Sin(bob*.5f),-.233f-lower+.006f*Mathf.Cos(bob),a),new V(.205f,-.215f-lower,.59f),aim)
                    +new V(-.052f*r,-.16f*r+.014f*k,-.051f*k);
                arm.localRotation=Q.Euler(-6-2*k+19*r,-12+5*aim-14*r,-4-32*r+k*1.4f);
                if(linking || (Direct && pointer.x>Screen.width*.57f && pointer.y<Screen.height*.53f))
                    arm.localPosition+=new V(.10f,-.135f,0);
            }
            flash.gameObject.SetActive(kick>.69f && !title);
            flash.localScale=V.one*(.23f+kick*.13f);
            flash.localRotation=Q.Euler(0,0,t*990);
            tracer.gameObject.SetActive(kick>.61f && !title);
            droneRay.gameObject.SetActive(kick>.44f && G.Drone>0 && G.Hits%5==0 && !title);
            core.localPosition=title?V.zero:new V(G.Center.X*Unit,G.Center.Y*Unit,.11f*glint);
            core.localRotation=title?Q.Euler(-8,19,-8):Q.identity;
            bool gone=G.State==Phase.Clear || G.State==Phase.Complete || G.State==Phase.Draft;
            core.gameObject.SetActive(title||!gone);
            fins.gameObject.SetActive(!title && G.Boss);
            fins.localScale=V.one*(1+.036f*Mathf.Sin(t*2));
            fins.localRotation=Q.Euler(0,0,linking?t*34:0);
            plates.SetColor("_Tint",Color.Lerp(Art.Hex(palette[zone]),new Color(1.58f,1.36f,1.1f),glint*.62f));
            double damage=title?0:Math.Max(0,(1-G.Hp/G.MaxHp)*G.Layers-G.Layer);
            for(int i=0;i<25;i++)
            {
                float loose=(i*13+5)%25/25f;
                V p=origins[i]; float shift=loose<damage*.9f?.103f:0;
                tiles[i].localPosition=p+new V(p.x*.028f,p.y*.028f,-1)*shift;
                tiles[i].localRotation=Q.Euler(shift*48,shift*37,shift*18);
                tiles[i].localScale=V.one*(.911f-shift*.92f);
            }
            mark.gameObject.SetActive(!linking && !gone && !title);
            other.gameObject.SetActive(!linking && !gone && G.Twin && !title);
            mark.localPosition=PlanePoint(G.Mark);other.localPosition=PlanePoint(G.Other);
            mark.localScale=other.localScale=V.one*Unit*G.AimRadius*(1+.043f*Mathf.Sin(7*t));
            cache.gameObject.SetActive(!title && !gone && !linking && G.HasCache);
            cache.GetComponent<Renderer>().sharedMaterial=G.Jackpot?Art.Paint("ff9458",true):Art.Paint();
            cache.localPosition=PlanePoint(G.Cache);cache.localRotation=Q.Euler(0,Mathf.Sin(t*3)*17,Mathf.Cos(t*2)*9);
            for(int i=0;i<6;i++)
            {
                bool visible=linking && i>=G.Links && i<G.LinkCount;
                locks[i].gameObject.SetActive(visible);
                if(!visible)continue;
                locks[i].localPosition=PlanePoint(G.Lock(i));
                locks[i].localScale=V.one*(i==G.Links?.72f:.49f);
                locks[i].GetComponent<MeshRenderer>().sharedMaterial=i==G.Links?Art.Paint("ffffff",true):Art.Paint("487591");
            }
            for(int i=0;i<hits.Length;i++)hits[i].age-=dt;
            foreach(var f in particles)
            {
                if(f.age<=0)continue;
                f.age-=dt;
                if(f.age<=0){f.item.gameObject.SetActive(false);continue;}
                f.vel.y-=13*dt;
                f.item.position+=f.vel*dt;
                if(f.item.position.y<.12f){f.vel.y=Mathf.Abs(f.vel.y)*.42f; f.item.position+=V.up*.045f;}
                f.item.Rotate(223*dt,399*dt,201*dt);
                f.item.localScale=f.size*Mathf.Min(1,f.age*3.5f);
            }
        }
        static void RayFX(Transform tr,V a,V b,float width)
        {
            tr.position=(a+b)*.5f;tr.localScale=new V(width,width,(a-b).magnitude);tr.rotation=Q.LookRotation(b-a);
        }
        void Shatter(V at,int count,bool big)
        {
            for(int i=0;i<count;i++)
            {
                var f=particles[cursor++%particles.Length];
                f.item.position=at;
                f.item.gameObject.SetActive(true);
                f.age=f.life=R.Range(.36f,1.28f)*(big?1.6f:1);
                f.vel=R.insideUnitSphere*(big?8:4)+V.up*(big?4:1)-deck.forward*2.1f;
                bool spark=i%3==0;
                f.size=spark?new V(.029f,.028f,.19f):V.one*R.Range(.045f,big?.39f:.13f);
                f.item.GetComponent<Renderer>().sharedMaterial=spark?Art.Paint("ffc128",true):Art.Paint(i%2==0?"26374a":"9fb3be");
            }
        }
        void Number(V p,string message,Color color,int size)
        {
            hits[ticker++%hits.Length]=new FloatText{at=p+deck.right*R.Range(-.7f,.7f)+V.up*.23f,text=message,color=color,size=size,age=.79f};
        }
        void Effects(Cue c,Point pos,double amount)
        {
            Sound(c);
            V p=At(pos);
            if(c==Cue.Shot || c==Cue.Bull || c==Cue.Miss || c==Cue.Cache)
            {
                kick=1;shake=.4f;
                RayFX(tracer,flash.position,p,.017f);
                RayFX(droneRay,p+V.up*6+deck.right*4,p,.04f);
                if(c==Cue.Miss)return;
                glint=.8f;impactTimer=.12f;critical=c==Cue.Bull;
                Shatter(p,c==Cue.Cache?18:critical?8:3,false);
                if(c==Cue.Cache)Number(p,"+$"+Fmt(amount),Mint,26);
                else if(amount>0 && (G.Tempo<9 || G.Hits%3==0))Number(p,Fmt(amount),critical?Gold:Color.white,critical?29:20);
                else if(amount==0 && G.Hits%5==0)Number(p,"HIT MARK",Gold,20);
            }
            if(c==Cue.Strike){shake=1;Shatter(p,55,true);Number(p,"AIRSTRIKE",Mint,31);}
            if(c==Cue.Link || c==Cue.Open || c==Cue.Clear)
            {
                shake=1;Shatter(p,c==Cue.Clear?130:c==Cue.Open?50:23,true);
                if(c==Cue.Clear)intro=1.12f;
                if(c==Cue.Open || c==Cue.Clear)Array.Clear(hits,0,hits.Length);
            }
        }
        AudioSource sound;
        AudioClip[] clips;
        // Brief original synth cues. Each can be replaced independently in Resources/Sound.
        void SoundSetup()
        {
            sound=gameObject.AddComponent<AudioSource>();
            clips=new AudioClip[Enum.GetValues(typeof(Cue)).Length];
            var rng=new System.Random(45);
            foreach(Cue c in Enum.GetValues(typeof(Cue)))
            {
                AudioClip sample=Resources.Load<AudioClip>("Sound/"+c);
                if(!sample)
                {
                    bool shot=c==Cue.Bull||c==Cue.Shot||c==Cue.Miss;
                    bool boom=c==Cue.Clear||c==Cue.Open||c==Cue.Strike;
                    int n=boom?28000:shot?6500:12000;
                    float[] pcm=new float[n];
                    float tone=boom?66:shot?104:300+(int)c*47;
                    for(int i=0;i<n;i++)
                    {
                        float x=(float)i/n,t=i/44100f;
                        float noise=(float)rng.NextDouble()*2-1;
                        float v=Mathf.Sin(6.283f*t*tone*(shot||boom?1.6f-.56f*x:1+.26f*x));
                        if(boom || shot)v=.68f*v+noise*(.98f-x*.86f);
                        if(c==Cue.Bull)v+=.45f*Mathf.Sin(6100*t);
                        pcm[i]=.42f*v*Mathf.Exp(-x*(boom?4:7));
                    }
                    sample=AudioClip.Create(c.ToString(),n,1,44100,false);sample.SetData(pcm,0);
                }
                clips[(int)c]=sample;
            }
        }
        void Sound(Cue c)
        {
            if(!audioOn)return;
            sound.pitch=(c==Cue.Bull||c==Cue.Shot)?1.05f-.055f*G.Gun+R.Range(-.04f,.04f):1;
            sound.PlayOneShot(clips[(int)c],c==Cue.Clear?.72f:.44f);
        }
    }
}
