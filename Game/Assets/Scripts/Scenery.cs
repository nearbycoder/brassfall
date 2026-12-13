using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;

namespace Brassfall
{
    static class Art
    {
        public static Color Hex(string c){ ColorUtility.TryParseHtmlString("#"+c,out var color);return color; }
        static Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
        static Dictionary<string,Material> paints=new Dictionary<string,Material>();
        public static Material Paint(string color="ffffff",bool glow=false,int finish=0)
        {
            string key=color+(glow?"+":"")+finish;
            if(!paints.TryGetValue(key,out var m))
            {
                m=new Material(Resources.Load<Shader>("Enamel"));
                m.SetColor("_Tint",Hex(color));m.SetFloat("_Glow",glow?1:0);
                m.SetFloat("_Finish",finish);paints[key]=m;
            }
            return m;
        }
        public static Transform Group(string name,Transform parent=null)
        {
            var o=new GameObject(name).transform;
            if(parent!=null)o.SetParent(parent,false);
            return o;
        }
        public static Transform Show(Mesh mesh,Transform parent,Material m,int layer=0)
        {
            var t=Group(mesh.name,parent);
            t.gameObject.layer=layer;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var mr=t.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial=m;mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;
            return t;
        }
        public static Mesh Load(string name)
        {
            if(meshes.TryGetValue(name,out var cached))return cached;
            var bytes=Resources.Load<TextAsset>("Meshes/"+name).bytes;
            int n=bytes.Length/28;
            V[] pos=new V[n],norm=new V[n];var col=new Color32[n];int[] tri=new int[n];
            using(var b=new BinaryReader(new MemoryStream(bytes)))
            for(int i=0;i<n;i++)
            {
                pos[i]=new V(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
                norm[i]=new V(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
                col[i]=new Color32(b.ReadByte(),b.ReadByte(),b.ReadByte(),b.ReadByte());tri[i]=i;
            }
            var model=new Mesh{name=name,indexFormat=n>65535?IndexFormat.UInt32:IndexFormat.UInt16,
                vertices=pos,normals=norm,colors32=col,triangles=tri};
            model.UploadMeshData(true);
            return meshes[name]=model;
        }
        public static Transform Model(string name,Transform parent,int layer=0,bool glow=false) =>
            Show(Load(name),parent,Paint("ffffff",glow,layer==8?1:0),layer);
        public static Material Haze(string color,float opacity,bool flare=false)
        {
            string key=color+opacity+flare;
            if(paints.TryGetValue(key,out var cached))return cached;
            Color c=Hex(color);c.a=opacity;
            var m=new Material(Resources.Load<Shader>("Plume"));
            m.SetColor("_Tint",c);m.SetFloat("_Flare",flare?1:0);return paints[key]=m;
        }
        static Mesh sheet;
        public static Transform Sprite(Transform parent,Material m,int layer=0)
        {
            if(!sheet)sheet=new Mesh{name="Atmosphere",
                vertices=new[]{new V(-.5f,-.5f),new V(-.5f,.5f),new V(.5f,.5f),new V(.5f,-.5f)},
                uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right},triangles=new[]{0,1,2,2,3,0}};
            return Show(sheet,parent,m,layer);
        }
        public static Mesh Cube
        {
            get {
                if(!meshes.TryGetValue("unit",out var box)){var builder=new Geometry();builder.Box(V.zero,V.one,"ffffff");meshes["unit"]=box=builder.Build("unit");}
                return box;
            }
        }
        public static Transform Block(Transform parent,V p,V s,string c,bool lit=false,int layer=0)
        {
            var t=Show(Cube,parent,Paint(c,lit),layer);t.localPosition=p;t.localScale=s;return t;
        }
    }

