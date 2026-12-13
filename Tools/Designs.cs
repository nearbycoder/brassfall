using System;
using System.Collections.Generic;
using Brassfall;
using static Playtest;
using static Brassfall.RangeRun;

// Run each design against an equally expensive mod for a gun that is never
// used. This cancels the common 0.4% power bonus and keeps the same economy.
// Both branches use the same legal input stream starting at the fifth cube.
static class DesignsTest
{
    static byte[] Setup()
    {
        var r=new Record();
        r.Command(14);
        while(r.Game.Growth<5){
            Require(r.Game.Ticks<15000,"probe preparation");
            if(r.Game.State==Phase.Active && r.Game.Ticks%90==0){
                Require(r.Visit(ConsoleX,ConsoleZ),"counter");
                for(int i=0;i<3;i++)if(r.Game.Rank[i]<2)r.Command(i);
            }
            Aim(r);
        }
        Require(r.Game.Chips>=8 && r.Game.Fitted==0,"expected eight chips");
        return r.Save();
    }
    static Record Branch(byte[] log,int gun,int mode,int item)
    {
        var r=Record.Read(log);
        if(r.Game.Gun!=gun)Require(r.Command(12+gun),"test weapon");
        Require(r.Visit(ConsoleX,ConsoleZ),"test counter");
        if(mode!=0)Require(r.Command(Record.ModeBase+mode),"test mode");
        Require(r.Command(Record.ModBase+item),"cannot fit "+item);
        return r;
    }
    static string Effect(RangeRun a,RangeRun b)
    {
        if(a.Capacity!=b.Capacity)return "capacity";
        if(a.AimRadius!=b.AimRadius || a.Twin!=b.Twin || a.DoubleMark!=b.DoubleMark)return "target";
        if(a.Tempo!=b.Tempo || a.ReadyFraction!=b.ReadyFraction || a.Shots!=b.Shots ||
            a.Rapid!=b.Rapid || a.Charge!=b.Charge || a.Spin!=b.Spin)return "cadence";
        if(a.Ammo!=b.Ammo || a.Free!=b.Free || a.Reload!=b.Reload)return "ammo";
        if(a.Meter!=b.Meter || a.Fury!=b.Fury || a.FuryDuration!=b.FuryDuration)return "drive";
        if(a.Cash!=b.Cash || a.Earned!=b.Earned)return "payout";
        if(a.StreakLife!=b.StreakLife || a.StreakLeft!=b.StreakLeft || a.Streak!=b.Streak ||
            a.ChainCap!=b.ChainCap || a.LinkWindow!=b.LinkWindow || a.Bridges!=b.Bridges)return "chain";
        if(a.ModeMax!=b.ModeMax || a.ModeCharge!=b.ModeCharge || a.PowerHits!=b.PowerHits)return "mode";
        if(a.PulseCount!=b.PulseCount || a.Primed!=b.Primed || a.Airstrike!=b.Airstrike)return "trigger";
        if(a.SalvageTicks!=b.SalvageTicks || a.SalvageValue!=b.SalvageValue ||
            a.SupplyLeft!=b.SupplyLeft || a.HasCache!=b.HasCache)return "loot";
        if(a.JumpBonus!=b.JumpBonus || a.SprintBonus(true)!=b.SprintBonus(true) ||
            a.PickupReach!=b.PickupReach)return "movement";
        if(a.Forecast!=b.Forecast || a.Event!=b.Event)return "weather";
        if(a.Hp!=b.Hp || a.BestHit!=b.BestHit || a.HeatBonus!=b.HeatBonus)return "impact";
        return null;
    }
    static string Observe(byte[] save,int id,int style)
    {
        int section=id/ShelfSize;
        int gun=section<6?section:new[]{1,2,5,0,3,4}[style];
        int mode=section>=6 && section<10?section-6:style%4;
        var item=Branch(save,gun,mode,id);
        var neutral=Branch(save,gun,mode,(int)(gun==3?Mod.Beat:Mod.Plate));
        var a=item.Game;var b=neutral.Game;
        Require(a.ActiveMod(id) && !b.ActiveMod(gun==3?(int)Mod.Beat:(int)Mod.Plate) &&
            a.Power==b.Power && a.Chips==b.Chips,"unequal control "+id);
        for(int i=0;i<12000;i++){
            string result=Effect(a,b);
            if(result!=null)return result;
            if(a.Growth>=9 && i>3600)break;
            bool collect=style==0 || style==2 || style==4;
            bool late=style==2 || style==4;
            bool body=style==2 && (i%450<180) || style==3 && i%7==2;
            var at=body?a.Center:a.Mark;
            if(gun==3 && style>=1){
                int spread=style==1?119:149;
                at=new Point(a.Center.X+spread,a.Center.Y+(style==2?150:0));
            }
            if(collect && a.HasCache && i%37==1)at=a.Cache;
            bool act=style==0 || style==2 || style==4;
            bool fire=style!=3 || i%8!=0;
            if(gun==0 && style!=0)fire=i%15==0;
            if(gun==4 && style==1)fire=a.Charge<33;
            if(gun==5 && style==1 && i%95>=52)fire=false;
            item.Tick(at.X,at.Y,fire,act);neutral.Tick(at.X,at.Y,fire,act);
            if(collect && a.Landed && (!late || a.SalvageTicks<=100)){
                item.Command(Record.Collect);neutral.Command(Record.Collect);
            }
        }
        return null;
    }
    static void Main()
    {
        var baseline=Setup();
        var missing=new List<string>();
        var observations=new SortedDictionary<string,int>();
        foreach(var mod in Enum.GetValues(typeof(Mod))){
            int id=(int)mod;
            string change=null;
            for(int n=0;n<6 && change==null;n++)change=Observe(baseline,id,n);
            if(change==null){missing.Add(Designs[id].Name);continue;}
            if(!observations.ContainsKey(change))observations[change]=0;
            observations[change]++;
        }
        Console.WriteLine("Independent outcomes for "+(DesignCount-missing.Count)+"/"+DesignCount+" mods at matching base power");
        foreach(var t in observations)Console.Write(t.Key+" "+t.Value+"  ");
        Console.WriteLine();
        Require(missing.Count==0,"unobserved mod effects | "+string.Join(", ",missing));
    }
}
