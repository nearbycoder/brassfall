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
        public static Material Paint(string color="ffffff",bool glow=false)
        {
            string key=color+(glow?"+":"");
            if(!paints.TryGetValue(key,out var m))
            {
                m=new Material(Resources.Load<Shader>("Enamel"));
                m.SetColor("_Tint",Hex(color));m.SetFloat("_Glow",glow?1:0);
                paints[key]=m;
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
            return meshes[name]=new Mesh{name=name,vertices=pos,normals=norm,colors32=col,triangles=tri};
        }
        public static Transform Model(string name,Transform parent,int layer=0,bool glow=false) =>
            Show(Load(name),parent,Paint("ffffff",glow),layer);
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
        public Mesh Build(string name)
        {
            var m=new Mesh{name=name,indexFormat=v.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16};
            m.SetVertices(v);m.SetNormals(norm);m.SetColors(col);m.SetTriangles(idx,0);
            return m;
        }
    }

    sealed class Scenery
    {
        static readonly string[] sky={"337cc3","3588ac","557aa0","273264","aa4144","315065"};
        static readonly string[] mist={"dcebf2","ffdbac","d8f5ff","978ac4","ffbb80","94ddc1"};
        static readonly string[] tint={"ffffff","ffdda9","dbf5ff","9d98da","ffa580","b2e1dd"};
        static readonly string[] light={"ffffff","fff7dd","f6fcff","b395d9","ffcd9b","d5fae9"};
        static readonly string[] hills={"557580","c58f65","b6cbdc","504774","8f5244","466866"};
        readonly System.Random rng=new System.Random(2984);
        float N(float low,float high)=>low+(high-low)*(float)rng.NextDouble();
        Transform landscape;
        public Scenery()
        {
            RenderSettings.skybox=new Material(Resources.Load<Shader>("Sky"));
            var g=new Geometry();
            for(int i=-7;i<=7;i++)for(int j=-7;j<=7;j++)
            {
                float x=i*3,z=j*3;
                g.Box(new V(x,-.19f,z),new V(2.98f,.38f,2.98f),rng.Next(3)==0?"848f95":"929da1");
                if(Math.Abs(i)+Math.Abs(j)<8)
                    for(int k=-1;k<=1;k+=2)g.Box(new V(x+1.34f,.004f,z+1.34f*k),new V(.066f,.01f,.066f),"384953");
            }
            g.Box(new V(0,-.42f,0),new V(46,.63f,46),"475660");
            for(int i=0;i<120;i++)
            {
                float a=3*i;V d=Quaternion.Euler(0,a,0)*V.forward;
                g.Box(d*6.2f+V.up*.013f,new V(.33f,.018f,.42f),"3c484b",a);
                if(i%2==0)g.Box(d*6.2f+V.up*.029f,new V(.28f,.012f,.40f),"f4ac27",a+22);
                if(i%3!=0)g.Box(d*13.8f+V.up*.017f,new V(.74f,.022f,.143f),"f8ebcc",a);
                if(i%5==0)g.Box(d*8f+V.up*.017f,new V(.12f,.013f,.86f),"fff0cd",a);
            }
            for(int i=0;i<4;i++)
            {
                float a=90*i;V d=Quaternion.Euler(0,a,0)*V.forward,side=V.Cross(V.up,d);
                for(int j=-10;j<=10;j++)
                {
                    V p=d*20+side*j*2;
                    g.Box(p+V.up*.49f,new V(1.95f,1,.6f),"4a5a62",a);
                    g.Box(p+V.up*.96f,new V(1.95f,.17f,.66f),j%2==0?"ffad26":"172b38",a);
                    g.Box(p+V.up*1.3f,new V(1.99f,.06f,.06f),"273946",a);
                    if(j%2==0)g.Box(p+V.up*1.22f,new V(.06f,.60f,.08f),"263641",a);
                }
                for(int j=0;j<4;j++)
                {
                    V p=d*(18-j%2*2.7f)+side*(j<2?-9:12);
                    for(int h=0;h<(j==0?2:1);h++)
                    {
                        V b=p+V.up*(1.34f+h*2.71f);
                        string c=new[]{"cd512a","186277","926f38","4f6654"}[(i+j+h)%4];
                        g.Box(b,new V(5.98f,2.64f,2.36f),c,a);
                        for(int f=-8;f<=8;f++)g.Box(b+side*f*.33f,new V(.133f,2.47f,2.46f),c,a);
                        for(int k=-1;k<=1;k+=2)
                        {
                            g.Box(b+V.up*1.27f*k,new V(6,.11f,2.51f),"344755",a);
                            g.Box(b+side*2.911f*k,new V(.14f,2.69f,2.51f),"26394a",a);
                        }
                        g.Box(b+side*1.87f-d*1.245f+V.up*.35f,new V(1.17f,.45f,.025f),"ebead1",a);
                        for(int k=0;k<4;k++)g.Box(b+side*(1.48f+k*.16f)-d*1.268f+V.up*.35f,new V(.08f,.31f,.03f),"33404a",a);
                    }
                }
                V tower=d*22+side*8;
                for(int k=0;k<5;k++)
                {
                    V b=tower+V.up*(k*2+1);
                    for(int h=-1;h<=1;h+=2)
                    {
                        g.Box(b+side*.87f*h,new V(.17f,2,.2f),"253c4c",a);
                        g.Box(b,new V(.083f,2.69f,.12f),"475565",a,h*42);
                    }
                    g.Box(b+V.up*.94f,new V(2,.11f,.35f),"2a3745",a);
                }
                g.Box(tower+V.up*10,new V(3.84f,.28f,2.12f),"182b37",a);
                for(int j=-2;j<=2;j++)for(int k=0;k<2;k++)
                {
                    V b=tower+side*j*.74f+V.up*(10.62f+k*.71f);
                    g.Box(b,new V(.73f,.7f,.45f),"35434b",a);
                    g.Box(b-d*.244f,new V(.55f,.52f,.07f),"fff4b6",a);
                }
            }
            for(int i=0;i<3;i++)g.Box(new V(0,.088f+i*.135f,0),new V(6.52f-i*.41f,.15f,6.52f-i*.41f),new[]{"243845","f09c1a","2e404e"}[i]);
            Art.Show(g.Build("Firing deck"),null,Art.Paint());
        }
        public void Set(int zone)
        {
            Shader.SetGlobalColor("_Zenith",Art.Hex(sky[zone]));
            Shader.SetGlobalColor("_Haze",Art.Hex(mist[zone]));
            Shader.SetGlobalColor("_Filter",Art.Hex(tint[zone]));
            Shader.SetGlobalColor("_Cloud",Art.Hex(light[zone]));
            if(landscape){UnityEngine.Object.Destroy(landscape.GetComponent<MeshFilter>().sharedMesh);UnityEngine.Object.Destroy(landscape.gameObject);}
            var g=new Geometry();
            for(int i=0;i<95;i++)
            {
                V d=Quaternion.Euler(0,i*137.52f,0)*V.forward;
                float h=N(14,46); V b=d*N(43,89)-V.up*8;
                g.Peak(b,N(12,31),h,hills[zone],6);
                if(zone==0 || zone==2)g.Peak(b+V.up*h*.74f,h*.165f,h*.272f,"eff8ff",6);
            }
            for(int i=0;i<300;i++)
            {
                V p=Quaternion.Euler(0,i*137.52f,0)*V.forward*N(28,51)-V.up*3;
                float h=N(4,15);
                if(zone==1 || zone==5)g.Box(p+V.up*.4f*h,new V(N(1,6),h,N(1,5)),hills[zone],N(0,360),N(-8,8));
                else for(int j=0;j<3;j++)g.Peak(p+V.up*h*j*.22f,h*(.21f-j*.031f),h*.62f,zone==2?"9caeba":j<1?"193c43":"29594f");
            }
            landscape=Art.Show(g.Build("Skyline"),null,Art.Paint());
        }
    }
}