    class Geometry
    {
        readonly List<V> v=new List<V>(),norm=new List<V>();
        readonly List<int> idx=new List<int>();
        readonly List<Color32> col=new List<Color32>();
        void Face(V a,V b,V c,V d,Color32 color,V normal)
        {
            int n=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);
            for(int i=0;i<4;i++){col.Add(color);norm.Add(normal);}
            idx.Add(n);idx.Add(n+1);idx.Add(n+2);idx.Add(n);idx.Add(n+2);idx.Add(n+3);
        }
        public void Box(V p,V s,string color,float y=0,float z=0,float x=0)
        {
            Quaternion r=Quaternion.Euler(x,y,z);
            V a=r*V.right*s.x*.5f,b=r*V.up*s.y*.5f,c=r*V.forward*s.z*.5f;
            Color32 k=Art.Hex(color);
            for(int i=-1;i<=1;i+=2)
            {
                V t=p+c*i;Face(t-a-b,t+a-b,t+a+b,t-a+b,k,r*V.forward*i);
                t=p+b*i;Face(t-a-c,t+a-c,t+a+c,t-a+c,k,r*V.up*i);
                t=p+a*i;Face(t-b-c,t+b-c,t+b+c,t-b+c,k,r*V.right*i);
            }
        }
        public void Peak(V p,float radius,float height,string color,int count=7)
        {
            Color32 k=Art.Hex(color);
            for(int j=0;j<count;j++)
            {
                V a=p+Quaternion.Euler(0,360f*j/count,0)*V.forward*radius;
                V b=p+Quaternion.Euler(0,360f*(j+1)/count,0)*V.forward*radius;
                V c=p+V.up*height;
                Face(a,b,c,c,k,V.Cross(c-a,b-a).normalized);
            }
        }
        public void Beam(V a,V b,float width,string color)
        {
            V dir=b-a; float pitch=-Mathf.Asin(dir.normalized.y)*Mathf.Rad2Deg;
            Box((a+b)*.5f,new V(width,width,dir.magnitude),color,Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg,0,pitch);
        }
        public void Stack(V p,float radius,float height,string color)
        {
            for(int j=0;j<16;j++){
                V a=Quaternion.Euler(0,22.5f*j,0)*V.forward;
                V b=Quaternion.Euler(0,22.5f*(j+1),0)*V.forward;
                Face(p+a*radius,p+b*radius,p+b*radius+V.up*height,p+a*radius+V.up*height,Art.Hex(color),(a+b).normalized);
            }
        }
        public Mesh Build(string name)
        {
            var m=new Mesh{name=name,indexFormat=v.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16};
            m.SetVertices(v);m.SetNormals(norm);m.SetColors(col);m.SetTriangles(idx,0);
            return m;
        }
    }

