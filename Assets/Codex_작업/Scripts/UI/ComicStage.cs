using UnityEngine;

namespace AMon
{
    [DisallowMultipleComponent, RequireComponent(typeof(TableSkin))]
    public sealed class ComicStage : MonoBehaviour
    {
        [Header("00    아몬 분배 애니메이션  /  3열 × 2행")]
        [InspectorName("카드 분배 연출")] public bool dealerIntro=true;
        [InspectorName("아몬 스프라이트 시트")]public Texture2D dealSheet;
        [InspectorName("한 바퀴 시간 (초)"),Range(.56f,1.3f)]public float throwPeriod=.79f;
        [InspectorName("카드 비행 시간 (초)"),Range(.24f,.6f)]public float flight=.42f;
        [InspectorName("아몬 크기"),Range(.78f,1.08f)]public float dealerSize=1;
        [Header("화면 배치  /  왼쪽 플레이어 칸과 가운데 테이블")]
        [InspectorName("테이블만 자른 그림  /  기본 · 천사 · 악마")] public Texture2D[] cutTables=new Texture2D[3];
        [InspectorName("테이블 그림자")] public Texture2D tableShadow;
        [InspectorName("테이블 중심")] public Vector2 tableCenter=new Vector2(856,365);
        [InspectorName("테이블 크기"),Range(.4f,1)] public float tableZoom=.77f;
        [InspectorName("테이블 이름표")] public bool seatTags=true;
        [InspectorName("첫 플레이어 칸 위치")] public Vector2 rosterCorner=new Vector2(14,91);
        [InspectorName("플레이어 칸 간격"),Range(136,170)] public float rosterStep=153;
        [InspectorName("얼굴 맞춤  /  카이 · 바론 · 미나 · 잭 (X 얼굴 중심, Y 전신 높이)")] public Vector2[] faces={
            new Vector2(.58f,373),new Vector2(.35f,484),new Vector2(.45f,416),new Vector2(.415f,428)};
        [Header("플레이어 정보 패널과 테이블 이름표")]
        [InspectorName("패널 크기"),Range(.75f,1.12f)] public float panelScale=1;
        [InspectorName("패널 이름 글자 크기"),Range(15,26)] public int panelNameSize=23;
        [InspectorName("칩 수 글자 크기"),Range(18,29)] public int chipTextSize=27;
        [InspectorName("칩과 베팅액 글자색")] public Color chipTextColor=new Color32(245,207,131,255);
        [InspectorName("선택 중 글자색")] public Color selectedTextColor=new Color32(7,21,42,255);
        [InspectorName("이름표 크기"),Range(.65f,1.25f)] public float tagScale=1;
        [InspectorName("양옆 이름표 배율"),Range(.65f,1.1f)] public float sideTagScale=.89f;
        [InspectorName("이름표 글자 크기"),Range(14,20)] public int tagTextSize=18;
        [Tooltip("테이블 중심 기준으로 위치를 지정합니다. X는 오른쪽, Y는 아래쪽으로 커집니다.")]
        [InspectorName("내 자리 이름표 위치")] public Vector2 localTagPos=new Vector2(0,412);
        [InspectorName("왼쪽 이름표 위치")] public Vector2 leftTagPos=new Vector2(-537,15);
        [InspectorName("맞은편 이름표 위치")] public Vector2 farTagPos=new Vector2(0,-356);
        [InspectorName("오른쪽 이름표 위치")] public Vector2 rightTagPos=new Vector2(537,15);
        [InspectorName("문양 시트  /  미나 · 잭 · 카이 · 바론")] public Texture2D crestAtlas;
        [InspectorName("카이 · 에메랄드 날개")] public PlayerPlate kaiPlate=new PlayerPlate();
        [InspectorName("바론 · 루비 왕관")] public PlayerPlate baronPlate=new PlayerPlate();
        [InspectorName("미나 · 사파이어 별")] public PlayerPlate minaPlate=new PlayerPlate();
        [InspectorName("잭 · 광대 모자")] public PlayerPlate jackPlate=new PlayerPlate();
        public PlayerPlate Plate(int avatar)=>avatar==0?kaiPlate:avatar==1?baronPlate:avatar==2?minaPlate:jackPlate;
        public Vector2 TagPosition(int seat)=>seat==0?localTagPos:seat==1?leftTagPos:seat==2?farTagPos:rightTagPos;

