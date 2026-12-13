using System;

namespace Brassfall
{
    public sealed partial class RangeRun
    {
        // A shift spans four three-cube groups and a final group of five.
        // Level remains only as the original economy and work-order index.
        public const int GrowthCount=102, ShiftSize=17, RankTotal=144;
        public const int BurstTicks=17;
        public int Growth=>Zone*ShiftSize+((Level-1)%5)*3+Layer+1;
        public int Cleared=>Growth-((State==Phase.Shatter || State==Phase.Complete)?0:1);
        public int GrowthTicks {get;private set;}
        public double CubeMax=>MaxHp/Layers;
        public double CubeHp=>Math.Max(0,Hp-MaxHp*(Layers-1-Layer)/Layers);
        public double Integrity=>Math.Min(1,CubeHp/CubeMax);
        public int Skin=>Integrity>2.0/3?0:Integrity>1.0/3?1:2;
        public int Ranks {
            get {int n=0;foreach(var value in Rank)n+=value;return n;}
        }
        public int PendingPerks {
            get {
                int n=0;
                for(int i=0;i<5;i++)if(Cleared>=(i+1)*ShiftSize && PerksTaken[i]<0)n++;
                return n;
            }
        }
        public int FirstPerk {
            get {
                for(int i=0;i<5;i++)if(Cleared>=(i+1)*ShiftSize && PerksTaken[i]<0)return i;
                return -1;
            }
        }
        public bool ClaimPerk(int id)
        {
            if(Legacy || !AtVendor || State!=Phase.Active || id<0 || id>=Perks.Length ||
                PerksTaken[id/3]>=0 || Cleared<(id/3+1)*ShiftSize)return false;
            PerksTaken[id/3]=id;
            Reload=Math.Min(Reload,ReloadTime);
            return true;
        }

        // World coordinates of the stamping pad and vendor, in meters.
        // The cabinet stays in front of the largest cube's footprint.
        public const float PadZ=-17.5f, MachineX=-3.65f, MachineZ=PadZ-.96f;
        public const float ConsoleX=MachineX+.28f, ConsoleZ=MachineZ-.74f, ServiceRadius=2.12f;
        public static bool CanReach(float x,float z)
        {
            float dx=x-ConsoleX,dz=z-ConsoleZ;
            return dz<=.74f && dx*dx+dz*dz<=ServiceRadius*ServiceRadius;
        }
        bool counter;
        public bool AtVendor=>Legacy || counter;
        public bool Approach(float x,float z)
        {
            if(Legacy || State!=Phase.Active || !CanReach(x,z))return false;
            counter=true;
            return true;
        }
        public void Leave()=>counter=false;
        public int Stock {
            get {
                int n=0;
                for(int i=0;i<Parts.Length;i++)if(CanBuy(i))n++;
                return n;
            }
        }
        public int NextRank {
            get {
                if(CanBuy(Pinned))return Pinned;
                int best=-1;double cost=double.MaxValue;
                for(int i=0;i<Parts.Length;i++)if(Available(i) && Cost(i)<cost){best=i;cost=Cost(i);}
                return best;
            }
        }
        // Use a fixed price ladder. A change of cube never reprices a part.
        static readonly double[,] prices=PriceList();
        static double[,] PriceList()
        {
            double[,] p=new double[8,60];
            int[] first={26,48,71,88,105,220,57,138};
            for(int i=0;i<8;i++)
            for(int rank=0;rank<(i==0?60:12);rank++){
                if(rank==0){p[i,rank]=first[i];continue;}
                if(i==0){
                    p[i,rank]=rank==1?255:Math.Ceiling(Health(rank/2+1)*(rank%2==0?.29:.57));
                }else{
                    double cycle=rank==1?1.1+.093*i:1.75+(rank-2)*3.01+.366*i;
                    double budget=Grade(cycle);
                    p[i,rank]=Math.Ceiling(budget*(.127+i*.009));
                }
            }
            return p;
        }
        static double RankPrice(int i,int rank)=>rank>=(i==0?60:12)?0:prices[i,rank];
        double budget;
        double Budget=>Legacy?MaxHp:budget;
        static double Grade(double index)
        {
            int low=(int)index;
            return Health(low)*Math.Pow(Health(low+1)/Health(low),index-low);
        }
        void SizeTarget()
        {
            double offset=(Layer+.5)/Layers-.5;
            double at=Level+offset;
            budget=Grade(Math.Max(1,at));
            double factor=at<1.4?.48:at<6?1.22*Math.Pow(at-1,1.5):13.65+1.52*(at-6);
            MaxHp=Math.Round(budget*factor);
            Hp=MaxHp*(Layers-Layer)/Layers;
        }

