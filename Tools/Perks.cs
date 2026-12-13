using System;
using System.Threading.Tasks;
using Brassfall;
using static Playtest;

class Sweep
{
    static void Main()
    {
        var times=new double[243];var last=new double[243];
        Parallel.For(0,243,new ParallelOptions{MaxDegreeOfParallelism=5},index=>{
            var r=new Record();var g=r.Game;
            r.Command(14);
            while(g.State!=Phase.Complete){
                Require(g.Ticks<220*1800,"stalled path "+index);
                if(g.State==Phase.Active){
                    if(g.MaxGun>=4 && g.Gun!=4)Require(r.Command(16),"switch");
                    if(g.Ticks%60==0 && (g.Stock>0 || g.Chips>0 || g.PendingPerks>0)){
                        int was=g.Ranks;
                        Visit(r,1,index);
                        if(was!=g.Ranks)last[index]=g.Ticks/1800.0;
                    }
                }
                var p=g.HasCache?g.Cache:g.Mark;
                r.Tick(p.X,p.Y,true,true);
                if(g.Landed)r.Command(Record.Collect);
            }
            for(int slot=0;slot<5;slot++)Require(g.PerksTaken[slot]==3*slot+(index/(int)Math.Pow(3,slot))%3,"wrong perk");
            times[index]=g.Ticks/1800.0;
            Require(g.Ranks==144 && g.Fitted==216 && g.Growth==102 && g.Chips==0 && times[index]>=42,
                "skipped progression on perk route "+index);
        });
        Array.Sort(times);Array.Sort(last);
        Console.WriteLine("243 perk combinations | earliest max cash ranks {0:F2}m | full loadouts | finish {1:F2}–{2:F2}m",last[0],times[0],times[242]);
    }
}
