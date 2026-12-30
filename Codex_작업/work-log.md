# A-Mon 작업 기록

**사용자 요청 · beta02 이후에는 사용자가 명시적으로 빌드를 부탁할 때만 빌드한다.** 코드 수정이나 커밋·푸시 요청만으로 플레이어 빌드를 실행하지 않는다. 아래 빌드 명령은 이전 작업 재현용 참고 자료다.

## 2026-12-29 · Codex · Windows 베타 0.1

### Claude 인계 지점

- 인계 자료는 `%USERPROFILE%\OneDrive\Desktop\A-Mon 작업  파일\이미지 파일\Codex_인계\Codex_프롬프트.md`와 그 옆의 `A-Mon 카드 게임 기획서.md`다. ‘작업’ 뒤에 공백이 두 칸 있다. 2026-12-29 기획서 1~8장을 읽었고 프로젝트 루트의 동명 파일과 SHA-256이 일치했다.
- 인계 시점에는 v11 연출 영상과 원본 미술, 영상 제작 소스 ZIP 7개, 이전 웹 시험판·C 시뮬레이션, 손팔 v7 파일이 있었다. Unity 프로젝트에는 기본 샘플 씬과 템플릿이 있었다. 이전 작업자의 마지막 커밋은 확인할 수 없었다. 당시 로컬 Git 이력이 없었다.
- 영상 v11의 어두운 테이블, 큰글자 카드와 부채꼴 배치를 참고했다. 기존 30칩, 3인전, 과거 승패와 스토리는 가져오지 않았다. v6와 OneDrive 원본을 수정하지 않았다. 시험판 JS와 C를 실행하거나 이식하지 않았다.
- 이번 Codex 작업은 새 Unity 씬과 C# 규칙 엔진, 인터페이스, 로컬 네트워크 구현부터다. 사용자 요청에 따라 Inspector 편집과 종류별 폴더 분류를 추가했다.
- 변경 전 원본 프로젝트의 Assets, Packages, ProjectSettings는 로컬 `Codex_작업/BeforeBeta.zip`에 보관했다. 복원이 필요하면 별도 위치에 압축을 풀어 비교한다. 기존 프로젝트 전체를 덮어쓰지 않는다.

### 실행 및 수정

- 루트는 `%USERPROFILE%\A-Mon`이다. Unity 6000.7.0f1, Unity CLI 1.4.0, Pipeline 1.2.0을 사용했다. [AMonBeta 씬](../Assets/Codex_작업/Scenes/AMonBeta.unity)을 열고 Play를 누른다. 샘플 씬과 기존 빌드 씬 목록은 유지했다. CLI 빌드에는 새 씬만 명시한다.
- Hierarchy에서 `A-Mon  |  Beta`를 선택한다. 재생을 멈춘 상태에서 Inspector 값을 바꾸고 Ctrl+S로 씬을 저장한다. 재생 중 변경한 값은 종료하면 사라진다. 게임 규칙은 새 게임부터, 글꼴은 재생을 다시 시작한 뒤 반영된다.
- 기본 100칩, 앤티 1칩부터 5판마다 1칩 증가, 환급 50%, 징수 20%, 기부 1칩당 15%다. AI 행동 간격, 효과음, 컷인, 카드·인물·맵·색상과 화면 위치, 크기, LAN 포트도 Inspector에서 바꾼다. 좌표는 1600×900 왼쪽 위 기준이다.
- 혼자 플레이하면 AI 3명이 참여한다. 카드 한 장을 클릭하고 버리기를 확정한 뒤 공개할 카드도 같은 방식으로 선택한다. 베팅 슬라이더의 숫자는 이번에 추가로 내는 칩이다. 다음 판과 새 게임은 방장이 진행한다.
- 같은 신뢰할 수 있는 LAN의 Windows PC끼리 한 명이 방을 만들고 나머지는 방장의 IPv4를 입력한다. 기본 TCP 47831이며 모든 빌드의 포트가 같아야 한다. 방장은 빈자리를 AI로 채울 수 있다. 진행 중 이탈자는 AI가 이어받는다. 방장이 나가면 방이 닫힌다. 인증, 암호화, 재접속, 인터넷 중계와 매칭은 미구현이다. 외부 공개 서버용으로 사용하지 않는다.

### 파일 지도

`Assets/Codex_작업/` 아래에 모았다. 씬의 직렬화 참조를 쓰므로 파일을 옮길 때는 Unity Project 창에서 이동하고 .meta를 유지한다.

| 경로 | 책임 |
| --- | --- |
| Scenes/AMonBeta.unity | 카메라와 컨트롤러, 원본 66개 참조, 설정값 |
| Art/Cards | Numbers 40개, Angels 4개, Devils 4개, Back 1개. c번호는 무늬×12+값이다. 스페이드, 하트, 다이아, 클로버 순이며 악마=0, A=1, 천사=11이다. |
| Art/Characters, Art/Dealer | 카이·바론·미나·잭 전신, 기본·천사·악마 2D 아몬. 기본 아몬은 런타임에 흰 외곽 배경만 처리한다. 변신 이미지는 영상제작소스_3.zip 안의 w/v9/amon_*.png를 사용했다. |
| Art/Maps, Art/Cutins | 기본·천사·악마 테이블과 바닥, 카지노 홀, 카이 콜과 바론 올인·탈락 |
| Scripts/Rules/Hands.cs | 7장 중 5장 조합, 족보와 6개 모드 비교 |
| Scripts/Game/Table.cs | 덱, 공개·기부, 베팅, 봇, 메인·사이드 팟 정산, 비공개 카드 가리기 |
| Scripts/Game/AMonBeta.cs | 게임 상태와 Inspector 설정, LAN 연결, 효과음, 화면 갱신 |
| Scripts/UI/BetaUI.cs, CasinoTable.cs | 한국어 IMGUI, 카드·컷인 연출, URP 테이블과 칩 |
| Scripts/Network/Room.cs | TCP 방과 좌석, 서버 판정, 개인별 화면 상태 전송 |
| Scripts/Editor/BetaInspector.cs | 한국어 Inspector와 무늬별 카드 슬롯 |

### 확인이 필요한 가정

1. 앤티로 올인했어도 기부를 받아 칩이 생기면 베팅할 수 있다.
2. 행동 가능한 마지막 한 명에게 콜할 금액이 남으면 콜 또는 폴드를 먼저 받는다.
3. 누가 기부를 받을지는 공개 시점 칩으로 고정한다. 보장 추첨에 성공한 사람의 천사를 먼저 확보하고 나머지를 분배한다.
4. 기존 기획을 바꾸기 전 사용자와 확인한다. 사용자는 DALTW/A-Mon에 beta01 푸시를 요청했다. 그 외 공개나 결제, 원본 덮어쓰기와 삭제는 먼저 확인한다.

### 테스트와 수정 이력