        public int Chips=>ChipsEarned-Fitted;
        public int ChipsEarned {get;private set;}
        // Pay the last three chips on the approach, so all 216 can be
        // spent before the final cube breaks.
        int ChipsBefore=>2*(Growth-1)+Zone*2+(Boss && Layer>0?1:0)+Math.Max(0,Growth-(GrowthCount-3));
        public int DropsThisCube=>Growth==GrowthCount?0:Growth>=GrowthCount-3 || Boss && Layer==0 || Boss && Layer==4?3:2;
        public int Dropped=>ChipsEarned-ChipsBefore;
        int contact,contactTick,heatFraction;
        double ChipThreshold=>Dropped==0?.17:Dropped==1?.62:.87;
        int ChipWork=>Hz*(Dropped==0?12:Dropped==1?33:52);
        public double ChipProgress {
            get {
                if(Dropped>=DropsThisCube)return 1;
                double start=Dropped==0?0:Dropped==1?.17:.62;
                int time=Dropped==0?0:Dropped==1?12*Hz:33*Hz;
                return Math.Max(0,Math.Min(1,Math.Max((1-Integrity-start)/(ChipThreshold-start),
                    (double)(contact-time)/(ChipWork-time))));
            }
        }
        void AwardChips(bool announce)
        {
            int before=ChipsEarned;
            while(Dropped<DropsThisCube && ChipProgress>=1)ChipsEarned++;
            if(announce && ChipsEarned!=before)Signal(Cue.Chip,Center,ChipsEarned-before);
        }
        int shownSkin;
        void OnDamage(Point at)
        {
            contact+=Math.Min(24,GrowthTicks-contactTick);
            contactTick=GrowthTicks;
            AwardChips(true);
            if(Skin!=shownSkin && CubeHp>.01){
                shownSkin=Skin;
                OnPeel();
                Signal(Cue.Shed,at,Skin);
            }
        }
        void BeginGrowth()
        {
            GrowthTicks=contact=contactTick=shownSkin=0;
            SizeTarget();
            heatedTicks=lastHitTick=heatFraction=0;
            Bulls=Hold=Links=shield=Rest=0;
            Bridges=Window=SalvageTicks=0;
            ResetTrigger();Reload=0;Ammo=Capacity;cadence=30;
            State=Phase.Active;
            NewTarget();
        }
        void BreakCube()
        {
            State=Phase.Shatter;
            Rest=BurstTicks;
            AwardChips(true);
            if(Has(Mod.Ash))Drive(12);
            if(Mode==3 && Has(Mod.DeepCut))Prime(3);
            double payout=Budget*.18/Layers*(Has(Mod.Armored)?1.4:1);
            Credit(payout);
            Signal(Cue.Clear,Center,payout);
        }
        void Reform()
        {
            Ticks++;RoundTicks++;
            if(--Rest>0)return;
            if(Layer+1<Layers){
                Layer++;
                BeginGrowth();angle+=41;Locate();
            }else if(Level<Last){
                banked+=RoundStamps;
                Level++;
                Begin();
            }else{
                State=Phase.Complete;
                return;
            }
            Signal(Cue.Grow,Center,Growth);
        }
        // The old log is evaluated with its original rules, including past prices.
        // At the changeover keep the current HP, inventory, weapon and credits.
        internal void Reforge()
        {
            if(!Legacy)return;
            Migrate();Legacy=false;
            budget=Health(Level);
            if(State==Phase.Interlock){
                Layer++;BeginGrowth();Locate();
            }else if(State==Phase.Draft || State==Phase.Clear){
                if(Level==Last)State=Phase.Complete;
                else{banked+=RoundStamps;Level++;Begin();}
            }
            shownSkin=Skin;
            ChipsEarned=ChipsBefore;
            AwardChips(false);
            if(State==Phase.Complete)ChipsEarned=DesignCount;

        }
    }
}
