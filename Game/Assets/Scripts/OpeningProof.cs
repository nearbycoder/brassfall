#if BRASS_CAPTURE
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static Brassfall.RangeRun;

namespace Brassfall
{
    public partial class Session
    {
        // Check the impulse at both edges on all sides. Measure in world space
        // with camera movement off so camera recoil cannot satisfy the test.
        IEnumerator ReboundTest()
        {
            motion=true;cameraShake=0;
            int cases=0;
            float smallest=10,largest=0;
            for(int side=0;side<4;side++)foreach(int rate in new[]{30,60,120})
            for(int sign=-1;sign<=1;sign+=2){
                Show(Page.Starter);StartWith(0);DrawView(0);
                feet=OnFloor(padCenter)+sideTurn[side]*V.back*5;
                findCore=true;DrawView(0);
                Point expected=new Point(G.Center.X+sign*129,G.Center.Y-105);
                Point p=AimPoint(At(expected,side));
                Check(p.Near(expected.X,expected.Y,2) && hitSide==side,"wrong contact "+p.X+"/"+expected.X+" side "+side);
                Q still=lens.transform.rotation;
                V normal=inward;
                record.Tick(p.X,p.Y,true,false);
                Check(G.Hits==1 && G.Bulls==0 && V.Dot(shiftSpeed,normal)>0,"missing impact force");
                Check(twistSpeed.y*sign<0,"wrong turn at "+side+"/"+sign);
                float peak=0,reverse=0,angle=0;
                for(int i=0;i<rate;i++){
                    DrawView(1f/rate);
                    peak=Mathf.Max(peak,V.Dot(offset,normal));reverse=Mathf.Min(reverse,V.Dot(offset,normal));
                    angle=Mathf.Max(angle,tilt.magnitude);
                    Check(Q.Angle(still,lens.transform.rotation)<.08f,"camera shake when disabled");
                    Check(V.Distance(At(G.Mark,side),marks[side].position)<.0001f,"mark drift");
                }
                Check(peak>.06f && reverse<-.01f && angle>2 && tilt.magnitude<.08f && offset.magnitude<.002f,"insufficient kick or damping");
                smallest=Mathf.Min(smallest,peak);largest=Mathf.Max(largest,peak);
                cases++;
                if(cases%4==0)yield return null;
            }
            Check(largest-smallest<.023f,"frame-rate dependent displacement");
            Debug.Log("REBOUND VERIFIED "+cases+" trials, peak inward "+smallest+" to "+largest+" m, no camera motion");
            Application.Quit();
        }

        IEnumerator InventoryTest()
        {
            foreach(int growth in new[]{1,14,18,43,82,102}){
                var source=Record.Read(File.ReadAllBytes(Path.Combine(Flag("INPUT"),"start"+growth.ToString("000")+".dat")));
                Check(source!=null && source.Game.Growth==growth,"inventory input");
                SetRecord(source);Show(Page.Play);DrawView(0);world.SettleWeather();
                hasSave=true;
                if(growth==GrowthCount && G.Chips>0){
                    // The moment log is taken before walking in for the last chip.
                    LocateVendor();
                    for(int i=0;i<300 && !Serving;i++){
                        MoveTo(waypoint);
                        if(!TryArrival())record.Tick(0,0,false,true);
                        DrawView(FrameStep);
                    }
                    Check(Serving,"last chip visit");
                    FitStock();
                }
                Show(Page.Pause);yield return Shot("pause"+growth);
                int prior=record.Save().Length,ticks=G.Ticks;
                Show(Page.Loadout);
                Check(page==Page.Loadout && !Serving && !G.AtVendor,"loadout opened a shop");
                yield return Shot("stats"+growth);
                LoadTab(1);
                yield return Shot("active"+growth);
                if(activeCount>0){
                    Check(activeCursor==0,"bad selection");
                    for(int j=0;j<activeCount;j++){
                        Check(activeCursor==j && G.ActiveMod(activeMods[j]),"bad active mod #"+j);
                        LoadoutInput(1,0,false,false);
                    }
                    LoadoutInput(-2,0,false,false);
                    Check(Leaf==LeafCount-1,"wrap to last page");
                    if(growth==102)yield return Shot("finalPage");
                }
                LoadTab(2);
                yield return Shot("shelves"+growth);
                int owned=0;
                for(int k=0;k<Shelves;k++){
                    SetShelf(k);
                    if(G.ShelfCount(k)>0)Check(G.Owns(k*12+selection),"missing fitted card");
                    for(int j=0;j<12;j++){
                        if(G.Owns(k*12+selection))owned++;
                        LoadoutInput(1,0,false,false);
                    }
                }
                Check(owned==G.Fitted,"missing purchases");
                SetShelf(G.Gun);
                yield return Shot("owned"+growth);
                LoadTab(3);
                yield return Shot("perks"+growth);
                Check(record.Save().Length==prior && G.Ticks==ticks && !G.AtVendor,"changed save while reading");
                Show(Page.Pause);back=Page.Pause;Show(Page.Map);yield return Shot("growth"+growth);
                Debug.Log("INVENTORY "+growth+" ranks "+G.Ranks+" mods "+owned+" active "+activeCount);
            }
            Check(G.Fitted==216 && activeCount==120,"all-mod coverage");
            Debug.Log("INVENTORY VERIFIED six loadouts, 120 active effects across 216 designs");
            Application.Quit();
        }

