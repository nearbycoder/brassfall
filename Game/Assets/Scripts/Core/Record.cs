using System;
using System.IO;
using System.Security.Cryptography;

namespace Brassfall
{
    // Save only legal inputs, never serialized levels, money, or inventory.
    public sealed class Record
    {
        public readonly RangeRun Game = new RangeRun();
        readonly MemoryStream log = new MemoryStream();
        // Records up to this boundary use the original auto-fire rules.
        int legacyWords;
        uint last;
        int run;
        const uint Menu = 1u << 24;
        public void Tick(int x,int y,bool fire,bool drive)
        {
            x=Math.Max(-1024,Math.Min(1023,x));
            y=Math.Max(-1024,Math.Min(1023,y));
            uint input=(uint)((x+1024) | ((y+1024)<<11) | (fire?1<<22:0) | (drive?1<<23:0));
            if(input!=last || run>=128)Flush();
            last=input;run++;
            Game.Step(x,y,fire,drive);
        }
        public bool Command(int id)
        {
            if(id<0 || id>17)return false;
            bool ok=id<8?Game.Buy(id):id<11?Game.Advance(id-8):id==11?Game.Refill():Game.Equip(id-12);
            if(ok){Flush();last=Menu+(uint)id;run=1;Flush();}
            return ok;
        }
        void Flush()
        {
            if(run==0)return;
            uint v=last|((uint)(run-1)<<25);
            for(int i=0;i<4;i++)log.WriteByte((byte)(v>>(i*8)));
            run=0;
        }
        public byte[] Save()
        {
            Flush();
            byte[] bytes=new byte[log.Length+36];
            bytes[32]=2;
            for(int i=0;i<3;i++)bytes[33+i]=(byte)(legacyWords>>(8*i));
            log.Position=0;log.Read(bytes,36,(int)log.Length);
            using(var sha=SHA256.Create())sha.ComputeHash(bytes,32,bytes.Length-32).CopyTo(bytes,0);
            return bytes;
        }
        public static Record Read(byte[] bytes)
        {
            if(bytes==null || bytes.Length<36 || bytes.Length%4!=0 || bytes.Length>32000036 || (bytes[32]!=1 && bytes[32]!=2))return null;
            using(var sha=SHA256.Create())
            {
                var hash=sha.ComputeHash(bytes,32,bytes.Length-32);
                for(int i=0;i<32;i++)if(hash[i]!=bytes[i])return null;
            }
            var r=new Record();
            int words=(bytes.Length-36)/4;
            r.legacyWords=bytes[32]==1 ? words : bytes[33]+256*bytes[34]+65536*bytes[35];
            if(r.legacyWords>words)return null;
            for(int p=36;p<bytes.Length;p+=4)
            {
                r.Game.Classic=(p-36)/4<r.legacyWords;
                uint v=BitConverter.ToUInt32(bytes,p);
                int count=(int)(v>>25)+1;
                if((v&Menu)!=0)
                {
                    if(count!=1 || !r.Command((int)(v&0xffffff)))return null;
                }
                else
                {
                    if(r.Game.Ticks+count>8000000)return null;
                    for(int i=0;i<count;i++)r.Tick((int)(v&2047)-1024,(int)((v>>11)&2047)-1024,(v&(1<<22))!=0,(v&(1<<23))!=0);
                }
            }
            r.Flush();
            r.Game.Classic=false;
            return r;
        }
    }
}
