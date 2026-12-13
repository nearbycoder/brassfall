using System;
using System.Linq;
using System.Collections.Generic;
using Brassfall;

// Simulation-only inputs. Station samples model a visit without travel time.
// The Unity proof also walks, projects rays and uses the actual interaction gate.
static class Playtest
{
    public static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
    public static void Aim(Record r,bool held=true)
    {
        var p=r.Game.Mark;r.Tick(p.X,p.Y,held,true);
    }
    static readonly int[] order={0,1,3,5,4,2,6,7};
    public static void Visit(Record r,int mode=0,int choices=0)
    {
        var g=r.Game;
        Require(r.Visit(RangeRun.ConsoleX,RangeRun.ConsoleZ),"counter");
        if(mode!=g.Mode)Require(r.Command(Record.ModeBase+mode),"mode switch");
        while(g.FirstPerk>=0){
            int row=g.FirstPerk,choice=(int)(choices/Math.Pow(3,row))%3;
            Require(r.Command(Record.PerkBase+row*3+choice),"free perk");
        }
        while(g.Chips>0){
            int id=g.Suggest(g.Fitted%3);
            Require(id>=0 && r.Command(Record.ModBase+id),"stock exhausted before chips");
        }
        foreach(int j in order)while(r.Command(j)){}
        g.Leave();
    }
    public static void Arrive(Record r,int growth)
    {
        var g=r.Game;
        while(g.Growth<growth || g.State==Phase.Shatter){
            Require(g.State!=Phase.Complete && g.Ticks<300000,"growth timeout");
            if(g.State==Phase.Active && (g.Ticks%180==0 || g.GrowthTicks==0))Visit(r);
            Aim(r);
        }
    }
    public static void Replay(Record r)
    {
        var g=r.Game;var input=r.Save();var read=Record.Read(input);
        Require(read!=null,"replay rejected "+g.Growth);
        var v=read.Game;
        Require(!v.AtVendor && v.State==g.State && v.Ticks==g.Ticks && v.Growth==g.Growth &&
            v.Gun==g.Gun && v.Ammo==g.Ammo && v.Cash==g.Cash && v.Earned==g.Earned && v.Hp==g.Hp &&
            v.CubeMax==g.CubeMax && v.Skin==g.Skin && v.Fitted==g.Fitted && v.Chips==g.Chips && v.Mode==g.Mode &&
            v.Rank.SequenceEqual(g.Rank) && v.PerksTaken.SequenceEqual(g.PerksTaken) && v.Stamps==g.Stamps &&
            v.PulseCount==g.PulseCount && g.BestHit==v.BestHit && g.Shots==v.Shots && g.Hits==v.Hits &&
            g.Recovered==v.Recovered && v.Pinned==g.Pinned,"progress lost on reload");
        for(int i=0;i<RangeRun.DesignCount;i++)Require(g.Owns(i)==v.Owns(i),"mod mismatch "+i);
        // Saving mid-hold splits one repeated input. Reading folds it back
        // together. The normalized log must then be stable byte-for-byte.
        var folded=read.Save();var second=Record.Read(folded);
        Require(second!=null && folded.SequenceEqual(second.Save()),"noncanonical replay");
    }