- 자동 대전은 C# 규칙과 진행 코드를 메모리에서 컴파일해 시드 0~149까지 진행했다. 150게임, 1,577판, 41,873행동에서 음수 칩, 칩 총액 불일치, 미종료, 상대 비밀 카드 노출을 검사했다. 쇼다운은 일반 227회, 천사 388회, 역족보 384회, 균형 286회, 천사 우세 93회, 악마 우세 88회였다. 나머지 111판은 쇼다운 없이 끝났다.
- 족보와 낮은 패, 악마 제외, 베팅 순서 및 최소 레이즈 미만 올인 후 재레이즈 제한 등 16개 조건을 검사했다. 폴드 승리 징수, 환급 후 징수, 무효 사이드 팟 반환과 이월, 균형 동점 분할까지 추가로 5건을 확인했다. 모두 통과했다. 모든 패 조합을 전수 검사하지는 않았다.
- Unity Play 모드에서 프레임 진행, 로비, 버리기부터 쇼다운까지 확인했다. 시작 120칩·앤티 3칩을 적용하면 117칩이 남았다. 저장된 씬은 100칩·앤티 1칩으로 확인했다. 씬에 연결한 PNG 66개의 GUID도 확인했다.
- LAN 첫 테스트에서 Unity JSON의 빈 상태 역직렬화로 인덱스 오류가 발생했다. Room.Packet.playing으로 대기와 게임을 구분하고 패 길이를 검사했다. 재검사에서는 호스트와 클라이언트 3개를 127.0.0.1로 연결했고 개인 패 가리기, 동일 결과와 총 400칩을 확인했다. 실제 4대 연결이나 인터넷 환경은 시험하지 않았다.
- [로비](Preview/Lobby.png), [테이블](Preview/Table.png), [쇼다운](Preview/Showdown.png)은 에디터 Game 뷰에서 캡처했다. Review는 화면 수정 전 참고본이고 SourceArt는 ZIP에서 가져온 딜러 이미지 사본이다.
- 작업 중 Unity AI Toolkit의 계정 API 접근 지연 경고가 있었다. 게임은 계정 API를 사용하지 않는다.
- 새 씬만 빌드하는 명령은 프로젝트 루트에서 다음과 같다. 기존 출력물을 보존하려면 새 빌드마다 출력 폴더 이름을 바꾼다.

```powershell
unity command build run --wait --timeout 1200 -- --target StandaloneWindows64 --output-path 'Codex_작업/Windows-next/AMonBeta.exe' --scenes '["Assets/Codex_작업/Scenes/AMonBeta.unity"]' --options '["DetailedBuildReport"]' --confirm true
```

### Git 및 빌드 인계 지점

- GitHub 저장소 `DALTW/A-Mon`의 기본 브랜치는 main이고 원격 이력이 비어 있었다. 작업 전 백업의 템플릿을 425bcb9로 커밋한 뒤 beta01 브랜치에서 변경을 모았다. main의 병합 메시지는 `beta01`이다. 소스, 에셋, README, 이 문서와 Preview만 인계하며 로컬 백업, 플레이어 폴더, 개인 문서와 캐시는 Git에서 제외한다.
- Unity에서 씬 저장과 빌드 과정에 직렬화가 갱신되었다. `Assets/Settings`의 DefaultVolumeProfile, Mobile_RPAsset, PC_RPAsset, UniversalRenderPipelineGlobalSettings와 `ProjectSettings`의 EditorBuildSettings, GraphicsSettings, MultiplayerManager, ProjectSettings에 기본값과 패키지 설정이 바뀌었다. 샘플 씬 자체는 그대로다.
- Unity CLI Windows x64 빌드가 성공했다. 오류 0개, 경고 210개로 모두 기존 com.unity.ai.inference 패키지 셰이더에서 발생했다. 최종 에디터 콘솔 오류도 0개였다. 게임 동작은 에디터 Play 모드에서 확인했다. 별도 Windows 플레이어 실기 조작 테스트는 남아 있다. 출력 위치는 로컬 `Codex_작업/Windows/AMonBeta.exe`다. 이동할 때는 데이터와 DLL이 포함된 로컬 `Codex_작업/AMon-beta01-Windows.zip`을 사용한다.

### 다음 작업자에게

- 이 베타는 원본 이미지와 런타임 테이블, 카드와 칩의 간단한 움직임으로 조작과 판정을 시험한다. 손팔 v7 리그, 정교한 쥐기·던지기·충돌, v11의 시점 전환, 마지막 카드 타격, 맵 소품은 연결하지 않았다. 일반 아몬의 흰 배경 처리는 주어진 기본 이미지 기준이다. 투명 PNG로 교체할 때는 원본의 알파를 확인한다.
- 먼저 Windows 4대에서 방 참가·이탈·동시 공개를 검증하고, 위 두 미정 규칙을 사용자에게 확인한다. 손팔을 넣을 때는 원본 v7의 한 동작만 시험해 확인받는다. 카이 초록, 바론 와인색, 미나 남색, 잭 빨강, 딜러 흰 장갑을 유지한다. 거절된 3D 아몬 두 모델을 사용하지 않는다.
- 외부 배포 전 원본 이미지, 소품 및 음악 라이선스 확인이 필요하다. 이번 버전은 효과음을 코드로 만들었고 음악과 3D 아몬 Lite를 넣지 않았다.
- 다음 기록은 날짜, 담당자, **이전 작업자와 인계받은 경로·버전·마지막 검증 결과**, 변경 범위, 확인 결과, 남은 문제 순으로 이 파일 아래에 덧붙인다.

## 2026-12-29 · Codex · beta02

### 이어받은 지점

