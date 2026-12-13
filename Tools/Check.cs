using System;
using System.Linq;
using System.Security.Cryptography;
using Brassfall;
using static Playtest;

class Check
{
    static void Main()
    {
        Controls();
        BurstOnRelease();
        Legacy();
        Vendor();
        Loadouts();
        Run(0,0,0,600,19);
        Run(1,1,2,600,19);
        Run(2,2,3,600,19);
        Run(1,3,0,600,19);
        Run(2,4,1,60,0,true);
        Run(2,5,0,600,19);
        Console.WriteLine("Reforge simulation checks passed");
    }
    static void Controls()
    {
        var r=new Record();var g=r.Game;
        Require(g.Growth==1 && g.MaxGun==2 && g.Tempo==2 && g.Ammo==8 && g.Cost(0)==26,"starter");
        Require(!r.Command(8) && !r.Command(15) && !r.Command(17) && !r.Command(-1),"illegal skip");
        for(int i=0;i<5400;i++)r.Tick(999,999,false,true);
        Require(g.HeatBonus==0 && g.Cash==0 && g.Chips==0 && g.Growth==1,"idle payout");
        for(int i=0;i<90;i++)r.Tick(0,0,i%2==0,false);
        Require(g.Shots<=7,"tapping bypassed cooldown");
        var taps=new Record();var hold=new Record();
        for(int i=0;i<48;i++){
            Aim(taps,i%15==0);Aim(hold);
        }
        Require(taps.Game.Hp<hold.Game.Hp && taps.Game.Shots==hold.Game.Shots,"tap bonus");
        r=new Record();g=r.Game;
        for(int i=0;i<6000;i++){
            var c=g.Center;r.Tick(c.X,c.Y,true,false);
        }
        Require(g.Bulls==0 && g.Growth==1 && g.CubeHp>=.99 && g.State==Phase.Active,"mark gate");
        double cash=g.Cash;int chips=g.Chips;
        for(int i=0;i<180;i++)r.Tick(g.Center.X,g.Center.Y,true,false);
        Require(g.Cash==cash && g.Chips==chips,"zero-damage payout");
        while(g.State==Phase.Active && g.Ticks<7000)Aim(r);
        Require(g.State==Phase.Shatter && g.Bulls>=2,"break after marks");
        Replay(r);
        for(int i=0;i<RangeRun.BurstTicks;i++)r.Tick(0,0,true,false);
        Require(g.State==Phase.Active && g.Growth==2 && g.MaxGun==3 && g.Gun==0,"automatic growth");
    }
    static void BurstOnRelease()
    {
        var r=new Record();var g=r.Game;
        Require(r.Command(14),"burst starter");
        int peels=0,afterRelease=0,breaks=0;
        bool held=false;
        g.OnCue=(cue,at,value)=>{
            if(cue==Cue.Shed){peels++;if(!held)afterRelease++;}
            if(cue==Cue.Clear)breaks++;
        };
        while(g.Growth<4){
            Require(g.Ticks<15000,"released burst timeout");
            held=g.VolleyLeft==0;
            Aim(r,held);
        }
        Require(peels==6 && breaks==3 && afterRelease>0,"a follow-up after release missed a peel");
        Replay(r);
    }
    static byte[] Sign(byte[] a)
    {
        using(var sha=SHA256.Create())sha.ComputeHash(a,32,a.Length-32).CopyTo(a,0);
        return a;
    }
    static byte[] Prior(Record r,int version)
    {
        var current=r.Save();int header=version>=3?40:36;
        var old=new byte[current.Length-44+header];old[32]=(byte)version;
        Array.Copy(current,44,old,header,current.Length-44);
        return Sign(old);
    }
    static void Legacy()
    {
        for(int version=1;version<=4;version++){
            var legacy=new Record(version<3);
            var game=legacy.Game;
            game.Classic=version==1;
            for(int i=0;i<14000 && !game.CanBuy(0);i++)Aim(legacy);
            Require(legacy.Command(0),"old purchase");
            if(version==4)Require(legacy.Command(Record.PinBase+1),"old pin");
            var old=Prior(legacy,version);
            var modern=Record.Read(old);
            Require(modern!=null && modern.Game.Hp==game.Hp && modern.Game.Cash==game.Cash &&
                modern.Game.Rank[0]==1 && modern.Game.Gun==game.Gun && modern.Game.Ammo<=modern.Game.Capacity,
                "v"+version+" migration");
            Aim(modern);Replay(modern);
            var invalid=modern.Save();invalid[40]=255;invalid[41]=255;
            Require(Record.Read(Sign(invalid))==null,"invalid boundary");
        }
        // Reconstruct the actual rank-capped fifth-core route from the old rules.
        var r=new Record(false);var g=r.Game;
        bool testedLock=false,active=false,intermission=false,draft=false;
        while(!draft && g.Ticks<100000){
            if(g.State==Phase.Clear){
                if(g.Level==5){
                    var v=Record.Read(Prior(r,4));intermission=true;
                    Require(v.Game.Growth==18 && v.Game.PendingPerks==1 && v.Game.Gun==g.Gun,"clear transition");
                    Replay(v);
                }
                Require(r.Command(8),"old advance");
                if(g.State==Phase.Draft){
                    var v=Record.Read(Prior(r,4));draft=true;
                    Require(v.Game.Growth==18 && v.Game.PendingPerks==1 && v.Game.State==Phase.Active,"draft transition");
                    Visit(v);Replay(v);
                }
                continue;
            }
            if(g.Ticks%180==0 || g.RoundTicks==0)foreach(int i in new[]{0,1,3,5,4,2,6,7})while(r.Command(i)){}
            if(g.Level==5 && g.State==Phase.Interlock && !testedLock){
                var v=Record.Read(Prior(r,4));testedLock=true;
                Require(v.Game.Growth==14 && v.Game.State==Phase.Active && v.Game.Cash==g.Cash,"lock transition");Replay(v);
            }
            if(g.Level==5 && g.Ranks==25 && g.RoundTicks>=1800 && g.State==Phase.Active && g.Ammo>0 && !active){
                var v=Record.Read(Prior(r,4));active=true;var h=v.Game;
                Require(h.Hp==g.Hp && h.Ammo==g.Ammo && h.Gun==g.Gun && h.Cash==g.Cash && h.Rank.SequenceEqual(g.Rank)
                    && h.Stamps==g.Stamps && h.Chips>=24 && h.MaxGun==5 && h.Stock>0,"capped fifth core");
                Visit(v);Aim(v);Replay(v);
                Require(h.Ranks>25 && h.Fitted>=24,"stuck after migration");
            }
            var p=g.State==Phase.Interlock?g.Lock(g.Links):g.Mark;
            r.Tick(p.X,p.Y,true,true);if(g.Landed)r.Command(Record.Collect);
        }
        Require(active && draft && testedLock && intermission,"incomplete v4 coverage");
        Console.WriteLine("v1–v4 replay and active, locked, cleared and perk-pending fifth-core migrations passed");
    }
    static void Vendor()
    {
        var r=new Record();var g=r.Game;
        for(int j=0;j<750 && g.Chips==0;j++)Aim(r);
        Require(g.Stock>0 && g.Chips>0,"no first awards");
        int pick=g.Suggest(0);
        Require(!r.Visit(0,RangeRun.PadZ-5) && !r.Visit(float.NaN,0) && !r.Visit(RangeRun.ConsoleX,RangeRun.ConsoleZ+1.8f),"outside booth");
        Require(!r.Command(0) && !r.Command(Record.ModBase+pick) && !r.Command(Record.ModeBase+1) &&
            !r.Command(Record.PinBase) && !r.Command(Record.PerkBase) && !g.AtVendor,"remote upgrade");
        foreach(int cmd in new[]{8,17,0,Record.ModeBase+1,Record.ModBase+pick,Record.PinBase,Record.PerkBase,0x840000}){
            var b=r.Save();int end=b.Length;
            Array.Resize(ref b,end+4);BitConverter.GetBytes((1<<24)|cmd).CopyTo(b,end);
            Require(Record.Read(Sign(b))==null,"illegal log command "+cmd);
        }
        Require(r.Visit(RangeRun.ConsoleX+.65f,RangeRun.ConsoleZ-1.5f),"legitimate visit");
        Require(!r.Command(Record.ModBase+36) && !r.Command(Record.PerkBase),"future item");
        Require(r.Command(0) && r.Command(Record.PinBase+1) && r.Command(Record.ModeBase+2),"cash purchase");
        int balance=g.Chips;
        Require(r.Command(Record.ModBase+pick) && g.Chips==balance-1 && !r.Command(Record.ModBase+pick),"duplicate chip");
        Replay(r);
        Aim(r);Require(!g.AtVendor && !r.Command(Record.ModeBase+1),"walk away");
        var bad=r.Save();bad[44]^=1;Require(Record.Read(bad)==null,"modified record");
        r=new Record();g=r.Game;
        while(g.Bulls<8 && g.Ticks<900)Aim(r);
        Require(g.SalvageTicks>0 && !r.Command(Record.Collect),"in-flight canister");
        var old=Record.Read(r.Save());
        for(int i=0;i<RangeRun.SalvageLife;i++)old.Tick(0,0,false,false);
        Require(!old.Command(Record.Collect),"expired pickup");
        for(int i=0;i<RangeRun.FlightTicks;i++)r.Tick(0,0,false,false);
        double reward=g.SalvageValue,cash=g.Cash;
        Require(r.Command(Record.Collect) && !r.Command(Record.Collect) && g.Cash==cash+reward,"single pickup");
        Replay(r);
    }
    static void Loadouts()
    {
        var items=RangeRun.Designs;
        Require(items.Length==216 && Enum.GetValues(typeof(Mod)).Length==216 &&
            items.Select(i=>i.Name).Distinct().Count()==216 && items.Select(i=>i.Text).Distinct().Count()==216,"duplicate mod");
        var r=new Record();
        for(int stage=1;stage<=5;stage++){
            Arrive(r,stage);
            Require(r.Game.MaxGun==new[]{2,3,4,4,5}[stage-1],"issue timing");
        }
        for(int i=1;i<=5;i++){
            var v=Record.Read(r.Save());var g=v.Game;
            Require(v.Command(12+i),"switch");while(g.Reload>0)Aim(v,false);
            int prior=g.Shots;
            if(i==5){
                for(int k=0;k<52;k++)Aim(v);
                Require(g.FullSpin,"spin up");
                for(int k=0;k<50;k++)Aim(v,false);
                Require(g.Spin==0,"spin down");
            }else if(i==4){
                while(!g.CanRelease && g.Charge<120)Aim(v);
                Require(g.Shots==prior,"early charge");
                Aim(v,false);Require(g.Shots==prior+1 && g.LastCharge<120,"short release");
            }else{
                Aim(v);
                if(i==3)Require(g.Fragments>=3 && g.Bulls==1,"fan counting");
                for(int j=0;j<5;j++)Aim(v,false);
                Require(g.Shots==prior+(i<3?i+1:1),"volley");
            }
            Replay(v);
        }
        for(int i=0;i<4;i++){
            var v=Record.Read(r.Save());var g=v.Game;
            Visit(v,i);Require(g.Mode==i,"mode failed");
            for(int t=0;t<120;t++)Aim(v);
            Replay(v);
        }
    }
}
