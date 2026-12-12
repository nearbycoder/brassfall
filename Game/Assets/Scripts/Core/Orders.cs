namespace Brassfall
{
    public sealed partial class RangeRun
    {
        // Work orders are reconstructed from the same inputs as the run. They never modify damage or cash.
        static readonly int[] thresholds={0,3,9,18,32,50,70,90};
        public static int InkAt(int stamps)
        {
            int i=0;
            while(i+1<thresholds.Length && stamps>=thresholds[i+1])i++;
            return i;
        }
        public int InkTier=>InkAt(Stamps);
        public int NextInk=>thresholds[System.Math.Min(InkTier+1,thresholds.Length-1)];
        int banked,initialFaults,initialSupplies;
        int finalLayerSupplies;
        int SalvageTarget=>Boss?4:Level==1?1:Zone<2?2:3;
        // A lost drop gets one second chance. Only drones caught after the final drop expires qualify.
        public bool Overtime { get; private set; }
        void CheckOvertime()
        {
            if(Overtime || Layer!=Layers-1 || RoundRecovered+1!=SalvageTarget)return;
            Overtime=true;
            finalLayerSupplies=Caught;
        }
        public int RoundDrives { get; private set; }
        public int RoundStrikes { get; private set; }
        void BeginOrders()
        {
            initialFaults=Faults;
            initialSupplies=Caught;
            RoundDrives=RoundStrikes=0;
            Overtime=false;
        }
        public string OrderName(int i)
        {
            if(i==0)return "Mark streak";
            if(i==2)return Overtime?"Overtime drones":"Salvage collected";
            switch(Level%5){
                case 2:return "Supply drones";
                case 3:return "Overdrives";
                case 4:return "Airstrikes landed";
                default:return "Faults triggered";
            }
        }
        public int OrderTarget(int i)
        {
            if(i==0)return 10+Zone*8+(Boss?10:0);
            if(i==2)return Overtime?3:SalvageTarget;
            switch(Level%5){
                case 2:return 3+Zone;
                case 3:return 2+Zone/2;
                case 4:return 1+Zone/2;
                default:return 2+Zone+(Boss?3:0);
            }
        }
        public int Progress(int i)
        {
            if(i==0)return RoundBest;
            if(i==2)return Overtime?Caught-finalLayerSupplies:RoundRecovered;
            switch(Level%5){
                case 2:return Caught-initialSupplies;
                case 3:return RoundDrives;
                case 4:return RoundStrikes;
                default:return Faults-initialFaults;
            }
        }
        public bool Stamped(int i)=>Progress(i)>=OrderTarget(i);
        public int RoundStamps=>(Stamped(0)?1:0)+(Stamped(1)?1:0)+(Stamped(2)?1:0);
        public int OrderMask=>(Stamped(0)?1:0)|(Stamped(1)?2:0)|(Stamped(2)?4:0);
        public int Stamps=>banked+RoundStamps;
    }
}
