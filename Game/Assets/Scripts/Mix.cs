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
            desks[0]=Voice();desks[1]=Voice();
            desks[0].priority=desks[1].priority=10;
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
                    float lift=cue==Cue.Bull?Mathf.Min(G.Streak,40)*.002f:0;
                    if(G.Fury>0)lift+=.035f;
                    voice.pitch=1f+lift+Mathf.Sin(G.Shots*17.4f)*.036f;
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
        readonly AudioSource[] desks=new AudioSource[2];
        readonly float[] gains=new float[2];
        int activeDeck,playingZone=-1;
        float crossfade,scoreLevel;
        static readonly string[] Songs={"Dead Weight","Kiln Road","Below Zero","Night Relay","Firebreak","Last Transmission"};
        void Music(float level)
        {
#if BRASS_CAPTURE
            if(proof && !auditAudio)return;
#endif
            int next=G.Zone;
            var live=desks[activeDeck];
            bool overlap=live.clip && live.isPlaying && live.time>=live.clip.length-4.15f;
            if(next!=playingZone || overlap)
            {
                var clip=next==playingZone?live.clip:Resources.Load<AudioClip>("Sound/Shift"+next);
                playingZone=next;
                if(clip)
                {
                    activeDeck=1-activeDeck;
                    var player=desks[activeDeck];
                    player.Stop();player.clip=clip;player.volume=0;
                    player.Play();
                    crossfade=live.isPlaying?0:.72f;
                }
            }
            crossfade=Mathf.MoveTowards(crossfade,1,Time.unscaledDeltaTime/4);
            gains[activeDeck]=Mathf.Sin(crossfade*Mathf.PI*.5f);
            gains[1-activeDeck]=Mathf.Cos(crossfade*Mathf.PI*.5f);
            scoreLevel=Mathf.MoveTowards(scoreLevel,page==Page.Play || page==Page.Title?1:.57f,Time.unscaledDeltaTime*1.1f);
            for(int i=0;i<desks.Length;i++)
            {
                var track=desks[i];
                track.volume=level*musicVolume*scoreLevel*gains[i]*.66f;
                if(i!=activeDeck && crossfade>=1 && track.clip)
                {
                    var old=track.clip;
                    track.Stop();track.clip=null;
                    if(old!=desks[activeDeck].clip)Resources.UnloadAsset(old);
                }
            }
        }
        void LateUpdate()
        {
            DrawGrains();
            float level=audioOn?master:0;
            Music(level);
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
