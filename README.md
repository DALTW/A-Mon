# A-Mon · beta03

천사와 악마가 포함된 48장의 카드로 즐기는 4인 홀덤입니다. Windows에서 혼자 AI와 플레이하거나 같은 네트워크의 플레이어와 한 테이블에 앉을 수 있습니다.

![A-Mon 테이블](Codex_작업/Beta03/Preview/Hand.png)

## Unity에서 실행하기

1. Unity 6000.7.0f1로 프로젝트 루트를 엽니다.
2. [AMonBeta03.unity](Assets/Codex_작업/Scenes/AMonBeta03.unity)를 열고 Play를 누릅니다.
3. **혼자 플레이**를 누르면 AI 3명이 참여합니다. LAN에서는 방장 한 명이 방을 만든 다음 참가자가 방장 PC의 IPv4 주소를 입력합니다. 기본 TCP 포트는 47831입니다. 신뢰하는 로컬 네트워크에서 사용하세요.
4. 손에 든 카드를 눌러 버릴 패 한 장을 고르고, 한 번 더 누르거나 버튼으로 확정합니다. 이어서 공개할 패 한 장을 고릅니다. 연출 중 화면을 누르면 빨리 넘어갑니다. 베팅과 쇼다운을 진행하고 한 명이라도 칩이 바닥나면 순위가 정해집니다.

## 편집과 빌드

- Hierarchy의 `A-Mon  |  Beta03`에 있는 Inspector에서 게임 규칙, AI와 컷인, LAN 포트를 조정합니다. 3D 연출 속도, 조명, 카메라 흔들림, 소매와 좌석 색은 `Stage 3D`에서 수정합니다. 변경을 저장하려면 재생을 멈춘 뒤 수정하고 씬을 저장합니다.
- 빌드는 사용자가 명시적으로 요청할 때만 진행합니다. 기본 목록에는 샘플 씬이 있으므로 요청받은 경우 [작업 기록](Codex_작업/work-log.md)의 beta03 명령에서 베타 씬을 지정합니다.
- Git 저장소에는 Unity 소스와 에셋, 확인용 화면을 담았습니다. Windows 플레이어 출력과 로컬 백업은 포함하지 않습니다.

[천사 맵](Codex_작업/Beta03/Preview/Angel.png) · [악마 맵](Codex_작업/Beta03/Preview/Devil.png) · [마지막 카드](Codex_작업/Beta03/Preview/Slam.png) · [작업 기록](Codex_작업/work-log.md) · 이전 씬 [beta01](Assets/Codex_작업/Scenes/AMonBeta.unity), [beta02](Assets/Codex_작업/Scenes/AMonBeta02.unity)
