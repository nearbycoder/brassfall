using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace Brassfall
{
    public partial class Session
    {
        // Coordinates are in yard meters. Neither movement nor mouse look uses the target heading.
        const float Wall=44.8f,EyeHeight=1.68f;
        V feet,velocity;
        float yaw,pitch,lift,pace,landing,runBlend;
        int spawnLevel;
        bool findCore,zoomTouch;
        bool Direct=>!mobile && pointMode;
        bool Buttons=>mobile || Direct;
        bool freeLook=>!Buttons;
        Vector2 screenCenter=>new Vector2(Screen.width*.5f,Screen.height*.5f);
        void Spawn()
        {
            spawnLevel=G.Level;
            feet=new V(1.6f,0,front-8.05f-edge*.105f);
            velocity=V.zero;
            yaw=pitch=lift=pace=landing=runBlend=bob=aim=0;
            findCore=true;
        }
        void LookAt(V target)
        {
            V d=target-eye;
            yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
            pitch=Mathf.Clamp(-Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg,-89,89);
        }
        void Turn(Vector2 delta,bool zoom)
        {
            float s=sensitivity*(zoom?aimSpeed:1);
            yaw=Mathf.Repeat(yaw+delta.x*s+180,360)-180;
            pitch=Mathf.Clamp(pitch-delta.y*s*(invert?-1:1),-89,89);
        }
        // Push out on the shallower axis. Preserve the tangent for sliding along edges.
        void KeepOutside(float x,float z,float hx,float hz)
        {
            float dx=feet.x-x,dz=feet.z-z;
            float px=hx-Mathf.Abs(dx),pz=hz-Mathf.Abs(dz);
            if(px<=0 || pz<=0)return;
            if(px<pz){feet.x+=Mathf.Sign(dx)*px;if(velocity.x*dx<0)velocity.x=0;}
            else {feet.z+=Mathf.Sign(dz)*pz;if(velocity.z*dz<0)velocity.z=0;}
        }
        float BodyRadius=>-front+.67f;
        void Constrain()
        {
            KeepOutside(anchor.x,anchor.z,BodyRadius,BodyRadius);
            // Eight light towers inside the concrete perimeter, in the same layout as Scenery.
            for(int i=-1;i<=1;i+=2)
            {
                KeepOutside(19*i,37*i,1.76f,1.22f);
                KeepOutside(-24*i,37*i,1.76f,1.22f);
                KeepOutside(37*i,-19*i,1.22f,1.76f);
                KeepOutside(37*i,24*i,1.22f,1.76f);
            }
            feet.x=Mathf.Clamp(feet.x,-Wall,Wall);
            feet.z=Mathf.Clamp(feet.z,-Wall,Wall);
        }
        void Walk(Vector2 input,bool sprint,bool jump,bool zoom,float dt)
        {
            input=Vector2.ClampMagnitude(input,1);
            bool run=sprint && !zoom && input.sqrMagnitude>.01f;
            V goal=Q.Euler(0,yaw,0)*new V(input.x,0,input.y)*(zoom?3.6f:run?10.5f:6.1f);
            if(jump && feet.y==0)lift=7.1f;
            V old=feet;
            // Substeps keep the smallest core and the tower legs solid during a long frame.
            int steps=Mathf.Max(1,Mathf.CeilToInt(dt*90));
            float step=dt/steps;
            for(int i=0;i<steps;i++){
                velocity=V.MoveTowards(velocity,goal,(feet.y>0?26:66)*step);
                feet+=velocity*step;
                lift-=21*step;feet.y+=lift*step;
                if(feet.y<=0){if(lift< -3)landing=1;feet.y=lift=0;}
                Constrain();
            }
            V moved=feet-old;moved.y=0;
            float speed=moved.magnitude/Mathf.Max(.001f,dt);
            pace=Mathf.MoveTowards(pace,motion && feet.y==0?Mathf.Clamp01(speed/6):0,dt*10);
            landing=Mathf.MoveTowards(landing,0,dt*5);
            runBlend=Mathf.MoveTowards(runBlend,motion && run && speed>5?1:0,dt*6);
            bob=Mathf.Repeat(bob+Mathf.Min(19*dt,moved.magnitude*2.2f),Mathf.PI*4);
            aim=Mathf.MoveTowards(aim,zoom?1:0,dt*7);
        }
        int moveFinger=-1,lookFinger=-1,fireFinger=-1;
        Vector2 stickHome,stick,swipe;
        bool touchJump;
        float frameWidth=>720f*Screen.width/Screen.height;
        float padding=>Mathf.Max(24,Screen.safeArea.xMin*720f/Screen.height+10);
        Vector2 FirePad=>new Vector2(frameWidth-padding-100,482);
        Vector2 JumpPad=>FirePad+new Vector2(-125,43);
        Vector2 ZoomPad=>FirePad+new Vector2(40,-115);
        Vector2 FindPad=>FirePad+new Vector2(-64,-110);
        bool OnButtons(Vector2 p)
        {
            float width=frameWidth,x=padding;
            return (p.x>width-x-157 && p.y<84) || (p.x>width-x-227 && p.y>600)
                || (p.x<x+211 && p.y>614) || (Mathf.Abs(p.x-width*.5f)<160 && p.y>626);
        }
        void ClearHands()
        {
            fireFinger=moveFinger=lookFinger=-1;
            stick=swipe=Vector2.zero;
            touchJump=zoomTouch=false;
        }
        // Design coordinates have the origin at the upper left. Fingers keep their role when crossing the screen.
        void Finger(int id,TouchPhase phase,Vector2 pos,Vector2 delta)
        {
            if(phase==TouchPhase.Ended || phase==TouchPhase.Canceled)
            {
                if(moveFinger==id){moveFinger=-1;stick=Vector2.zero;}
                if(lookFinger==id)lookFinger=-1;
                if(fireFinger==id)fireFinger=-1;
                return;
            }
            if(phase==TouchPhase.Began)
            {
                if(OnButtons(pos))return;
                if(Vector2.Distance(pos,FirePad)<71 && fireFinger<0){fireFinger=id;pendingFire=true;}
                else if(Vector2.Distance(pos,JumpPad)<52)touchJump=true;
                else if(Vector2.Distance(pos,ZoomPad)<48)zoomTouch=!zoomTouch;
                else if(Vector2.Distance(pos,FindPad)<48)findCore=true;
                else if(pos.x<frameWidth*.44f && moveFinger<0){moveFinger=id;stickHome=pos;}
                else if(lookFinger<0)lookFinger=id;
                return;
            }
            if(id==moveFinger)stick=Vector2.ClampMagnitude((pos-stickHome)/76f,1.3f);
            if(id==lookFinger || id==fireFinger)swipe+=new Vector2(delta.x,-delta.y)*.148f;
        }
        void PlayInput(float dt,out bool fire)
        {
            Vector2 move=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
            bool sprint=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
            bool jump=Input.GetKeyDown(KeyCode.Space);
            bool zoom=Input.GetMouseButton(1);
            fire=Input.GetMouseButton(0) || Input.GetMouseButtonDown(0);
            pointer=screenCenter;
            if(mobile)
            {
                swipe=Vector2.zero;
                touchJump=false;
                float scale=720f/Screen.height;
                for(int i=0;i<Input.touchCount;i++)
                {
                    Touch f=Input.GetTouch(i);
                    Vector2 p=f.position*scale;
                    Finger(f.fingerId,f.phase,new Vector2(p.x,720-p.y),new Vector2(f.deltaPosition.x,-f.deltaPosition.y)*scale);
                }
                if(Input.touchCount==0){fireFinger=moveFinger=lookFinger=-1;stick=Vector2.zero;}
                move+=new Vector2(stick.x,-stick.y);
                sprint|=stick.sqrMagnitude>1.12f;
                jump|=touchJump;zoom=zoomTouch;fire=fireFinger>=0;
                Turn(swipe,zoom);
            }
            else
            {
                if(Direct)
                {
                    pointer=Input.mousePosition;
                    Vector2 p=pointer*(720f/Screen.height);
                    if(OnButtons(new Vector2(p.x,720-p.y)))fire=false;
                }
                bool looking=!Direct || zoom;
#if UNITY_WEBGL && !UNITY_EDITOR
                if(freeLook && !webCaptured)
                {
                    // Embedded players can deny pointer lock. Right-drag still turns the camera.
                    looking=zoom;
                    if(BrassPointer()==0){
                        if(Input.GetMouseButtonDown(0))BrassCapture();
                        fire=false;
                    }
                }
#endif
                if(looking && Time.unscaledTime-opened>.075f)
                    Turn(new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y")),zoom);
                if(fire && Input.GetMouseButtonDown(0))pendingFire=true;
            }
            if(Input.GetKeyDown(KeyCode.F))findCore=true;
            if(Input.GetKeyDown(KeyCode.E))drive=true;
            Walk(move,sprint,jump,zoom,dt);
        }
    }
}
