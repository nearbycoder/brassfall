using UnityEngine;
using System.Collections.Generic;

namespace Brassfall
{
    public partial class Session
    {
        readonly Dictionary<string,AudioClip> soundBank=new Dictionary<string,AudioClip>();
        static readonly string[] cues={
            "Rook","Jackal","Harrier","Mammoth","Osprey","Atlas",
            "Hit","Bull","Cache","Link","Open","Surge","Event","Clear","Buy","Dry","Strike","Fault",
            "Click","Equip","Charge","Air","Victory"
        };
        readonly AudioSource[] shots=new AudioSource[10];
        AudioSource room,ui,noise;
        int channel,heardGun=-1,heardCharge;
        float lastHit=-1;
        AudioSource Voice()
        {
            var v=gameObject.AddComponent<AudioSource>();
            v.playOnAwake=false;v.spatialBlend=0;
            return v;
        }
        void SoundSetup()
        {
            ui=Voice();noise=Voice();room=Voice();
            for(int i=0;i<shots.Length;i++)shots[i]=Voice();
            foreach(string name in cues)soundBank[name]=Resources.Load<AudioClip>("Sound/"+name);
            room.clip=soundBank["Air"];room.volume=0;room.loop=true;
            if(room.clip)room.Play();
        }
        void Sample(string name,float gain,bool menu=false)
        {
            if(!audioOn || !soundBank.TryGetValue(name,out var clip) || !clip)return;
            (menu?ui:noise).PlayOneShot(clip,gain);
        }
        void Sound(Cue cue)
        {
            if(!audioOn)return;
            if(cue==Cue.Shot || cue==Cue.Miss || cue==Cue.Bull || cue==Cue.Cache)
            {
                var clip=soundBank[RangeRun.Guns[G.Gun]];
                if(clip){
                    var voice=shots[channel++%shots.Length];
                    voice.pitch=1f+Mathf.Sin(G.Shots*17.4f)*.047f;
                    voice.clip=clip;
                    voice.Play();
                }
                if(cue==Cue.Cache)Sample("Cache",.72f);
                if(cue!=Cue.Miss && Time.unscaledTime-lastHit>.084f)
                {
                    lastHit=Time.unscaledTime;
                    Sample(cue==Cue.Bull?"Bull":"Hit",cue==Cue.Bull?.36f:.26f);
                }
                return;
            }
            if(cue==Cue.Buy){Sample("Buy",.7f,true);return;}
            Sample(cue.ToString(),cue==Cue.Clear?.89f:cue==Cue.Dry?.35f:.64f);
        }
        void LateUpdate()
        {
            float level=audioOn?master:0;
            ui.volume=level*uiVolume;
            noise.volume=level*effectsVolume;
            room.volume=noise.volume*(page==Page.Play?.12f:.055f);
            foreach(var channel in shots)channel.volume=noise.volume*(G.Gun==5?.31f:G.Gun==4?.74f:.5f);
            if(page==Page.Play)
            {
                if(heardGun>=0 && heardGun!=G.Gun)Sample("Equip",.62f);
                if(G.Charge>0 && heardCharge==0)Sample("Charge",.22f);
                heardCharge=G.Charge;heardGun=G.Gun;
            }
        }
    }
}
