using UnityEngine;
using System;
using System.Collections.Generic;
namespace AMon
{
    // The Beta03 table. Owns every 3D object on it and places them from the presented game state.
    // Seats are relative here: 0 is the local player, then clockwise left, far and right.
    [DisallowMultipleComponent]
    [AddComponentMenu("A-Mon/Beta03 3D Stage")]
    public sealed partial class Stage3D:MonoBehaviour
    {
        [Header("Beta 03    /    v11 3D 테이블")]
        [InspectorName("손·테이블·소품 모델")] public StageModels models;
        [InspectorName("v11 동작 데이터")] public TextAsset motion;
        [Header("재질")]
        [InspectorName("손과 소매")] public Material armSkin;
        [InspectorName("카드")] public Material cardSkin;
        [InspectorName("칩")] public Material chipSkin;
        [Header("장면 오브젝트    /    기본 · 천사 · 악마 순")]
        [InspectorName("테이블 묶음")] public Transform room;
        [InspectorName("홀 배경")] public GameObject[] halls=new GameObject[3];
        [InspectorName("맵 소품")] public Transform[] props=new Transform[3];
        [InspectorName("테이블 빛 띠")] public GameObject[] rings=new GameObject[3];
        [InspectorName("촛불 묶음")] public Transform flames;
        [InspectorName("그림자용 빛")] public Light sun;
        [Header("진행")]
        [InspectorName("연출 속도"),Range(.5f,3)] public float tempo=1.5f;
        [InspectorName("첫 판 홀 소개")] public bool useIntro=true;
        [InspectorName("승부 순간 맵 변화 연출")] public bool useMapShow=true;
        [InspectorName("카메라 흔들림"),Range(0,.1f)] public float sway=.022f;
        [Header("조명")]
        [InspectorName("위 조명 위치")] public Vector3 lampOffset=new Vector3(-2.2f,5.4f,2);
        [InspectorName("위 조명 세기"),Range(0,150)] public float lampPower=57;
        [InspectorName("보조광 세기"),Range(0,60)] public float fillPower=19f;
        [InspectorName("주변광")] public Color ambient=new Color(.56f,.51f,.51f);
        [Header("소매 색    /    카이 · 바론 · 미나 · 잭 순")]
        [InspectorName("소매")] public Color[] sleeves={new Color32(0x1f,0x7a,0x4d,255),new Color32(0x7a,0x1c,0x33,255),new Color32(0x2b,0x3f,0x8f,255),new Color32(0xb3,0x20,0x2a,255)};
        [InspectorName("딜러 소매단")] public Color dealerCuff=new Color32(0x24,0x22,0x2b,255);
        [Header("자리 강조색    /    카이 · 바론 · 미나 · 잭 순")]
        [InspectorName("강조색")] public Color[] accents={new Color32(0x2f,0xe0,0x8a,255),new Color32(0xf0,0x55,0x9c,255),new Color32(0x4f,0x8c,0xf5,255),new Color32(0xf5,0x80,0x36,255)};

        const float CloseScale=1.78f;
        static readonly Color CardGold=new Color32(0xd9,0x9a,0x2b,255),SlotGold=new Color32(0xc9,0x9a,0x4e,255);
        static readonly Vector3[] SeatAt={new Vector3(0,0,-3),new Vector3(-4.38f,0,0),new Vector3(0,0,3),new Vector3(4.38f,0,0)};
        static readonly float[] SeatYaw={0,90,180,-90};
        // Wide layout: chip rows and bets, x and z.
        static readonly Vector2[] Rows={new Vector2(1.03f,-1.97f),new Vector2(-2.86f,-.98f),new Vector2(1,2),new Vector2(2.19f,-.98f)};
        static readonly Vector2[] Bets={new Vector2(-1.12f,-1.02f),new Vector2(-1.86f,-.72f),new Vector2(-.8f,1.36f),new Vector2(1.86f,.72f)};
        static readonly Vector2[] Piles={new Vector2(1.72f,-.70f),new Vector2(1.93f,-.22f),new Vector2(2.15f,-.66f),new Vector2(2.36f,-.2f)};

