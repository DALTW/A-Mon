using UnityEngine;
using System;

namespace AMon
{
    [Serializable] public class VoiceLines
    {
        [InspectorName("폴드")] public AudioClip fold;
        [InspectorName("체크")] public AudioClip check;
        [InspectorName("벳")] public AudioClip bet;
        [InspectorName("올인")] public AudioClip allIn;
        [InspectorName("콜")] public AudioClip call;
        [InspectorName("레이즈")] public AudioClip raise;
    }
    // Each character says the action they just chose. One voice at a time.
    public sealed class Voices : MonoBehaviour
    {
        [Header("캐릭터 보이스  /  베팅 행동을 말로 알려 줍니다")]
        [InspectorName("보이스 재생")] public bool play=true;
        [InspectorName("음량"),Range(0,1)] public float volume=.8f;
        [InspectorName("대사가 끝날 때까지 AI가 기다림")] public bool botsWait=true;
        [InspectorName("카이")] public VoiceLines kai=new VoiceLines();
        [InspectorName("바론")] public VoiceLines baron=new VoiceLines();
        [InspectorName("미나")] public VoiceLines mina=new VoiceLines();
        [InspectorName("잭")] public VoiceLines jack=new VoiceLines();
        // The free ElevenLabs plan asks for this credit and does not allow commercial use.
        public const string Credit="캐릭터 보이스    ElevenLabs (elevenlabs.io)";
        AudioSource mouth;
        float ends;
        public float Remaining=>play&&botsWait?Mathf.Max(0,ends-Time.unscaledTime):0;
        void Awake(){
            mouth=gameObject.AddComponent<AudioSource>();
            mouth.playOnAwake=false;mouth.spatialBlend=0;mouth.priority=16;
        }
        // Called with the state before and after every change, on the host and on guests.
        public void Observe(State old,State now){
            if(!play||old==null||old.round!=now.round||now.revision!=old.revision+1)return;
            if(old.actor<0||old.picking||old.step<Step.Preflop||old.step>Step.River)return;
            var was=old.players[old.actor];var p=now.players[old.actor];
            var lines=was.avatar==0?kai:was.avatar==1?baron:was.avatar==2?mina:jack;
            // The table's own words, because a refund can already have lowered the amount paid.
            string head=p.Name+"   ";if(!now.news.StartsWith(head))return;
            string word=now.news.Substring(head.Length).Split(' ')[0];
            Say(word=="폴드"?lines.fold:word=="체크"?lines.check:word=="벳"?lines.bet:word=="올인"?lines.allIn:word=="콜"?lines.call:word=="레이즈"?lines.raise:null);
        }
        void Say(AudioClip clip){
            mouth.Stop();ends=0;
            if(!clip)return;
            mouth.clip=clip;mouth.volume=volume;mouth.Play();
            ends=Time.unscaledTime+clip.length;
        }
        public void Hush(){if(mouth)mouth.Stop();ends=0;}
    }
}