        // Track a delayed, imperfect screen observation, keeping the stick's
        // angular velocity bounded. Each profile walks in, buys, backs away
        // and returns to the target without setting its position.
        IEnumerator OpeningProfiles()
        {
            float[] first=new float[30],five=new float[30];
            int fewest=int.MaxValue,least=216;
            int totalHits=0,totalShots=0,totalMarks=0;
            for(int sample=0;sample<30;sample++){
                motion=sample%7!=6;
                cameraShake=sample%3==0?0:1;
                int starter=sample%3;
                Show(Page.Starter);StartWith(starter);DrawView(0);
                int lag=3+sample%9+(sample/10)*3;
                // About 0.25 to 2.1 degrees of pointing error at the spawn.
                // Include larger swipes, late corrections, and pauses between bursts.
                float error=.025f+.015f*(sample%5)+.061f*(sample/10);
                int visit=(12+sample%19)*Hz;
                int next=(5+sample%8)*Hz;
                V home=feet,observed=mark.position;
                int last=0;
                int arrivals=0;
                int budget=30*300;
                int gun=starter;
                bool chose=false;
                while(G.Growth<=5){
                    Check(G.Ticks<budget,"opening timeout #"+sample+" at "+G.Growth+" marks "+G.Bulls);
                    if(!Guiding && G.State==Phase.Active && G.Ticks>=next && (G.Chips>0 || G.Stock>0))
                        Show(Page.Workshop);
                    if(Guiding && !Serving){
                        MoveTo(waypoint);
                        if(!TryArrival()){
                            DrawView(0);
                            var release=Sight(screenCenter);
                            record.Tick(release.X,release.Y,false,true);
                        }
                    }
                    if(Serving){
                        if(arrivals==0)first[sample]=G.Ticks/30f;
                        arrivals++;
                        if(G.Mode!=sample%4)SetSpecialty(sample%4);
                        next=G.Ticks+visit;
                        FitStock();
                        observed=mark.position;
                        continue;
                    }
                    if(!Guiding){
                        if(G.State==Phase.Active && G.Growth<=5 && G.MaxGun>2 && !chose &&
                            (sample%2==0 || G.Growth>=5)){
                            Check(HasNewGun,"unlock did not highlight armory");
                            Show(Page.Locker);
                            Check(previewGun==G.MaxGun,"new issue not on display");
                            gun=previewGun;EquipPreview();
                            Check(G.Gun==gun && !HasNewGun && page==Page.Play,"cannot take new issue");
                            chose=true;
                        }
                        MoveTo(home);
                        if(last==0 || G.Ticks-last>=lag){
                            last=G.Ticks;
                            float slip=(last/lag+sample)%7==0?error*3.1f:error;
                            observed=mark.position+new V(Mathf.Sin(sample+last*.07f),Mathf.Cos(last*.09f))*slip;
                        }
                        float y=yaw,q=pitch;
                        LookAt(observed);
                        yaw=Mathf.MoveTowardsAngle(y,yaw,5.5f);
                        pitch=Mathf.MoveTowardsAngle(q,pitch,4.5f);
                        DrawView(0);
                        Point p=Sight(screenCenter);
                        bool held=sample<10 || G.Ticks%140<137-sample;
                        record.Tick(p.X,p.Y,G.State==Phase.Active && held,true);
                    }
                    DrawView(FrameStep);
                    if(G.Ticks%400==0)yield return null;
                }
                five[sample]=G.Ticks/30f;
                fewest=Math.Min(fewest,G.Ranks);least=Math.Min(least,G.Fitted);
                totalHits+=G.Hits;totalShots+=G.Shots;totalMarks+=G.MarkHits;
                Check(G.Gun==gun && G.MaxGun==5 && G.Ranks>0 && G.Fitted>0 && first[sample]>0 && first[sample]<30,"empty loadout "+sample);
                var loaded=Record.Read(record.Save());
                Check(loaded!=null && loaded.Game.Ranks==G.Ranks && loaded.Game.Fitted==G.Fitted && loaded.Game.Gun==G.Gun && loaded.Game.Mode==G.Mode,"lost loadout "+sample);
                Debug.Log("OPENING "+sample+" lag "+lag+" starter "+Guns[starter]+" to "+Guns[gun]+" first "+first[sample]+" five "+five[sample]+
                    " visits "+arrivals+" ranks "+G.Ranks+" mods "+G.Fitted+" marked "+G.MarkHits+" hits "+G.Hits+"/"+G.Shots);
                if(sample==1 || sample==29)yield return Shot("opening"+sample);
                yield return null;
            }
            Array.Sort(first);Array.Sort(five);
            Debug.Log("OPENINGS VERIFIED 30 first purchase range "+first[0]+"-"+first[29]+"s, median "+((first[14]+first[15])*.5f)+"s, five cubes "+five[0]+"-"+five[29]+"s, median "+((five[14]+five[15])*.5f)+"s. At least "+fewest+" ranks and "+least+" mods. "+totalHits+"/"+totalShots+" hits ("+totalMarks+" marked)");
            Application.Quit();
        }
    }
}
#endif
