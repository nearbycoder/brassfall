using UnityEngine;
using V=UnityEngine.Vector3;

namespace Brassfall
{
    public partial class Session
    {
        // At a layer break the two outside seams unzip from the floor up.
        float crackTime;
        int crackSide,crackRow;
        void OpenSeams()
        {
            crackTime=.44f;crackSide=hitSide;crackRow=0;
        }
        void Rupture(float dt)
        {
            if(crackTime<=0 || dt<=0 || page!=Page.Play)return;
            crackTime-=dt;
            if(!motion || particleAmount<=0){crackTime=0;return;}
            V normal=sideTurn[crackSide]*V.back;
            int rows=Mathf.Min(5,1+(int)((.44f-crackTime)/.088f));
            while(crackRow<rows){
                float y=(crackRow-2)*.2f;
                for(int i=-1;i<=1;i+=2){
                    V start=anchor+normal*(-front+.05f)+sideTurn[crackSide]*new V(.3f*i,y)*edge;
                    Spray(start,normal,Mathf.RoundToInt(31*particleAmount),.92f);
                    Vent(start,normal,1,ThrowScale);
                }
                crackRow++;
            }
        }
    }
}
