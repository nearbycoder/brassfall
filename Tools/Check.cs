using System;
using System.Security.Cryptography;
using Brassfall;
class Check
{
    static void Require(bool b,string msg) { if(!b)throw new Exception(msg); }
    static void Main()
    {
        var fast=new Record();
        for(int i=0;i<90;i++)fast.Tick(0,0,i%2==0,false);
        Require(fast.Game.Shots<=16,"tapping bypassed the cooldown");
        var taps=new Record();
        var hold=new Record();
        for(int i=0;i<22;i++)
        {
            var p=taps.Game.Mark;
            taps.Tick(p.X,p.Y,i%6==0,false);
            hold.Tick(p.X,p.Y,true,false);
        }
        Require(taps.Game.Hp<hold.Game.Hp && taps.Game.Shots==hold.Game.Shots,"tap reward");
        var old=hold.Save();old[32]=1;
        using(var sha=SHA256.Create())sha.ComputeHash(old,32,old.Length-32).CopyTo(old,0);
        var migrated=Record.Read(old);
        Require(migrated!=null && migrated.Game.Hp==hold.Game.Hp+6,"original damage");
        migrated.Tick(0,0,false,false);
        migrated.Tick(migrated.Game.Mark.X,migrated.Game.Mark.Y,true,false);
        Require(Record.Read(migrated.Save()).Game.Hp==migrated.Game.Hp,"mixed replay");
        var forged=new byte[40];
        forged[32]=1;forged[36]=8;forged[39]=1;
        using(var sha=SHA256.Create())sha.ComputeHash(forged,32,8).CopyTo(forged,0);
        Require(Record.Read(forged)==null,"advance command before clear");
        var a=new Record(); var g=a.Game;
        Require(!a.Command(8) && !a.Command(17) && !a.Command(0) && !a.Command(-1),"illegal purchase/skip");
        for(int i=0;i<9000;i++)a.Tick(0,0,true,true);
        Require(g.Level==1 && g.Layer==0 && g.Bulls==0,"idle farm");
        while(g.State==Phase.Active)a.Tick(g.Mark.X,g.Mark.Y,true,true);
        for(int i=0;i<5000;i++)a.Tick(0,0,true,true);
        Require(g.Links==0 && g.State==Phase.Interlock && !a.Command(8),"lock bypass");
        var money=g.Cash;
        for(int i=0;i<500;i++)a.Tick(g.Lock(1).X,g.Lock(1).Y,true,false);
        Require(g.Cash==money && g.Links==0,"out of order locks");
        for(int n=0;n<4;n++)Play(n);
    }
    static void Play(int mode)
    {
        var a=new Record();var g=a.Game;var rng=new Random(mode+270);
        int last=0, decisions=0, count=0,wait=0,before=0;
        int[] buys={0,1,3,5,4,2,6,7}; int[] sec=new int[30];
        var p=g.Mark;
        while(g.State!=Phase.Complete)
        {
            Require(g.Ticks<30*18000,"stalled "+g.Level);
            if(g.State==Phase.Clear)
            {
                Require(g.MarkHits-before>=g.Layers*(5+g.Zone*2+(g.Boss?3:0))+g.Layers*(g.Layers-1)/2,"skipped marks");
                before=g.MarkHits;
                sec[count++]=(g.Ticks-last)/30; last=g.Ticks;
                Require(g.Level==count && g.Layer==g.Layers-1 && g.Hp==0 && g.Bulls>=g.Required,"early clear");
                Require(a.Command(8),"advance");
                if(g.State==Phase.Draft) Require(a.Command(8+(mode==0?0:rng.Next(3))),"draft");
                continue;
            }
            if(mode==0 && g.Level==19 && g.RoundTicks==0)
            {
                var spool=Record.Read(a.Save());
                for(int i=0;i<50;i++)spool.Tick(999,999,true,false);
                Require(spool.Game.Spin==45,"spin up");
                for(int i=0;i<24;i++)spool.Tick(999,999,false,false);
                Require(spool.Game.Spin==0,"spin down");
            }
            if(mode==0 && g.Level==14 && g.RoundTicks==0)
            {
                var charge=Record.Read(a.Save());var q=charge.Game;
                int n=q.Shots;
                while(q.Charge<35)charge.Tick(q.Mark.X,q.Mark.Y,true,false);
                Require(q.Shots==n,"early charge discharge");
                charge.Tick(q.Mark.X,q.Mark.Y,false,false);
                Require(q.Shots==n+1 && q.Charge==0 && q.LastCharge<120,"partial release");
            }
            if(mode==0 && g.Level==10 && g.RoundTicks==0)
            {
                var blast=Record.Read(a.Save());var pt=blast.Game.Mark;
                blast.Tick(pt.X,pt.Y,true,false);
                Require(blast.Game.Fragments>=3 && blast.Game.Bulls==1,"fan counted extra marks");
            }
            if(mode==0 && g.Level==6 && g.RoundTicks==0)
            {
                var tri=Record.Read(a.Save());int initial=tri.Game.Shots;
                for(int i=0;i<6;i++)tri.Tick(tri.Game.Mark.X,tri.Game.Mark.Y,i==0,false);
                Require(tri.Game.Shots==initial+3,"Harrier burst");
            }
            if(mode==0 && g.Level==3 && g.RoundTicks==0)
            {
                var pair=Record.Read(a.Save());
                var p0=pair.Game.Mark;int initial=pair.Game.Shots;
                pair.Tick(p0.X,p0.Y,true,false);pair.Tick(p0.X,p0.Y,false,false);
                Require(pair.Game.Shots==initial+2,"Jackal echo");
            }
            if(g.Ticks% (mode==0?30:300)==0 || g.RoundTicks==0)
            {
                foreach(int j in buys)while(a.Command(j))decisions++;
                if(mode==0 && g.MaxGun>=4 && g.Gun!=4)a.Command(16);
            }
            bool lockOn=g.State==Phase.Interlock;
            if(--wait<=0)
            {
                wait=mode==0?1:mode==1?8:mode==2?14:19;
                var b=lockOn ? g.Lock(g.Links) : (g.HasCache && g.Ammo<8 ? g.Cache:g.Mark);
                int e=mode==0?0:mode==1?20:mode==2?35:43;
                p=new Point(b.X+rng.Next(-e,e+1),b.Y+rng.Next(-e,e+1));
            }
            a.Tick(p.X,p.Y,true,mode<3);
            Require(g.Cash>=0 && g.Ammo>=0 && g.Ammo<=g.Capacity,"economy");
        }
        Require(g.Faults>0,"no faults triggered");
        Require(count==30 && g.Ticks>12*1800,"campaign too short");
        var data=a.Save(); var loaded=Record.Read(data).Game;
        Require(loaded.State==Phase.Complete && loaded.Cash==g.Cash && loaded.Shots==g.Shots && loaded.Ticks==g.Ticks,"save roundtrip");
        data[40]^=1; Require(Record.Read(data)==null,"modified replay");
        Console.WriteLine("Mode {0} | {1:F1} active min | {2} shots | {3} purchases | {4} KB | {5} marks",mode,g.Ticks/1800.0,g.Shots,decisions,data.Length/1024,g.MarkHits);
        Console.WriteLine("Seconds per stage: "+string.Join(" ",sec));
    }
}
