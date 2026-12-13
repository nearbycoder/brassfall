using System;

namespace Brassfall
{
    public sealed partial class RangeRun
    {
        readonly bool[] owned=new bool[DesignCount];
        public int Mode {get;private set;}
        public int Fitted {get;private set;}
        public int PulseCount {get;private set;}
        public bool LastPulse {get;private set;}
        public int Primed {get;private set;}
        public int Rapid {get;private set;}
        public int DoubleMark {get;private set;}
        public int PowerHits {get;private set;}
        int blitz,skinHits,cubeMarks,cubeHits,spinHits,fanRun,pairs,perfectRun,fullCharges;
        int reserveStreak,reserveTime,reserveBridges,reserveDrive;
        int sequenceMarks;
        bool openerMarked,startedFull;
        bool Has(Mod m)=>owned[(int)m];
        public bool Owns(int id)=>id>=0 && id<DesignCount && owned[id];
        public bool ActiveMod(int id)
        {
            int group=id/ShelfSize;
            return Owns(id) && (group>=10 || group==Gun || group==6+Mode);
        }
        public double CollectionBonus=>Fitted*.004;
        public bool Unlocked(int id)=>!Legacy && id>=0 && id<DesignCount && (id/12>=6 || id/12<=MaxGun);
        public bool CanFit(int id)=>State==Phase.Active && Chips>0 && Unlocked(id) && !owned[id];
        public int ShelfCount(int section)
        {
            int total=0;
            for(int i=0;i<ShelfSize;i++)if(Owns(section*ShelfSize+i))total++;
            return total;
        }
        public bool Fit(int id)
        {
            if(!AtVendor || !CanFit(id))return false;
            int before=Capacity;
            owned[id]=true;Fitted++;
            Ammo+=Capacity-before;
            if(id==(int)Mod.HeadStart && Bulls>=6 && Bulls<8 && SalvageTicks==0)SalvageTicks=SalvageLife;
            if(id==(int)Mod.FastLane)blitz=Math.Min(blitz,BlitzPeriod-1);
            Signal(Cue.Buy,Center);
            return true;
        }
        public bool SetMode(int id)
        {
            if(!AtVendor || Legacy || State!=Phase.Active || id<0 || id>=ModeDetails.Length || id==Mode)return false;
            Mode=id;
            Signal(Cue.Buy,Center);
            return true;
        }
        // Offers rotate independently of the catalog. All eligible items cost one chip.
        // Consult currently equipped gear first, then other shelves once it is filled.
        public int Suggest(int column,int reroll=0,int skip=-1,int other=-1)
        {
            int start=column==0?Gun:column==1?Mode+6:10+(Growth+reroll+Fitted)%8;
            for(int n=0;n<Shelves;n++){
                int shelf=(start+n)%Shelves;
                if(n>0 && shelf<10 && shelf!=Gun && shelf!=Mode+6)continue;
                for(int step=0;step<ShelfSize;step++){
                    int local=(step+reroll*5+(column==2?Growth:0))%ShelfSize;
                    int id=shelf*ShelfSize+local;
                    if(id!=skip && id!=other && !Owns(id))return id;
                }
            }
            for(int i=0;i<DesignCount;i++){
                int id=(i+reroll*7+Growth*11)%DesignCount;
                if(id!=skip && id!=other && Unlocked(id) && !Owns(id))return id;
            }
            return -1;
        }
        // Every design contributes to the shared base, even while using another loadout.
        double PowerBonus(int gun)
        {
            if(Legacy)return 1;
            double tune=1+Math.Min(9,Rank[1])*(gun==0?.145:gun==1?.086:gun==2?.055:gun==3?.048:0);
            return (1+CollectionBonus)*tune*(gun==0?1.45:gun==1?1.09:1);
        }
        int TempoChange(int gun,int rank)
        {
            if(Legacy)return 0;
            switch(gun){
                case 0:return Has(Mod.Chime)?2:0;
                case 1:return -3+Math.Min(3,rank);
                case 2:return -3+Math.Min(3,rank);
                case 3:return Has(Mod.Drum)?3:0;
                default:return 0;
            }
        }
        static readonly Mod[] pockets={Mod.Pocket,Mod.Stash,Mod.Span,Mod.Hide,Mod.Nest,Mod.Hopper};
        static readonly int[] sizes={4,8,9,15,6,20};
        int ExtraCapacity(int gun)=>Has(pockets[gun])?sizes[gun]:0;
        int SpinUp=>Has(Mod.Torque)?2:1;
        int SpinDown=>Has(Mod.Coast)?1:2;
        int ChargeBoost=>Has(Mod.BlueHour)?2:0;
        int ExtendedDrive=>Has(Mod.Time)?30:0;
        int RapidBonus=>Has(Mod.Gale)?3:0;
        int BonusSpeed {
            get {
                if(Legacy)return 0;
                int n=(Rapid>0?3:0)+(Streak>=12 && Has(Mod.Rhythm)?1:0);
                if(Fury>0 && Has(Mod.Throttle))n+=2;
                if(Event<0 && Forecast<=90 && Has(Mod.Forecast))n+=2;
                if(Mode==0 && Has(Mod.Spark))n++;
                if(Mode==2 && PowerHits>0 && Has(Mod.FlashSale))n+=4;
                if(Mode==3 && skinHits<SeismicLimit && Has(Mod.RockSlide))n+=2;
                if(Gun==1 && Event>=0 && Has(Mod.Pack))n+=2;
                if(Gun==1 && Ammo*2<Capacity && Has(Mod.Snap))n+=2;
                if(Gun==2 && HeatBonus>0 && Has(Mod.Thermal))n+=3;
                if(FullSpin && Has(Mod.Tram))n+=3;
                return n;
            }
        }
        public float SprintBonus(bool towardLoot)
        {
            float bonus=Mode==0 && Has(Mod.Outrun)?.18f:0;
            if(SalvageTicks>0){
                if(Has(Mod.Runner))bonus+=.20f;
                if(Mode==2 && towardLoot && Has(Mod.Transit))bonus+=.25f;
            }
            return 1+bonus;
        }
        public float JumpBonus=>Mode==1 && Has(Mod.ScoutJump)?1.095445f:1;
        public float PickupReach=>1.3f+(Has(Mod.Magnet)?.9f:0)+(Mode==2 && Has(Mod.LongArm)?1:0);
        public int SalvageAt=>Has(Mod.HeadStart)?6:DropOnMark;
        double SalvageBonus=>(Has(Mod.HardCase)?1.4:1)*(Mode==2 && Has(Mod.Rich)?1.5:1)*
            (SalvageTicks>0 && SalvageTicks<=120 && Has(Mod.Overtime)?2:1);
        double SupplyBonus=>(Has(Mod.Cargo)?1.4:1)*(Event==0 && Has(Mod.DayRate)?1.5:1);
        int EventDuration=>240+(Has(Mod.LongNight)?60:0);
        int EventDelay=>420-(Has(Mod.EarlyBird)?90:0);
        int Grace=>Has(Mod.SoftStep)?21:0;
        public int ChainCap=>Has(Mod.Chain)?60:40;
        int BridgeGrace=>(Has(Mod.Rope)?12:0)+(Mode==1 && Has(Mod.Signal)?18:0);
        bool SecondMark=>DoubleMark>0;
        int ExtraRadius=>(Has(Mod.Halo)?4:0)+(Mode==1 && Has(Mod.Maps)?6:0)+(FullSpin && Has(Mod.Gravity)?6:0);
        public int DroneLife=>SupplyLife+(Has(Mod.Beacon)?60:0);
        public int BlitzPeriod=>Has(Mod.FastLane)?10:12;
        public int SeismicLimit=>Has(Mod.Aftershock)?7:4;
        public int ModeCharge=>Mode==0?blitz:Mode==1?Bridges:Mode==2?PowerHits:Math.Max(0,SeismicLimit-skinHits);
        public int ModeMax=>Mode==0?BlitzPeriod:Mode==1?3:Mode==2?(Has(Mod.Vault)?18:12):SeismicLimit;
        int WorkingHeat {
            get {
                int work=Math.Max(0,heatedTicks-12*Hz);
                int overtime=Math.Min(1800,Math.Max(0,work-18*Hz));
                return Math.Min(2400,work/8+overtime*overtime/1000);
            }
        }
        void Drive(int pct){if(Fury==0)Meter=Math.Min(100,Meter+pct);}
        void Refund(int count)
        {
            if(Unlimited)return;
            Ammo=Math.Min(Capacity,Ammo+count);
            if(Ammo>0)Reload=0;
        }
        void Fill(){Ammo=Capacity;Reload=0;}
        void Prime(int n){Primed=Math.Min(12,Primed+n);}
        void Echo(int ticks){DoubleMark=Math.Max(DoubleMark,ticks);}
        void FreeFire(int ticks){Free=Math.Max(Free,ticks);}
        void Accelerate(int ticks){Rapid=Math.Max(Rapid,ticks);}
        void AgeTalents()
        {
            GrowthTicks++;
            LastPulse=false;
            if(DoubleMark>0)DoubleMark--;
            if(Rapid>0)Rapid--;
            if(Fury==1){
                if(Has(Mod.Blowback))FreeFire(46);
                if(Has(Mod.Reserve))Meter=Math.Min(100,Meter+8);
            }
        }
        void StoreChain()
        {
            reserveStreak=Has(Mod.Carry)?Streak:0;
            reserveTime=Has(Mod.Carry)?chainTime:0;
            reserveBridges=Has(Mod.Momentum)?Bridges:0;
            reserveDrive=Has(Mod.Overrun)?Fury:0;
        }
        void NewTarget()
        {
            skinHits=cubeMarks=cubeHits=0;
            DoubleMark=Rapid=PowerHits=0;
            if(Mode==0 && Has(Mod.Fuse))blitz=Math.Max(4,blitz);
            if(Mode==1 && Has(Mod.FirstLight))Echo(120);
            if(Mode==3 && Has(Mod.Shelter))FreeFire(45);
            if(Has(Mod.Tinder))Accelerate(120);
            if(Has(Mod.Fuel))Meter=Math.Max(Meter,20);
            Streak=reserveStreak;chainTime=reserveTime;
            if(reserveBridges>0){Bridges=reserveBridges;Window=LinkWindow;Previous=new Point(0,0);}
            Fury=reserveDrive;
            reserveDrive=reserveStreak=reserveTime=reserveBridges=0;
        }
        void OnPeel()
        {
            skinHits=0;
            if(Gun==3 && Has(Mod.Quarry))Prime(2);
            if(Gun==4 && Has(Mod.Wake))FreeFire(45);
            if(Mode==2 && Has(Mod.SideJob))Credit(Budget/Layers*.005);
            if(Mode==3){
                if(Has(Mod.Wave))Drive(8);
                if(Has(Mod.Rift))Echo(60);
                if(Has(Mod.Tectonic))Fill();
            }
            if(Has(Mod.Glitter) && Event>=0)Credit(Budget/Layers*.01);
            if(Has(Mod.CoreSample))Credit(Budget/Layers*.007);
            if(Has(Mod.RelayCharge))Drive(6);
            if(Has(Mod.FreshAir))FreeFire(30);
            if(Has(Mod.SplitSecond))Refund(3);
        }
        void OnDrive()
        {
            if(Has(Mod.Kickoff))Prime(3);
            if(Has(Mod.Radar))Echo(90);
        }
        void OnEvent()
        {
            if(Has(Mod.Bells))Drive(12);
            if(Event==0 && Has(Mod.Ticker))Prime(4);
            if(Event==2 && Has(Mod.Minute))FreeFire(90);
            if(Has(Mod.Storm))Fill();
        }
        void PickUp(bool drone,bool orange)
        {
            if(Mode==2){
                PowerHits=Has(Mod.Vault)?18:12;
                if(Has(Mod.Battery))Fill();
                if(Has(Mod.Magpie))Echo(90);
                if(Has(Mod.DoubleTap))Prime(2);
            }
            if(Mode==0 && Has(Mod.Relay))blitz=Math.Min(BlitzPeriod-1,blitz+4);
            if(drone){
                if(Gun==1 && Has(Mod.Den))Prime(1);
                if(Has(Mod.BatteryPack))Drive(10);
                if(Has(Mod.Search))Echo(60);
                if(Has(Mod.Skyhook))FreeFire(30);
                if(orange && Has(Mod.HotDrop))Prime(3);
                if((Caught+1)%3==0 && Has(Mod.Convoy))Accelerate(90);
                if(!orange && Has(Mod.Pallet))Prime(1);
            }else{
                if(Has(Mod.LooseChange))Drive(15);
                if(Has(Mod.Finders))FreeFire(90);
                if(Has(Mod.Unpack))Prime(4);
                if(Has(Mod.Cleanup))Echo(150);
                if(Has(Mod.Radio) && cacheAge<0)cacheAge=-1;
                if(Has(Mod.Haul))Accelerate(120);
                if(Has(Mod.Porter))Airstrike=true;
            }
        }
    }
}
