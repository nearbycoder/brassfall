using UnityEngine;
using V=UnityEngine.Vector3;

namespace Brassfall
{
    public partial class Session
    {
        float seamClock;
        int looseMask,seenLayer=-1;
        void Loosen(int index)
        {
            int bit=1<<index;
            if((looseMask&bit)!=0)return;
            looseMask|=bit;
            if(!motion || particleAmount<=0 || G.State!=Phase.Active || page!=Page.Play)return;
            int face=nearSide;
            V normal=sideTurn[face]*V.back;
            V corner=origins[index]+new V(index%2==0?.43f:-.43f,index%3==0?.43f:-.43f,-.27f);
            V source=anchor+sideTurn[face]*corner*(edge/4.56f);
            Spray(source,normal,Mathf.RoundToInt(27*particleAmount),.74f);
            Fragments(source,normal,Mathf.RoundToInt(6*particleAmount),false);
            Vent(source,normal,1,ThrowScale*.86f);
        }
        // Seams follow the five-by-five armor grid. Particles leave it in world space.
        void Breathe(float dt,float damage)
        {
            if(!motion || particleAmount<=0 || dt<=0 || G.State!=Phase.Active || page!=Page.Play)return;
            seamClock+=dt*damage*damage*particleAmount*75;
            while(seamClock>=1){
                seamClock--;
                int face=nearSide;
                V normal=sideTurn[face]*V.back;
                float seam=(Mathf.Floor(Pick(0,4))-1.5f)*.2f;
                V point=new V(seam,Pick(-.48f,.48f));
                if(Pick(0,1)>.5f)point=new V(point.y,point.x);
                V source=anchor+normal*(-front+.025f)+sideTurn[face]*point*edge;
                float scale=ThrowScale;
                V speed=(V.up*Pick(.71f,2.4f)+normal*Pick(.33f,1.87f)+sideTurn[face]*V.right*Pick(-.69f,.69f))*scale;
                Emit(GrainKind.Ember,source,speed,Pick(.025f,.074f)*scale,Pick(.61f,1.42f),HotSpark);
                if(Pick(0,1)<.12f)Vent(source,normal,1,scale*.68f);
            }
        }
    }
}
