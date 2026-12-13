using System;
using Brassfall;
using static Playtest;

// Compare optional work-order goals without charging travel time to the economy.
class OrderStudy
{
    static void Main(){for(int mode=0;mode<5;mode++)Play(mode);}
    static void Play(int mode)
    {
        var r=new Record();var g=r.Game;
        string actor=new[]{"Marks only","Supplies","Orders","Delayed","One missed"}[mode];
        int completed=0,first=0,sweeps=0,overtime=0;
        int[] bySlot=new int[3];
        var p=g.Mark;var rng=new Random(38);
        Require(g.Stamps==0 && g.InkTier==0,"free ink");
        while(g.State!=Phase.Complete){
            Require(g.Ticks<240*1800,"timeout");
            if(g.State==Phase.Active && (g.Ticks%360==0 || g.GrowthTicks==0))Visit(r);
            int before=g.Stamps,group=g.Level;
            if(mode!=3 || g.Ticks%14==0 || g.GrowthTicks==0){
                bool hunt=mode==4 && g.Overtime && !g.Stamped(2) || mode==1 || mode>=2 && !g.Stamped(1)
                    && (g.Level%5==2 || g.Level%5==4 && !g.Airstrike);
                p=hunt && g.HasCache?g.Cache:g.Mark;
                if(mode==3)p=new Point(p.X+rng.Next(-35,36),p.Y+rng.Next(-35,36));
            }
            r.Tick(p.X,p.Y,true,true);
            if(mode>=2 && (mode!=4 || g.Level==1 || g.Layer>0) && g.Landed && !g.Stamped(2))
                Require(r.Command(Record.Collect),"collection");
            if(g.Stamps>before && first==0)first=g.Ticks;
            if(g.State==Phase.Shatter && g.Rest==RangeRun.BurstTicks && g.Layer==g.Layers-1){
                if(g.Overtime && g.Stamped(2))overtime++;
                if(g.RoundStamps==3)sweeps++;
                for(int i=0;i<3;i++)if(g.Stamped(i)){bySlot[i]++;completed++;}
                Require(g.Stamps==completed && g.RoundPeak>0,"invalid work order");
            }
            if(group!=g.Level)Require(g.Stamps==completed && g.OrderMask==0 && g.RoundPeak==0,"work order rolled back");
        }
        Replay(r);
        Require(g.Ranks==144 && completed==g.Stamps,"accounting");
        Console.WriteLine("{0} | {1} stamps ({2}) | sweeps {3}, overtime {4} | first {5:F1}s | {6} supplies, {7} salvage | ink {8}",
            actor,completed,string.Join("/",bySlot),sweeps,overtime,first/30d,g.Caught,g.Recovered,g.InkTier);
        if(mode==4)Require(completed==90 && overtime>0,"overtime recovery");
        if(mode==2)Require(completed==90 && g.InkTier==7,"orders out of reach");
    }
}
