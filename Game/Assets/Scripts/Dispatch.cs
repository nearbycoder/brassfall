using System;
using UnityEngine;
using static Brassfall.RangeRun;

namespace Brassfall
{
    public partial class Session
    {
        Texture2D prints;
        static readonly Color[] sectorInk={
            Art.Hex("ffb358"),Art.Hex("fc8a4d"),Art.Hex("a0dadc"),
            Art.Hex("abbff6"),Art.Hex("ff7553"),Art.Hex("c3d6ab")};
        void Landscape(int area,float x,float y,float width,float height)
        {
            float u=(area%2)*.5f,v=(2-area/2)/3f;
            float crop=Mathf.Min(1,8*height/(3*width));
            GUI.DrawTextureWithTexCoords(new Rect(x,y,width,height),prints,
                new Rect(u+.001f,v+(1-crop)/6+.001f,.498f,crop/3-.002f));
        }
        void Ticket(float x,float y)
        {
            var matrix=GUI.matrix;
            float rise=1-Settle(opened+.16f,4);
            y+=rise*36;
            Pivot(-2+rise*3,new Vector2(x+161,y+87));
            Print(chit,x+5,y+8,348,197,Carbon);
            Print(chit,x,y,348,197,Ivory);
            Landscape(G.Zone,x+15,y+14,318,88);
            Txt(x+18,y+106,203,36,Zones[G.Zone].ToUpper(),25,Ink,titleFont);
            Right(x+328,y+106,117,35,"CORE "+G.Level.ToString("00")+" / 30",18,Ink);
            for(int i=0;i<30;i++){
                float a=x+18+i*9.7f+i/5*4;
                Box(a,y+146,7,7,i<G.Level-1||G.State==Phase.Complete?Ink:i==G.Level-1?Rust:Art.Hex("b8ab8a"));
            }
            Txt(x+18,y+157,300,27,hasSave?G.Stamps+" STAMPS    /    "+inks[G.InkTier+1].ToUpper():"FIRST SHIFT    /    ROOK",16,Slate);
            Right(x+324,y+157,92,27,hasSave?G.State==Phase.Complete?"CLEARED":"ON FILE":"NEW",16,Art.Hex("9c301a"));
            GUI.matrix=matrix;
        }
    }
}
