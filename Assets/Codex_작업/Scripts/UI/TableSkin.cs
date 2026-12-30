using UnityEngine;
namespace AMon
{
    [DisallowMultipleComponent]
    [AddComponentMenu("A-Mon/Beta02 Table Skin")]
    public sealed class TableSkin : MonoBehaviour
    {
        [Header("Beta 02    /    v11 테이블")]
        [InspectorName("기본 테이블")] public Texture2D normal;
        [InspectorName("천사 테이블")] public Texture2D angel;
        [InspectorName("악마 테이블")] public Texture2D devil;
        [InspectorName("기본 홀")] public Texture2D hall;
        [InspectorName("천사 홀")] public Texture2D lightHall;
        [InspectorName("악마 홀")] public Texture2D darkHall;
        [InspectorName("칩")] public Texture2D chip;
        [Header("손과 소매    /    카이 · 바론 · 미나 · 잭 순")]
        [InspectorName("칩 집기")] public Texture2D[] grip=new Texture2D[4];
        [InspectorName("카드 놓기")] public Texture2D[] palm=new Texture2D[4];
        [InspectorName("딜러 흰 장갑")] public Texture2D glove;
        [InspectorName("손 연출")] public bool useHands=true;
        [InspectorName("맵 전환 시간 (초)"),Range(.25f,2)] public float transition=.85f;
        [InspectorName("손 크기"),Range(.6f,1.4f)] public float handSize=1;
        [InspectorName("칩 크기"),Range(.6f,1.4f)] public float chipSize=1;
        [InspectorName("상대 카드 너비"),Range(54,96)] public float otherWidth=73;
        [Header("좌석 강조색    /    나 · 왼쪽 · 맞은편 · 오른쪽")]
        [InspectorName("좌석 색상")]public Color[] seats={new Color32(83,240,192,255),new Color32(255,110,144,255),new Color32(111,177,255,255),new Color32(255,168,75,255)};
        public Texture2D Table(int theme)=>theme==1?angel:theme==2?devil:normal;
        public Texture2D Hall(int theme)=>theme==1?lightHall:theme==2?darkHall:hall;
        public Color SeatColor(int seat)=>seat<seats.Length?seats[seat]:Color.white;
    }
}
