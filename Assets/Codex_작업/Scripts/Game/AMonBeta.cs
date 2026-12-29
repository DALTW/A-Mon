using UnityEngine;
using System;
using System.Linq;
using System.Collections.Generic;

namespace AMon
{
    [Serializable] public class Art
    {
        [Tooltip("스페이드, 하트, 다이아, 클로버 순입니다. 무늬별로 악마, A, 2~10, 천사 순서입니다.")]
        public Texture2D[] cards=new Texture2D[48];
        public Texture2D back;
        [Tooltip("카이, 바론, 미나, 잭")] public Texture2D[] cast=new Texture2D[4];
        [Tooltip("기본, 천사, 악마")] public Texture2D[] dealer=new Texture2D[3], felt=new Texture2D[3],floor=new Texture2D[3];
        public Texture2D hall;
        [Tooltip("카이 콜, 바론 올인, 바론 탈락")] public Texture2D[] cutins=new Texture2D[3];
    }
    [Serializable] public class Layout
    {
        public Color gold=new Color32(241,199,125,255),accent=new Color32(112,239,209,255);
        [Range(.78f,1.15f)]public float tableScale=1;
        [Range(.15f,1)]public float feltLight=.52f,floorLight=.39f;
        public Vector2 handCenter=new Vector2(800,656),boardCenter=new Vector2(800,444);
        [Range(78,154)]public float handWidth=118;
        [Range(65,123)]public float boardWidth=98;
        [Range(0,18)]public float fanDegrees=8;
        [Range(.65f,1.3f)]public float portraitScale=1;
        public Vector2 dealerCenter=new Vector2(800,137);
        [Range(.5f,1.4f)]public float dealerScale=1;
        public Vector2 leftSeat=new Vector2(247,343),rightSeat=new Vector2(1353,343),farSeat=new Vector2(525,125);
        public string koreanFont="Malgun Gothic", titleFont="Georgia";
    }
    public class AMonBeta:MonoBehaviour
    {
        [Header("01    게임 규칙    /    다음 게임부터 적용")]
        public Stakes stakes=new Stakes();
        [Header("02    원본 이미지")]
        public Art art=new Art();
        [Header("03    화면 배치와 색상")]
        public Layout layout=new Layout();
        [Header("04    진행과 연출")]
        [Range(.12f,2.5f)]public float botDelay=.76f;
        [Range(.1f,1f)]public float dealDuration=.37f;
        [Range(0,1)]public float soundVolume=.32f;
        [Range(0,1)]public float musicVolume=.18f;
        public bool useCutins=true;
        [Range(.3f,2)]public float cutinSeconds=.8f;
        [Header("05    LAN")]
        [Range(1024,65535)]public int port=47831;
        [Header("06    렌더링")]
        public Shader surface;
        public Camera tableCamera;
        [NonSerialized]public State state;
        [NonSerialized]public TableSkin skin;
        [NonSerialized]public Stage3D stage;
        [NonSerialized]public int lastPayer=-1,previousBoard;
        [NonSerialized]public Room room;
        [NonSerialized]public Stakes live;
        [NonSerialized]public int me,joined,cut=-1;
        [NonSerialized]public float changed,cutTime,acted;
        [NonSerialized]public string notice="";
        Table game;
        CasinoTable table;
        BetaUI ui;
        float next;
        AudioSource audioOut;
        AudioClip tap,coin;
        bool wasBackground;
        public bool Host=>room==null||room.Host;
        void Awake(){
            wasBackground=Application.runInBackground;Application.runInBackground=true;
            skin=GetComponent<TableSkin>();
            stage=GetComponent<Stage3D>();
            if(stage&&(!stage.enabled||!stage.models||!stage.motion))stage=null;
            if(stage){skin=null;stage.Open(this,tableCamera);}
            else if(!skin||!skin.enabled||!skin.normal){skin=null;table=new CasinoTable(tableCamera,surface);}
            else {tableCamera.clearFlags=CameraClearFlags.SolidColor;tableCamera.backgroundColor=new Color(.037f,.025f,.043f);}
            ui=new BetaUI(this);
            if(stage)soundVolume=PlayerPrefs.GetFloat(VolumeKey,soundVolume);
            live=stakes;audioOut=gameObject.AddComponent<AudioSource>();
            audioOut.playOnAwake=false;tap=Sound(false);coin=Sound(true);
            table?.Set(null,art,layout);if(stage)Music();
        }
        AudioClip Sound(bool chip){
            var rng=new System.Random(31);
            float[] data=new float[5200];
            for(int i=0;i<data.Length;i++){
                float t=i/44100f;
                float noise=(float)rng.NextDouble()*2-1;
                data[i]=chip?(.28f*Mathf.Sin(t*15100)+.18f*Mathf.Sin(t*24880)+.35f*noise)*Mathf.Exp(-46*t):
                    noise*(.24f*Mathf.Exp(-29*t)+.32f*Mathf.Exp(-Mathf.Abs(t-.046f)*180));
            }
            var clip=AudioClip.Create(chip?"Chip":"Deal",data.Length,1,44100,false);
            clip.SetData(data,0);return clip;
        }
        public void Back(string message=""){
            room?.Dispose();room=null;game=null;state=null;me=joined=0;notice=message;cut=-1;
            live=stakes;ui.Reset();if(stage){Hush();stage.Clear();}
        }
        public void Connect(string ip){
            Back();
            try{
                room=new Room();
                if(ip==null){room.Open(port);joined=1;}
                else room.Join(ip,port);
            }catch(Exception){Back("연결할 수 없습니다. IPv4 주소와 포트를 확인하세요.");}
        }
        public void Begin(){
            if(!Host)return;
            live=JsonUtility.FromJson<Stakes>(JsonUtility.ToJson(stakes));
            game=new Table(live,room?.Count??1,Guid.NewGuid().GetHashCode());
            for(int i=1;i<4;i++)game.s.players[i].bot=room==null||!room.Human(i);
            notice="";Sync();
        }
        public void Choose(string cmd,int amount=0){
            if(state==null)return;
            try{
                if(!Host)room.Send(state,cmd,amount);
                else if(game.Input(0,cmd,amount))Sync();
            }catch(Exception){Back("방 연결이 종료되었습니다.");}
        }
        void Sync(){
            room?.Broadcast(game,live);
            if(game!=null)Show(game.s.View(0));
        }
        // The 3D stage calls this once the matching shot has been shown.
        public void Present(State shown){
            if(state==null||shown.step!=state.step||shown.round!=state.round)changed=Time.unscaledTime;
            state=shown;acted=Time.unscaledTime;
            next=acted+(state.step<=Step.Gift?.18f:botDelay*.5f);
            ui.Refresh();
        }
        // Recorded sounds of the 3D table. A missing file falls back to the simple tap.
        AudioSource[] voices;AudioSource pulse;int voice;
        readonly System.Collections.Generic.Dictionary<string,AudioClip> cues=new System.Collections.Generic.Dictionary<string,AudioClip>();
        public const string VolumeKey="AMon.EffectVolume";
        public void SetVolume(float v){soundVolume=v;if(pulse)pulse.volume=Mathf.Sqrt(v);PlayerPrefs.SetFloat(VolumeKey,v);}
        AudioSource Voice(){var a=gameObject.AddComponent<AudioSource>();a.playOnAwake=false;return a;}
        public void Cue(string name,float vary=0){
            if(!cues.TryGetValue(name,out var clip))cues[name]=clip=Resources.Load<AudioClip>("효과음/"+name);
            if(!clip){Ring(false);return;}
            if(voices==null){voices=new AudioSource[6];for(int i=0;i<voices.Length;i++)voices[i]=Voice();pulse=Voice();}
            float loud=Mathf.Sqrt(soundVolume);
            if(name=="tension_heartbeat"){if(!pulse.isPlaying){pulse.clip=clip;pulse.volume=loud;pulse.Play();}return;}
            var v=voices[voice=(voice+1)%voices.Length];
            v.pitch=1+UnityEngine.Random.Range(-vary,vary);v.volume=loud;v.clip=clip;v.Play();
        }
        // One looping track for the 3D game. It starts low so the effects stay clear.
        AudioSource music;
        public const string MusicKey="AMon.MusicVolume";
        void Music(){
            var clip=Resources.Load<AudioClip>("배경음악/bgm_deadly_roulette");if(!clip)return;
            music=Voice();music.clip=clip;music.loop=true;music.priority=0;SetMusic(PlayerPrefs.GetFloat(MusicKey,musicVolume));music.Play();
        }
        public void SetMusic(float v,bool keep=false){musicVolume=v;if(music)music.volume=v;if(keep)PlayerPrefs.SetFloat(MusicKey,v);}
        public void Hush(){pulse?.Stop();if(voices!=null)foreach(var v in voices)v.Stop();}
        public void Ring(bool chip)=>audioOut.PlayOneShot(chip?coin:tap,soundVolume);
        void Show(State fresh){
            if(fresh==null)return;
            if(stage){stage.Push(fresh);return;}
            bool phase=state==null||fresh.step!=state.step||fresh.round!=state.round;
            if(phase){
                changed=Time.unscaledTime;
                previousBoard=state!=null&&fresh.round==state.round?state.board.Length:0;
            }
            lastPayer=state!=null&&fresh.round==state.round&&fresh.pot>state.pot?state.actor:-1;
            if(state!=null&&fresh.round==state.round&&state.actor>=0){
                int i=state.actor;var p=fresh.players[i];
                if(p.avatar==0&&p.action.StartsWith("콜"))cut=0;
                else if(p.avatar==1&&p.action.StartsWith("올인"))cut=1;
                else cut=-1;
                if(fresh.over&&fresh.players.Any(q=>q.avatar==1&&q.chips==0))cut=2;
                cutTime=Time.unscaledTime;
            }else cut=-1;
            bool paid=state!=null&&fresh.pot>state.pot;
            if(phase||paid)audioOut.PlayOneShot(paid?coin:tap,soundVolume);
            acted=Time.unscaledTime;
            state=fresh;
            next=acted+(state.step<=Step.Gift?.18f:botDelay);
            ui.Refresh();
        }
        void Update(){
            try{
                room?.Tick(game,m=>{me=m.id;joined=m.count;live=m.rules;Show(m.view);});
                if(room!=null&&room.Host){
                    joined=room.Count;
                    if(room.updated)Sync();
                }
            }catch(Exception){Back("방 연결이 종료되었습니다. 방 주소와 인원을 확인하세요.");}
            if(game!=null&&state!=null&&Time.unscaledTime>=next&&state.step!=Step.Result&&!(stage&&stage.Busy)){
                for(int i=1;i<4;i++)if(state.players[i].bot&&state.Waiting(i)){
                    game.Bot(i);Sync();break;
                }
            }
            table?.Set(state,art,layout);
        }
        void OnGUI(){if(ui!=null)ui.Draw();}
        void OnDestroy(){
            room?.Dispose();table?.Dispose();ui?.Dispose();
            if(tap)Destroy(tap);if(coin)Destroy(coin);
            Application.runInBackground=wasBackground;
        }
    }
}