        [Header("01    승부 컷인  /  카이 · 바론 · 미나 · 잭")]
        [InspectorName("캐릭터 원화")] public Texture2D[] reactions=new Texture2D[4];
        [InspectorName("캐릭터 고유색 (모든 화면 공통)")] public Color[] accents={
            new Color32(92,243,190,255),new Color32(255,93,146,255),
            new Color32(124,193,255,255),new Color32(255,145,64,255)};
        [InspectorName("레이즈도 표시")] public bool raiseCuts=true;
        [InspectorName("대결 컷 시간 (초)"),Range(.65f,2.5f)] public float duelSeconds=1.32f;
        [Header("02    카드와 쇼다운")]
        [InspectorName("패 선택 확대"),Range(1,1.32f)]public float fanScale=1.16f;
        [InspectorName("공용 카드 간격"),Range(5,18)]public float spacing=10;
        [InspectorName("리버 타격 효과")]public bool slam=true;
        [InspectorName("한 장 공개 시간"),Range(.18f,.65f)] public float flipSeconds=.32f;
        [Header("03    맵 연출")]
        [InspectorName("맵 전환 효과")]public bool wipe=true;
        [InspectorName("판정 컷인")]public bool ruleCuts=true;
        [InspectorName("판정 컷 시간 (초)"),Range(.65f,2.5f)]public float ruleSeconds=1.55f;
        [InspectorName("빛과 불씨")]public bool particles=true;
        [InspectorName("카메라 이동"),Range(0,1)]public float motion=.86f;
        [Header("04    최종 결과  /  카이 · 바론 · 미나 · 잭")]
        [InspectorName("최종 결과 컷인")]public bool finalCuts=true;
        [InspectorName("우승 원화")]public Texture2D[] victories=new Texture2D[4];
        [InspectorName("탈락 원화")]public Texture2D[] eliminations=new Texture2D[4];
        [InspectorName("우승 컷 시간 (초)"),Range(.7f,3)]public float victoryTime=1.75f;
        [InspectorName("탈락 컷 시간 (초)"),Range(.7f,3)]public float eliminationTime=1.15f;

        [Header("05    베팅 동작  /  캐릭터별 소매와 손끝")]
        [InspectorName("카이 · 직선")]public BettingArm kai=new BettingArm(new Vector2(405,207),1.05f,7,1,64,.76f);
        [InspectorName("바론 · 강하게")]public BettingArm baron=new BettingArm(new Vector2(372,200),1.22f,-12,1.15f,84,1.03f);
        [InspectorName("미나 · 낮게")]public BettingArm mina=new BettingArm(new Vector2(395,179),1.13f,4,.88f,32,.45f);
        [InspectorName("잭 · 회전")]public BettingArm jack=new BettingArm(new Vector2(388,217),.98f,19,1.04f,107,1.66f);
        [Header("06    족보표  /  내 족보는 캐릭터 강조색으로 표시")]
        [InspectorName("족보표 표시")]public bool showRanks=true;
        [InspectorName("족보표 위치와 크기")]public Rect rankArea=new Rect(1337,64,252,617);
        [InspectorName("족보표 카드 그림")]public Texture2D rankCard;
        [InspectorName("악마 맵 족보 반전 (초)"),Range(0,3)]public float rankFlip=1.6f;
        [InspectorName("판 규칙으로 넘기기 (초)"),Range(0,1.5f)]public float rankPage=.6f;
        [Header("07    균형 추첨  /  천사와 악마 카드를 섞어 한 장 뽑기")]
        [InspectorName("균형 추첨 연출")]public bool showLots=true;
        [InspectorName("추첨 시간 (초)"),Range(3,10)]public float lotSeconds=6;
        [InspectorName("추첨 카드 크기"),Range(90,170)]public float lotCard=132;
        [Header("08    균형 승부  /  10장 중 한 장을 골라 높은 숫자가 승리")]
        [InspectorName("펼치고 섞는 시간 (초)"),Range(2.5f,8)]public float pickDeal=4.5f;
        [InspectorName("AI가 고르는 시간 (초)"),Range(.3f,3)]public float pickThink=.95f;
        [InspectorName("한 장씩 공개하는 간격 (초)"),Range(.4f,2)]public float pickReveal=.85f;
        [InspectorName("승자 표시 시간 (초)"),Range(.8f,5)]public float pickWinner=2.2f;
        public BettingArm Arm(int avatar)=>avatar==0?kai:avatar==1?baron:avatar==2?mina:jack;

        public Color Accent(int avatar)=>avatar>=0&&avatar<accents.Length?accents[avatar]:Color.white;
        public Texture2D Face(int avatar)=>avatar>=0&&avatar<reactions.Length?reactions[avatar]:null;
    }
}
