using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

namespace Brassfall
{
    // One dynamic mesh for world-space particles. Positions are already in world space.
    // The shader uses the third UV component to select the silhouette and blend mode.
    sealed class SpallBatch
    {
        struct Vertex
        {
            public V position;
            public Color32 tint;
            public V uv;
            public Vertex(V p,Color32 c,float u,float v,float shape)
            {
                position=p;tint=c;uv=new V(u,v,shape);
            }
        }
        readonly Mesh mesh;
        readonly Renderer renderer;
        readonly Vertex[] data;
        int count;
        const MeshUpdateFlags Fast=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
        public SpallBatch(int capacity)
        {
            data=new Vertex[capacity*4];
            mesh=new Mesh{name="Reactor fragments"};
            mesh.MarkDynamic();
            mesh.SetVertexBufferParams(data.Length,
                new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,3));
            var indices=new ushort[capacity*6];
            for(int i=0;i<capacity;i++){
                int j=i*6;
                indices[j]=indices[j+3]=(ushort)(4*i);
                indices[j+1]=(ushort)(4*i+1);
                indices[j+2]=indices[j+4]=(ushort)(4*i+2);
                indices[j+5]=(ushort)(4*i+3);
            }
            mesh.SetIndexBufferParams(indices.Length,IndexFormat.UInt16);
            mesh.SetIndexBufferData(indices,0,0,indices.Length,Fast);
            mesh.subMeshCount=1;
            mesh.bounds=new Bounds(V.zero,V.one*300);
            var material=new Material(Resources.Load<Shader>("Spall"));
            renderer=Art.Show(mesh,null,material).GetComponent<Renderer>();
            renderer.enabled=false;
        }
        public void Quad(V p,V a,V b,Color32 c,float shape)
        {
            if(count==data.Length)return;
            data[count++]=new Vertex(p-a-b,c,-1,-1,shape);
            data[count++]=new Vertex(p-a+b,c,-1,1,shape);
            data[count++]=new Vertex(p+a+b,c,1,1,shape);
            data[count++]=new Vertex(p+a-b,c,1,-1,shape);
        }
        public void Release()
        {
            if(renderer)Object.Destroy(renderer.sharedMaterial);
            if(mesh)Object.Destroy(mesh);
            if(renderer)Object.Destroy(renderer.gameObject);
        }
        public bool Ready=>renderer && mesh;
        public int Visible { get; private set; }
        public void Submit()
        {
            Visible=count/4;
            renderer.enabled=count>0;
            if(count==0)return;
            mesh.SetVertexBufferData(data,0,0,count,0,Fast);
            mesh.SetSubMesh(0,new SubMeshDescriptor(0,count/4*6){vertexCount=count,bounds=mesh.bounds},Fast);
            count=0;
        }
    }
}
