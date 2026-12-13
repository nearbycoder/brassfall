using System;
using UnityEngine;
using static Brassfall.RangeRun;

namespace Brassfall
{
    // Read-only. The inventory derives from the exact record used in play.
    public partial class Session
    {
        static readonly string[] loadTabs={"STATS","ACTIVE MODS","ALL SHELVES","PERKS"};
        static string Quantity(int count,string unit)=>count+" "+unit+(count==1?"":char.IsLower(unit[0])?"s":"S");
        string InventoryLine=>Quantity(G.Ranks,"RANK")+"    /    "+Quantity(G.Fitted,"MOD");
        readonly int[] activeMods=new int[DesignCount];
        const int RowsPerLeaf=5;
        int loadTab,activeCount,activeCursor;
        int Leaf=>activeCursor/RowsPerLeaf;
        int LeafCount=>(activeCount+RowsPerLeaf-1)/RowsPerLeaf;

        void OpenLoadout()
        {
            activeCount=activeCursor=0;
            for(int i=0;i<DesignCount;i++)if(G.ActiveMod(i))activeMods[activeCount++]=i;
            shelf=G.Gun;
            LoadTab(0);
        }
        void LoadTab(int index)
        {
            loadTab=Wrap(index,loadTabs.Length);
            shelfList=loadTab==2;
            selection=shelf;
            paperTime=Time.unscaledTime;
        }
        void TurnLeaf(int dir)
        {
            if(LeafCount<=1)return;
            activeCursor=Wrap(Leaf+dir,LeafCount)*RowsPerLeaf;
            paperTime=Time.unscaledTime;
        }
        void LoadoutInput(int step,int shoulder,bool accept,bool alternate)
        {
            if(page!=Page.Loadout)return;
            if(loadTab==1 && activeCount==0 && accept){LoadTab(2);return;}
            int dir=Math.Sign(step);
            if(shoulder!=0){LoadTab(loadTab+shoulder);return;}
            if(loadTab==2){
                if(alternate){SetShelf(shelf+1);return;}
                if(shelfList){
                    selection=Wrap(selection+dir*(Math.Abs(step)==1?3:1),Shelves);
                    if(accept)SetShelf(selection);
                }else if(accept)LoadTab(2);
                else if(Math.Abs(step)==2)SetShelf(shelf+dir);
                else selection=Wrap(selection+dir,ShelfSize);
            }else if(loadTab==1 && activeCount>0){
                if(Math.Abs(step)==2)TurnLeaf(dir);
                else if(dir!=0){activeCursor=Wrap(activeCursor+dir,activeCount);paperTime=Time.unscaledTime;}
            }else if(dir!=0)LoadTab(loadTab+dir);
        }
        void Loadout()
        {
            Panel(900,638);
            float x=mid-406;
            Icon(Mark.Ammo,x,63,38,Brass);
            Txt(x+51,54,317,56,"LOADOUT",38,Paper,titleFont);
            Right(mid+404,54,463,55,InventoryLine,23,Teal);
            for(int i=0;i<loadTabs.Length;i++){
                float at=x+206*i;
                Rect area=new Rect(at,121,194,50);
                Print(ribbon,at,121,194,50,i==loadTab?Brass:Hot(area)?Rule:Metal);
                Center(at+97,121,184,50,loadTabs[i]+(i==1?"   "+activeCount:""),20,i==loadTab?Ink:Paper);
                if(Press(area)){LoadTab(i);return;}
            }
            switch(loadTab){
                case 0:StatsSheet(x);break;
                case 1:ActiveSheet(x);break;
                case 2:Catalog(x);break;
                case 3:PerkLedger(x);break;
            }
            Box(x,596,812,1,Rule);
            if(Button(x,608,137,49,"BACK",false,18,icon:Mark.Back)){Show(Page.Pause);return;}
            Txt(x+166,606,434,53,"VISIT THE EXCHANGE TO MAKE CHANGES",17,Ivory);
            if(loadTab==2 && !shelfList){
                if(Button(x+619,608,193,49,"ALL SHELVES",false,18,icon:Mark.Sheet))LoadTab(2);
            }else{
                Icon(Mark.Core,x+655,622,23,Teal);
                Txt(x+686,606,122,54,Quantity(G.Chips,"CHIP"),18,Teal);
            }
        }
        void StatsSheet(float x)
        {
            float r=x+359;
            Print(chit,x,192,332,386,Ivory);
            Txt(x+21,202,120,31,"EQUIPPED",17,Slate);
            Right(x+311,202,154,31,Modes[G.Gun],17,printsInk[0]);
            Plot(x+24,240,284,114,new Color(.14f,.12f,.07f,.12f),Rule);
            Specimen(G.Gun,x+166,293,229);
            Center(x+166,361,308,46,Guns[G.Gun].ToUpper(),31,Ink,titleFont);
            Center(x+166,407,315,33,"+"+(G.CollectionBonus*100).ToString("0.#")+"% BASE POWER FROM MODS",17,printsInk[1]);
            for(int j=0;j<22;j++)Box(x+18+13.7f*j,452,7,1,Rule);
            Badge(G.Mode+6,x+58,508,65,printsInk[1]);
            Txt(x+105,463,206,33,Sections[G.Mode+6].ToUpper(),24,Ink);
            Caption(x+105,495,208,65,Specialty(G.Mode),17,Slate);
            Txt(r+5,186,248,30,"CURRENT STATS",16,Brass);
            Right(r+309,186,110,30,"RANK",16,Brass);
            Right(r+447,186,118,30,"VALUE",16,Brass);
            for(int i=0;i<Parts.Length;i++){
                float y=219+i*45;
                if(i%2==0)Box(r,y,453,43,Metal);
                Print(diagrams[i],r+4,y+5,32,32,G.Rank[i]>0?Brass:Pale);
                Txt(r+46,y,166,42,metrics[i],18,G.Rank[i]>0?Paper:Pale);
                Right(r+309,y,100,42,G.Rank[i]+" / "+G.Limit(i),17,Pale);
                Right(r+447,y,132,42,Stat(i,0),20,G.Rank[i]>0?SignalGreen:Paper);
                Bar(r+220,y+38,90,2,(float)G.Rank[i]/G.Limit(i),Teal);
            }
        }
        void ActiveSheet(float x)
        {
            if(activeCount==0){
                Badge(G.Mode+6,mid,279,111,Teal);
                Center(mid,351,685,49,G.Fitted==0?"NO MODS FITTED":"NO ACTIVE MODS",31,Paper,titleFont);
                Center(mid,406,761,47,G.Fitted==0?"Earn a chip by damaging the cube. Spend it at the orange machine.":
                    "Your mods are for other weapons or modes. Their base power still counts.",18,Ivory,body);
                if(Button(mid-137,476,274,54,"BROWSE SHELVES",true,18,icon:Mark.Sheet))LoadTab(2);
                return;
            }
            if(Button(x,189,55,47,"<",false,23,LeafCount>1))TurnLeaf(-1);
            if(Button(x+367,189,55,47,">",false,23,LeafCount>1))TurnLeaf(1);
            Center(x+211,186,288,50,"EFFECTS    /    "+(Leaf+1)+" OF "+LeafCount,18,Brass);
            for(int n=Leaf*RowsPerLeaf;n<Math.Min(activeCount,(Leaf+1)*RowsPerLeaf);n++){
                int id=activeMods[n],group=id/ShelfSize;
                float y=251+(n%RowsPerLeaf)*66;
                Rect row=new Rect(x,y,422,60);
                bool chosen=activeCursor==n;
                Box(x,y,422,60,Metal);
                ListHighlight(row,chosen);
                if(group<6)Silhouette(group,x+14,y+17,60,Ivory);
                else Icon(shelfArt[group-6],x+23,y+13,34,Teal);
                Txt(x+91,y,213,60,Designs[id].Name.ToUpper(),21,chosen?Brass:Paper);
                Right(x+408,y,118,60,Sections[group].ToUpper(),16,chosen?Brass:Pale);
                if(chosen && MenuFocus)FocusFrame(row);
                if(Press(row)){activeCursor=n;paperTime=Time.unscaledTime;}
            }
            int chosenId=activeMods[activeCursor],section=chosenId/ShelfSize;
            float r=x+450+10*(1-Settle(paperTime,7));
            Print(chit,r,193,362,385,Ivory);
            Txt(r+22,205,170,33,"MOD  #"+(chosenId+1).ToString("000"),16,Slate);
            Right(r+340,205,188,33,Status(section),16,printsInk[1]);
            Box(r+22,239,318,1,Slate);
            Badge(section,r+181,314,122,printsInk[section%3]);
            Center(r+181,390,339,48,Designs[chosenId].Name.ToUpper(),29,Ink,titleFont);
            Caption(r+25,437,312,70,Designs[chosenId].Text,19,Slate,true);
            Stamp(r+111,521,140,32,"ACTIVE",printsInk[1]);
        }
    }
}