        // Presented table contents, in relative seats.
        public readonly int[] bank=new int[4],bet=new int[4];
        public readonly bool[] folded=new bool[4],openUp=new bool[4],secretUp=new bool[4],tossed=new bool[4];
        [NonSerialized]public int pot,theme;
        [NonSerialized]public bool dealt;
        int held,shownBoard;
        bool close;
        readonly List<Pose3>[] landed={new List<Pose3>(),new List<Pose3>(),new List<Pose3>(),new List<Pose3>()};

        AMonBeta app;
        MotionData data;
        Camera cam;
        readonly CardView[,] hole=new CardView[4,3],frames=new CardView[4,3];
        readonly CardView[] board=new CardView[5],slots=new CardView[5];
        CardView deck,deckSide;
        readonly HandRig[,] arms=new HandRig[5,2];
        readonly List<Transform> chips=new List<Transform>();
        int usedChips;
        readonly Vector2[] bend=new Vector2[CardView.Columns];
        Transform actors;
        float burn=-1;Vector3 burnAt;
        Vector3[] flameSize=Array.Empty<Vector3>();
        float K=>close?CloseScale:1;
        int Real(int seat)=>(app.me+seat)%4;
        public int Avatar(int seat)=>app.state.players[Real(seat)].avatar;
        public Color Accent(int seat)=>accents[Avatar(seat)];

