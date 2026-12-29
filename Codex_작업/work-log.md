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

## 2026-12-29 · Claude · beta03

### 이어받은 지점

이전 버전은 Codex가 만든 [beta02 커밋 080c32e](https://github.com/DALTW/A-Mon/commit/080c32e)다. 테이블은 미리 렌더링한 그림이고 손은 투명 PNG였으며, 손가락 리깅과 이동 카메라가 남은 과제였다. 사용자 요청은 beta03 브랜치를 만들어 v11 영상처럼 3D로 제작하고, 명령 없이 빌드하지 않으며, 이 문서를 작성한 뒤 `beta03` 메시지로 푸시하는 것이었다.

- 기준 화면은 `A-Mon 플레이 영상 v11.mp4`와 그 제작 소스(손팔 v7 리그, 동작 스크립트, 맵과 소품)다. 규칙은 최신 기획서와 현재 엔진을 따른다. v11 영상의 옛 규칙과 30칩·3인전은 가져오지 않았다.
- `Table.cs`, `Hands.cs`, `Room.cs`와 beta01·beta02 씬은 바꾸지 않았다.
- 브랜치는 `beta03`, 커밋 메시지도 `beta03`다. main 병합과 PR은 하지 않는다.

### 이번 변경

- [AMonBeta03 씬](../Assets/Codex_작업/Scenes/AMonBeta03.unity)을 열고 Play를 누른다. 테이블, 홀, 촛대, 천사 기둥, 악마 가시, 카드, 칩, 손과 팔이 모두 실시간 3D다. 딜러 아몬은 2D 그림을 유지했고 거절된 3D 아몬은 쓰지 않았다.
- 손팔 v7의 메시와 뼈대를 `Art/Beta03/Models/StageModels.asset`으로, v11의 손·카드·칩·카메라 동작을 `Art/Beta03/Motion/v11_motion.bytes`로 옮겼다. 게임 상황에 맞는 동작을 골라 재생하므로 카드와 칩 수, 좌석, 승자가 매 판 달라도 같은 연출이 나온다.
- 연출 순서는 홀 소개와 아몬 등장(첫 판), 앤티, 딜러 분배, 한 손 부채꼴로 들고 버리기, 공개 카드 놓기와 동시 공개, 차례인 사람만 칩 던지기, 플랍·턴·리버, 쇼다운, 마지막 카드 "탁!", 맵 변화, 칩 회수다. 규칙 변화는 카드가 모두 공개된 뒤 맵이 바뀌며 드러난다.
- `Scripts/Stage/Stage3D.cs`는 배치·카메라·조명을, `Stage3D.Show.cs`는 진행 순서를 맡는다. `HandRig.cs`는 손팔, `CardView.cs`는 카드, `MotionData.cs`는 동작 데이터다. 화면 글자와 버튼은 `Scripts/UI/BetaUI.Stage.cs`에 있다. `AMonBeta.cs`는 Stage3D가 있으면 3D로, 없으면 이전 베타 화면으로 연다.
- 셰이더는 `Shaders/AMonStage.shader`(툰 조명, 외곽선, 맵이 번지는 효과)와 `AMonCard.shader`(카드 테두리와 빛)다. 테이블을 어둡게 하고 카드는 밝고 선명하게 유지한다.
- Hierarchy의 `A-Mon  |  Beta03`에서 게임 규칙을, `Stage 3D`에서 연출 속도, 홀 소개, 맵 변화 연출, 카메라 흔들림, 조명, 소매와 좌석 색을 편집한다. 재질은 `Art/Beta03/Materials`에 있다.

### 검증 및 다음 단계

- 사용자 지시에 따라 플레이어 빌드는 하지 않았다. 아래 확인은 모두 Unity 6000.7.0f1 에디터에서 했다.
- 폴드, 올인과 컷인, 균형, 천사의 심판, 역족보, 천사 우세, 악마 우세, 팟 분배, 최종 순위까지 3D 화면을 캡처해 확인했다. 자동 진행 6게임 16판에서 멈춤과 콘솔 오류가 없었다.
- 마우스로 카드 선택, 확정 버튼, 콜 버튼, 연출 빨리 넘기기를 눌러 확인했다. 레이즈 슬라이더와 기부 버튼은 마우스로 눌러 보지 않았다.
- LAN은 같은 PC의 127.0.0.1에서 참가자 한 명으로 3판을 진행했고 방장과 결과가 같았다. 실제 PC 여러 대와 3D 화면의 방장 쪽 진행은 시험하지 않았다.
- 규칙 자동 대전 150게임(시드 0~149), 1,577판, 41,873행동이 이전과 같은 수치로 통과했다. 칩 총액, 음수 칩, 상대 비밀 카드 노출, 미종료를 검사했다. beta01·beta02 씬은 첫 패가 나오는 것까지 확인했다.
- [손패](Beta03/Preview/Hand.png) · [딜러](Beta03/Preview/Deal.png) · [베팅](Beta03/Preview/Bet.png) · [내 차례](Beta03/Preview/Turn.png) · [마지막 카드](Beta03/Preview/Slam.png) · [천사](Beta03/Preview/Angel.png) · [악마](Beta03/Preview/Devil.png)
- 변환 스크립트와 자동 진행 도구 사본은 로컬 `Codex_작업/Beta03/Source`에만 있다. 모델과 동작 데이터를 다시 만들 때 사용한다. 칩은 양에 따라 쌓이는 시각적 요약이며 정확한 수는 숫자로 표시한다. 음악은 없고 효과음은 beta01의 것을 쓴다.
- 다음 작업은 사용자 검토 의견 반영, 실제 여러 PC의 LAN 확인, 사양이 낮은 PC의 성능 확인이다. 손과 팔은 한쪽에 약 3만 8천 삼각형이다.
- 사용자가 빌드를 명시적으로 요청한 경우에만 다음 명령을 쓴다.

```powershell
unity command build run --wait --timeout 1200 -- --target StandaloneWindows64 --output-path 'Codex_작업/Beta03/Windows/AMonBeta03.exe' --scenes '["Assets/Codex_작업/Scenes/AMonBeta03.unity"]' --options '["DetailedBuildReport"]' --confirm true
```
