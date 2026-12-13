using UnityEngine;
using UnityEngine.InputSystem;
using Touches=UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase=UnityEngine.InputSystem.TouchPhase;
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
        bool spawned;
        bool findCore,zoomTouch;
        bool Direct=>!usingPad && !mobile && pointMode;
        bool Buttons=>mobile || Direct;
        bool freeLook=>!usingPad && !Buttons;
        Vector2 screenCenter=>new Vector2(Screen.width*.5f,Screen.height*.5f);
        void Spawn()
        {
            spawned=true;
            feet=new V(.3f,0,RangeRun.PadZ-5.65f);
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
        static readonly Bounds[] towers=TowerBounds();
        static Bounds[] TowerBounds()
        {
            var result=new Bounds[8];int n=0;
            for(int i=-1;i<=1;i+=2)
            {
                result[n++]=new Bounds(new V(19*i,0,37*i),new V(3.52f,8,2.44f));
                result[n++]=new Bounds(new V(-24*i,0,37*i),new V(3.52f,8,2.44f));
                result[n++]=new Bounds(new V(37*i,0,-19*i),new V(2.44f,8,3.52f));
                result[n++]=new Bounds(new V(37*i,0,24*i),new V(2.44f,8,3.52f));
            }
            return result;
        }
        static bool NearTower(V p)
        {
            foreach(var tower in towers)if(tower.SqrDistance(p)<.49f)return true;
            return false;
        }
        void Constrain()
        {
            KeepOutside(padCenter.x,padCenter.z,BodyRadius,BodyRadius);
            KeepOutside(RangeRun.MachineX,RangeRun.MachineZ,1.35f,1.23f);
            foreach(var tower in towers)KeepOutside(tower.center.x,tower.center.z,tower.extents.x,tower.extents.z);
            feet.x=Mathf.Clamp(feet.x,-Wall,Wall);
            feet.z=Mathf.Clamp(feet.z,-Wall,Wall);
        }
        void Walk(Vector2 input,bool sprint,bool jump,bool zoom,float dt)
        {
            input=Vector2.ClampMagnitude(input,1);
            bool run=sprint && !zoom && input.sqrMagnitude>.01f;
            V goal=Q.Euler(0,yaw,0)*new V(input.x,0,input.y)*(zoom?3.6f:run?10.5f:6.1f);
            if(run)goal*=G.SprintBonus(V.Dot(goal,landingSpot-feet)>0);
            if(jump && feet.y==0)lift=7.1f*G.JumpBonus;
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
                if(Guiding && AtMachine){
                    // Stop within the marked circle even on a slow frame.
                    velocity=V.zero;break;
                }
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
        // Use the larger of the two side cutouts, including after a phone is rotated.
        float padding=>Mathf.Max(24,Mathf.Max(Screen.safeArea.xMin,Screen.width-Screen.safeArea.xMax)*720f/Screen.height+10);
        bool leftFire;
        Vector2 ThumbPoint(float x,float y)=>new Vector2(leftFire?frameWidth-x:x,y);
        Vector2 MovePad=>ThumbPoint(padding+106,484);
        Vector2 FirePad=>ThumbPoint(frameWidth-padding-100,482);
        Vector2 JumpPad=>ThumbPoint(frameWidth-padding-225,leftFire?500:525);
        Vector2 ZoomPad=>ThumbPoint(frameWidth-padding-60,367);
        Vector2 FindPad=>ThumbPoint(frameWidth-padding-164,372);
        bool OnButtons(Vector2 p)
        {
            float width=frameWidth,x=padding;
            return (p.x>width-x-157 && p.y<84) || (p.x>width-x-227 && p.y>600)
                || (p.x<x+211 && p.y>553) || (Mathf.Abs(p.x-width*.5f)<160 && p.y>626);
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
                else if((leftFire?frameWidth-pos.x:pos.x)<frameWidth*.44f && moveFinger<0){moveFinger=id;stickHome=pos;}
                else if(lookFinger<0)lookFinger=id;
                return;
            }
            if(id==moveFinger)stick=Vector2.ClampMagnitude((pos-stickHome)/76f,1.3f);
            if(id==lookFinger || id==fireFinger)swipe+=new Vector2(delta.x,-delta.y)*.148f;
        }
        void PlayInput(float dt,out bool fire)
        {
            pointer=screenCenter;
            if(usingPad){PadPlay(dt,out fire);return;}
            var kb=Keyboard.current;
            int Held(Key a,Key b)=>kb!=null && (kb[a].isPressed || kb[b].isPressed)?1:0;
            Vector2 move=new Vector2(Held(Key.D,Key.RightArrow)-Held(Key.A,Key.LeftArrow),
                Held(Key.W,Key.UpArrow)-Held(Key.S,Key.DownArrow));
            bool sprint=Held(Key.LeftShift,Key.RightShift)!=0;
            bool jump=Pressed(Key.Space);
            var mouse=Mouse.current;
            bool zoom=mouse!=null && mouse.rightButton.isPressed;
            bool clicked=mouse!=null && mouse.leftButton.wasPressedThisFrame;
            fire=clicked || (mouse!=null && mouse.leftButton.isPressed);
            if(mobile)
            {
                swipe=Vector2.zero;
                touchJump=false;
                float scale=720f/Screen.height;
                for(int i=0;i<Touches.activeTouches.Count;i++)
                {
                    var f=Touches.activeTouches[i];
                    Vector2 p=f.screenPosition*scale;
                    Finger(f.touchId,f.phase,new Vector2(p.x,720-p.y),new Vector2(f.delta.x,-f.delta.y)*scale);
                }
                if(Touches.activeTouches.Count==0){fireFinger=moveFinger=lookFinger=-1;stick=Vector2.zero;}
                move+=new Vector2(stick.x,-stick.y);
                sprint|=stick.sqrMagnitude>1.12f;
                jump|=touchJump;zoom=zoomTouch;fire=fireFinger>=0;
                Turn(swipe,zoom);
            }
            else if(mouse!=null)
            {
                if(Direct)
                {
                    pointer=mouse.position.ReadValue();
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
                        if(clicked)BrassCapture();
                        fire=false;
                    }
                }
#endif
                if(looking && Time.unscaledTime-opened>.075f)
                    Turn(mouse.delta.ReadValue()*.1f,zoom);
                if(fire && clicked)pendingFire=true;
            }
            if(Pressed(Key.F))findCore=true;
            if(Pressed(Key.E))drive=true;
            Walk(move,sprint,jump,zoom,dt);
        }
    }
}
