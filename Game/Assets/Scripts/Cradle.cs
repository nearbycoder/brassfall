using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace Brassfall
{
    public partial class Session
    {
        Transform cradle,suspensionRing,column,hotbed;
        Renderer gasLight,rotatingBulbs;
        int litSkin=-1;
        void BuildCradle()
        {
            cradle=Art.Group("Induction bed");
            var baseFrame=new Geometry();var emit=new Geometry();
            baseFrame.Box(new V(0,.046f,0),new V(1.54f,.084f,1.54f),"38393a");
            baseFrame.Box(new V(0,.099f,0),new V(1.32f,.045f,1.32f),"18191b");
            baseFrame.Stack(V.up*.08f,.589f,.13f,"63605a");
            baseFrame.Box(V.up*.16f,new V(.87f,.069f,.87f),"27292b");
            for(int i=0;i<4;i++){
                Q q=Q.Euler(0,i*90,0);
                baseFrame.Box(q*new V(-.625f,.127f,-.625f),new V(.244f,.15f,.244f),"ae581e",i*90);
                baseFrame.Box(q*new V(-.625f,.202f,-.625f),new V(.145f,.022f,.145f),"3b3a35",i*90);
                for(int j=-3;j<=3;j++)
                    baseFrame.Box(q*new V(.119f*j,.101f,-.69f),new V(.068f,.028f,.116f),j%2==0?"eb942e":"262824",i*90-17);
                emit.Box(q*new V(-.625f,.218f,-.625f),new V(.087f,.018f,.087f),"ffffff",i*90);
            }
            for(int i=0;i<32;i++){
                float a=i*11.25f;
                var q=Q.Euler(0,a,0);
                baseFrame.Box(q*new V(0,.164f,-.562f),new V(.09f,.128f,.092f),i%4==0?"ac521d":"545658",a);
                if(i%8!=0)emit.Box(q*new V(0,.232f,-.548f),new V(.083f,.018f,.049f),"ffffff",a);
            }
            Art.Show(baseFrame.Build("Dynamo"),cradle,Art.Paint());
            gasLight=Art.Show(emit.Build("Luminous gauge"),cradle,Art.Paint("f8752e",true)).GetComponent<Renderer>();
            var rings=new Geometry();
            for(int n=0;n<36;n++){
                float a=n*10;
                var d=Q.Euler(0,a,0)*V.forward;
                if(n%9<6)rings.Box(d*.373f,new V(.06f,.016f,.021f),"ffffff",a);
                if(n%9==1)rings.Box(d*.365f+V.up*.062f,new V(.027f,.121f,.011f),"ffffff",a);
            }
            suspensionRing=Art.Show(rings.Build("Rotating field"),cradle,Art.Paint("ffb555",true));
            rotatingBulbs=suspensionRing.GetComponent<Renderer>();
            column=Art.Sprite(cradle,Art.Haze("ff8333",.63f,true));
            hotbed=Art.Sprite(cradle,Art.Haze("ff662d",.8f,true));
        }
        void DrawCradle(bool title)
        {
            bool visible=!title && edge<4.3f;
            if(cradle.gameObject.activeSelf!=visible)cradle.gameObject.SetActive(visible);
            if(!visible)return;
            float radius=Mathf.Clamp(.93f+edge*.16f,1,1.59f);
            float t=motion?G.Ticks/30f:0;
            float gap=Mathf.Max(.03f,anchor.y-.51f*edge-.20f);
            cradle.position=new V(padCenter.x,0,padCenter.z);
            cradle.localScale=new V(radius,Mathf.Clamp01((4.35f-edge)*3),radius);
            suspensionRing.localPosition=V.up*(.226f+gap*(.47f+.13f*Mathf.Sin(3.5f*t)));
            suspensionRing.localRotation=Q.Euler(0,t*79+kick*14,0);
            if(litSkin!=coating){
                litSkin=coating;
                string paint=coatings[coating];
                rotatingBulbs.sharedMaterial=gasLight.sharedMaterial=Art.Paint(paint,true);
                column.GetComponent<Renderer>().sharedMaterial=Art.Haze(paint,.63f,true);
                hotbed.GetComponent<Renderer>().sharedMaterial=Art.Haze(paint,.8f,true);
            }
            column.localPosition=V.up*(.21f+gap*.5f);
            column.localScale=new V(.77f+.14f*Mathf.Sin(t*5),gap*1.71f,1);
            hotbed.localPosition=V.up*.233f;
            hotbed.localScale=new V(1.48f,.76f+(flashes?hitCompress*4:0),1);
            column.rotation=hotbed.rotation=lens.transform.rotation;
        }
    }
}