이전 버전은 Codex가 Claude 인계 자료를 사용해 완성한 [beta01 병합 커밋 2365571](https://github.com/DALTW/A-Mon/commit/23655718a1901cfb7d88ca3056c347cd4d69b301)이다. 이번에는 이 커밋의 `AMonBeta.unity`와 4인 플레이 흐름을 이어받았다. 새로 전달된 Claude 코드나 병합 대상은 없었다. 사용자 요청은 v11의 미술을 적용하고 기존 틀을 유지하는 것이었다.

- 기준 영상은 `이미지 파일/A-Mon 플레이 영상 v11.mp4`다. 손팔_v7 하위의 동명 파일과 SHA-256이 일치한다. 2초·12초의 테이블과 딜러, 19초의 소매, 28초·42초의 좌석별 패와 칩, 54초의 장갑, 79초의 악마 홀과 146초·155초의 천사 홀을 확인했다.
- beta01 씬, `Table.cs`, `Hands.cs`, `Room.cs`는 바꾸지 않았다. 기존 100칩과 4인 규칙을 사용한다. 영상의 30칩·3인전은 가져오지 않았다.
- 브랜치는 `beta02`이며 커밋 메시지도 `beta02`다. main 병합은 하지 않는다. 로컬 작업 브랜치는 제작 중 먼저 분리했고, 작업 기록과 커밋 및 첫 원격 푸시는 빌드와 압축 검증 이후 진행한다.

### 이번 변경

- [AMonBeta02 씬](../Assets/Codex_작업/Scenes/AMonBeta02.unity)을 열고 Play를 누른다. 기존 빌드 목록은 유지했다. Hierarchy의 `A-Mon  |  Beta02`에서 게임 설정과 화면 배치를 편집하고, `Table Skin`에서 테이블, 홀, 칩, 장갑과 소매, 강조색, 손 연출과 맵 전환 시간을 조절한다. 재생 중 변경은 저장되지 않는다.
- `Assets/Codex_작업/Art/Beta02`에 이미지 16개를 분류했다. Maps는 테이블 3장, Hall은 홀 3장, Props는 칩 1장, Hands는 캐릭터별 두 동작과 딜러 장갑 9장이다. 기존 카드와 인물 등 66개 참조도 유지했다.
- `영상제작소스_*.zip`의 `w/zz`에 있는 large_round, ornate_gothic, luxurious FBX와 텍스처, 원본 맵, 천사기둥·악마가시 GLB를 Blender 5.3에서 렌더링했다. 홀 이미지는 `w/v9/hall.png`와 `w/as/maps/bg_*.png`다. 원본 영상 프레임은 게임에 넣지 않았다.
- `Scripts/UI/TableSkin.cs`와 `BetaUI.VideoTable.cs`가 새 화면을 담당한다. 클래스 이름은 BetaUI의 부분 클래스다. `AMonBeta.cs`에서 이 컴포넌트가 없는 씬은 beta01 화면으로 연다. `BetaInspector.cs`는 씬에 맞게 항목을 표시한다.
- 좌석별 테두리와 상단 패 표시, 특수 카드 종류와 무늬, 카드 덱, 칩 더미, 베팅 손과 흰 장갑, 쇼다운의 맵 전환을 추가했다. 칩 더미는 시각적 요약이며 실제 개수는 숫자로 표시한다.

### 검증 및 다음 단계

- Unity CLI 1.4.0, Pipeline 1.2.0, Unity 6000.7.0f1을 사용했다. 에디터에서 프레임 진행과 AI 한 판을 확인했다. 별도로 시드 4의 천사 판정과 시드 2의 악마 우세 판정을 확인했다. 플랍 장면은 장갑 위치를 보기 위해 재생 중 연출 시간을 늘린 뒤 기본값으로 되돌렸다.
- [로비](Beta02/Preview/Lobby.png) · [첫 패](Beta02/Preview/Opening.png) · [딜러](Beta02/Preview/Deal.png) · [천사](Beta02/Preview/Light.png) · [악마](Beta02/Preview/Dark.png)
- 자동 대전 150게임, 1,577판, 41,873행동을 재검사했다. 에디터 콘솔 오류 0개, Windows 64비트 빌드 성공, 빌드 오류 0개. 경고 210개는 모두 기존 `com.unity.ai.inference`의 셰이더 경고다.
- 로컬 실행 경로는 `Codex_작업/Beta02/Windows/AMonBeta02.exe`다. `Codex_작업/Beta02/AMon-beta02-Windows.zip`은 203개 파일의 무결성을 확인했다. 실행본, 모델 중간 파일과 작업용 렌더 스크립트는 로컬에만 보관한다. Git에는 Unity에서 쓰는 최종 이미지와 소스, 문서, 미리보기를 담는다.
- 이번 범위는 이미지 중심이다. 테이블은 미리 렌더링한 배경이며 손은 투명 그림이다. v7 손가락 리깅, 물리 접촉과 영화식 이동 카메라는 구현하지 않았다. Windows 실행본의 독립 조작과 실제 PC 4대의 LAN 검증은 남아 있다.
- 사용자가 빌드를 명시적으로 요청한 경우에만 다음 명령의 출력 폴더를 새 이름으로 바꿔 사용한다.

```powershell
unity command build run --wait --timeout 1200 -- --target StandaloneWindows64 --output-path 'Codex_작업/Beta02/Windows-next/AMonBeta02.exe' --scenes '["Assets/Codex_작업/Scenes/AMonBeta02.unity"]' --options '["DetailedBuildReport"]' --confirm true
```

## 2026-12-29 · Codex · beta03-1 · 2D 연출

### 인계 지점

- 출발점은 `beta02`의 커밋 `080c32e`다. 별도 `beta03`의 3D 씬은 합치지 않았다. 처음 열려 있던 미저장 3D 씬은 `Assets/_Recovery/Beta03_before_2D_20261229_152030.unity`로 복구 사본을 남겼다. 이번 작업은 `AMonBeta02.unity`를 복제한 [AMonBeta03_1.unity](../Assets/Codex_작업/Scenes/AMonBeta03_1.unity)에 적용했다.
- v11의 17~22초 부채꼴 패, 55초 바론 올인, 63초 카이 콜, 74초 타격, 76~81초 악마 전환과 143~148초 천사 전환을 참고했다. 기존 4인 규칙과 시작 칩, LAN 동작은 유지했다. 게임 로직 Table, Hands, Room은 변경하지 않았다.
- 원화 폴더는 `%USERPROFILE%\OneDrive\Desktop\A-Mon 작업  파일\이미지 파일`이다. 폴더의 기본·천사·악마 테이블판과 바닥 6장, 우승 및 탈락 컷 8장을 Unity 사본과 비교했다. 이번 작업 중 새로 발견한 결과 원화 7장의 제작자는 확인되지 않았다. 기존 바론 탈락 그림을 포함해 4명에게 각각 우승·탈락 그림을 연결했다.

### 실행과 편집

1. Unity에서 위 2D 씬을 열고 Play를 누른다. `A-Mon  |  Beta03-1`을 선택한다.
2. `Comic Stage`에서 분배 시간, 시트, 비행 속도, 초상화 4개 위치, 승부·우승·탈락 컷, 카드 간격, 타격, 판정 시간, 카메라 이동과 효과를 편집한다. 캐릭터별 배열은 카이, 바론, 미나, 잭 순이다. 좌석은 나, 왼쪽, 맞은편, 오른쪽 순이다. 맵 전환 시간은 `Table Skin`에서 편집한다.
3. 아몬은 오프닝 중앙에서 카드를 네 자리로 3회 날린 뒤 퇴장한다. 테이블 초상화는 플레이어만 사용한다. 천사·악마 판정 일러스트는 일시적인 별도 컷이다. 분배와 쇼다운은 건너뛸 수 있다. 최종 우승자는 마지막 팟 수령과 관계없이 정산 후 칩 수로 정한다.
4. `Scripts/UI/ComicStage.cs`가 설정을 보관하고 `BetaUI.Opening.cs`, `BetaUI.Dealing.cs`, `BetaUI.Cutins.cs`, `BetaUI.Comic.cs`가 분배, 테이블, 컷인과 시간 순서를 담당한다. 스프라이트 시트는 `Scripts/Editor/AmonSheetImporter.cs`가 정해진 경로에서만 크로마키 처리하므로 파일 이동 시 경로 상수도 바꾼다.

### 원화와 검증

- Gemini Nano Banana 3에 사용자가 지정한 `Meshy_AI_dealer_base_full_body.png`를 첨부해 3열 × 2행, 2496 × 1664 크기의 아몬 시트를 만들었다. 원본 파일명은 `아몬_카드분배_6프레임_NanoBanana3_beta03-1.png`이고 Unity 사본은 [AmonDeal.png](../Assets/Codex_작업/Art/Dealer/Beta03_1/AmonDeal.png)다. 투명 처리는 Unity 임포트 시 적용한다.
- 미나와 잭은 Nano Banana 요청 전에 내장 imagegen으로 원본 캐릭터와 카이 콜 컷을 참조해 제작했다. [Mina.png](../Assets/Codex_작업/Art/Cutins/Beta03_1/Mina.png), [Jack.png](../Assets/Codex_작업/Art/Cutins/Beta03_1/Jack.png)는 각각 원화 폴더의 `컷인_미나_승부_beta03-1.png`, `컷인_잭_승부_beta03-1.png`와 동일하다.
- Play 모드에서 아몬 등장·퇴장, 12장 도착, 4명 중복 없음, 총 400칩과 다음 판 진행을 확인했다. 시드 100개에서 판정 6종의 공개 순서를 확인했다. 단독·공동 우승 및 1~3명 동시 탈락 사례를 확인했다. 원화 92장의 씬 참조를 검사했다. 작업 도중 에셋 재임포트 중 Unity AI Relay가 한 차례 중단됐지만 최종 에디터 검사에서 컴파일 오류 및 콘솔 오류는 0개였다.
- [24.4초 무음 하이라이트](Preview/Beta03-1/AMon-Beta03-1-Highlights.mp4)는 서로 다른 상황의 Unity 게임 화면 586프레임을 960×540, 24fps로 합친 시연이다. 연속 실전 한 판과는 구분한다. 원화 폴더의 `beta03-1_연출_미리보기`에도 저장했다.
- 후속 요청에 따라 `beta03-1` 브랜치에 같은 이름의 커밋으로 2D 씬, 에셋, 스크립트, 미리보기와 작업 기록을 인계한다. 3D 씬과 복구 사본은 로컬에 유지한다. 실기 4대 LAN 테스트는 남아 있다. 빌드는 사용자가 요청할 때만 진행한다.

<details>
<summary>원화 생성 프롬프트 기록</summary>

**Mina / built-in imagegen**

Create one new wide 16:9 landscape, full bleed 2D illustrated casino card game reaction cut-in for this original game. Reference image 1 supplies the character design. Mina, the adult woman in reference 1. Keep the same dark navy blue long hair tied back, windswept bangs, cool gray-blue eyes, slim oval gold wire glasses, dangling gold cross earring, white shirt and dark indigo gold-trimmed cape jacket. Calm analytical confidence, tiny knowing smirk. One slender index finger pushing the outer corner of her glasses on screen right, a sharp icy glint at the rim but eyes visible. A few loose strands blowing across the face. Rich midnight indigo background, sapphire and cyan light slashes and flying warm gold sparks.

**Jack / built-in imagegen**

Create one new wide 16:9 landscape, full bleed 2D illustrated casino card game reaction cut-in for this original game. Reference image 1 supplies the character design. Jack, the adult man in reference 1. Keep the same tousled chestnut hair, amber-brown eyes, cheeky crooked grin, open white collar and red-and-black ornate damask jacket with gold embroidery. Leaning into a daring bet. He flicks a single black and gold poker chip near his face at screen right, airborne, with a flash of orange-gold light. Foreshortened hand only at bottom right, no cards. Rich carmine and black speed lines, gold sparks.

**Shared suffix**

Reference image 2 is ONLY the drawing, framing and lighting style. Do not include its character. Match its bold black ink outline, flat hard-edged cel shadow shapes, expressive manga energy, sparse diagonal streaks on deep textured color and tiny gold flecks. Face dominates middle of image, both eyes near y=42%, chin visible, only head and shoulders, dynamic bold close-up. Keep facial features inside central 45% horizontally for game cropping, extra content at both sides. No text, symbols overlaid, watermarks, panels, borders, UI, other people or logos.

**Amon / Gemini Nano Banana 3**

Create ONE production-ready 2D anime sprite sheet for a Unity card dealing animation. Landscape 3:2 image. Exactly SIX separate WAIST-UP sprites of the same adult female dealer from the attached image, in a perfectly aligned grid of 3 columns by 2 rows. Each frame is a square, equal scale, same fixed eye level, the head and entire upper body and hands entirely inside its cell with generous space on all sides. Preserve her distinctive white hair with black lock and horns, tiny white wing ornament, asymmetrical black white red and gold uniform, white gloves, and bold cel-shaded ink style. Plain solid pure chroma green #00ff00 background throughout, no lines, no dividers, no text, no lettering, no numbers, no shadows, no floor, no particles. Different sequential movement in reading order: 1. poised holding a small deck of dark red backed playing cards in her left hand at chest height, facing the viewer. 2. Her right gloved hand slides the top card off the deck. 3. She draws that card back across her chest, a playful wink. 4. Dynamic wrist flick toward viewer: she throws ONE card from her right hand, card still touching fingertips. 5. Open right hand follow-through reaching toward viewer, no flying cards (they will be added in game), smiling. 6. Hand returns to the deck, confident smile. Left hand keeps the remaining deck at all times. Make exactly 3 sprites across and 2 down, with a continuous lime green background. No two drawings touch. Consistent proportions, not chibi.

</details>

## 2026-12-29 · Codex · beta03-1 베팅 모션 보완

- 시작점은 `beta03-1`의 `1c84957` 커밋이다. [AMonBeta03_1 씬](../Assets/Codex_작업/Scenes/AMonBeta03_1.unity)을 수정했다. 새로 받은 그림을 사용했으며 별도로 생성하거나 원본을 덮어쓰지 않았다.
- 원본은 이미지 파일 폴더의 `배팅팔_beta03-1/게임용_1024` 안에 있다. 4명 × 칩쥐기·던지기·놓기 PNG 12장을 `Assets/Codex_작업/Art/BettingArms`에 캐릭터별로 복사했다. 원본과의 일치 및 씬 참조를 확인했다. 동작 참고 영상은 `배팅팔_beta03-1/칩 제출 모션_beta03-1.mp4`다.
- Inspector의 `Comic Stage → 05 베팅 동작`에서 캐릭터별 그림, 칩 중심, 시간, 손목 회전, 거리, 칩 높이, 회전수, 손 크기를 조정한다. 칩 중심은 1024×1024 원본의 좌상단 기준 픽셀 좌표다. 카이는 직선, 바론은 긴 밀어내기, 미나는 낮은 궤적, 잭은 큰 회전으로 설정했다.
- `BetaUI.Betting.cs`는 상대 좌석으로 팔의 방향을 정하고 배정된 캐릭터로 그림과 궤적을 정한다. 칩은 손끝에서 출발해 팟에 내려앉고, 팟 표시와 효과음은 착지에 맞춘다. 칩 그림은 최대 3장으로 요약하고 실제 베팅액은 숫자로 표시한다. 컷인과 다음 공용 카드 공개는 베팅 연출 이후 시작한다. 규칙과 네트워크 코드는 유지했다.
- 16개 좌석·캐릭터 조합, 체크와 폴드의 모션 제외, 올인 뒤 컷인 및 쇼다운 순서, AI 대전 한 판의 400칩 정산을 확인했다. Unity 최종 콘솔 오류 0개. 실기 LAN은 별도 테스트하지 않았다. 빌드, 커밋, 푸시는 진행하지 않았다.
- [4인 베팅 미리보기](Preview/Beta03-1/AMon-Betting.mp4)는 Unity Play 모드에서 각 좌석이 5칩씩 제출하는 장면을 모은 무음 영상이다. 1280×720, 30fps, 216프레임이다. 원화 폴더의 `beta03-1_연출_미리보기/베팅_4인_팔모션_게임화면_beta03-1.mp4`에도 저장했다.

### 2026-12-30 · 베팅 동작 재검증

- 앞선 로컬 베팅 작업을 이어서 같은 하단 좌석에서 각자 5칩씩 내는 장면을 다시 캡처했다. [캐릭터별 비교 영상](Preview/Beta03-1/AMon-Betting-Review.mp4)은 카이·바론·미나·잭을 3초씩 0.5배속으로 보여 주고, 12초부터 4인 테이블을 실제 속도로 재생한다. 슬로 모션은 영상에만 적용했다.
- 19.2초, 1280×720, 30fps, 무음. 576프레임 전체 재생 검사와 OneDrive의 `beta03-1_연출_미리보기/베팅_캐릭터별_비교_beta03-1.mp4` 사본 일치 확인을 마쳤다. 에디터 콘솔 오류 0개. 작업 씬을 열어 둔 채 재생을 종료했다. 후속 요청에 따라 베팅 모션과 미리보기 2개를 `beta03-1` 브랜치에 함께 인계한다. 빌드와 병합은 하지 않았다.

## 2026-12-30 · Claude · beta04-1 족보표

- 시작점은 `beta03-1`의 `4a197ec`에서 만든 `beta04-1` 브랜치다. [AMonBeta03_1 씬](../Assets/Codex_작업/Scenes/AMonBeta03_1.unity)을 그대로 사용했다.
- 화면 오른쪽에 족보 10단계를 강한 순서로 표시한다. 현재 내 족보는 플레이 중인 캐릭터의 `Comic Stage → 캐릭터 강조색`으로 빛난다. 카이 민트, 바론 분홍, 미나 파랑, 잭 주황이다.
- `BetaUI.Ranks.cs`가 표시를, `Hands.Category`가 보이는 카드만으로 족보 계산을 담당한다. 공용 카드는 뒤집힌 뒤에 반영한다. 세 장을 들고 있을 때는 한 장을 버리므로 원페어까지만 표시한다. 천사나 악마를 들고 있으면 아래에 안내가 나온다. 쇼다운 뒤에는 실제 판정 족보를 표시하고, 균형·천사 우세·악마 우세에서는 족보를 쓰지 않으므로 강조하지 않는다.
- 자리를 만들려고 맞은편 초상화를 테이블 위쪽으로 옮겨 0.64배로 줄이고, 게임 방법·나가기 버튼을 한 줄로 놓았다. Inspector의 `Comic Stage → 06 족보표`에서 표시 여부, 위치, 크기를 바꾼다.
- 무작위 7장 4,000개에서 기존 판정과 결과가 같음을 확인했다. Play 모드에서 네 캐릭터 색, 버리기·베팅·역족보 화면, 오른쪽과 맞은편 베팅 팔, 실제 한 판의 진행을 확인했다. 콘솔 오류 0개. 게임 규칙, 네트워크 코드와 빌드는 건드리지 않았고 커밋과 푸시도 하지 않았다.

### 2026-12-30 · 족보표를 카드 그림으로 교체

- 빈 카드 앞면 `Meshy_AI_playing_card_front_template.png`를 참고 그림으로 넣어 Gemini Nano Banana로 족보표 판을 만들었다. 원본은 이미지 파일 폴더의 `족보표_빈카드판_beta04-1.png`(1728×2304)이고, 게임용 사본은 모서리를 둥글게 자른 [RankCard.png](../Assets/Codex_작업/Art/Ranks/RankCard.png)(768×1024)다.
- 그림에는 글자가 없다. 족보 이름, 구분선과 빛나는 효과는 `BetaUI.Ranks.cs`가 그 위에 그린다. 그림 교체는 `Comic Stage → 06 족보표 → 족보표 카드 그림`에서 한다. 비워 두면 단색 판으로 표시한다.
- 밝은 종이에서도 강조가 보이도록 캐릭터 강조색의 진한 색을 테두리와 번짐에 함께 쓴다. 족보 계산은 바꾸지 않았다. 네 캐릭터 색과 기본·천사·악마 맵, 오른쪽 베팅 팔이 나온 화면을 Play 모드에서 확인했다. 콘솔 오류 0개. 빌드, 커밋, 푸시는 하지 않았다.

### 2026-12-30 · 악마 맵 족보 반전 연출

- 악마 맵이 되는 두 판정, 역족보(악마만 있음)와 악마 우세(악마가 천사보다 많음)에서 족보표의 순서가 위아래로 뒤집힌다. 판정 컷인이 끝난 뒤 1.6초 동안 진행하고 그다음 결과를 보여 준다. 강한 족보가 내려가고 약한 족보가 그 위로 올라온다. 카드가 붉게 물들고 명패 글자도 `역족보` 또는 `악마 우세`로 바뀐다.
- 뒤집히는 중간에 강조가 가장 강한 내 족보에서 실제로 판정된 족보로 옮겨 간다. 악마 우세는 규칙상 개인 카드 2장의 높낮이로만 겨루므로 뒤집힌 뒤 강조하지 않는다. 다음 판을 나누면 원래 순서로 돌아온다. 연출 건너뛰기도 적용된다.
- 시간은 `Comic Stage → 06 족보표 → 악마 맵 족보 반전 (초)`에서 바꾼다. 시간 순서는 `BetaUI.Comic.cs`의 `flipStart`, 그리기는 `BetaUI.Ranks.cs`에 있다. 승패 규칙은 바꾸지 않았다.
- 규칙대로 나눈 역족보 한 판을 실제 속도로 진행해 풀하우스에서 원페어로 강조가 옮겨 가고 다음 판에 복귀하는 것을 확인했다. 악마 우세와, 뒤집히지 않아야 하는 천사 맵은 판을 구성해 확인했다. 콘솔 오류 0개. 효과음은 기존 타격음을 썼고 귀로 확인하지는 않았다. 빌드, 커밋, 푸시는 하지 않았다.

### 2026-12-30 · 판마다 족보표에 그 판의 규칙 표시

- 족보표는 해당 판의 규칙을 설명하는 용도다. 판정 컷인이 끝나면 카드가 옆으로 넘어가면서 그 판의 내용으로 바뀌고, 다음 판에는 기본 족보로 돌아온다. 내용은 기획서 3~5장을 따랐다.
- 천사: 투페어 이상 족보 다음에 공개 천사, 비밀 천사를 둔 승리 순서. 천사 우세·악마 우세: 개인 카드 2장의 강한 순서와 비교 규칙. 균형: 뽑힌 무늬와 숫자 순서. 일반·역족보: 족보 순서와 승리 조건 한 줄.
- 내 순위나 내 카드는 캐릭터 강조색으로 빛난다. 천사 우세·악마 우세에서는 승부를 정하는 카드를 밝게, 동점 때 쓰는 두 번째 카드를 옅게 표시한다. 이길 수 없는 패, 악마 제외, 해당 없음은 강조하지 않고 글자로 알린다.
- 악마 우세는 순서가 뒤집힌 뒤 규칙 면으로 넘어간다. 넘기는 시간은 `Comic Stage → 06 족보표 → 판 규칙으로 넘기기 (초)`에서 바꾼다. 규칙 면은 `BetaUI.RulePage.cs`에 있다. 승패 규칙은 바꾸지 않았다.
- 규칙대로 나눈 천사, 천사 우세, 악마 우세, 균형 판을 하나씩 실제 속도로 진행해 표시 내용과 승자가 맞고 다음 판에 돌아오는 것을 확인했다. 콘솔 오류 0개. 빌드, 커밋, 푸시는 하지 않았다.

### 2026-12-30 · 화면 배치 변경 (왼쪽 플레이어 칸, 테이블 전체 보기)

- 샘플을 먼저 보여 드리고 승인받은 배치(샘플 6)를 적용했다. 캐릭터 얼굴, 이름, 칩, 패, 행동, 베팅 금액을 한 칸으로 묶어 왼쪽에 1P부터 4P까지 세로로 놓았다. 맨 윗줄 상태 칸과 테이블 둘레의 초상화는 없앴다. 네 얼굴은 칸 가운데에 비슷한 크기로 맞췄다.
- 테이블은 0.77배로 줄여 테두리 전체가 보인다. 기존 테이블 그림 3장에서 테이블과 촛대만 자른 사본과 그림자를 [Art/Beta04](../Assets/Codex_작업/Art/Beta04)에 추가하고, 그 뒤에 맵 바닥 그림을 깔았다. 원본 `Art/Beta02/Maps`는 그대로 두었다. 카드와 칩은 테이블보다 덜 줄였다.
- 테이블 위 좌석은 나(아래), 왼쪽, 맞은편, 오른쪽 그대로다. 누구 패인지 알 수 있도록 테두리에 작은 이름표를 달았다.
- 베팅 팔은 새 칩 위치에서 나온다. 왼쪽 팔은 플레이어 칸 뒤에서, 내 팔은 왼쪽 아래에서 나온다. 카드 분배, 쇼다운, 맵 전환, 판정과 대결 컷인도 새 자리에 맞췄다. 맵이 바뀔 때 바닥도 함께 서서히 바뀐다.
- Inspector의 `Comic Stage → 화면 배치`에서 테이블 중심과 크기, 이름표 표시, 플레이어 칸 위치와 간격, 얼굴 맞춤을 바꾼다. 카드 자리와 크기는 `A Mon Beta → 03 화면 배치와 색상`에 있다. 플레이어 칸은 `BetaUI.Roster.cs`에 있다. 값은 AMonBeta03_1 씬에만 저장했다.
- 확인한 것: 에디터 플레이 모드에서 분배부터 천사 우세 결과까지 한 판을 진행했고, 악마 쪽 판 하나를 리버부터 다음 판까지 진행했다. 카드 선택, 버리기, 공개, 체크, 게임 방법 버튼은 실제 마우스 입력으로 눌러 보았다. 네 좌석의 베팅 팔, 천사와 역족보 맵 전환, 폴드, 올인, 긴 족보 이름은 상태를 만들어 화면으로 확인했다. 콘솔 오류는 없었다.
- 확인하지 못한 것: LAN 대전과 다른 화면 비율은 확인하지 않았다. 이전 AMonBeta03 씬은 같은 스크립트를 쓰지만 새 배치 값이 없어 화면이 맞지 않을 수 있다.
- 빌드, 커밋, 푸시는 하지 않았다.

### 2026-12-30 · 플레이어 색 고정

- 자리마다 정해져 있던 색을 캐릭터마다 고정했다. 카이는 민트, 바론은 분홍, 미나는 파랑, 잭은 주황이며 어느 자리에 앉아도 같다. 족보표와 대결 컷인이 이미 쓰던 색과 같은 값이다.
- 왼쪽 플레이어 칸, 테이블 이름표, 카드 테두리, 카드 분배 효과, 베팅 문구, 내가 고른 카드의 글자에 적용했다. 콜, 폴드 같은 버튼 색은 바꾸지 않았다.
- 색은 `Comic Stage → 01 승부 컷인 → 캐릭터 고유색 (모든 화면 공통)`에서 바꾼다. `Table Skin → 좌석 색상`은 Comic Stage가 없는 예전 화면에서만 쓴다.
- 네 가지 자리 배치와 카드 분배, 카드 선택 화면에서 색이 캐릭터를 따라가는 것을 확인했고, 악마 판 하나를 다음 판까지 진행했다. 빌드, 커밋, 푸시는 하지 않았다.

### 2026-12-30 · 긴 족보표와 원본 길이 베팅 팔

- 샘플 영상을 먼저 보여 드리고 승인받은 모션을 적용했다. 족보표를 아래로 길게 늘려(높이 354에서 617) 오른쪽 팔이 그 뒤에서 나온다. 족보 이름과 설명은 두 줄로 나눠 적는다. 카드 그림은 위, 가운데, 아래로 나눠 이어 붙여 장식이 늘어나지 않는다. 판마다 바뀌는 규칙 면도 긴 카드에 맞췄다.
- 네 자리 모두 소매만 늘리던 방식을 없애고 팔 그림의 원래 비율로 그린다. 칩에 손이 닿도록 팔 전체를 같은 비율로 12~25% 키우고 칩 더미를 조금씩 옮겼다. 팔은 통째로 미끄러져 나와 칩을 집고 살짝 틀어 던진 뒤 들어간다. 팔 그림 파일은 바꾸지 않았다.
- 왼쪽 팔은 1P 칸과 2P 칸 사이 틈에 걸쳐 잘린 것처럼 보이지 않도록 자기 플레이어 칸 뒤에서만 나온다. 내 팔은 반투명한 아래 버튼 줄에 비치지 않도록 그 경계 바로 아래까지만 그린다. 족보표를 끄거나 짧게 줄이면 오른쪽 팔은 화면 끝까지 닿도록 예전처럼 소매를 늘린다.
- 족보표 크기는 `Comic Stage → 06 족보표 → 족보표 위치와 크기`에서 바꾼다. 팔의 크기와 각도는 `BetaUI.Betting.cs`의 `ArmSize`, `Lean`, `Gesture`에, 칩 더미 위치는 `BetaUI.VideoTable.cs`에 있다.
- 에디터 플레이 모드에서 일반 판 하나를 분배부터 결과까지, 역족보 판 하나를 리버부터 다음 판까지 진행했다. 네 자리의 올인은 상태를 만들어 확인했다. 새 콘솔 오류는 없었다. LAN 대전과 다른 화면 비율은 확인하지 않았다. 빌드, 커밋, 푸시는 하지 않았다.

### 2026-12-30 · 게임 방법을 두 페이지로 변경

- 1페이지 `전체 규칙`은 한 판의 흐름 5단계, 공개한 천사와 악마의 효과, 쇼다운 판정 6가지의 조건과 승리 방법을 요약한다. 2페이지 `카드 순서`는 카드 그림으로 악마부터 천사까지 낮은 순서대로 보여 준다. 판정마다 달라지는 A의 자리는 세 줄로 나눠 강조했다. 아래에는 족보 10개의 순서를 적었다. 내용은 기획서 2~5장과 7장을 따랐다.
- 위의 탭과 아래의 넘기기 버튼으로 이동한다. 닫았다가 다시 열면 1페이지부터 시작한다. 로비와 게임 중 화면이 같은 창을 쓴다.
- 시작 칩, 앤티, 환급, 징수, 기부 확률은 Inspector의 규칙 값을 그대로 표시한다. 설명 문구와 배치는 `BetaUI.Help.cs`에 있다. 이전 한 페이지짜리 설명은 `BetaUI.cs`에서 뺐다. 게임 규칙은 바꾸지 않았다.
- 에디터 플레이 모드의 로비와 게임 중에 두 페이지를 확인했다. 게임 중에는 열기, 탭, 넘기기, 닫기 버튼을 마우스 입력으로 눌러 보았고, 창이 열려 있을 때 뒤쪽 버튼이 눌리지 않는 것도 확인했다. 새 콘솔 오류는 없었다. 빌드, 커밋, 푸시는 하지 않았다.

### 2026-12-30 · beta04-1 README 새로 작성

- **사용자 요청 · 버전을 푸시할 때마다 그 버전의 화면을 넣어 README를 새로 쓰고 함께 푸시한다.** beta04-1은 README가 beta03-1 내용 그대로여서 새로 작성했다.
- 화면 7장은 [Preview/Beta04-1](Preview/Beta04-1)에 있다. 에디터 플레이 모드에서 진행한 일반 진행, 천사 판, 역족보 판과 게임 방법 창을 찍었다. 빌드는 하지 않았다.

### 2026-12-30 · 버전 표시를 04-1로 변경

- AMonBeta03_1 씬의 Hierarchy 이름을 `A-Mon  |  Beta04-1`로, 로비 아래의 버전 표시를 `BETA / 04-1`로 바꿨다. README의 이름도 맞췄다. 씬 파일 이름은 그대로 두었다. 로비 화면에서 확인했다. 빌드, 커밋, 푸시는 하지 않았다.

### 2026-12-30 · beta04-1 플레이어 패널과 이름표 시안 01 적용

- 시작점은 `08f3204`다. 사용자 승인 후 `UI_이름표_시안01`의 4인별 PNG 16개와 문양 시트를 `Assets/Codex_작업/Art/Beta04/Roster`에 복사했다. 원본과 바이트 일치, [씬](../Assets/Codex_작업/Scenes/AMonBeta03_1.unity) 참조 17개를 확인했다.
- `A-Mon  |  Beta04-1 → Comic Stage` 상단의 왼쪽 플레이어 패널, 테이블 이름표, 캐릭터별 이미지와 글자색에서 수정한다. 패널 시작점과 간격은 1600×900 화면 기준이다. 이름표 좌표는 테이블 중심 기준이며 테이블 배율을 따른다. 초상화는 기존 캐릭터 원화를 사용한다. 장식 자체를 바꾸려면 해당 이미지 슬롯을 교체한다.
- `BetaUI.Roster.cs`에서 캐릭터별 패널과 이름표를 선택한다. 내 자리, 차례와 폴드 상태, 덱 공개 시점, 칩 및 베팅액은 실시간 값이다. `ComicStage.cs`에 설정을 보관하고 `Editor/BetaInspector.cs`에서 한국어 편집 항목을 표시한다.
- [기본 화면](Preview/Beta04-1/Roster.png), [베팅과 폴드](Preview/Beta04-1/RosterBet.png), [정산 화면](Preview/Beta04-1/RosterEnd.png)을 확인했다. [임시 변경 예시](Preview/Beta04-1/RosterEdited.png)는 크기·위치·글자색 테스트이며 씬에는 기본값을 저장했다.
- 좌석과 캐릭터의 16가지 조합을 검사했다. 첫 검사에서 시점과 다른 좌석의 패를 테스트에 전달해 실패했고, 실제 시점에 맞춰 검사 코드를 바로잡은 후 통과했다. AI 한 판에서 상대 비밀 카드 가림과 총 400칩을 확인했다. 재생 종료 후 씬과 저장값이 일치하며 콘솔 오류 0개다. 빌드·커밋·푸시는 하지 않았다.
- 후속 푸시 요청에 따라 `beta04-1`의 README를 이번 게임 화면과 Inspector 설정 안내로 갱신했다. 2D 씬, UI 에셋과 스크립트, 미리보기 4장을 함께 인계한다. 별도 3D 씬, 복구 자료, 로컬 프로젝트 설정 변경은 제외했다.

## 2026-12-30 · Claude · beta05-1

### 2026-12-30 · 게임 시작 화면 앞에 오프닝 영상 추가

- 시작점은 beta04-1의 `e4aeba0`이다. 게임을 켜면 앞서 만든 네 명의 결투 프롤로그(90초, 1920×1080)가 먼저 나오고, 끝나면 로비로 서서히 넘어간다. 게임에서 로비로 돌아올 때는 다시 나오지 않는다.
- 오른쪽 아래 `건너뛰기` 버튼이나 Esc, Space, Enter로 넘길 수 있다. 영상을 재생하지 못하거나 12초 안에 시작하지 못하면 로비로 넘어간다.
- `A-Mon  |  Beta05-1 → Opening Movie`에서 재생 여부, 영상 파일, 소리 크기, 건너뛰기 허용, 넘어가는 시간을 바꾼다. 코드는 `OpeningMovie.cs`, 화면 그리기는 `BetaUI.cs`의 `Movie`에 있다.
- 영상은 `Assets/Codex_작업/Video/Opening.mp4`다. 원본 `A-Mon 프롤로그 v2_네 명의 결투.mp4`를 88MB에서 43MB로 줄인 사본이고 원본은 그대로 두었다. 음악은 Kevin MacLeod의 Deadly Roulette(CC BY 4.0), 효과음은 ElevenLabs이며 영상 끝에 출처가 나온다.
- 로비와 Hierarchy의 버전 표시를 05-1로 바꿨다. 씬 파일 이름은 그대로 두었다.
- 에디터 플레이 모드에서 재생과 소리 출력, 건너뛰기 버튼과 Esc, 끝까지 재생한 뒤의 전환, 로비로 돌아왔을 때 다시 나오지 않는 것을 확인했다. 에디터에서는 첫 화면이 나오기까지 몇 초 걸렸다. 빌드, 커밋, 푸시는 하지 않았다.

### 2026-12-30 · 스탠딩 캐릭터 네 명의 배경 다시 제거

- 받은 원본 네 장(카이, 바론, 미나, 잭)에서 새로 오려냈다. 기존 그림에는 머리카락 사이, 귀 옆, 손가락 사이, 옷자락 틈에 흰 조각이 남아 있었고 외곽선 바깥에 흰색이 섞인 점이 있었다. 막힌 틈을 하나씩 골라 비우고, 테두리에 섞인 흰색을 빼서 외곽선 색으로 바꿨다.
- `Art/Characters/p0~p3.png`를 같은 크기와 위치로 바꿨기 때문에 로비, 플레이어 칸 등 이 그림을 쓰는 화면의 배치는 그대로다.
- 오프닝 영상에서 이 그림을 쓰는 18.5~47.3초(소개 네 장면, 네 명이 함께 선 장면)를 다시 그려 `Video/Opening.mp4`를 바꿨다. 길이, 소리, 나머지 장면은 같다. 바탕화면 폴더의 원본 영상은 바꾸지 않았다.
- 에디터 플레이 모드에서 로비, 플레이어 칸, 새 오프닝 재생을 확인했다. 빌드, 커밋, 푸시는 하지 않았다.

### 2026-12-30 · 균형 판에서 카드 뽑는 연출 추가

- 균형 판정 컷인 다음에 추첨 장면이 6초 동안 나온다. 살아 있는 플레이어의 천사·악마 카드가 자리에서 가운데로 모이고, 뒤집혀 섞인 뒤, 아몬의 손이 한 장을 뽑아 앞면을 보여준다. 이어서 뽑힌 무늬와 승리 조건이 나온다. 기획서의 "발동한 천사·악마 카드를 뒤집어 섞은 뒤 한 장 뽑아 정한다"를 화면으로 옮긴 것이다.
- 뽑힌 무늬와 각자의 비교 결과는 카드 앞면이 보인 뒤에만 표시한다. 전에는 판정 컷인과 플레이어 칸에 먼저 나왔다.
- 승패 규칙과 확률은 그대로다. 뽑힌 카드를 화면에 보여주려고 `State.drawn`을 추가했고 LAN 참가자에게도 같은 카드가 전달된다.
- `Comic Stage → 07 균형 추첨`에서 연출 사용, 추첨 시간, 카드 크기를 바꾼다. 코드는 `BetaUI.Lots.cs`에 있다. 아래쪽 `연출 건너뛰기`로 넘길 수 있다.
- 자동 진행 8,999판 중 균형 1,660판에서 뽑힌 카드가 항상 살아 있는 플레이어의 천사·악마이고 무늬가 일치하는 것과 칩 합계가 맞는 것을 확인했다. 에디터에서 2장, 4장, 6장 추첨과 건너뛰기, 연출 끄기를 확인했다. LAN 두 대 접속은 시험하지 않았다. 빌드, 커밋, 푸시는 하지 않았다.

### 2026-12-30 · 균형 판을 10장 중 한 장 고르기로 변경, beta05-1 푸시

- 샘플 영상을 보고 승인받아 균형 판의 승부 규칙을 바꿨다. 아몬이 뽑은 무늬의 A~10 10장을 뒤집어 섞고, 폴드하지 않은 사람이 딜러 왼쪽부터 한 장씩 고른다. 가장 높은 숫자가 이기고 A는 1이다. 손패의 숫자는 더 이상 비교하지 않는다. 같은 카드를 고를 수 없어서 동점과 무효가 없다.
- 기획서의 균형 규칙(개인 카드 중 뽑힌 무늬의 숫자 비교, 가진 사람이 없으면 팟 분배)과 다르다. 사용자가 새로 정한 규칙이며 기획서 파일은 고치지 않았다.
- `Table.cs`: 균형이면 정산 전에 `State.picking`으로 고르기를 받고, 모두 고르면 `Settle()`에서 정산한다. 고르는 순서는 `actor`, 고른 자리는 `picks`, 숫자는 `values`다. 어느 자리에 어떤 숫자가 있는지는 방장의 `Table`만 알고, 모두 고르기 전에는 화면이나 LAN으로 보내지 않는다. 천사 환급과 악마 징수는 그대로다.
- 화면은 `BetaUI.Picks.cs`에 있다. 내 차례에는 카드를 직접 누른다. `연출 건너뛰기`는 고르는 순간 앞에서 멈추고, 모두 고른 뒤에는 결과까지 넘긴다. 족보표의 균형 페이지와 게임 방법의 설명도 바꿨다.
- `Comic Stage → 08 균형 승부`에서 펼치고 섞는 시간, AI가 고르는 시간, 공개 간격, 승자 표시 시간을 바꾼다.
- README를 beta05-1 화면으로 새로 썼다. 이미지는 `Codex_작업/Preview/Beta05-1`에 있다.
- 자동 진행 15,989판 중 균형 3,112판에서 승자, 칩 합계, 중복 선택 거부, 차례가 아닌 입력 거부, 고르기 전 숫자 비공개를 확인했다. 한 PC 안에서 방장과 참가자를 소켓으로 연결해 균형 12판의 선택과 결과가 같은 것을 확인했다. 에디터에서 4명, 3명, 2명, 내가 폴드한 판, 건너뛰기, 추첨 연출 끄기, 게임이 끝나는 판을 확인했다. PC 두 대의 LAN 대전은 시험하지 않았다. 빌드는 하지 않았다.

### 2026-12-30 · 기획서의 균형 규칙 수정

- 사용자 요청으로 `A-Mon 카드 게임 기획서.md`의 균형 규칙을 게임과 같게 고쳤다. 판정 모드 표, 균형 진행 순서, 동점과 예외 표, 기준 날짜를 바꿨다. 프로젝트 폴더와 바탕화면 `A-Mon 작업  파일/기획서`의 사본이 같다. 기획서는 저장소에 올리지 않는 파일이다. 커밋과 푸시는 하지 않았다.
- 이어서 바탕화면의 소개 PPT 8번 슬라이드와 발표자 노트, 기획서 PDF도 새 균형 규칙으로 바꿨다. 바꾸기 전 파일은 같은 폴더의 `이전 버전`에 있다.

### 2026-12-30 · beta05-1 Windows 빌드

- 사용자 요청으로 AMonBeta03_1 씬만 넣어 Windows 64비트로 빌드했다. 오류 0개, 경고 210개다. 출력 위치는 로컬 `Codex_작업/Beta05-1/Windows/AMonBeta05-1.exe`이고, 다른 PC로 옮길 때는 `Codex_작업/Beta05-1/AMon-beta05-1-Windows.zip`을 쓴다. 두 파일은 저장소에 올리지 않는다.
- 빌드한 게임을 1280×720 창으로 실행해 오프닝 영상, 로비, 게임 방법 두 페이지, AI 대전 한 판(천사 판, 칩 합계 400)과 다음 판 시작을 확인했다. 게임 로그에 예외는 없었다. 빌드에서 균형 판, LAN 대전, 전체 화면은 확인하지 않았다.

### 2026-12-30 · LAN을 없애고 Supabase 온라인 대전으로 교체

- 사용자 요청으로 LAN 방(TCP, IPv4 입력)을 없애고, 6자리 방 코드로 접속하는 온라인 방으로 바꿨다. [Relay.cs](../Assets/Codex_작업/Scripts/Network/Relay.cs)가 Supabase Realtime broadcast에 접속하고, [Room.cs](../Assets/Codex_작업/Scripts/Network/Room.cs)가 방과 좌석을 관리한다. 카드 섞기, 판정, 정산은 전과 같이 방장 PC만 한다.
- Supabase 프로젝트는 `a-mon`(서울, 무료 요금제)이고 테이블은 없다. 주소와 공개(publishable) 키는 `AMonBeta`의 Inspector `05 온라인`에 있다. secret, service_role 키는 게임이나 저장소에 넣지 않는다.
- 참가자마다 전용 채널을 쓰고, 패가 담긴 메시지는 방장과 그 참가자만 풀 수 있게 암호화한다(RSA로 키 교환, AES와 HMAC). 연결이 끊기면 자동으로 다시 접속하고, 25초 동안 응답이 없으면 나간 것으로 본다. 진행 중 나간 자리는 AI가 이어받고 다시 들어올 수는 없다. 방장이 나가면 방이 닫힌다.
- 무료 프로젝트는 활동이 적으면 약 일주일 뒤 멈출 수 있다. 그때는 Supabase 화면에서 다시 켠다.
- 실제 서버로 4명 8판(균형 3판)을 진행해 결과와 칩이 모두 같고 남의 패가 전달되지 않는 것을 확인했다. 시험용 로컬 서버에서는 도중에 연결을 두 번 끊어도 이어졌다. 게임 화면으로 방장과 참가자 양쪽, 잘못된 코드, 시작된 방 참가 거부, 방장 퇴장 안내를 확인했다. PC 두 대와 서로 다른 와이파이에서는 시험하지 않았다.
- 사용자 요청으로 이전 beta05-1 빌드를 지우고 온라인 버전으로 다시 빌드했다. 오류 0개, 경고 210개이고 출력 위치와 zip 이름은 이전과 같다. 빌드한 게임이 방장이 되고 에디터 쪽 참가자가 들어와 플랍까지 진행하는 것을 확인했다. README에 온라인 대전 설명과 화면을 넣었다.

### 2026-12-30 · 배경음악 추가

- 사용자가 미리듣기로 고른 세 곡을 넣었다. 로비는 Deadly Roulette, 게임 테이블은 Bass Walker, 균형 승부는 Dances and Dames다. 모두 Kevin MacLeod의 곡(CC BY 4.0)이고 출처는 로비 아래와 README에 표시한다. 곡을 바꾸면 `Music.Credit`의 제목도 함께 바꾼다.
- 파일은 `Assets/Codex_작업/Audio`의 `Lobby.ogg`, `Table.ogg`, `Balance.ogg`다. 앞뒤 무음을 자르고 평균 음량을 -18 LUFS로 맞췄다. 원본은 바탕화면 `음악/배경음악` 폴더에 있다.
- [Music.cs](../Assets/Codex_작업/Scripts/UI/Music.cs)를 `AMonBeta03_1.unity`의 게임 오브젝트에 붙였다. Inspector의 `Music`에서 곡, 음량, 곡이 바뀌는 시간을 고친다. 균형 음악은 무늬 추첨부터 승자 표시까지 나오고, 끝나면 테이블 음악이 멈췄던 곳부터 이어진다.
- 에디터에서 오프닝, 로비, 테이블, 균형 승부, 테이블, 로비 순서로 곡이 바뀌고 소리 신호가 나오는 것과 로비 곡의 반복을 확인했다. 음량과 분위기는 사용자가 듣고 판단해야 한다. 빌드, 커밋, 푸시는 하지 않았다.

### 2026-12-30 · 칩 던지는 소리 교체

- 사용자가 후보 5개 중 고른 Kenney Casino Audio의 `chips-stack-3`(CC0)을 베팅한 칩이 떨어질 때 나는 소리로 넣었다. 파일은 `Assets/Codex_작업/Audio/ChipToss.wav`이고, Inspector `02 진행과 연출`의 `칩 던지는 소리`에서 바꾼다. 카드를 내려칠 때의 소리는 그대로다. 에디터에서 칩이 떨어지는 순간 소리가 나오는 것을 확인했다. 빌드, 커밋, 푸시는 하지 않았다.

### 2026-12-30 · 캐릭터 보이스 추가

- 사용자가 미리듣기로 확인한 보이스 24개(네 캐릭터의 폴드, 체크, 벳, 올인, 콜, 레이즈)를 넣었다. 카이는 여유로운 반말, 바론은 하오체, 미나는 차가운 존댓말, 잭은 거친 반말이다. 파일은 `Assets/Codex_작업/Audio/Voice`에 있다.
- [Voices.cs](../Assets/Codex_작업/Scripts/UI/Voices.cs)를 게임 오브젝트에 붙였다. 테이블이 기록한 행동 이름에 맞춰 방장과 참가자 화면에서 같은 대사를 낸다. 한 번에 한 명만 말하고, AI는 앞 사람의 대사가 끝날 때까지 기다린다. Inspector의 `Voices`에서 끄거나 음량과 파일을 바꾼다.
- ElevenLabs 무료 요금제(Voice Design)로 만들었다. 상업적으로 쓸 수 없고 출처 표시가 필요해 로비 아래와 README에 적었다. 판매하려면 유료 요금제에서 다시 만들어야 한다.
- 자동 진행으로 모든 행동의 대사가 맞는지 확인하고, 에디터에서 실제 재생과 AI의 대기를 확인했다. 온라인 참가자 화면에서는 따로 시험하지 않았다. 빌드, 커밋, 푸시는 하지 않았다.
