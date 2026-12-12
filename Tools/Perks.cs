using System;
using System.Threading.Tasks;
using Brassfall;
class Sweep{
 static void Main(){
    double[] times=new double[243]; double[] last=new double[243];
    Parallel.For(0,243,new ParallelOptions{MaxDegreeOfParallelism=5},index=>{
      int[] order={0,1,3,5,4,2,6,7};
      int k=index,shots=0,buys=0;
      var g=new RangeRun();
      while(g.State!=Phase.Complete && g.Ticks<380000){
        if(g.State==Phase.Clear){g.Advance(0);if(g.State==Phase.Draft){g.Advance(k%3);k/=3;}continue;}
        if(g.Ticks%15==0 || g.RoundTicks==0)
           foreach(int j in order)while(g.Buy(j)){buys++;last[index]=g.Ticks/1800.0;}
        var p=g.State==Phase.Interlock?g.Lock(g.Links):g.HasCache?g.Cache:g.Mark;
        bool release=g.Gun==0 && g.State==Phase.Active && shots<g.Shots;
        shots=g.Shots;g.Step(p.X,p.Y,!release,true);
        if(g.Landed)g.Recover();
      }
      times[index]=g.Ticks/1800.0;
      if(buys!=144 || last[index]<60 || g.State!=Phase.Complete)throw new Exception("Pacing failure on perk path "+index);
    });
    Array.Sort(last,times);
    Console.WriteLine("All 243 perk paths | earliest last rank {0:F3} min | finish on that route {1:F3} min",last[0],times[0]);
 }
}
