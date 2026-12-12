using System;
using System.IO;
using System.Security.Cryptography;

namespace Brassfall
{
    // Save only legal inputs, never serialized levels, money, or inventory.
    public sealed class Record
    {
        public readonly RangeRun Game;
        public Record():this(false) {}
        internal Record(bool old){Game=new RangeRun(old);}
        readonly MemoryStream log = new MemoryStream();
        // Records up to this boundary use the original auto-fire rules.
        int legacyWords,previousWords;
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
        public const int Collect=18,PinBase=19;
        public bool Command(int id)
        {
            if(id<0 || id>=PinBase+RangeRun.Parts.Length)return false;
            bool ok;
            if(id<8)ok=Game.Buy(id);
            else if(id<11)ok=Game.Advance(id-8);
            else if(id==11)ok=Game.Refill();
            else if(id<Collect)ok=Game.Equip(id-12);
            else if(id==Collect)ok=Game.Recover();
            else ok=Game.Pin(id-PinBase);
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
            byte[] bytes=new byte[log.Length+40];
            bytes[32]=4;
            for(int i=0;i<3;i++)bytes[33+i]=(byte)(legacyWords>>(8*i));
            BitConverter.GetBytes(previousWords).CopyTo(bytes,36);
            log.Position=0;log.Read(bytes,40,(int)log.Length);
            using(var sha=SHA256.Create())sha.ComputeHash(bytes,32,bytes.Length-32).CopyTo(bytes,0);
            return bytes;
        }
        public static Record Read(byte[] bytes)
        {
            if(bytes==null || bytes.Length<36 || bytes.Length%4!=0 || bytes.Length>32000040 || bytes[32]<1 || bytes[32]>4)return null;
            using(var sha=SHA256.Create())
            {
                var hash=sha.ComputeHash(bytes,32,bytes.Length-32);
                for(int i=0;i<32;i++)if(hash[i]!=bytes[i])return null;
            }
            int header=bytes[32]>=3?40:36;
            if(bytes.Length<header)return null;
            int words=(bytes.Length-header)/4;
            int previous=bytes[32]>=3?BitConverter.ToInt32(bytes,36):words;
            int classic=bytes[32]==1?words:bytes[33]+256*bytes[34]+65536*bytes[35];
            if(classic>previous || previous>words)return null;
            var r=new Record(previous>0);
            for(int p=header;p<bytes.Length;p+=4)
            {
                int word=(p-header)/4;
                // Flush at each boundary even if the adjacent inputs happen to be identical.
                if(word==classic){r.Flush();r.legacyWords=(int)r.log.Length/4;}
                if(word==previous){r.Flush();r.previousWords=(int)r.log.Length/4;r.Game.Migrate();}
                r.Game.Classic=word<classic;
                uint v=BitConverter.ToUInt32(bytes,p);
                int count=(int)(v>>25)+1;
                if((v&Menu)!=0)
                {
                    int id=(int)(v&0xffffff);
                    if(count!=1 || (id>=Collect && (bytes[32]<4 || word<previous)) || !r.Command(id))return null;
                }
                else
                {
                    if(r.Game.Ticks+count>8000000)return null;
                    for(int i=0;i<count;i++)r.Tick((int)(v&2047)-1024,(int)((v>>11)&2047)-1024,(v&(1<<22))!=0,(v&(1<<23))!=0);
                }
            }
            r.Flush();
            if(classic==words)r.legacyWords=(int)r.log.Length/4;
            if(previous==words)r.previousWords=(int)r.log.Length/4;
            r.Game.Migrate();
            return r;
        }
    }
}
