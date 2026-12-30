using UnityEngine;
using UnityEngine.Video;

namespace AMon
{
    // Plays once when the game starts, then uncovers the lobby. Going back to the lobby does not repeat it.
    [DisallowMultipleComponent]
    public sealed class OpeningMovie : MonoBehaviour
    {
        [Header("오프닝 영상  /  게임을 켤 때 한 번 재생")]
        [InspectorName("오프닝 재생")] public bool play=true;
        [InspectorName("영상 파일")] public VideoClip clip;
        [InspectorName("소리 크기"),Range(0,1)] public float volume=.7f;
        [InspectorName("건너뛰기 허용")] public bool canSkip=true;
        [InspectorName("로비로 넘어가는 시간 (초)"),Range(.1f,2)] public float fade=.8f;
        const float PrepareLimit=12;
        VideoPlayer player;
        AudioSource speaker;
        float begun,retry,ending=-1;
        bool started;
        public bool Active{get;private set;}
        // The lobby is already drawn underneath while the last frame fades out.
        public bool Covers=>Active&&ending<0;
        public float Cover=>ending<0?1:1-Mathf.Clamp01((Time.unscaledTime-ending)/Mathf.Max(.1f,fade));
        public Texture Frame=>player&&player.isPrepared?player.texture:null;
        void Awake(){
            if(!play||!clip)return;
            speaker=gameObject.AddComponent<AudioSource>();speaker.playOnAwake=false;speaker.spatialBlend=0;speaker.volume=volume;
            player=gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake=false;player.isLooping=false;player.source=VideoSource.VideoClip;player.clip=clip;
            player.renderMode=VideoRenderMode.APIOnly;player.skipOnDrop=true;
            player.audioOutputMode=VideoAudioOutputMode.AudioSource;player.controlledAudioTrackCount=1;
            player.EnableAudioTrack(0,true);player.SetTargetAudioSource(0,speaker);
            player.prepareCompleted+=p=>{if(Covers)p.Play();};
            player.sendFrameReadyEvents=true;player.frameReady+=(p,f)=>{if(f>0){started=true;p.sendFrameReadyEvents=false;}};
            player.loopPointReached+=p=>Skip();
            player.errorReceived+=(p,m)=>{Debug.LogWarning("오프닝 영상을 재생하지 못해 로비로 넘어갑니다. "+m);Skip();};
            begun=Time.unscaledTime;Active=true;
        }
        void Start(){
            if(!Active)return;
            begun=Time.unscaledTime;player.Prepare();
        }
        public void Skip(){if(Covers)ending=Time.unscaledTime;}
        void Update(){
            if(!Active)return;
            // The first Play can be left paused while the window is behind another one. Ask again until it runs.
            if(Covers&&player.isPrepared&&!player.isPlaying&&Time.unscaledTime>retry){retry=Time.unscaledTime+.5f;player.Play();}
            if(!started&&Time.unscaledTime-begun>PrepareLimit)Skip();
            speaker.volume=volume*Cover;
            if(Cover<=0)Close();
        }
        void Close(){
            Active=false;player.Stop();
            Destroy(player);Destroy(speaker);
        }
    }
}
