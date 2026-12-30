using UnityEditor;
using UnityEngine;

namespace AMon.Editor
{
    [CustomEditor(typeof(ComicStage))]
    public sealed class ComicStageInspector : UnityEditor.Editor
    {
        static readonly string[] panelFields={"rosterCorner","rosterStep","panelScale","panelNameSize","chipTextSize","chipTextColor","selectedTextColor","faces"};
        static readonly string[] tagFields={"seatTags","tagScale","sideTagScale","tagTextSize","localTagPos","leftTagPos","farTagPos","rightTagPos"};
        static readonly string[] artwork={"crestAtlas","kaiPlate","baronPlate","minaPlate","jackPlate"};
        static readonly string[] parts={"normal","active","tag","localTag","nameColor","textColor"};
        static readonly string[] otherFields=ExcludeRoster();
        bool panels=true,tags=true,skins=true;

        static string[] ExcludeRoster(){
            var names=new System.Collections.Generic.List<string>{"m_Script"};
            names.AddRange(panelFields);names.AddRange(tagFields);names.AddRange(artwork);
            return names.ToArray();
        }
        static GUIContent Caption(System.Type type,string field,string hint){
            var member=type.GetField(field);
            var label=System.Attribute.GetCustomAttribute(member,typeof(InspectorNameAttribute)) as InspectorNameAttribute;
            return new GUIContent(label?.displayName??field,hint);
        }
        void Section(string title,ref bool open,string[] fields){
            open=EditorGUILayout.Foldout(open,title,true,EditorStyles.foldoutHeader);
            if(!open)return;
            using(new EditorGUI.IndentLevelScope()){
                foreach(string key in fields){
                    var prop=serializedObject.FindProperty(key);
                    var caption=Caption(typeof(ComicStage),key,prop.tooltip);
                    if(prop.propertyType!=SerializedPropertyType.Generic||prop.isArray){
                        EditorGUILayout.PropertyField(prop,caption,true);
                        continue;
                    }
                    prop.isExpanded=EditorGUILayout.Foldout(prop.isExpanded,caption,true);
                    if(!prop.isExpanded)continue;
                    using(new EditorGUI.IndentLevelScope()){
                        foreach(var part in parts){
                            var child=prop.FindPropertyRelative(part);
                            EditorGUILayout.PropertyField(child,Caption(typeof(PlayerPlate),part,child.tooltip));
                        }
                    }
                }
            }
        }
        public override void OnInspectorGUI(){
            serializedObject.Update();
            using(new EditorGUI.DisabledScope(true))EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));
            Section("왼쪽 플레이어 패널",ref panels,panelFields);
            Section("테이블 이름표",ref tags,tagFields);
            Section("캐릭터별 이미지와 글자색",ref skins,artwork);
            EditorGUILayout.Space(6);
            DrawPropertiesExcluding(serializedObject,otherFields);
            serializedObject.ApplyModifiedProperties();
        }
    }

    [CustomEditor(typeof(AMonBeta))]
    public class BetaInspector:UnityEditor.Editor
    {
        bool rules=true,style,visuals,game=true,net,render;
        readonly bool[] groups=new bool[9];
        bool Section(ref bool open,string name){
            EditorGUILayout.Space(5);
            open=EditorGUILayout.Foldout(open,name,true,EditorStyles.foldoutHeader);
            return open;
        }
        void Field(string name,string label){
            var p=serializedObject.FindProperty(name);
            EditorGUILayout.PropertyField(p,new GUIContent(label,p.tooltip),true);
        }
        void Images(int n,string title,string key,string[] names,int offset=0){
            if(!Section(ref groups[n],title))return;
            var images=serializedObject.FindProperty("art."+key);
            EditorGUI.indentLevel++;
            for(int i=0;i<names.Length;i++){
                var p=images.GetArrayElementAtIndex(offset+i);
                EditorGUILayout.PropertyField(p,new GUIContent(names[i]));
                if(!p.objectReferenceValue)EditorGUILayout.HelpBox(names[i]+" 이미지가 없습니다.",MessageType.Warning);
            }
            EditorGUI.indentLevel--;
        }
        public override void OnInspectorGUI(){
            serializedObject.Update();
            bool v2=((AMonBeta)target).GetComponent<TableSkin>();
            bool v3=((AMonBeta)target).GetComponent<ComicStage>();
            GUILayout.Label(v3?"A-MON     /     BETA   03-1":v2?"A-MON     /     BETA   0.2":"A-MON     /     BETA   0.1",EditorStyles.boldLabel);
            if(v3)EditorGUILayout.HelpBox("Comic Stage에서 분배·좌석·대결·판정 연출을, Table Skin에서 맵과 칩을 조절합니다.",MessageType.None);
            else if(v2)EditorGUILayout.HelpBox("새 맵, 홀, 소매, 장갑, 칩, 좌석 색상은 Table Skin에서 편집합니다. 이전 맵과 홀은 beta01용입니다.",MessageType.None);
            EditorGUILayout.HelpBox("저장할 값은 재생을 멈춘 뒤 수정하세요. 온라인에서는 방장의 규칙을 적용합니다.",MessageType.Info);
            if(Section(ref rules,"01    게임 규칙  ·  새 게임부터 적용")){
                Field("stakes.startingChips","시작 칩"); Field("stakes.firstAnte","첫 앤티");
                Field("stakes.handsPerIncrease","앤티 증가 주기 (판)");Field("stakes.anteStep","앤티 증가량");
                Field("stakes.refund","천사 환급 (%)");Field("stakes.levy","악마 징수 (%)");Field("stakes.chancePerChip","기부 1칩당 확률 (%)");
            }
            if(Section(ref game,"02    진행과 연출")){
                Field("botDelay","AI 행동 간격 (초)");Field("dealDuration","카드 연출 시간 (초)");
                Field("useCutins","컷인 사용");Field("cutinSeconds","컷인 시간 (초)");Field("soundVolume","효과음 음량");Field("chipToss","칩 던지는 소리");
            }
            if(Section(ref style,"03    화면 배치와 색상")){
                EditorGUILayout.HelpBox("1600 × 900 기준, 왼쪽 위가 원점입니다. 글꼴은 재생을 다시 시작하면 반영됩니다.",MessageType.None);
                string[] labels={"골드","강조색","테이블 크기","테이블 밝기","바닥 밝기","내 카드 위치","공용 카드 위치","내 카드 너비","공용 카드 너비","부채꼴 각도","캐릭터 크기","아몬 위치","아몬 크기","왼쪽 좌석","오른쪽 좌석","맞은편 좌석","한글 글꼴","제목 글꼴"};
                string[] keys={"gold","accent","tableScale","feltLight","floorLight","handCenter","boardCenter","handWidth","boardWidth","fanDegrees","portraitScale","dealerCenter","dealerScale","leftSeat","rightSeat","farSeat","koreanFont","titleFont"};
                for(int i=0;i<keys.Length;i++)if((!v2||i!=4)&&(!v3||i!=11&&i!=12))Field("layout."+keys[i],labels[i]);
            }
            if(Section(ref visuals,"04    원본 아트  ·  카드와 인물, 맵")){
                EditorGUI.indentLevel++;
                if(!v2)Field("art.hall","로비 배경");Field("art.back","카드 뒷면");
                for(int i=0;i<4;i++)Images(i,Hands.Suits[i],"cards",new[]{"악마","A","2","3","4","5","6","7","8","9","10","천사"},12*i);
                Images(4,"캐릭터","cast",new[]{"카이","바론","미나","잭"});
                string[] theme={"기본","천사","악마"};
                Images(5,"딜러 아몬","dealer",theme);
                if(v3){Images(6,"판정 배경 원화","felt",theme);Images(7,"바닥 원화","floor",theme);}
                if(!v2){Images(6,"테이블","felt",theme);Images(7,"바닥","floor",theme);}
                Images(8,"컷인","cutins",new[]{"카이 콜","바론 올인","바론 탈락"});
                EditorGUI.indentLevel--;
            }
            if(Section(ref net,"05    온라인  ·  Supabase")){
                Field("supabaseUrl","Supabase 주소");Field("supabaseKey","Supabase 공개 키");
            }
            if(Section(ref render,"06    렌더링")){Field("surface","URP 셰이더");Field("tableCamera","카메라");}
            serializedObject.ApplyModifiedProperties();
        }
    }
}