    // Play three starters and each specialty at a bounded, repeatable aim error.
    public static void Run(int start,int gun,int mode,int interval,int error,bool rush=false)
    {
        var r=new Record();var g=r.Game;
        if(start>0)Require(r.Command(12+start),"starter");
        int next=0,firstOffer=0,firstChip=0,firstBreak=0,firstFive=0,last=0,visits=0;
        int chips=0,breaks=0,sheds=0,cycles=0,firstPurchase=0,gains=0,lastRank=0;
        bool[] ready=new bool[8];bool lift=false;
        var opportunities=new List<int>();var rng=new Random(1307);
        var p=g.Mark;
        g.OnCue=(cue,at,amount)=>{
            if(cue==Cue.Shed)sheds++;
            if(cue==Cue.Clear){
                breaks++;
                Require(g.Bulls>=g.Required && g.CubeHp<.1 && breaks==g.Growth,"skipped mark or cube");
                Require(g.Dropped==g.DropsThisCube,"chip skipped on shatter");
                if(breaks==1)firstBreak=g.Ticks;
                if(breaks==5)firstFive=g.Ticks;
            }
            if(cue==Cue.Grow){
                cycles++;
                Require(g.Integrity>.9999 && g.Growth==breaks+1,"invalid refill");
            }
        };
        while(g.State!=Phase.Complete){
            Require(g.Ticks<260*1800,"run timeout");
            if(g.State==Phase.Shatter){
                Require(!r.Command(8) && !r.Command(17),"shatter command");
                r.Tick(0,0,true,true);continue;
            }
            Require(g.State==Phase.Active && !g.AtVendor,"unexpected menu or active vendor");
            if(gun<=g.MaxGun && gun!=g.Gun)Require(r.Command(12+gun),"gun unavailable");
            if(g.Ticks>=next && (g.Chips>0 || g.PendingPerks>0 || g.Stock>0)){
                int n=g.Ranks;
                Visit(r,mode,102);
                if(g.Ranks>n)lastRank=g.Ticks;
                for(int i=0;i<ready.Length;i++)ready[i]=g.CanBuy(i);
                if(firstPurchase==0)firstPurchase=g.Ticks;
                next=g.Ticks+interval;
                visits++;
            }
            int before=g.Shots;
            if(rush || g.GrowthTicks==0 || g.Ticks%9==0){
                p=rush && g.HasCache?g.Cache:g.Mark;
                if(error!=0)p=new Point(p.X+rng.Next(-error,error+1),p.Y+rng.Next(-error,error+1));
            }
            r.Tick(p.X,p.Y,!lift,true);
            lift=rush && g.Gun==0 && g.Shots>before;
            if(g.Landed && rush)Require(r.Command(Record.Collect),"salvage");
            Require(g.Cash>=0 && g.Ammo>=0 && g.Ammo<=g.Capacity && g.Chips>=0,"negative inventory");
            Require(g.ChipsEarned>=chips && g.ChipsEarned<=216,"chip regression");
            bool opportunity=g.ChipsEarned>chips;
            if(opportunity && firstChip==0)firstChip=g.Ticks;
            chips=g.ChipsEarned;
            for(int j=0;j<ready.Length;j++){
                bool open=g.CanBuy(j);if(open && !ready[j])opportunity=true;ready[j]=open;
            }
            if(opportunity){
                if(firstOffer==0)firstOffer=g.Ticks;
                opportunities.Add(g.Ticks-last);last=g.Ticks;
                if(g.Ticks<=60*30)gains++;
            }
            if(g.Growth==5 && g.GrowthTicks==1){
                Require(g.MaxGun==5 && g.Ranks>=1 && g.ChipsEarned>=8,"flat opening");
                Replay(r);
            }
            if(g.Growth==50 && g.GrowthTicks==1)Replay(r);
        }
        opportunities.Sort();
        int p95=opportunities[opportunities.Count*95/100];
        Console.WriteLine("{0,-7} -> {1,-7} {2,-9} | first offer {3:F1}s, chip {4:F1}s, purchase {5:F1}s | cube 1 {6:F1}s, 5 {7:F1}s | first minute {8} opportunities | median {9:F1}s, p95 {10:F1}s, max {11:F1}s | {12} visits, {13} ranks, {14} mods | last rank {15:F1}m, finish {16:F1}m",
            RangeRun.Guns[start],RangeRun.Guns[gun],RangeRun.Sections[mode+6],firstOffer/30d,firstChip/30d,firstPurchase/30d,
            firstBreak/30d,firstFive/30d,gains,opportunities[opportunities.Count/2]/30d,p95/30d,opportunities.Last()/30d,
            visits,g.Ranks,g.Fitted,lastRank/1800d,g.Ticks/1800d);
        Require(g.Ranks==144 && g.ChipsEarned==216 && g.Fitted==216 && g.PerksTaken.All(i=>i>=0),"unfinished loadout");
        Require(breaks==102 && cycles==101 && sheds==204,"missing shells");
        Require(firstPurchase<=900 && firstChip<=900 && firstBreak<1200 && firstFive<30*180 &&
            gains>=8 && p95<=30*32 && opportunities.Last()<=30*75,"reward drought");
        Require(g.Ticks>=42*1800 && g.Ticks<=160*1800,"pacing outside target");
        Replay(r);
    }
}
