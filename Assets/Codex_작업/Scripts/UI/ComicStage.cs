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
        [Header("플레이어 위치  /  나 · 왼쪽 · 맞은편 · 오른쪽")]
        [InspectorName("초상화 상단 중심")] public Vector2[] portraits={
            new Vector2(141,505),new Vector2(141,205),new Vector2(1459,205),new Vector2(1459,505)};
        [Header("01    승부 컷인  /  카이 · 바론 · 미나 · 잭")]
        [InspectorName("캐릭터 원화")] public Texture2D[] reactions=new Texture2D[4];
        [InspectorName("캐릭터 강조색")] public Color[] accents={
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
        public BettingArm Arm(int avatar)=>avatar==0?kai:avatar==1?baron:avatar==2?mina:jack;

        public Color Accent(int avatar)=>avatar>=0&&avatar<accents.Length?accents[avatar]:Color.white;
        public Texture2D Face(int avatar)=>avatar>=0&&avatar<reactions.Length?reactions[avatar]:null;
    }
}