    sealed class Scenery
    {
        static readonly string[] enamel={"ffae42","e06a31","81c4ce","579fae","e13522","ded8ba"};
        static readonly string[] sky={"242b30","47342b","1e3037","0c141c","2d1b1b","151d1c"};
        static readonly string[] mist={"817d73","b07552","93a2a8","394761","9e5133","747e72"};
        static readonly string[] tint={"f5eee2","f7d5b7","daeff6","a1b0cc","ffc49b","cedfcf"};
        static readonly string[] light={"9a9c99","ce946d","9aabb9","545c6a","a74f33","7d9087"};
        static readonly string[] hills={"343f42","544437","66747e","212837","563834","35453e"};
        readonly System.Random rng=new System.Random(2984);
        float N(float low,float high)=>low+(high-low)*(float)rng.NextDouble();
        Transform landscape;
        readonly List<Transform> smoke=new List<Transform>(),bulbs=new List<Transform>();
        readonly List<V> vents=new List<V>();
        static V Dir(float degrees)=>Quaternion.Euler(0,degrees,0)*V.forward;
        readonly Vector4[] weather={
            new Vector4(.042f,-.036f,.022f,.013f),new Vector4(.26f,-.043f,.057f,.008f),
            new Vector4(-.064f,-.102f,.027f,.034f),new Vector4(.12f,-.83f,.01f,.31f),
            new Vector4(.057f,.11f,.022f,.046f),new Vector4(-.04f,.035f,.028f,.018f)
        };
        static readonly string[] motes={"dec8a3","fbbe7c","f0f7ff","bacee2","ff7520","adffce"};
        public float Density=1;
        public bool Weather=true;
        Transform fallout;
        void BuildFallout()
        {
            const int n=1400;
            var p=new V[n*4];var uv=new Vector2[p.Length];var faces=new int[n*6];
            var r=new System.Random(85);
            for(int i=0;i<n;i++)
            {
                var a=new V((float)r.NextDouble(),(float)r.NextDouble(),(float)r.NextDouble());
                for(int j=0;j<4;j++){p[4*i+j]=a;uv[4*i+j]=new Vector2(j%2,j/2);}
                int k=i*6;
                faces[k]=4*i;faces[k+1]=4*i+1;faces[k+2]=4*i+2;
                faces[k+3]=4*i+2;faces[k+4]=4*i+1;faces[k+5]=4*i+3;
            }
            var m=new Mesh{name="Yard fallout",vertices=p,uv=uv,triangles=faces,bounds=new Bounds(V.zero,V.one*400)};
            fallout=Art.Show(m,null,new Material(Resources.Load<Shader>("Fallout")));
        }
        public Scenery()
        {
            var data=new Texture2D(1024,1024,TextureFormat.RGBA32,true,true);
            data.SetPixelData(Resources.Load<TextAsset>("wear").bytes,0);
            data.filterMode=FilterMode.Trilinear;data.wrapMode=TextureWrapMode.Repeat;data.anisoLevel=4;
            data.Apply(true,true);
            Shader.SetGlobalTexture("_Wear",data);
            Shader.SetGlobalVector("_SunVector",new V(-.52f,.394f,.87f).normalized);
            BuildFallout();
            RenderSettings.skybox=new Material(Resources.Load<Shader>("Sky"));
            var floor=new Geometry();var g=new Geometry();var lamps=new Geometry();
            for(int i=-13;i<=13;i++)for(int j=-13;j<=13;j++)
            {
                V p=new V(i*4,-.16f,j*4);
                floor.Box(p,new V(3.981f,.32f,3.981f),rng.Next(3)==0?"5e5c55":"64645e");
                if(Math.Abs(i)+Math.Abs(j)<9 && rng.Next(4)==0)
                {
                    g.Box(p+V.up*.17f,new V(1.85f,.026f,.52f),"1d201e");
                    for(int k=-11;k<=11;k++)g.Box(p+V.up*.19f+V.right*k*.078f,new V(.036f,.04f,.54f),"4d514e");
                }
            }
            g.Box(new V(0,-.42f,0),new V(110,.71f,110),"1e201f");
            for(int i=0;i<4;i++)
            {
                float a=90*i;V d=Dir(a),side=Dir(a+90);
                Gate(floor,g,lamps,i,d,side,a);
                for(int j=-27;j<=27;j++)
                {
                    V p=d*26+side*j*1.9f;
                    floor.Box(p+V.up*.01f,new V(1.9f,.014f,.18f),"e09342",a);
                    floor.Box(d*5.6f+side*j*1.9f+V.up*.019f,new V(1.25f,.015f,.124f),"e8ddc4",a);
                    if(j%5==0)floor.Box(p-d*.64f+V.up*.02f,new V(.122f,.02f,1.29f),"d5cdac",a);
                }
                for(int j=-20;j<=20;j++)
                {
                    V p=d*46+side*j*2.4f;
                    g.Box(p+V.up*.8f,new V(2.37f,1.62f,.87f),"62625c",a);
                    g.Box(p+V.up*1.56f,new V(2.38f,.16f,.97f),"252525",a);
                    for(int l=-1;l<=1;l+=2)g.Box(p-d*.44f+side*l*.36f+V.up*.89f,new V(.22f,.5f,.06f),"b67430",a,-28);
                    if(j%2==0)g.Box(p+V.up*1.97f,new V(.084f,.88f,.11f),"222821",a);
                    g.Box(p+V.up*2.35f,new V(2.4f,.08f,.08f),"2b302e",a);
                    if(j%4==0){
                        lamps.Box(p-d*.5f+V.up*1.57f,new V(1.24f,.08f,.14f),"ff8837",a);
                        Light(p-d*.6f+V.up*1.57f,2.2f);
                    }
                }
                for(int j=-2;j<=2;j++){
                    V p=d*N(55,64)+side*(j*19+N(-3,3));
                    float h=N(3.8f,9);
                    g.Box(p+V.up*(h*.5f),new V(18,h,13),"383c3a",a);
                    g.Box(p+V.up*h,new V(18.7f,.52f,14),"242929",a);
                    for(int k=-7;k<=7;k++){
                        g.Box(p+side*k*1.125f+V.up*h*.52f-d*6.55f,new V(.17f,h,.2f),"484943",a);
                        if(rng.Next(4)>0)lamps.Box(p+side*(k+.5f)*1.125f+V.up*(h-1.26f)-d*6.54f,new V(.76f,.4f,.08f),"be7843",a);
                    }
                    if(j%2==0)
                    {
                        V stack=p+side*5.3f;
                        float top=N(18,31);
                        g.Stack(stack,1.62f,top,"41423e");
                        for(int b=0;b<3;b++)g.Stack(stack+V.up*(top-1.6f-3*b),1.67f,1.42f,"703a29");
                        g.Stack(stack+V.up*top,1.88f,.55f,"1c2122");
                        vents.Add(stack+V.up*top);
                        Light(stack+V.up*(top+.51f)-d*1.84f,3);
                    }
                }
                for(int j=-1;j<=1;j+=2)
                {
                    V t=d*37+side*j*(j==1?19:24);
                    float h=j==1?14.6f:10.3f;
                    for(int k=0;k<5;k++)
                    {
                        V p=t+V.up*h*k/5;
                        for(int l=-1;l<=1;l+=2)
                        {
                            g.Beam(p+side*l*1.13f,p+side*l*1.13f+V.up*h/5,.16f,"323333");
                            g.Beam(p-side*l*1.13f,p+side*l*1.13f+V.up*h/5,.103f,"3e4342");
                        }
                        g.Box(p,new V(2.57f,.12f,1.4f),"272c2a",a);
                    }
                    t+=V.up*h;
                    g.Box(t,new V(5.6f,.26f,3.44f),"242927",a);
                    g.Box(t+V.up*1.32f,new V(4.53f,2.55f,1.1f),"222723",a);
                    for(int b=-2;b<=2;b++)for(int k=0;k<2;k++)
                    {
                        V p=t+V.up*(.84f+k*1.02f)+side*b*.82f-d*.62f;
                        lamps.Box(p,new V(.65f,.78f,.15f),"fff4ca",a);
                    }
                    Light(t+V.up*1.28f-d,10,"fff2c2");
                    V prev=t;for(int k=1;k<=24;k++){
                        float f=k/24f;V next=V.Lerp(t,d*51+side*j*40+V.up*11,f)-V.up*3.8f*Mathf.Sin(f*Mathf.PI);
                        g.Beam(prev,next,.058f,"181c1a");prev=next;
                    }
                }
                // Gantry, hanging control room, winches and suspended lines.
                V crane=d*57-side*21;
                for(int k=0;k<=7;k++)
                {
                    V p=crane+V.up*3.15f*k;
                    for(int s=-1;s<=1;s+=2)
                    {
                        g.Beam(p+side*1.54f*s,p+side*1.54f*s+V.up*3.15f,.33f,"5b4b38");
                        g.Beam(p+side*1.54f*s,p-side*1.54f*s+V.up*3.15f,.17f,"4e4439");
                    }
                }
                crane+=V.up*25;
                for(int k=-5;k<12;k++)
                {
                    V p=crane+side*k*2;
                    g.Beam(p,p+side*2,.23f,"53412e");
                    g.Beam(p+V.up*2,p+side*2+V.up*2,.21f,"625331");
                    g.Beam(p+V.up*(k%2==0?0:2),p+side*2+V.up*(k%2==0?2:0),.18f,"554735");
                }
                // Glazed crane cab, railing, pulley block and striped traveling hook.
                V cab=crane+side*2.85f-V.up*.8f;
                g.Box(cab,new V(2.74f,2.44f,2.33f),"795839",a);
                g.Box(cab+V.up*1.24f,new V(3.22f,.17f,2.57f),"252423",a);
                for(int pane=-1;pane<=1;pane++){
                    V window=cab+side*pane*.82f-d*1.18f+V.up*.29f;
                    g.Box(window,new V(.7f,1.19f,.12f),"202426",a);
                    lamps.Box(window+V.up*.39f-d*.071f,new V(.61f,.18f,.035f),"d69a48",a);
                }
                for(int k=-4;k<=9;k++){
                    V railing=crane+side*2*k-d*.54f;
                    g.Beam(railing,railing+V.up, .061f,"976638");
                    g.Beam(railing+V.up,railing+side*2+V.up,.067f,"976638");
                }
                V trolley=crane+side*16.5f;
                g.Box(trolley,new V(2.45f,1.04f,1.77f),"936343",a);
                for(int k=0;k<5;k++)
                    g.Box(trolley+side*(k-2)*.34f-V.up*10-d*.57f,new V(.16f,.65f,.09f),"dea345",a,-22);
                g.Beam(trolley-V.up*10,trolley-V.up*11.4f,.22f,"584735");
                g.Beam(trolley-V.up*11.4f,trolley-V.up*11.1f+side*.54f,.22f,"584735");
                g.Box(crane-side*8.2f,new V(4.22f,3.66f,4.4f),"353630",a);
                for(int k=0;k<2;k++)g.Beam(crane+side*(16+k),crane+side*(16+k)-V.up*10,.075f,"222425");
                g.Box(crane+side*16.5f-V.up*10,new V(2,.84f,1),"353536",a);
                Light(crane+side*24+V.up*2,4);
            }
            for(int i=0;i<1600;i++){
                V p=Dir(N(0,360))*N(5,44);float size=N(.038f,.23f);
                g.Box(p,new V(size,.44f*size,size*N(.44f,2)),"30302b",N(0,360),N(-24,22));
            }
            Art.Show(g.Build("Foundry"),null,Art.Paint());
            Art.Show(lamps.Build("Industrial lighting"),null,Art.Paint("ffffff",true));
            Art.Show(floor.Build("Fractured concrete"),null,Art.Paint("ffffff",false,3));
            for(int i=0;i<vents.Count*5;i++)
                smoke.Add(Art.Sprite(null,Art.Haze("222624",.52f)));
        }
        void Light(V point,float size,string color="ff6225")
        {
            var t=Art.Sprite(null,Art.Haze(color,.85f,true));t.position=point;t.localScale=V.one*size;
            bulbs.Add(t);
        }
        public void Animate(Transform cam,float time)
        {
            if(transition<1)Atmosphere(Mathf.Min(1,transition+Time.unscaledDeltaTime*.153f));
            if(Weather!=fallout.gameObject.activeSelf)fallout.gameObject.SetActive(Weather);
            Shader.SetGlobalFloat("_Density",Density);
            foreach(var b in bulbs)b.rotation=cam.rotation;
            for(int j=0;j<smoke.Count;j++)
            {
                float f=Mathf.Repeat(time*.061f+j*.2f+j/5*.37f,1);
                var p=smoke[j];
                p.position=vents[j/5]+V.up*(1+f*17)+V.right*(f*f*26);
                p.localScale=V.one*(6+f*24);
                p.rotation=cam.rotation*Quaternion.Euler(0,0,f*35+j*9);
            }
        }
        // Numbered loading bays and matching approach stripes give each direction a landmark.
        static void Gate(Geometry floor,Geometry steel,Geometry lamps,int id,V d,V side,float a)
        {
            string accent=new[]{"e48b33","859f94","b8452d","d8cba5"}[id];
            V back=d*47.5f;
            steel.Box(back+V.up*3.65f,new V(9.4f,7.3f,1),"242628",a);
            for(int j=0;j<15;j++)
                steel.Box(back-d*.51f+V.up*(1.78f+j*.32f),new V(7.75f,.302f,.12f),j%3==0?"403f39":"353735",a);
            for(int sign=-1;sign<=1;sign+=2)
            {
                V pillar=back+side*(4.16f*sign)-d*.55f;
                steel.Box(pillar+V.up*3.6f,new V(.65f,7.3f,.82f),accent,a);
                lamps.Box(pillar-d*.425f+V.up*5.1f,new V(.17f,2.92f,.06f),accent,a);
                for(int j=0;j<10;j++)
                    floor.Box(d*(9+j*3.5f)+side*sign*2.6f+V.up*.031f,new V(.11f,.012f,2.15f),accent,a);
            }
            steel.Box(back-d*.82f+V.up*6.9f,new V(10,.54f,1.16f),"20211e",a);
            lamps.Box(back-d*1.04f+V.up*6.56f,new V(7.2f,.07f,.3f),"fcd490",a);
            // A caged service ladder and lit projecting direction boards at every entrance.
            for(int sign=-1;sign<=1;sign+=2){
                V post=back+side*(4.05f*sign)-d*.89f;
                steel.Box(post+V.up*8.08f,new V(1.51f,1.86f,.51f),"252825",a);
                for(int row=0;row<3;row++){
                    V arrow=post+V.up*(7.54f+.49f*row)-d*.3f;
                    lamps.Box(arrow,new V(.82f,.208f,.07f),accent,a,-sign*32);
                }
                steel.Beam(back+side*(5.55f+.36f*sign)-d*.84f,back+side*(5.55f+.36f*sign)-d*.84f+V.up*8.7f,.118f,accent);
            }
            for(int i=0;i<20;i++)steel.Box(back+side*5.55f-d*.89f+V.up*(.42f*i+.46f),new V(.72f,.068f,.096f),"8f785a",a);
            // Numerals are built from seven strips so the paint takes the same grime as the door.
            int mask=new[]{6,91,79,102}[id];
            for(int j=0;j<7;j++)
            {
                if((mask & (1<<j))==0)continue;
                bool bar=j==0 || j==3 || j==6;
                float x=bar?0:(j==1 || j==2?1:-1);
                float y=bar?(j==0?1.65f:j==3?-1.65f:0):(j==1 || j==5?.82f:-.82f);
                steel.Box(back-d*.61f+V.up*(4.16f+y)+side*x,bar?new V(1.91f,.36f,.06f):new V(.38f,1.55f,.06f),accent,a);
            }
        }
        // Keep distant meshes outside the entire walkable square, including its corners.
        static float Beyond(V d,float radius)=>46.8f*(Mathf.Abs(d.x)+Mathf.Abs(d.z))+radius;
        // One permanent skyline. Each side has a distinct industrial silhouette.
        void Works(Geometry g)
        {
            const string metal="383433", brace="51483a", cable="211f1c";
            for(int q=0;q<8;q++)
            {
                float a=q*45+16;
                V d=Dir(a),side=Dir(a+90),p=d*73;
                V up=V.up;
                switch(q%6){
                case 0:
                    for(int s=-1;s<=1;s+=2)
                    {
                        V cap=p+side*6*s+up*26;
                        g.Beam(p+side*s*9,cap,.91f,metal);
                        g.Beam(p+side*s*3,cap,.61f,brace);
                        g.Beam(cap,cap+side*18-up*10,.17f,cable);
                    }
                    g.Box(p+up*26,new V(16,2.7f,6),metal,a);
                    for(int i=-3;i<=3;i++)g.Box(p+up*26+side*i*1.8f-d*3.1f,new V(1.2f,.55f,.2f),"eb9733",a);
                    break;
                case 1:
                    g.Stack(p,6,21,metal);
                    g.Peak(p+up*21,6.3f,3,brace,16);
                    for(int i=1;i<=5;i++)g.Stack(p+up*i*4,6.1f,.47f,i==5?"af552d":"504337");
                    g.Beam(p+up*18,p+side*39+up*11,2,brace);
                    break;
                case 2:
                    for(int i=0;i<2;i++)
                    {
                        var b=p+side*i*14;g.Stack(b,3,35-i*7,metal);
                        for(int k=0;k<5;k++)g.Stack(b+up*(34-i*7-k*2),3.1f,.61f,"a7b5bd");
                        g.Beam(b+up*18,b+side*15+up*18,.78f,cable);
                    }break;
                case 3:
                    g.Box(p+up*15,new V(12,32,14),cable,a);
                    for(int i=0;i<8;i++)
                        g.Box(p+up*(5+i*3)+side*(i%2==0?1:-1)-d*7.1f,new V(8,.35f,.1f),"d7944a",a);
                    g.Beam(p+up*30,p+up*44,.35f,metal);
                    break;
                case 4:
                    for(int i=-1;i<=1;i+=2)
                    {
                        var b=p+side*9*i;
                        g.Beam(b,b+up*33,.52f,cable);
                        g.Beam(b,b+up*33-side*18*i,.42f,brace);
                        g.Box(b+up*33,new V(7,5,4),metal,a);
                        for(int j=1;j<=7;j++)g.Beam(b+side*(j-4)*.83f+up*31,b+side*(j-4)*.83f+up*(22+j%3),.38f,"ff5720");
                    }break;
                default:
                    V center=p+up*23;
                    g.Beam(p,center,1.9f,cable);
                    for(int i=0;i<29;i++){
                        double t=i*Math.PI/16,t2=t+Math.PI/16;
                        V u=center+side*13*(float)Math.Cos(t)+up*13*(float)Math.Sin(t);
                        V v=center+side*13*(float)Math.Cos(t2)+up*13*(float)Math.Sin(t2);
                        g.Beam(u,v,1.14f,metal);
                        if(i%3==0)g.Beam(u,center-d*7,.24f,cable);
                    }
                    g.Beam(center+d,center-d*9,1.36f,metal);break;
                }
            }
        }
        int from,to;
        float transition;
        static Color Dust(int tone)
        {
            Color result=Art.Hex(motes[tone]);
            result.a=tone==3?.42f:tone==4?1:.67f;
            return result;
        }
        void Atmosphere(float progress)
        {
            transition=progress;
            float f=Mathf.SmoothStep(0,1,progress);
            Color Blend(string[] source)=>Color.Lerp(Art.Hex(source[from]),Art.Hex(source[to]),f);
            Shader.SetGlobalColor("_Enamel",Blend(enamel));
            Shader.SetGlobalVector("_Drift",Vector4.Lerp(weather[from],weather[to],f));
            Shader.SetGlobalColor("_Dust",Color.Lerp(Dust(from),Dust(to),f));
            Shader.SetGlobalColor("_Zenith",Blend(sky));
            Shader.SetGlobalColor("_Haze",Blend(mist));
            Shader.SetGlobalColor("_Filter",Blend(tint));
            Shader.SetGlobalColor("_Cloud",Blend(light));
        }
#if BRASS_CAPTURE
        public void SettleWeather()=>Atmosphere(1);
#endif
        public void Set(int tone)
        {
            from=to;to=tone;
            Atmosphere(landscape?0:1);
            if(landscape)return;
            var g=new Geometry();
            for(int i=0;i<110;i++)
            {
                V d=Dir(i*137.52f);
                float h=N(14,53),distance=N(69,106);
                int zone=i%6;
                bool block=zone==1 || zone==5;
                float extent=block?26:N(26,55);
                V b=d*Mathf.Max(distance,Beyond(d,extent))-V.up*8;
                if(block)g.Box(b,new V(N(5,25),h*1.43f,N(8,21)),hills[zone],N(-55,23),N(-9,9));
                else g.Peak(b,extent,h*.81f,hills[zone],9);
                if(zone==2)g.Peak(b+V.up*h*.47f,h*.32f,h*.24f,"b6bdbb",6);
            }
            for(int i=0;i<150;i++)
            {
                V d=Dir(i*137.52f);V p=d*Mathf.Max(N(56,87),Beyond(d,5))-V.up*3;
                float h=N(8,20);
                int zone=i%6;
                if(zone%2==1)g.Stack(p,N(2,5),h,hills[zone]);
                else for(int j=0;j<5;j++)g.Peak(p+V.up*h*j*.154f,h*(.163f-j*.022f),h*.51f,zone==2?"535c57":"1a2220");
            }
            Works(g);
            landscape=Art.Show(g.Build("Skyline"),null,Art.Paint());
        }
    }
}
