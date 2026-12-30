using UnityEngine;

namespace AMon
{
    // Background music: one looping track per place, cross-faded. A track that is faded out keeps its position.
    public sealed class Music : MonoBehaviour
    {
        [Header("배경음악  /  장면이 바뀌면 자연스럽게 이어집니다")]
        [InspectorName("배경음악 재생")] public bool play=true;
        [InspectorName("로비")] public AudioClip lobby;
        [InspectorName("게임 테이블")] public AudioClip table;
        [InspectorName("균형 승부")] public AudioClip balance;
        [InspectorName("음량"),Range(0,1)] public float volume=.45f;
        [InspectorName("곡이 바뀌는 시간 (초)"),Range(.1f,4)] public float fade=1.2f;
        // The licence (CC BY 4.0) asks for this credit wherever the game is shared.
        public const string Credit="음악    \"Deadly Roulette\", \"Bass Walker\", \"Dances and Dames\"\nKevin MacLeod (incompetech.com)    ·    CC BY 4.0 (creativecommons.org/licenses/by/4.0)    ·    반복 재생용으로 편집";
        readonly AudioSource[] decks=new AudioSource[3];
        readonly float[] level=new float[3];
        AMonBeta app;
        // -1 none, 0 lobby, 1 table, 2 balance
        public int Track{get;private set;}=-1;
        void Awake(){
            app=GetComponent<AMonBeta>();
            for(int i=0;i<3;i++){
                var d=decks[i]=gameObject.AddComponent<AudioSource>();
                d.playOnAwake=false;d.loop=true;d.spatialBlend=0;d.volume=0;d.priority=0;
            }
        }
        void Update(){
            Track=!play||app.movie&&app.movie.Covers?-1:app.state==null?0:app.Balancing?2:1;
            for(int i=0;i<3;i++){
                var d=decks[i];var clip=i==0?lobby:i==1?table:balance;
                if(d.clip!=clip){d.Stop();d.clip=clip;level[i]=0;}
                if(!clip)continue;
                // A new visit to the lobby, a table or a balance match starts its track again; the table resumes after a balance match.
                if(Track==i&&level[i]<=0&&!d.isPlaying){
                    if(i!=1||Restart)d.time=0;
                    if(i==1)Restart=false;
                    d.Play();
                }
                level[i]=Mathf.MoveTowards(level[i],Track==i?1:0,Time.unscaledDeltaTime/Mathf.Max(.1f,fade));
                d.volume=volume*Mathf.Sin(level[i]*Mathf.PI*.5f);
                if(level[i]<=0&&d.isPlaying)d.Pause();
            }
            if(Track==0)Restart=true;
        }
        bool Restart=true;
    }
}
