using System;
using Brassfall;

// An input-only comparison. These runs isolate incentives and do not simulate walking to a drop.
class OrderStudy
{
    static void Check(bool condition,string reason){if(!condition)throw new Exception(reason);}
    static void Main()
    {
        for(int mode=0;mode<5;mode++)Play(mode);
    }
    static void Play(int mode)
    {
        var r=new Record();var g=r.Game;
        string actor=new[]{"Marks only","Supplies","Orders","Delayed","One missed"}[mode];
        int[] order={0,1,3,5,4,2,6,7},bySlot=new int[3];
        int earned=0,first=0,last=0,gap=0,actions=0,ranks=0,sweeps=0,lastStamp=0,firstStamp=0,early=0;
        int supplies=0,opening=0,recoveredOrders=0;
        var p=g.Mark;
        var rng=new Random(38);
        Check(g.Stamps==0 && g.InkTier==0,"free ink");
        while(g.State!=Phase.Complete){
            Check(g.Ticks<240*1800,"timeout");
            if(g.State==Phase.Clear){
                if(g.Overtime && g.Stamped(2))recoveredOrders++;
                if(g.RoundStamps==3){
                    sweeps++;
                    if(lastStamp-opening<g.RoundTicks/2)early++;
                }
                for(int i=0;i<3;i++)if(g.Stamped(i)){bySlot[i]++;earned++;}
                Check(g.Stamps==earned && g.RoundPeak>0 && g.RoundPeak<=g.MaxHp/g.Layers+.01,"invalid result");
                Check(r.Command(8) && g.Stamps==earned,"reward on advance");
                if(g.State==Phase.Draft)Check(r.Command(8) && g.Stamps==earned,"reward on draft");
                if(g.State!=Phase.Complete)Check(g.OrderMask==0 && g.RoundPeak==0,"uncleared orders");
                opening=g.Ticks;
                continue;
            }
            if(g.RoundTicks==0 || g.Ticks%180==0){
                int old=ranks;
                foreach(int i in order)while(r.Command(i))ranks++;
                if(old!=ranks){
                    actions++;
                    if(first==0)first=g.Ticks;
                    gap=Math.Max(gap,g.Ticks-last);
                    last=g.Ticks;
                }
            }
            int before=g.Stamps;
            if(mode!=3 || g.Ticks%14==0){
                bool hunt=mode==4 && g.Overtime && !g.Stamped(2) || mode==1 || mode>=2 && !g.Stamped(1) && (g.Level%5==2 || g.Level%5==4 && !g.Airstrike);
                p=g.State==Phase.Interlock?g.Lock(g.Links):hunt && g.HasCache?g.Cache:g.Mark;
                if(mode==3)p=new Point(p.X+rng.Next(-35,36),p.Y+rng.Next(-35,36));
            }
            r.Tick(p.X,p.Y,true,true);
            if(mode>=2 && (mode!=4 || g.Level==1 || g.Layer>0) && g.Landed && !g.Stamped(2))Check(r.Command(Record.Collect),"collection");
            if(g.Stamps>before){
                if(firstStamp==0)firstStamp=g.Ticks;
                lastStamp=g.Ticks;
                if(g.Level==1 && g.Stamps==1)Check(Record.Read(r.Save()).Game.OrderMask==g.OrderMask,"live order replay");
            }
            supplies=g.Caught;
        }
        var loaded=Record.Read(r.Save()).Game;
        Check(loaded.Stamps==earned && loaded.InkTier==g.InkTier && loaded.BestHit==g.BestHit,"campaign replay");
        Check(last>=60*1800 && ranks==144,"rank bypass");
        Console.WriteLine("{0}: stamps {1} ({2}) | sweeps {3}, before halfway {4} | first stamp {5:F1}s | first buy {6:F1}s | {7} shopping visits, longest gap {8:F1}s | last {9:F2}m | finish {10:F2}m | supplies {11}, salvage {12} | ink {13}",
            actor,earned,string.Join("/",bySlot),sweeps,early,firstStamp/30.0,first/30.0,actions,gap/30.0,last/1800.0,g.Ticks/1800.0,supplies,g.Recovered,g.InkTier);
        if(mode==4)Check(earned==90 && recoveredOrders==16 && g.Recovered==71,"overtime recovery");
        if(mode==2)Check(earned==90 && g.InkTier==7,"orders out of reach");
    }
}
