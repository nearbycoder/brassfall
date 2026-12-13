using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static Brassfall.RangeRun;

namespace Brassfall
{
    public partial class Session
    {
        // A tiny visibility graph over the same clearances used by Walk.
        // Recompute while a guide is requested, so a freshly exposed skin
        // can open a shortcut. Ordinary combat never runs the search.
        const int Obstacles=10,Nodes=2+4*Obstacles;
        readonly Bounds[] barriers=new Bounds[Obstacles];
        readonly V[] corners=new V[Nodes];
        readonly float[] distanceTo=new float[Nodes];
        readonly bool[] visited=new bool[Nodes];
        readonly int[] nextCorner=new int[Nodes];
        readonly Transform[] breadcrumbs=new Transform[18];
        int refreshPath;
        V waypoint;
        static V OnFloor(V p)=>new V(p.x,0,p.z);
        static V CounterStep=>ConsolePoint+new V(.58f,0,-1.21f);
        void BuildRoute()
        {
            var arrow=new Geometry();
            for(int s=-1;s<=1;s+=2)
                arrow.Box(V.right*(s*.142f),new V(.347f,.018f,.066f),"7ef5c4",s*30);
            var mesh=arrow.Build("Inlaid arrows");
            for(int i=0;i<breadcrumbs.Length;i++){
                breadcrumbs[i]=Art.Show(mesh,null,Art.Paint("ffffff",true));
                breadcrumbs[i].gameObject.SetActive(false);
            }
        }
        bool PathClear(V a,V b)
        {
            V delta=b-a;
            float length=delta.magnitude;
            if(length<.001f)return true;
            var ray=new Ray(a,delta/length);
            foreach(var barrier in barriers)
                if(barrier.IntersectRay(ray,out float d) && d<length)return false;
            return true;
        }
        void FindPath()
        {
            barriers[0]=new Bounds(OnFloor(padCenter),new V(2*BodyRadius,1,2*BodyRadius));
            barriers[1]=new Bounds(Cabinet,new V(2.7f,1,2.46f));
            System.Array.Copy(towers,0,barriers,2,towers.Length);
            corners[0]=OnFloor(feet);corners[1]=CounterStep;
            for(int i=0;i<barriers.Length;i++){
                Bounds b=barriers[i];
                V d=b.extents;
                for(int j=0;j<4;j++)
                    corners[2+i*4+j]=b.center+new V((j%2==0?1:-1)*(d.x+.61f),0,(j<2?1:-1)*(d.z+.61f));
                // A player may already be touching a wall.
                b.Expand(-.012f);
                barriers[i]=b;
            }
            for(int i=0;i<Nodes;i++){visited[i]=false;distanceTo[i]=float.PositiveInfinity;nextCorner[i]=-1;}
            distanceTo[1]=0;
            for(int n=0;n<Nodes;n++){
                int v=-1;
                for(int i=0;i<Nodes;i++)if(!visited[i] && (v<0 || distanceTo[i]<distanceTo[v]))v=i;
                if(v<=0 || float.IsInfinity(distanceTo[v]))break;
                visited[v]=true;
                for(int i=0;i<Nodes;i++){
                    if(visited[i])continue;
                    float cost=distanceTo[v]+V.Distance(corners[v],corners[i]);
                    if(cost>=distanceTo[i] || !PathClear(corners[i],corners[v]))continue;
                    distanceTo[i]=cost;nextCorner[i]=v;
                }
            }
            waypoint=nextCorner[0]>0?corners[nextCorner[0]]:CounterStep;
            refreshPath=G.Ticks+6;
        }
        void FollowRoute(bool title)
        {
            if(!Guiding || title || InRange){
                if(breadcrumbs[0].gameObject.activeSelf)
                    foreach(var t in breadcrumbs)t.gameObject.SetActive(false);
                return;
            }
            if(G.Ticks>=refreshPath)FindPath();
            V a=OnFloor(feet);
            int node=nextCorner[0],count=0;
            float run=motion?.42f+Mathf.Repeat(G.Ticks*.04f,.81f):.56f;
            while(node>0 && count<breadcrumbs.Length){
                V b=corners[node],dir=(b-a).normalized;
                float length=V.Distance(a,b);
                while(run<length && count<breadcrumbs.Length){
                    var t=breadcrumbs[count++];
                    t.gameObject.SetActive(true);
                    t.SetPositionAndRotation(a+V.up*.069f+dir*run,Q.LookRotation(dir));
                    run+=.81f;
                }
                run-=length;
                a=b;node=nextCorner[node];
            }
            for(int i=count;i<breadcrumbs.Length;i++)breadcrumbs[i].gameObject.SetActive(false);
        }
    }
}
