using System;

namespace Brassfall
{
    public sealed partial class RangeRun
    {
        // Only the bonus component stacks between designs. The pulse uses base
        // damage, never the size of a previous pulse.
        double HitBonuses(bool star,bool linked,bool fault,bool strike,out double income)
        {
            bool pulse=Primed>0;
            if(pulse)Primed--;
            bool full=Ammo+1==Capacity && !Unlimited;
            int skin=Skin;
            double power=1;
            income=1;
            cubeHits++;skinHits++;
            if(star)cubeMarks++;
            switch(Gun){
                case 0:
                    if(Perfect){
                        if(star){
                            if(Has(Mod.Beat))power+=.6;
                            if(Has(Mod.Bell) && ++perfectRun%3==0) pulse=true;
                            if(Has(Mod.Slip))Drive(3);
                            if(Has(Mod.Throne) && fault)FreeFire(60);
                        }
                        if(Has(Mod.Toll))income+=1;
                    }else if(Has(Mod.Sundial))power+=.2;
                    if(full && Has(Mod.Crown))power+=1;
                    if(Ammo==0 && Has(Mod.FinalWord))power+=2;
                    if(linked && Has(Mod.Rewind))Refund(2);
                    if(star && cubeMarks%4==0 && Has(Mod.Cadence))Echo(30);
                    break;
                case 1:
                    if(cubeHits<=10 && Has(Mod.Pelt))income+=.5;
                    if(follow>0){
                        openerMarked=star;
                        if(Has(Mod.Fang))power+=.3;
                    }else{
                        if(Has(Mod.TwinFang))income+=.6;
                        if(star){
                            if(openerMarked){
                                if(Has(Mod.Pounce))Drive(3);
                                if(Has(Mod.Howl) && ++pairs%4==0)pulse=true;
                            }else if(Has(Mod.Split))power+=2;
                            if(Has(Mod.Chase))chainTime+=30;
                        }
                        if(skin>0 && Has(Mod.Echo))power+=.35;
                        openerMarked=false;
                    }
                    break;
                case 2:
                    if(follow==2){
                        sequenceMarks=0;startedFull=full;
                        if(Has(Mod.WingTip))power+=.4;
                        if(star && Has(Mod.Kite))kiteArmed=true;
                    }
                    if(star)sequenceMarks++;
                    if(startedFull && Has(Mod.Gust))power+=.6;
                    if(follow==1){
                        if(star && Has(Mod.Glide))Drive(4);
                        if(!star && Has(Mod.Squall))power+=1;
                    }
                    if(follow==0){
                        if(skin==2 && Has(Mod.Dive))power+=.5;
                        if(sequenceMarks==3 && Has(Mod.ThreeFold))pulse=true;
                        if(star && Has(Mod.Banner))income+=1;
                        if(fault && Has(Mod.Feather))Fill();
                        sequenceMarks=0;startedFull=false;
                    }
                    if(linked && Has(Mod.Lift))FreeFire(36);
                    break;
                case 3:
                    if(Fragments==5){
                        if(Has(Mod.Plate))power+=.25;
                        if(Has(Mod.Stampede) && ++fanRun%3==0)pulse=true;
                        if(star && Has(Mod.Tusk))Drive(4);
                    }else{
                        fanRun=0;
                        if(Fragments<=2 && Has(Mod.Flank))power+=1;
                        if(Fragments>=3 && Has(Mod.Middle))income+=.8;
                    }
                    if(star && Has(Mod.Herd))chainTime+=30;
                    if(Fury>0 && Has(Mod.Rumble))power+=.45;
                    if(star && Ammo*2<Capacity && Has(Mod.March))Refund(1);
                    if(Integrity<.15 && Has(Mod.Crush))power+=.6;
                    break;
                case 4:
                    if(LastCharge==120){
                        if(Has(Mod.Crest))power+=.30;
                        if(Has(Mod.Breaker) && ++fullCharges%3==0)pulse=true;
                        if(star && Has(Mod.Pearl))income+=1;
                        if(Integrity<.25 && Has(Mod.Undertow))power+=.6;
                        if(star && Has(Mod.Rain))chainTime+=45;
                        if(!star && Has(Mod.Current))Drive(5);
                    }else{
                        if(star && Has(Mod.LowTide))Drive(4);
                        if(LastCharge<60 && Has(Mod.Drift))power+=.9;
                    }
                    if(linked && Has(Mod.Frost))Echo(90);
                    break;
                case 5:
                    if(FullSpin){
                        if(Has(Mod.Iron))power+=.20;
                        if(Has(Mod.Forge) && ++spinHits%12==0)pulse=true;
                        if(Has(Mod.Rivet))income+=.45;
                        if(fault && Has(Mod.Sun))FreeFire(60);
                        if(star && skin==2 && Has(Mod.Cinder))Refund(1);
                    }else{
                        if(Has(Mod.Burn))power+=.5;
                        if(star && Has(Mod.Crank))Drive(2);
                    }
                    break;
            }
            switch(Mode){
                case 0:
                    if(++blitz>=BlitzPeriod){
                        blitz=0;pulse=true;
                        if(Has(Mod.LiveWire))power+=.75;
                        if(Has(Mod.AfterBeat))Drive(6);
                        if(Has(Mod.Roll))Refund(3);
                        if(Has(Mod.BrassBand))income+=1;
                        if(star && Has(Mod.Tremor))Echo(60);
                        if(Fury>0 && Has(Mod.RedShift))FreeFire(30);
                    }else if(blitz>=BlitzPeriod-3 && Has(Mod.Hammer))power+=.25;
                    break;
                case 1:
                    if(linked){
                        pulse=true;
                        if(Has(Mod.Wire))power+=.7;
                        if(Has(Mod.BountyLine))income+=2;
                        if(Has(Mod.Lead))Drive(5);
                        if(Has(Mod.Shadow))Refund(3);
                        if(fault && Has(Mod.Spyglass))Echo(120);
                        if(fault && Has(Mod.Eyrie))FreeFire(60);
                    }
                    if(star && cubeMarks==1 && Has(Mod.WakeUp))pulse=true;
                    if(star && Twin && Has(Mod.Pathfinder))power+=.25;
                    break;
                case 2:
                    if(PowerHits>0){
                        PowerHits--;
                        power+=Has(Mod.Minted)?.95:.65;
                        if(Has(Mod.CashBack))income+=.40;
                        if(star && Has(Mod.Payload))Drive(2);
                    }
                    break;
                case 3:
                    if(skinHits<=SeismicLimit){
                        power+=Has(Mod.Epicenter)?1.8:.8;
                        if(Has(Mod.PayDirt))income+=1;
                        if(Has(Mod.PulseTrain) && star && skinHits==4)pulse=true;
                    }
                    if(skin==2 && Has(Mod.Pressure))power+=.20;
                    if(skin==0 && Has(Mod.Outcrop))income+=.30;
                    break;
            }
            if(star){
                if(cubeMarks==1 && Has(Mod.Sunspot))power+=1;
                if(MarkHits%10==0 && Has(Mod.Tick))Drive(5);
                if(skin==1 && Has(Mod.Stain))income+=.25;
                if(Twin && Has(Mod.Scope))power+=.20;
                if(linked && Has(Mod.Chalk))income+=.40;
                if(MarkHits%25==0 && Has(Mod.Paint))Echo(60);
                if(Twin && Has(Mod.SplitPay))income+=.45;
                if(shield==0 && Has(Mod.PointBlank))power+=.40;
                if(MarkHits%5==0 && Has(Mod.Pace))Refund(1);
                if(cubeMarks<=5 && Has(Mod.InSight))Drive(2);
                if(Integrity<=.1 && Has(Mod.SignalFire))pulse=true;
                if(Streak<=3 && Has(Mod.Opener))income+=1;
                if(Streak==10 && Has(Mod.DoubleDigits))Drive(10);
                if(Streak==25 && Has(Mod.Quarter))Fill();
                if(Streak%30==0 && Has(Mod.Cheers))FreeFire(60);
                if(Streak>=15 && Has(Mod.Shine))income+=.20;
                if(Streak%20==0 && Has(Mod.Solo))pulse=true;
                if(Streak==40 && Has(Mod.Marathon))Echo(180);
                if(Streak%50==0 && Has(Mod.Meteor))power+=2;
                if(Meter==100 && Fury==0 && Has(Mod.Surplus))income+=.60;
            }else{
                bodyHits++;
                if(bodyHits%8==0 && Has(Mod.Needle))Drive(5);
                if(bodyHits%6==0 && Has(Mod.Scars))pulse=true;
                if(HeatBonus>=50 && Has(Mod.Molten))income+=.25;
            }
            if(Fury>0){
                if(Has(Mod.PowerTrip))power+=.12;
                if(Has(Mod.DoubleTime))income+=.2;
            }
            if(strike){
                if(Has(Mod.WingPay))income+=1;
                if(Has(Mod.Orbit))Drive(15);
            }
            if(Event==0 && Has(Mod.DoubleGold))income+=.35;
            if(Event==1 && Has(Mod.Eclipse))power+=.2;
            if(Integrity>.9 && Has(Mod.Edge))power+=.15;
            if(skin==2 && Has(Mod.Underside))power+=.20;
            if(linked){
                if(Has(Mod.Bind))power+=.15;
                if(Bridges==2 && Has(Mod.WirePay))income+=1;
                if(Has(Mod.Kick))Drive(2);
            }
            if(fault){
                if(Has(Mod.Flash))Prime(2);
                if(Has(Mod.Bridge))Refund(6);
                if(Has(Mod.Fracture))Credit(Budget/Layers*.02);
                if(Has(Mod.Ripples))Drive(10);
                if(Has(Mod.Lattice))Echo(60);
                if(Has(Mod.Sparkle))FreeFire(45);
                if(Has(Mod.Velocity))Accelerate(90);
            }
            if(pulse){
                LastPulse=true;
                PulseCount++;
                power+=1.5;
            }
            return power;
        }
        int bodyHits;
        bool kiteArmed;
    }
}
