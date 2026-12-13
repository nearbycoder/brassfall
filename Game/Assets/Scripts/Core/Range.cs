using System;

namespace Brassfall
{
    public enum Phase { Active, Interlock, Clear, Draft, Complete, Shatter }
    public enum Cue { Shot, Bull, Miss, Cache, Link, Open, Surge, Event, Clear, Buy, Dry, Strike, Fault, Salvage, Shed, Grow, Chip }
    public struct Point
    {
        public readonly int X, Y;
        public Point(int x, int y) { X = x; Y = y; }
        public bool Near(int x, int y, int r) => (X-x)*(X-x)+(Y-y)*(Y-y) <= r*r;
    }

    // All decisions use a 30 Hz simulation and integer aim points in a 720-unit-high view.
    // Both replay and the player use this API. No clock, renderer or file access here.
    public sealed partial class RangeRun
    {
        public const int Last = 30, Hz = 30;
        public static readonly string[] Zones = { "First light", "Dust storm", "Cold Snap", "Night Watch", "Afterburn", "Dead Signal" };
        public static readonly string[] Classes = { "Block", "Slider", "Cipher", "Cyclone", "Citadel" };
        public static readonly string[] EventNames = { "Gold rush", "Split signal", "Rapid fire" };
        public static readonly string[] Parts = { "Impact", "Overclock", "Capacity", "Deadeye", "Bounty", "Air support", "Tracker", "Adrenaline" };
        public static readonly string[] Descriptions = {
            "+50% base damage", "Faster attacks across all weapons", "+5 rounds per reload", "+0.28x bullseye damage",
            "+11% cash per hit", "+1 drone hit every 5 hits", "Wider marks, longer streak", "+0.4s of overdrive"
        };
        public static readonly int[] Unlock = {1,1,1,1,1,1,1,1};
        static readonly int[] PriorUnlock = {1,1,1,2,2,4,6,8};
        public static readonly string[] Perks = {
            "Heavy hitter","Redline","Payday", "Wingman","Quick hands","Eagle eye",
            "Last stand","Wide angle","Jet stream", "Hot streak","Smuggler","Contractor",
            "Vanguard","Full tilt","Parallax"
        };
        public static readonly string[] PerkText = {
            "+25% damage","40% more drive on marks","Double cache cash",
            "Two extra drone hits","Half reload time","+40% bullseye damage",
            "2x power below 25% HP","Larger marks","+4s overdrive",
            "Double streak bonus","3s free fire per cache","+65% cash per hit",
            "+33% damage","3x damage in overdrive","Two permanent marks"
        };
        public static readonly string[] Guns = { "Rook", "Jackal", "Harrier", "Mammoth", "Osprey", "Atlas" };
        public static readonly string[] Types = { "Sidearm", "Submachine gun", "Assault rifle", "Light machine gun", "Marksman rifle", "Rotary gun" };
        public static readonly int[] Issue = {1,1,1,2,3,5};
        static readonly int[] PriorIssue = {1,3,6,10,14,19};
        static readonly int[] Mag = {18,32,30,65,14,90};
        static readonly int[] Rate = {5,10,8,11,4,15};
        static readonly double[] Strength = {1,.72,1.06,.94,2.2,1.36};
        public int Gun { get; private set; }
        internal bool Classic;
        internal bool Legacy {get; private set;}
        // Older input prefixes replay with their original numbers before migrating in place.
        bool oldEconomy;
        internal void Migrate()
        {
            oldEconomy=Classic=false;
            Ammo=Math.Min(Ammo,Capacity);
        }
        bool trigger;
        int follow, spacing;
        public int Spin { get; private set; }
        public bool FullSpin=>Gun==5 && Spin==45;
        public bool CanRelease=>Gun==4 && Charge>=30;
        public int Charge { get; private set; }
        public int LastCharge { get; private set; }
        public static readonly int[] Fan={0,-32,32,-62,62};
        public int Fragments { get; private set; }
        public int VolleyLeft=>follow;
        void ResetTrigger(){trigger=Perfect=startedFull=openerMarked=kiteArmed=false;sequenceMarks=0;follow=spacing=Charge=LastCharge=Spin=0;}
        public bool Perfect { get; private set; }
        public int Reload { get; private set; }
        public int ReloadTime => (Perk(4)?15:30)+Gun%2*4;
        public int MaxGun { get { int i=0; while(i<5 && (Legacy?Level>=PriorIssue[i+1]:Growth>=Issue[i+1]))i++;return i; } }
        public bool Equip(int i)
        {
            if(i<0 || i>MaxGun || i==Gun || State!=Phase.Active || (Legacy && Reload>0))return false;
            ResetTrigger();Gun=i;
            if(!Legacy && Ticks==0){ Ammo=Capacity;Reload=0; }
            else{ Ammo=0;Reload=ReloadTime; }
            return true;
        }
        public bool Refill()
        {
            if(Ammo>=Capacity || Reload>0 || State!=Phase.Active)return false;
            ResetTrigger();Reload=ReloadTime; return true;
        }
        public readonly int[] Rank = new int[8];
        public readonly int[] PerksTaken = {-1,-1,-1,-1,-1};
        public int Level { get; private set; } = 1;
        public int Zone => (Level-1)/5;
        public bool Boss => Level%5 == 0;
        public Phase State { get; private set; }
        public int Layer { get; private set; }
        public int Layers => Boss ? 5 : 3;
        public int Links { get; private set; }
        public int LinkCount => 3 + Zone/2 + (Boss ? 1 : 0);
        public double Hp { get; private set; }
        public double MaxHp { get; private set; }
        public double Cash { get; private set; }
        public double Earned { get; private set; }
        public int Ticks { get; private set; }
        public int RoundTicks { get; private set; }
        public int Streak { get; private set; }
        public int StreakLife=>66+5*Rank[6]+Grace;
        public int StreakLeft=>chainTime;
        public double ChainBonus=>Math.Min(Streak,ChainCap)*(oldEconomy?.013:.008)*(Perk(9)?2:1);
        public int Best { get; private set; }
        // Each hit can bank at most the preceding fraction of a second. Waiting earns nothing.
        int heatedTicks,lastHitTick;
        public int HeatBonus=>Legacy?Math.Min(600,Math.Max(0,heatedTicks-99*Hz)/9):WorkingHeat;
        public int Bridges { get; private set; }
        public int Faults { get; private set; }
        public int Window { get; private set; }
        public int LinkWindow=>(Level<6?54:36)+BridgeGrace;
        public int HitsToJump=>4+(Level<3?2:0)-shield;
        public Point Previous { get; private set; }
        // A new plate can shed one salvage canister. Only live simulation ticks age it.
        public const int DropOnMark=8, FlightTicks=30, SalvageLife=14*Hz;
        public int SalvageTicks { get; private set; }
        public int Recovered { get; private set; }
        public int RoundRecovered { get; private set; }
        public int RoundHits { get; private set; }
        public double BestHit { get; private set; }
        public double RoundPeak { get; private set; }
        public int RoundBest { get; private set; }
        public double RoundEarned { get; private set; }
        public double SalvageValue=>Math.Ceiling(Budget*.015*SalvageBonus);
        public bool Landed=>State==Phase.Active && SalvageTicks>0 && SalvageTicks<=SalvageLife-FlightTicks;
        public bool Recover()
        {
            if(!Landed)return false;
            double value=SalvageValue;
            SalvageTicks=0;
            Recovered++;RoundRecovered++;
            // Taking the last canister also exposes a missed earlier drop.
            CheckOvertime();
            Credit(value);
            if(!Legacy)PickUp(false,false);
            Signal(Cue.Salvage,Center,value);
            return true;
        }
        public int MarkHits { get; private set; }
        public int Hits { get; private set; }
        public bool Jackpot => (Caught+Level)%3==0;
        public bool Airstrike { get; private set; }
        public int Caught { get; private set; }
        public int Ammo { get; private set; }
        public int CapacityFor(int gun)=>(!oldEconomy && gun==0?8:Mag[gun])+Rank[2]*5+ExtraCapacity(gun);
        public int Capacity => CapacityFor(Gun);
        public int Meter { get; private set; }
        public int Fury { get; private set; }
        public int FuryDuration => 150 + 12*Rank[7] + (Perk(8)?120:0)+ExtendedDrive;
        public int Event { get; private set; } = -1;
        public int Forecast { get; private set; }
        public int Free { get; private set; }
        public int AimRadius => 39 + Rank[6] + (Perk(7)?14:0) - Zone+ExtraRadius;
        public bool Twin => Event == 1 || Perk(14) || SecondMark;
        public int LockTime => 9 + Zone + (Boss?3:0);
        public int Hold { get; private set; }
        public int Rest { get; private set; }
        public int Required => Legacy?5 + Zone*2 + Layer + (Boss ? 3 : 0):Math.Min(Growth+1,5+Zone+Layer+(Boss?2:0));
        public int Bulls { get; private set; }
        public int Shots { get; private set; }
        public Point Center { get; private set; }
        public Point Mark { get; private set; }
        public Point Other => new Point(2*Center.X-Mark.X,2*Center.Y-Mark.Y);
        public Point Cache { get; private set; }
        public bool HasCache => cacheAge >= 0;
        public const int SupplyLife=201;
        public int SupplyLeft=>HasCache?DroneLife-cacheAge:0;
        public bool Unlimited => Fury>0 || Free>0;
        public Action<Cue,Point,double> OnCue;
        int cacheAge, angle, chainTime, cadence, shield;
        static readonly int[] Sine = MakeSine();
        static int[] MakeSine()
        {
            var a = new int[360];
            for(int i=0;i<a.Length;i++) a[i]=(int)Math.Round(1000*Math.Sin(i*Math.PI/180));
            return a;
        }
        static int Wave(int i) => Sine[(i%360+360)%360];
        public RangeRun():this(false,false) {}
        internal RangeRun(bool old,bool prior=true) {oldEconomy=old;Legacy=prior;Begin();}
        public bool Perk(int n) => PerksTaken[n/3] == n;
        public double PowerAt(int rank)=>BasePower(Gun,rank);
        public double BasePower(int gun,int rank)=>Math.Round(Strength[gun]*(oldEconomy?5:1)*Math.Pow(oldEconomy?1.51:1.50,rank)*PowerBonus(gun),2);
        public double Power=>PowerAt(Rank[0]);
        public int TempoAt(int gun,int rank)=>(!oldEconomy && gun==0?2:Rate[gun])+rank+TempoChange(gun,rank);
        public int TempoFor(int gun)=>TempoAt(gun,Rank[1]);
        public int Tempo => TempoFor(Gun);
        public double ReadyFraction=>Reload>0?1.0-(double)Reload/ReloadTime:
            Math.Max(0,Math.Min(1,1-(30-cadence)/(Gun==3?90.0:30.0)));
        public int Drone => Rank[5]+(Perk(3)?2:0);
        public double Focus => (2.6+(Gun==4?1:0)+Rank[3]*.28)*(Perk(5)?1.4:1);
        public static int LimitAt(int i,int level) => i==0 ? level*2 : Math.Min(12,(level+3)/3+1);
        public int Limit(int i) => Legacy?LimitAt(i,Level):i==0?60:12;
        public double Cost(int i)
        {
            // Prices are fixed per rank, including when the player changes stage.
            if(!Legacy)return RankPrice(i,Rank[i]);
            int at=i==0?Rank[i]/2+1:Math.Max(PriorUnlock[i],Math.Max(1,Rank[i]*3-3));
            double budget=Health(at);
            if(!oldEconomy && at==1)return Math.Ceiling(budget*(.204+.01*i+.018*Rank[i]));
            return Math.Ceiling(budget*(i==0?(Rank[i]%2==0?.132:.22):(.125+.009*i)));
        }
        static double Health(int level)=>Math.Round(3900*Math.Pow(2.29,level-1)*Math.Pow(1+.65*(level-1),1.94)*(level%5==0?1.42:1));
        // Pin a single rank. Current runs only change the pin at the vendor.
        public int Pinned { get; private set; }=0;
        public bool Available(int i)=>i>=0 && i<Parts.Length && State!=Phase.Complete && State!=Phase.Draft && (!Legacy || Level>=PriorUnlock[i]) && Rank[i]<Limit(i);
        public bool Pin(int i)
        {
            if(!Available(i) || !AtVendor)return false;
            Pinned=Pinned==i?-1:i;
            return true;
        }
        public bool CanBuy(int i)=>Available(i) && Cash>=Cost(i);
        public bool Buy(int i)
        {
            if(!CanBuy(i) || !AtVendor)return false;
            Cash-=Cost(i);
            Rank[i]++;
            if(Pinned==i)Pinned=-1;
            if(i==2)Ammo+=5;
            Signal(Cue.Buy,Center);
            return true;
        }
        public bool Advance(int option)
        {
            if(!Legacy)return false;
            if(State==Phase.Clear && option==0)
            {
                if(Level==Last) { State=Phase.Complete; return true; }
                if(Boss) { State=Phase.Draft; return true; }
            }
            else if(State==Phase.Draft && option>=0 && option<3) PerksTaken[Zone]=Zone*3+option;
            else return false;
            banked+=RoundStamps; Level++; Begin(); return true;
        }
        void Begin()
        {
            BeginOrders();
            heatedTicks=lastHitTick=0;
            RoundHits=RoundRecovered=RoundBest=SalvageTicks=0;RoundEarned=RoundPeak=0;
            Bridges=Window=0;
            State=Phase.Active;
            Layer=Links=RoundTicks=Bulls=Hold=Rest=chainTime=Streak=Free=Fury=0;
            MaxHp=Health(Level);
            Hp=MaxHp;
            if(Legacy && Level==PriorIssue[MaxGun]) Gun=MaxGun;
            ResetTrigger();
            Reload=0; Ammo=Capacity; cadence=30; angle=Level*67; shield=0;
            Event=-1; Forecast=480; cacheAge=-90;
            if(!Legacy)BeginGrowth();
            Locate();
        }
        public Point Lock(int i)
        {
            int k=LinkCount;
            int slot=(Level%5==3 || Boss) && k>=4 ? (i%2==0?i/2:k-1-i/2) : i;
            int a=Level*19+Layer*67+slot*360/k+(Zone>0?RoundTicks/(7-Zone):0);
            return new Point(Wave(a)*250/1000,Wave(a+90)*189/1000);
        }
        void Locate()
        {
            int t=RoundTicks;
            int travel=Level==1?0:(Boss?92:28+Zone*10);
            int x=travel*Wave(t/(Zone>=3?1:2)+Level*90)/1000;
            int y=Wave(t*2)*10/1000+travel*Wave(t+90)/3000;
            switch(Level%5)
            {
                case 2: x=Wave(t*2)*105/1000; y/=3; break;
                case 3: x=Wave(t)*45/1000; y=Wave(t*2)*58/1000; break;
                case 4: x=Wave(t)*74/1000; y=Wave(t+90)*74/1000; break;
            }
            Center=new Point(x,y);
            int a=angle+(Level==1?0:(t*(1+Zone)/5))+(Boss?Wave(t*2)/15:0);
            if(Level%5==4)a+=t*2;
            int r=90+Wave(t)/58;
            Mark=new Point(x+r*Wave(a)/1000,y+r*Wave(a+90)/1000);
            int side=((t-cacheAge+Level)%7<3)?-1:1;
            Cache=new Point(side*(284+Wave(t)/20),Wave(2*t+Level*27)*154/1000);
        }
        void Signal(Cue cue,Point p,double amount=0) => OnCue?.Invoke(cue,p,amount);
        void Credit(double n)
        {
            n=Math.Ceiling(n);
            Cash+=n; Earned+=n; RoundEarned+=n;
        }
        public void Step(int x,int y,bool held,bool burst)
        {
            if(!Legacy){
                counter=false;
                if(State==Phase.Shatter){Reform();return;}
                if(State!=Phase.Active)return;
                AgeTalents();
            }
            if(State!=Phase.Active && State!=Phase.Interlock)return;
            Ticks++; RoundTicks++;
            Locate();
            if(Rest>0){Rest--; return;}
            if(State==Phase.Interlock)
            {
                Point p=Lock(Links);
                if(held && p.Near(x,y,51+Rank[6]))
                {
                    if(Hold%4==0){ Signal(Cue.Shot,new Point(x,y),-1); Shots++; }
                    Hold++;
                }
                else Hold=Math.Max(0,Hold-2);
                if(Hold>=LockTime)
                {
                    Hold=0; Links++;
                    Signal(Cue.Link,p,Links);
                    if(Links==LinkCount)
                    {
                        Layer++; Bulls=0; shield=0; Ammo=Capacity;
                        State=Phase.Active; Rest=12; Links=0;
                        Signal(Cue.Open,Center);
                    }
                }
                return;
            }
            if(SalvageTicks>0 && --SalvageTicks==0)CheckOvertime();
            if(Window>0 && --Window==0)Bridges=0;
            if(chainTime>0 && --chainTime==0) Streak=0;
            if(Free>0)Free--;
            if(Fury>0)Fury--;
            if(burst && Meter>=100 && Fury==0)
            {
                RoundDrives++; Fury=FuryDuration; Meter=0; Reload=0; Ammo=Capacity;
                if(!Legacy)OnDrive();
                Signal(Cue.Surge,Center);
            }
            if(--Forecast<=0)
            {
                if(Event<0) { Event=(Level+Layer+RoundTicks/90)%3; Forecast=EventDuration;if(!Legacy)OnEvent(); Signal(Cue.Event,Center,Event); }
                else { Event=-1; Forecast=EventDelay+(Level*41)%150; }
            }
            if(++cacheAge>=DroneLife)cacheAge=-36;
            if(held && HasCache && Cache.Near(x,y,49+Rank[6]))
            {
                double reward=Budget*(Event==0?.016:.004)*(oldEconomy?1:.25)*(Perk(2)?2:1);
                if(Jackpot){reward*=3;Airstrike=true;}
                if(!Legacy){reward*=SupplyBonus;PickUp(true,Jackpot);}
                Credit(reward); Caught++; Ammo=Capacity; Reload=0;
                if(Perk(10))Free=Legacy?90:Math.Max(Free,90);
                Meter=Math.Min(100,Meter+(oldEconomy?12:5));
                Signal(Cue.Cache,Cache,reward); cacheAge=Event==0?-28:-110;
                if(Has(Mod.Logistics))cacheAge=Math.Min(-1,cacheAge+30); return;
            }
            int boost=oldEconomy?7:Gun==0?1:3;
            int speed=Tempo+(Event==2?(oldEconomy?5:boost+RapidBonus):0)+(Fury>0?boost:0)+BonusSpeed;
            if(!Classic && Gun==5)
            {
                Spin=Math.Min(45,Math.Max(0,Spin+(held && Reload==0?SpinUp:-SpinDown)));
                speed=5+(speed-5)*Spin/45;
            }
            cadence=Math.Min(held?59:30,cadence+Math.Min(30,speed));
            if(Reload>0){cadence=30; if(--Reload==0) Ammo=Capacity;}
            bool press=held && !trigger;
            trigger=held;
            if(Reload>0 || (Ammo==0 && !Unlimited))return;
            if(!Classic && Gun==4)
            {
                if(held)Charge=Math.Min(120,Charge+speed+ChargeBoost);
                if(held && Charge<120)return;
                if(Charge<30){Charge=0;return;}
                LastCharge=Charge;
                Charge=0;
            }
            else if(!Classic && Gun==3)
            {
                if(!held || cadence<30)return;
                cadence-=90;
            }
            else if(!Classic && (Gun==1 || Gun==2))
            {
                // Reserve a complete volley, even on a short tap. Each step samples the current aim.
                if(follow>0)
                {
                    if(--spacing>0)return;
                    follow--;
                    spacing=Gun==2 && speed<14?2:1;
                }
                else
                {
                    if(!held || cadence<30)return;
                    follow=Gun;
                    spacing=Gun==2 && speed<14?2:1;
                    cadence-=30*(1+follow);
                }
            }
            else
            {
                if(!held || cadence<30)return;
                cadence-=30;
            }
            // Accurate individual taps reward timing without bypassing cadence.
            Perfect=!Classic && Gun==0 && press;
            Shots++;
            if(!Unlimited && --Ammo==0){follow=spacing=0; Reload=ReloadTime; Signal(Cue.Dry,Center);}
            var pos=new Point(x,y);
            bool star=Mark.Near(x,y,AimRadius) || (Twin && Other.Near(x,y,AimRadius));
            Fragments=1;
            if(!Classic && Gun==3)
            {
                Fragments=0;
                foreach(int dx in Fan)
                {
                    int px=x+dx,py=y+Math.Abs(dx)/5;
                    if(Math.Abs(px-Center.X)<=153 && Math.Abs(py-Center.Y)<=153)Fragments++;
                    if(Mark.Near(px,py,AimRadius) || Twin && Other.Near(px,py,AimRadius))star=true;
                }
            }
            if(!star && Fragments==0){fanRun=0;Signal(Cue.Miss,pos);return;}
            if((Classic || Gun!=3) && !star && (Math.Abs(x-Center.X)>153 || Math.Abs(y-Center.Y)>153)) {
                if(Gun==1)openerMarked=false;
                if(Gun==2 && follow==2){sequenceMarks=0;startedFull=false;}
                Signal(Cue.Miss,pos);return;
            }
            Hits++;
            if(!oldEconomy)
            {
                int gain=Math.Min(Gun==0?15:Gun==4?24:9,(Legacy?RoundTicks:GrowthTicks)-lastHitTick);
                heatedTicks+=gain;
                if(!Legacy){
                    heatFraction+=gain*((Has(Mod.Kiln)?1:0)+(Event>=0 && Has(Mod.HeatWave)?2:0));
                    heatedTicks+=heatFraction/4;heatFraction%=4;
                }
                lastHitTick=Legacy?RoundTicks:GrowthTicks;
            }
            bool fault=false,linked=star && Window>0;
            if(star)
            {
                Bulls++; MarkHits++; Streak++; Best=Math.Max(Best,Streak); chainTime=StreakLife;
                RoundHits++;RoundBest=Math.Max(RoundBest,Streak);
                if(Bulls==SalvageAt)SalvageTicks=SalvageLife;
                if(Window>0)
                {
                    Window=0;
                    if(++Bridges==3){fault=true;Faults++;Bridges=0;}
                }
                if(++shield>=4+(Level<3?2:0))
                {
                    angle+=104+Level*11%80; shield=0;
                    if(!Classic)
                    {
                        Previous=new Point(x-Center.X,y-Center.Y);
                        Window=LinkWindow+(kiteArmed?18:0);kiteArmed=false;
                    }
                }
            }
            if(Fury<=0) Meter=Math.Min(100,Meter+(star?(Perk(1)?4:3):1));
            double amount=Power*(star?Focus:1)*(1+ChainBonus);
            if(!Classic && FullSpin)amount*=1.19;
            if(!Classic && Gun==4)amount*=LastCharge/30.0*(LastCharge==120?1.24:.79);
            if(!Classic && Gun==3)amount*=Math.Max(1,Fragments)*.68;
            if(!Classic && Gun==2 && follow==0 && star)amount*=1.35;
            if(Perfect && star)amount*=1.48;
            if(Perk(0))amount*=1.25;
            if(Perk(12))amount*=1.33;
            if(Perk(6) && (Legacy?Hp<=MaxHp*.25:Integrity<=.25))amount*=2;
            if(Fury>0)amount*=Perk(13)?(oldEconomy?4:3):2;
            if(Hits%5==0)amount*=1+Drone;
            if(HeatBonus>0)amount*=1+HeatBonus*.01;
            bool strike=star && Airstrike;
            double extra=0;
            if(strike){extra=MaxHp*(oldEconomy?.047:.003);RoundStrikes++;Airstrike=false;Signal(Cue.Strike,pos);}
            if(fault)
            {
                if(Legacy)amount+=extra;
                if(Legacy)extra=0;
                extra+=MaxHp*(oldEconomy?.018:.003)/Layers;
                Meter=Math.Min(100,Meter+12);
                Signal(Cue.Fault,pos);
            }
            double gate=MaxHp*(Layers-1-Layer)/Layers;
            double income=1;
            if(!Legacy)amount*=HitBonuses(star,linked,fault,strike,out income);
            amount+=extra;
            // A shell cannot break without its own marks. No overkill carries into a fresh one.
            double floor=Bulls>=Required?gate:gate+(Legacy?1:Math.Max(1,CubeMax*1e-8));
            if(!Legacy && Skin<2)floor=Math.Max(floor,gate+CubeMax*(2-Skin)/3-CubeMax*1e-9);
            double dealt=Math.Max(0,Math.Min(Hp-floor,Math.Ceiling(amount)));
            Hp-=dealt;
            RoundPeak=Math.Max(RoundPeak,dealt);
            BestHit=Math.Max(BestHit,dealt);
            double credit=dealt*.76*(1+.11*Rank[4])*(Perk(11)?1.65:1)*(Event==0?2:1);
            Credit(Legacy?credit:credit*income*(Budget/MaxHp));
            Signal(star?Cue.Bull:Cue.Shot,pos,dealt);
            if(!Legacy && dealt>0)OnDamage(pos);
            if(Hp<=gate+.01 && Bulls>=Required)
            {
                if(!Legacy)StoreChain();
                ResetTrigger(); Bridges=Window=SalvageTicks=0; Hp=gate; Streak=0; Rest=10; Reload=0;
                if(!Legacy){BreakCube();return;}
                if(Layer==Layers-1)
                {
                    State=Phase.Clear; Credit(MaxHp*.18); Signal(Cue.Clear,Center);
                }
                else { State=Phase.Interlock; Links=Hold=0; Signal(Cue.Open,Center); }
            }
        }
    }
}