        public void Open(AMonBeta owner,Camera view){
            app=owner;cam=view;data=new MotionData(motion.bytes);
            actors=new GameObject("움직이는 카드 · 손 · 칩").transform;actors.SetParent(transform,false);
            for(int p=0;p<4;p++)for(int k=0;k<3;k++){
                hole[p,k]=new CardView("카드 "+(p+1)+(k==0?" 공개":k==1?" 비밀":" 버림"),actors,cardSkin);
                hole[p,k].skin.SetTexture("_Back",app.art.back);hole[p,k].Edge(CardGold);
                frames[p,k]=new CardView("자리 "+(p+1)+"-"+(k+1),actors,cardSkin);
            }
            for(int i=0;i<5;i++){
                board[i]=new CardView("공용 카드 "+(i+1),actors,cardSkin);board[i].Edge(CardGold);board[i].Rotate(true);
                board[i].skin.SetTexture("_Back",app.art.back);
                slots[i]=new CardView("공용 자리 "+(i+1),actors,cardSkin);slots[i].Empty(SlotGold,new Vector4(.728f,.948f,.064f,.014f));
            }
            deck=new CardView("덱",actors,cardSkin);deck.skin.SetTexture("_Back",app.art.back);deck.Edge(CardGold);
            BuildDeck();
            for(int p=0;p<5;p++)for(int side=0;side<2;side++)
                arms[p,side]=new HandRig((p==4?"딜러":"손 "+(p+1))+(side==0?" 오른쪽":" 왼쪽"),actors,models,p==4,side==1,armSkin,p==4?dealerCuff:sleeves[p]);
            if(flames){flameSize=new Vector3[flames.childCount];for(int i=0;i<flameSize.Length;i++)flameSize[i]=flames.GetChild(i).localScale;}
            Clear();
        }
        Transform deckBody;Mesh deckMesh;Material deckPaint;
        void BuildDeck(){
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);Destroy(o.GetComponent<Collider>());o.name="덱 옆면";
            deckBody=o.transform;deckBody.SetParent(actors,false);
            deckPaint=new Material(chipSkin){hideFlags=HideFlags.DontSave};deckPaint.SetTexture("_BaseMap",Texture2D.whiteTexture);
            deckPaint.SetColor("_Color",new Color32(0xd9,0xcd,0xb4,255));o.GetComponent<Renderer>().sharedMaterial=deckPaint;
        }
        public void Clear(){
            StopAllCoroutines();queue.Clear();playing=false;
            dealt=finale=false;showHands=null;says=-1;held=shownBoard=pot=0;close=false;choice=picked=hover=-1;fan=0;overlay=default;caption="";slamAt=-9;
            for(int p=0;p<4;p++){
                bank[p]=bet[p]=0;folded[p]=openUp[p]=secretUp[p]=tossed[p]=false;landed[p].Clear();
                for(int k=0;k<3;k++){hole[p,k].Shown=frames[p,k].Shown=false;}
            }
            foreach(var c in board)c.Shown=false;
            foreach(var a in arms)a.Hide();
            SetMap(0,-1,default);Arrange();Look(data["cam_open"].View(0));
            if(gameObject.activeInHierarchy)StartCoroutine(Run());
        }
        void OnDestroy(){
            foreach(var c in hole)c?.Dispose();foreach(var c in frames)c?.Dispose();
            foreach(var c in board)c?.Dispose();foreach(var c in slots)c?.Dispose();deck?.Dispose();
            foreach(var a in arms)a?.Dispose();
            if(deckPaint)Destroy(deckPaint);
        }
        // ---------------------------------------------------------------- resting places
        static Quaternion Yaw(float a)=>Quaternion.Euler(0,a,0);
        static Vector3 Ground(Vector2 v,float y)=>new Vector3(v.x,y,v.y);
        static readonly Quaternion Over=Quaternion.Euler(0,0,180);
        Vector3 SeatPoint(int seat,Vector2 local,float y=0)=>SeatAt[seat]+Yaw(SeatYaw[seat])*new Vector3(local.x,0,local.y)+Vector3.up*y;
        Vector3 HoleAt(int seat,int k){
            if(close)return SeatPoint(seat,k==0?new Vector2(.55f,-.05f):k==1?new Vector2(-.42f,-.05f):new Vector2(-1.39f,-.05f));
            switch(seat){
                case 0:return new Vector3(new[]{.352f,-.352f,-1.056f}[k],0,-1.75f);
                case 1:return new Vector3(-2.446f,0,new[]{-.345f,.345f,1.035f}[k]);
                case 2:return new Vector3(new[]{-.352f,.352f,-1.056f}[k],0,1.93f);
                default:return new Vector3(2.446f,0,new[]{.345f,-.345f,1.035f}[k]);
            }
        }
        Pose3 HolePose(int seat,int k,bool up)=>new Pose3(HoleAt(seat,k)+Vector3.up*.012f,Yaw(SeatYaw[seat])*(up?Quaternion.identity:Over));
        Pose3 BoardPose(int i)=>new Pose3(new Vector3((i-2)*(close?.75f:.69f),.0095f,0),Yaw(180));
        static readonly Vector3[] Toss={new Vector3(.02f,-.03f,12),new Vector3(-.10f,.05f,-24),new Vector3(.10f,.06f,35),new Vector3(.04f,-.09f,-8)};
        static float StackY(int k)=>.032f+.057f*k;
        void Chip(Vector3 at,float yaw,float size)=>Chip(new Pose3(at,Yaw(yaw)),size);
        void Chip(in Pose3 pose,float size){
            if(usedChips==chips.Count){
                var o=new GameObject("칩 "+(usedChips+1));o.transform.SetParent(actors,false);
                o.AddComponent<MeshFilter>().sharedMesh=models.chip;o.AddComponent<MeshRenderer>().sharedMaterial=chipSkin;chips.Add(o.transform);
            }
            var t=chips[usedChips++];if(!t.gameObject.activeSelf)t.gameObject.SetActive(true);
            t.SetPositionAndRotation(pose.p,pose.q);t.localScale=Vector3.one*size;
        }
        void Stack(Vector3 at,int n,float size,int seed){
            for(int k=0;k<n;k++){
                float a=(k*37+seed*53)%360;
                Chip(at+new Vector3(Mathf.Sin(k*7.1f+seed)*.012f,StackY(k)*size,Mathf.Cos(k*5.3f+seed)*.012f),a,size);
            }
        }
        // Chips on the table are capped so stacks stay readable. The exact amount is always in the seat plate.
        static int Visual(int n)=>n<=18?n:Mathf.Min(68,18+Mathf.CeilToInt((n-18)*.36f));
        void Bank(int seat){
            int n=Visual(bank[seat]);
            if(close){
                for(int i=0;i<4&&n>0;i++,n-=18)Stack(SeatPoint(seat,Piles[i]+new Vector2(0,1.5f)),Mathf.Min(18,n),1,seat*7+i);
                return;
            }
            int each=n<=18?6:Mathf.CeilToInt(n/6f);
            for(int i=0;i<6&&n>0;i++,n-=each){
                var at=Rows[seat]+new Vector2(.30f*(i%3),seat==0?-.29f*(i/3):-.30f*(i/3));
                if(seat==2)at.y=Rows[2].y+.02f-.30f*(i/3);
                Stack(Ground(at,0),Mathf.Min(each,n),.66f,seat*7+i);
            }
        }
        void Pot(){
            int swept=pot;for(int p=0;p<4;p++)swept-=bet[p];
            int n=Mathf.Min(60,swept<=30?swept:30+Mathf.CeilToInt((swept-30)*.4f));
            for(int i=0;n>0;i++,n-=10){
                var at=close?new Vector2(-2.76f-.45f*(i%2),1.22f+.43f*(i/2)):new Vector2(-.62f+.31f*(i%5),.98f-.28f*(i/5));
                Stack(Ground(at,0),Mathf.Min(10,n),close?1:.66f,i*3+40);
            }
            for(int p=0;p<4;p++){
                if(bet[p]<=0)continue;
                if(close&&landed[p].Count>0){
                    foreach(var c in landed[p])Chip(c,1);
                    int old=Mathf.Min(12,bet[p]-landed[p].Count);
                    if(older[p]>0&&old>0)Stack(SeatPoint(p,new Vector2(-1.35f,.85f)),Mathf.Min(old,older[p]),1,p+70);
                }else if(close)Stack(SeatPoint(p,new Vector2(-.1f,1.0f)),Mathf.Min(14,bet[p]),1,p+70);
                else{
                    int m=Mathf.Min(24,bet[p]);
                    for(int i=0;m>0;i++,m-=8)Stack(Ground(Bets[p]+(p%2==0?new Vector2(.29f*i,0):new Vector2(0,.29f*i*(p==1?-1:1))),0),Mathf.Min(8,m),.66f,p+70+i);
                }
            }
        }
        readonly int[] older=new int[4];
        int hideBank=-1;bool hidePot,swept;
        // Puts every card, frame and chip at rest for the current layout. Clips then override what they move.
        void Arrange(){
            if(room)room.localScale=Vector3.one*K;
            bool burned=theme>0&&burn>3.6f;
            for(int p=0;p<4;p++){
                Color c=app&&app.state!=null?Accent(p):SlotGold;
                for(int k=0;k<3;k++){
                    var card=hole[p,k];var slot=frames[p,k];
                    bool third=k==2;
                    bool gone=folded[p]||(third?held<3&&!tossed[p]:held<2);
                    if(third&&tossed[p]){
                        var j=Toss[p];
                        if(close)card.Shown=false;
                        else card.Place(new Pose3(new Vector3(-1.10f+j.x,.012f+.012f*p,(swept?.56f:-.05f)+j.y),Yaw(swept?-j.z:180-j.z)*Over));
                    }else if(gone)card.Shown=false;
                    else card.Place(HolePose(p,k,k==0?openUp[p]:k==1&&secretUp[p]));
                    card.Edge(third||!dealt&&!openUp[p]?CardGold:c);card.Focus(0);card.Dim(false);
                    bool frame=(!third||(held==3||!dealt)&&!tossed[p])&&!(burned&&folded[p]);
                    if(third&&close)frame=false;
                    if(frame){
                        slot.Place(new Pose3(HoleAt(p,k)+Vector3.up*.006f,Yaw(SeatYaw[p])));
                        slot.Empty(c,new Vector4(.732f,.952f,.08f,.030f));slot.body.transform.localScale=new Vector3(.732f/.66f,1,.952f/.88f);
                    }else slot.Shown=false;
                }
            }
            for(int i=0;i<5;i++){
                if(i<shownBoard)board[i].Place(BoardPose(i));else board[i].Shown=false;
                board[i].Focus(0);
                if(burned)slots[i].Shown=false;
                else{
                    slots[i].Place(new Pose3(new Vector3((i-2)*(close?.75f:.69f),.0055f,0),Quaternion.identity));
                    slots[i].body.transform.localScale=new Vector3(.728f/.66f*(close?1:.925f),1,.948f/.88f*(close?1:.94f));
                }
            }
            Deck(close?new Vector3(-3.45f,0,2.76f):new Vector3(-1.35f,0,1.03f),close?.4f:.33f,close?-5:-4);
            usedChips=0;
            for(int p=0;p<4;p++)if(p!=hideBank)Bank(p);
            if(!hidePot)Pot();
            staticChips=usedChips;TrimChips();
        }
        int staticChips;
        void TrimChips(){for(int i=usedChips;i<chips.Count;i++)if(chips[i].gameObject.activeSelf)chips[i].gameObject.SetActive(false);}
        void Deck(Vector3 at,float height,float yaw){
            deckBody.gameObject.SetActive(true);deckBody.SetPositionAndRotation(at+Vector3.up*height*.5f,Yaw(yaw));
            deckBody.localScale=new Vector3(CardView.Width-.02f,height-.004f,CardView.Height-.02f);
            deck.Place(new Pose3(at+Vector3.up*height,Yaw(yaw)*Over));
        }
        // ---------------------------------------------------------------- playback
        CardView Find(string id){
            if(id=="deck")return deck;
            if(id[0]=='b')return board[id[1]-'0'];
            return id[0]=='x'?hole[id[1]-'0',2]:hole[id[1]-'0',id[2]-'0'];
        }
        void Sample(Clip c,float time,bool camera=true,int chipLimit=999,string skip=null){
            float f=Mathf.Clamp(time*MotionData.Rate,0,c.frames-1);
            foreach(var a in arms)a.Hide();
            foreach(var t in c.arms)arms[t.seat,t.left?1:0].Pose(t,f);
            foreach(var t in c.cards){
                if(skip!=null&&t.id==skip)continue;
                var card=Find(t.id);
                if(f<t.start){if(t.id!="deck")card.Shown=false;continue;}
                var pose=t.At(f,bend,out bool bent);
                if(t.id=="deck"){
                    float h=.30f;var up=pose.q*Vector3.down;
                    deckBody.SetPositionAndRotation(pose.p-up*(h*.5f),pose.q);deckBody.localScale=new Vector3(CardView.Width-.02f,h-.006f,CardView.Height-.02f);
                }
                card.Place(pose,bent?bend:null);
            }
            usedChips=staticChips;
            for(int i=0;i<c.chips&&i<chipLimit;i++)Chip(c.Chip(i,f),1);
            TrimChips();
            if(camera)Look(c.View(f));
        }
        // ---------------------------------------------------------------- camera, light and map
        Shot view;
        float drift=1;
        void Look(Shot s){view=s;}
        void Rest(string clip,float t=99){var c=data[clip];Look(c.View(Mathf.Min(t*MotionData.Rate,c.frames-1)));}
        void SetMap(int kind,float radius,Vector3 at){
            theme=kind;burn=radius;burnAt=at;
            bool full=kind>0&&radius>12;
            for(int i=0;i<halls.Length;i++)if(halls[i])halls[i].SetActive(i==(full?kind:0));
            for(int i=1;i<rings.Length;i++)if(rings[i])rings[i].SetActive(kind==i&&radius>7*K);
            for(int i=1;i<props.Length;i++){
                if(!props[i])continue;
                foreach(Transform t in props[i]){
                    var p=t.localPosition;float d=new Vector2(p.x*K-at.x,p.z*K-at.z).magnitude;
                    float u=i!=kind?0:Mathf.Pow(Mathf.Clamp01((radius-d-.9f)/2.2f),.6f);
                    t.gameObject.SetActive(u>.01f);
                    float h=t.GetComponent<MeshFilter>().sharedMesh.bounds.size.y*t.localScale.y;
                    t.localPosition=new Vector3(p.x,-2.3f-h*1.02f*(1-u),p.z);
                }
            }
        }
        static readonly int Lamp=Shader.PropertyToID("_StageLamp"),Fill=Shader.PropertyToID("_StageFill"),Aim=Shader.PropertyToID("_StageAim"),
            Ambient=Shader.PropertyToID("_StageAmbient"),Burn=Shader.PropertyToID("_StageBurn"),Theme=Shader.PropertyToID("_StageTheme");
        void LateUpdate(){
            if(!cam||data==null)return;
            float t=Time.unscaledTime;
            var off=new Vector3(Mathf.PerlinNoise(t*.23f,1)-.5f,Mathf.PerlinNoise(t*.19f,7)-.5f,0)*(2*sway*drift);
            var rot=Quaternion.LookRotation(view.forward,view.up);
            cam.transform.SetPositionAndRotation(view.pos+rot*off,rot*Quaternion.Euler(off.y*.8f,-off.x*.8f,0));
            // The film uses a 36 mm wide sensor at 16:9. Narrower windows keep the full width.
            float half=18/view.lens,aspect=Mathf.Max(.4f,cam.aspect);
            cam.fieldOfView=2*Mathf.Atan(aspect<16/9f?half/aspect:half*9/16)*Mathf.Rad2Deg;
            float k=theme>0?Mathf.Clamp01(burn/10):0,calm=theme==2?.15f:.1f;
            Vector3 aim=Vector3.zero;
            if(close){aim=view.pos+view.forward*Mathf.Max(1,view.pos.y/Mathf.Max(.15f,-view.forward.y));aim.y=0;aim=Vector3.ClampMagnitude(aim,4.2f)*.62f;}
            Vector3 lamp=aim+lampOffset;
            Shader.SetGlobalVector(Lamp,new Vector4(lamp.x,lamp.y,lamp.z,lampPower*(1-calm*k)));
            Vector3 fill=aim+new Vector3(4,3.4f,-3);
            Shader.SetGlobalVector(Fill,new Vector4(fill.x,fill.y,fill.z,fillPower));
            Shader.SetGlobalVector(Aim,aim);Shader.SetGlobalColor(Ambient,ambient);
            Shader.SetGlobalFloat(Theme,theme);Shader.SetGlobalVector(Burn,new Vector4(burnAt.x,burnAt.y,burnAt.z,burn));
            if(sun)sun.transform.rotation=Quaternion.LookRotation(-lampOffset);
            for(int i=0;i<flameSize.Length;i++){
                float w=1+.13f*Mathf.Sin(t*9+i*2.1f)+.09f*Mathf.Sin(t*17+i);
                flames.GetChild(i).localScale=Vector3.Scale(flameSize[i],new Vector3(1,w,1));
            }
        }
        public Vector3 Screen(Vector3 world)=>cam.WorldToScreenPoint(world);
        public Vector3 SeatAnchor(int seat)=>HoleAt(seat,0)*.5f+HoleAt(seat,1)*.5f;
        public bool Wide=>!close;
        public bool Above=>view.forward.y<-.86f;
        public int CardAt(int seat,int k)=>hole[seat,k].id;
    }
}
