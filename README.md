# 3D 경찰과 도둑

## Neighborhood & Pursuit v3 · Mac 플레이

Finder에서 `Builds/Mac/NeighborhoodPursuitV3.app`을 열고 **혼자 플레이 → 라운드 시작**을 누른다. 안내 화면에서 경찰 수와 준비 시간을 바꿀 수 있다. 기본은 경찰 2명, 준비 9초, 본 게임 120초다. 남서쪽 세탁마당에서 출발해 북동쪽 시장지구대의 트로피 앞에서 E를 2초간 누른 뒤 초록 깃발로 돌아오면 3,000점이다. 시간까지 생존하면 1,000점, 검거되면 0점이다.

WASD로 이동하고 Shift로 달린다. 지상 Space는 일반 점프다. 높은 턱이나 벽으로 접근하면서 공중에서 Space를 다시 누르면 턱 잡기나 벽 이동을 시도한다. Shift+C로 슬라이드하고 E로 통을 집거나 던진다. V로 시점을 바꾸고 Esc로 일시정지한다.

플레이 중 **F3**을 누르면 게임이 멈춘다. A는 기준 이동, B는 조절값이다. 같은 빌라 낮은 상자와 초록 차양을 A와 B로 각각 넘어본다. 수치 변경은 다음 동작부터, 경찰 수와 준비 시간은 다음 라운드부터 적용된다. B의 값을 저장하거나 기본값을 복원할 수 있다. Mac의 기능 키 설정에 따라 Fn+F3을 사용한다.

Unity 6000.3.5f2에서 다시 빌드하려면 `python3 tools/phase0.py build-neighborhood-pursuit`를 실행한다. 맵 생성 코드를 바꿨으면 `--regenerate-neighborhood-scene`을 붙인다. [씬 및 경로](docs/world-chase-v2.md#neighborhood-v3) · [실행 비교와 영상](Evidence/WORLD_CHASE_V2_POLICE.md#neighborhood-v3)

한국식 경찰과 도둑 놀이를 파쿠르와 동료 구출이 있는 캐주얼 3D 게임으로 만든다. Core Game Prototype v6는 한 동네에서 은신, 수색, 검거와 감옥 구출을 플레이하는 Mac 프로토타입이다.

- [확정 기획](GAME_DESIGN.md): 게임 규칙과 방향
- [개발 범위](MVP_SCOPE.md): 이번 작업과 제외 범위
- [현재 상태](PROJECT_STATE.md): 검증 결과, 미해결 문제, 다음 작업
- [개발 지침](AGENTS.md): Codex가 작업 전에 적용할 핵심 규칙

## Gameplay Feel & Tension Mac 비교

GitHub의 `codex/gameplay-feel-tension` 브랜치에서 시작한다. 이 브랜치에는 플레이한 빌드의 소스, Unity 씬, 실제 플레이 화면과 영상이 있다. 최근 일반 플레이는 39.85초 트로피 귀환 승리였다. [현재 상태](PROJECT_STATE.md) · [직접 플레이와 자동 입력 비교](Evidence/GAMEPLAY_FEEL_TENSION.md) · [설계와 맵 전체](docs/world-chase-v2.md)

개발 Mac에서는 `Builds/Mac/GameplayFeelTension.app`을 열고 **혼자 플레이**를 선택한다. 새 체크아웃에서는 Unity 6000.3.5f2와 Mac Build Support를 설치한 뒤 저장소 루트에서 `python3 tools/phase0.py build-complete-game`을 실행한다. 생성되는 앱은 `Builds/Mac/CompleteGameMVP.app`이다. 이전판과 비교할 때는 한쪽을 종료하고 다른 쪽을 연다.

- 빌라 앞에서 W와 Shift로 달리며 상자를 향해 Space를 한 번 누른다. 계속 누른 채로도 일반 점프가 나간다. 키를 놓았다가 공중에서 한 번 더 누르면 높은 턱을 잡을 수 있다. 벽을 따라 달릴 때는 두 번째 누름을 유지하고 붙은 뒤 놓아 벽 도약한다.
- 유인용 통을 보며 E로 집고 이동한 뒤 E로 던진다. V로 시점을 바꿔 반복한다. 트로피를 훔친 뒤에는 화면 표식, 미니맵의 집, 초록 깃발을 따라간다. 표식의 거리는 지도상의 직선거리다.
- 라운드 중 F3(맥 설정에 따라 fn+F3)로 일시정지하고 조절 패널을 연다. A는 기준 수치와 기존 경보 수색, B는 조절한 수치와 출구 실험이다. ±는 5% 단위로 적용한다. **현재 설정 저장**은 다음 실행에도 값을 쓰고, **기본값 복원**은 B를 초기화한다. F3로 같은 라운드를 계속한다.
- 이전판과 새 판의 입력·영상, 경찰 시나리오와 플레이할 때 비교할 질문은 [플레이 비교 기록](Evidence/GAMEPLAY_FEEL_TENSION.md)에 모았다.

## World & Chase v2 조작 비교

아래는 12월 6일 기준판의 조작이다.

12월 6일 기준판에서 `Builds/Mac/CompleteGameMVP.app`을 열고 **혼자 플레이 → 라운드 시작**을 선택한다. 놀이터 서쪽 빌라 벽을 따라 Shift로 달리며 Space를 짧게 눌러 본다. 같은 위치에서 이번에는 Space를 유지해 벽에 붙고, 손을 떼 벽 도약을 한다. 높은 턱 앞에서는 짧은 점프와 공중에서 Space를 다시 눌러 턱 잡기를 비교한다. Shift로 달리다가 C를 눌러 슬라이드하고, V로 시점을 바꿀 수 있다. [기준판 소스 a4a3324](https://github.com/jikyoung/cops-and-robbers/tree/a4a3324f4438c1f543483710195b1ae841e56ecd)

## Complete Game MVP v1 실행

[경찰과 도둑 Mac 앱](Builds/Mac/CompleteGameMVP.app)을 더블클릭한다. 메인 메뉴에서 **혼자 플레이 → 라운드 시작**을 선택한다. 20초 동안 동네에서 자리를 잡고, 수색 120초를 버티면 1,000점이다. 북쪽 물탱크 뒤의 파란 경찰 거점에서 E를 2초간 누르고 남쪽 횡단보도의 초록 아지트까지 돌아오면 즉시 3,000점을 얻는다. 경찰에게 잡히면 0점이다.

- WASD로 이동하고 마우스로 주위를 본다. Shift로 달리고 Space로 점프하거나 턱을 잡는다. C로 슬라이드한다.
- 지상에서는 서쪽 주차장의 차와 공장 사이 도로를 따라갈 수 있다. 옥상으로 가려면 놀이터에서 붉은 빌라 현관의 상자와 차양을 이용한다. 옥상 끝의 노란 띠에서 다음 빌라로 건너 물탱크 뒤편으로 내려간다.
- 가까운 통은 바라보고 E로 집은 뒤 E로 던진다. 경찰에게 보이지 않는 동안 통의 충돌음으로 주의를 돌릴 수 있다. HUD의 방향은 미션 목적지를 가리킨다.
- V로 시점을 바꾼다. Esc로 일시정지하고 감도, 음량, 창 모드와 그래픽을 조정한다. 결과에서 다시 플레이하거나 메인 메뉴로 돌아간다.
- 같은 버전을 다시 빌드하려면 이 작업 트리에서 `python3 tools/phase0.py build-complete-game`을 실행한다. Unity 6000.3.5f2와 Mac Build Support를 사용한다.

한 판은 은신으로 생존을 노리고, 다음 판은 보물을 들고 돌아와 보자. 경찰이 왜 방향을 바꿨는지 알아차린 순간과 길을 잃거나 잡힌 장소를 알려주면 다음 조정에 반영할 수 있다. [한 판 전체 영상](docs/media/complete-game-mvp-v1/full-round.mp4) · [메인 메뉴](docs/media/complete-game-mvp-v1/main-menu.png) · [경찰 거점](docs/media/complete-game-mvp-v1/police-post.png) · [결과 화면](docs/media/complete-game-mvp-v1/result.png) · [검증 결과](Evidence/COMPLETE_GAME_MVP_V1_RESULT.json)

## Core Fun v1 개발 기준

직전 버전은 `jikyoung/cops-and-robbers`의 `codex/core-fun-v1` 브랜치, 기준 커밋 `9600282`다. Core Fun 전용 앱은 `python3 tools/phase0.py build-core-fun`으로 빌드한다.

## 첫 빌라 A/B 플레이

두 앱에서 같은 길을 달린다. A는 [물탱크 맵 기준판](Builds/Mac/CoreFunRooftops.app), B는 [첫 빌라 개선판](Builds/Mac/CoreFunVilla.app)이다. 놀이터에서 왼쪽 붉은 빌라 현관으로 달려간다. 개선판에서는 푸른 주소판이 보인다. 상자에서 차양으로 점프해 보고, 다음에는 현관문 바로 앞에서 앞으로 뛰어 양손으로 높은 턱을 짚는다. 옥상에서는 노란 선에서 뛰어 건너편에 착지한다. V로 1인칭과 3인칭을 번갈아 본다.

경찰 없는 같은 조건으로 비교하려면 이 작업 트리에서 아래 명령을 차례로 실행한다. 다음 앱을 열기 전에 실행 중인 게임을 ⌘Q로 닫는다.

```sh
open -n Builds/Mac/CoreFunRooftops.app --args -core-practice
open -n Builds/Mac/CoreFunVilla.app --args -core-practice
```

## Core Fun v1 Mac 플레이

[CoreFunAlley.app](Builds/Mac/CoreFunAlley.app)을 열면 로컬 호스트가 시작된다. Enter로 20초 준비와 120초 수색 라운드를 시작한다. 경찰 없이 먼저 연습하려면 열린 게임 창을 ⌘Q로 닫은 뒤, 이 작업 트리에서 다음 명령을 실행한다.

```sh
python3 tools/phase0.py local-host --core-fun practice
```

[물탱크 옥상 경로 안내](docs/media/core-fun-v1/water-tower-route.png) · [제비 공장 골목 화면](docs/media/core-fun-v1/swallow-alley.png)

| 해 볼 동작 | 조작과 관찰할 점 |
| --- | --- |
| 물탱크 옥상까지 | 놀이터 쪽 상자와 차양을 밟아 낮은 붉은 빌라 지붕에 오른다. 같은 지붕 위에서 물탱크 쪽으로 돌아 노란 끝선에서 달려 뛰고, 건너편 세 단의 노란 모서리를 차례로 오른다. 서쪽 공장은 큰 제비 벽화로 구별할 수 있다. |
| 같은 벽에서 두 가지로 이탈 | 출발지에서 왼쪽의 붉은 빌라로 간다. 벽을 옆에 두고 Shift+W로 달리며 Space를 누른 채 점프한다. 한 번은 벽을 따라 보며 Space를 놓고, 다음에는 맞은편 청록색 지붕을 올려다보며 이동 방향을 틀고 놓는다. 공중에서 Space를 다시 누른 채 다음 벽에 닿는다. |
| 착지와 경로 선택 | 놀이터에서 붉은 빌라 동쪽 현관으로 가서 나무 상자와 청록색 차양을 밟고 옥상까지 오른다. 높은 턱을 향해 앞으로 점프한다. 질주하다 땅에 닿기 직전이나 직후에 C를 누르면 슬라이드로 이어진다. V 또는 F2로 시점을 바꾼다. |
| 경찰과 한 라운드 | 연습 창을 ⌘Q로 닫고 아래 명령으로 라운드를 연다. 경찰을 시야에 두고 지붕 가장자리에서 기다렸다가 올라올 때 뛰어내린다. 다음 추격은 빌라 모퉁이에서 시야를 끊고 발소리와 수색 방향을 확인한다. |

```sh
python3 tools/phase0.py local-host --core-fun round
```

두 Mac 프로세스로 확인할 때는 두 번째 터미널에서 `python3 tools/phase0.py local-client --core-fun round`를 실행한다. 기본 포트는 7777이다. 빌드를 다시 만들 때는 `python3 tools/phase0.py build-core-fun`을 사용한다. 직전 버전은 [기존 Core Fun 앱](Builds/Mac/CoreFunV1.app), Foundation은 옆 작업 트리의 [Foundation 앱](../movement-world-foundation-v1/Builds/Mac/MovementWorldFoundationV1.app)이다.

연습과 추격을 각각 한 번 해 본 뒤 **경찰 없이도 한 번 더 달리고 싶은가**, **경찰이 보이거나 들릴 때 다음 행동이 급해지는가**, **벽 점프로 가까스로 피한 순간이 재미있는가**를 각각 1~5점으로 기록한다. 가장 좋거나 답답했던 장소 하나와 그때 누른 키를 함께 적으면 다음 수정 조건을 특정할 수 있다.

[Mac 플레이 영상](docs/media/core-fun-v1/parkour-pursuit-mac.mp4)에는 1인칭 벽 점프와 같은 구간을 옆에서 본 장면, 경찰이 두 단을 올라와 검거하는 장면이 들어 있다. 영상은 자동 입력으로 녹화했고 소리는 포함하지 않았다. 순찰 발소리, 의심 신호와 검거 예고음은 게임에서 들을 수 있다. [같은 조건의 Foundation 비교 및 원본 로그 위치](Evidence/CORE_FUN_V1_RESULT.json).

자동 경로를 재현하려면 이 작업 트리에서 아래 명령을 쓴다. 화면을 켠 채 별도 포트에서 실행되고 검사 후 창이 닫힌다. 첫 명령의 `transfer`를 `villa`, `alternate`, `landing`으로 바꾸면 빌라 옥상, 반복 벽 접촉, 착지 슬라이드를 각각 시험한다. 두 번째 명령의 `roof`를 `drop`, `gap`, `loop`, `cover`로 바꾸면 하강, 지붕 사이 점프, 같은 건물 반복, 엄폐 후 수색을 시험한다.

```sh
app="Builds/Mac/CoreFunAlley.app/Contents/MacOS/U6-Multiplayer"
"$app" -phase0-role host -phase0-port 8299 -screen-fullscreen 0 -screen-width 960 -screen-height 540 -playground-test -foundation-trial transfer -core-practice -round-preparation 90 -logFile -
"$app" -phase0-role host -phase0-port 8299 -screen-fullscreen 0 -screen-width 960 -screen-height 540 -playground-test -foundation-trial roof -round-preparation 3 -round-hunt 120 -logFile -
```

## Mac 실행

Unity **6000.3.5f2 ARM64**, Mac Build Support/Mono를 사용한다. 이 폴더를 Hub의 기존 프로젝트로 연다. 기본 패키지는 manifest/lock으로 고정하며 Windows 모듈이나 별도 서버는 현재 필요 없다.

프로젝트 루트에서:

```sh
python3 tools/phase0.py check
python3 tools/phase0.py local-host
```

이미 생성된 `Builds/Mac/Phase0.app`을 사용한다. 빌드가 없으면 Editor를 닫고 다음을 실행한다.

```sh
python3 tools/phase0.py build-mac
```

WASD 이동, 마우스 시점, Shift 달리기, Space 점프, E 집기/던지기, 우클릭 물건 회전. 원본의 내려놓기와 던지기는 아직 분리하지 않았다. 로컬 시험은 Cloud 없이 시작하며 PauseUI가 꺼져 있으므로 Cmd+Tab으로 창 전환하고 창 닫기로 종료한다.

## Movement & World Foundation v1 Mac 실행

```bash
python3 tools/phase0.py build-foundation
python3 tools/phase0.py local-host --foundation round --port 8110
```

Enter로 라운드를 시작한다. V 또는 F2로 시점을 바꾼다. 낮은 턱과 외부 계단은 WASD 이동으로 오른다. 높은 턱은 이전처럼 Space로 뛰어 잡는다. 벽을 따라 Shift로 달리고 Space를 유지하면 벽을 짧게 탄다. 벽에 붙었을 때 Space를 놓아서 밀어낸다. 질주 중 C로 슬라이드한다. `round`를 `practice`로 바꾸면 경찰 없이 시작한다. 로컬 참가자는 같은 포트에서 `local-client --foundation round`로 접속한다.

자동 비교는 `python3 tools/phase0.py experiment-core --foundation-check ground --experiment-id MW01 --trials 2 --headless`로 실행한다. 다른 검사는 `walls`, `police-collision`, `coverage`, `performance`다. `coverage`의 각 시도는 49초 이상 걸리므로 `--trial-timeout 105`를 쓴다. 성능과 동일 카메라 이미지 비교는 `--headless` 없이 실행한다. 기준 프로필은 Foundation 추가 지오메트리, 경찰 에이전트 설정과 이동 변경을 끈다. 원래 Neighborhood 앱과 씬은 원본 작업 트리에 보존한다.

비교 화면과 측정값은 [현재 상태](PROJECT_STATE.md#movement--world-foundation-v1-놀이터-골목)에서 확인한다.

## Neighborhood Experience v1 Mac 실행

```bash
python3 tools/phase0.py build-neighborhood-experience
python3 tools/phase0.py local-host --neighborhood-experience round --port 8090
```

Enter로 시작한다. 기본 3인칭에서 V 또는 F2로 시점을 바꾼다. 키에 밝기 기능이 설정된 Mac에서는 fn과 함께 F2를 누르거나 V를 쓴다. WASD 이동, Shift 질주, Space 점프와 턱 잡기, 질주 중 C 슬라이드다. 벽을 따라 달리다 뛰고 벽 옆에서 Space를 다시 누르면 한 번 벽을 찬다. 감옥 옆에서 E를 눌러 동료를 구출한다.

경찰 없는 비교는 `round`를 `practice`로 바꾼다. `--neighborhood-e02`는 같은 동네에서 E02 이동 수치와 연속 벽 타기를 사용한다. 그대로 보존된 원래 E02 맵과 앱은 E02 작업 트리에서 실행한다. 호스트 명령에 `--neighborhood-inertia 50`, `--neighborhood-cap 24` 또는 `--neighborhood-short-warning`을 붙여 각각 관성, 특수 이동 상한, 0.30초 검거 예고를 비교한다. 관성은 145, 90, 50 중 하나이며, 상한은 24, 26, 34 중 하나다. 로컬 참가자는 같은 포트에서 `local-client --neighborhood-experience round`로 연결한다.

기존 실험 기록 도구로 `experiment-core --experiment-id N01 --neighborhood-check inertia --trials 2 --headless`를 실행한다. 나머지 시험은 `slide`, `parkour`, `pursuit`, `repeat`, `performance`다. 시점과 화면을 검증하는 `parkour` 및 성능 비교는 `--headless`를 빼고 실행하며, 성능 측정 중 게임 창에 포커스를 유지한다.

직접 비교할 때는 빌라 뒤에 숨기, 놀이터를 가로질러 추격을 끊기, 계단과 낮은 담을 써서 지름길 선택하기를 한 판씩 시도한다. 두 프로필에서 조작감, 경찰 행동 이해도, 은신의 긴장감, 회피 쾌감, 맵 탐색 의향, 재플레이 의향을 각각 5점 만점으로 기록한다.

[자동 검증 결과](Evidence/NEIGHBORHOOD_EXPERIENCE_V1_RESULT.json) · [동네 전경](docs/media/neighborhood-experience-v1/overview.png) · [빌라 골목](docs/media/neighborhood-experience-v1/villa-alley.png).

## Core Experience v2 Mac 실행

[CoreExperienceV2.app](Builds/Mac/CoreExperienceV2.app)을 열고 호스트 창에서 Enter를 누르면 10초 준비 후 75초 수색이 진행된다. WASD로 움직이고, Shift로 질주한다. 청록 벽 옆에서 질주하며 Space로 벽을 타고, Space를 다시 눌러 맞은편으로 밀어낼 수 있다. 경사면이나 낮은 보 앞에서 질주 중 C를 누르면 슬라이드한다. F2로 1인칭과 3인칭을 바꾼다.

시작 근처 통은 E로 집고 다시 E로 던진다. 지형에 부딪힌 소리를 경찰이 듣고 이동한다. 여러 명이 플레이할 때는 감옥 발판에서 E를 1.2초 유지해 팀원을 구출할 수 있다. 결과 화면에서 호스트가 Enter를 누르면 다음 판을 시작한다.

이 작업 트리에서 아래 명령으로 모드를 바꾼다. 같은 포트를 사용 중인 본인 창이 있다면 먼저 그 창을 닫는다.

```bash
cd "/Users/nam-youngjik/Documents/ChatGPT/project/.worktrees/core-experience-v2"
python3 tools/phase0.py local-host --core-experience practice
python3 tools/phase0.py local-host --core-experience straight
python3 tools/phase0.py local-host --core-experience loop
python3 tools/phase0.py local-host --core-experience round
```

| 모드 | 비교할 조건 |
| --- | --- |
| `practice` | 경찰 없이 8자 동선, 벽 연결, 상층 착지와 슬라이드 연습 |
| `straight` | 서쪽 직선에서 질주만 했을 때 경찰의 접근과 검거 예고 |
| `loop` | 중앙 골목에서 벽을 연결한 뒤 테라스의 경사로로 빠지는 추격 |
| `round` | 은신, 팀원 구출, 통 던지기를 포함한 시장 골목 한 판 |

`--old-police`를 붙이면 같은 맵과 이동 설정에서 이전 경찰로 비교한다. `--first-person`은 시작 시점만 바꾼다. 같은 Mac에서 두 창으로 비교할 때는 호스트와 참가자를 같은 모드와 포트로 실행한다. 기본 포트는 UDP 7777이다. 다른 창에서 7777을 쓰고 있으면 두 명령에 같은 `--port 8050`을 붙인다.

```bash
python3 tools/phase0.py local-client --core-experience round
```

Mac의 자동 입력으로 모드를 재현하려면 호스트 명령에 `--core-test`를 붙인다. 로그와 캡처는 `Evidence/Raw/`에 저장된다.

Unity에서 [CoreExperienceV2.unity](Assets/Scenes/CoreExperienceV2.unity)의 `Box arena` 속 Core Experience Course에서 경찰 속도와 청각 범위를 조정할 수 있다. 도둑의 이동 수치는 `Market lane movement loop`의 Movement Playground에 있다. 앱만 빌드하려면 `python3 tools/phase0.py build-core-experience`를 실행한다. 맵 생성 코드도 변경한 경우 `--regenerate-core-scene`을 붙인다.

## Core Experience v2 E02 벽 이동과 추격

`codex/core-parkour-e02` 체크아웃 루트에서 실행한다. 새 체크아웃에서는 먼저 Unity 6000.3.5f2를 설치하고 `python3 tools/phase0.py build-core-experience`로 Mac 앱을 빌드한다.

```bash
python3 tools/phase0.py local-host --core-experience round --port 8083
```

Enter로 라운드를 시작한다. 처음엔 `round`를 `practice`로 바꿔 경찰 없이 연습할 수 있다. 벽 옆에서 W와 Shift로 달리며 Space로 뛰면 벽을 탄다. 벽에서 Space를 다시 누르는 타이밍이 빠르거나 늦으면 밀어내는 힘이 달라진다. `SPACE NOW` 표시 근처에서 눌러 첫 벽과 다음 벽을 연결할 수 있다. W와 함께 A 또는 D로 벽에서 떨어질 방향을 조향하고, 시선을 위로 올려 상승량을 조절한다. F2로 기존 1인칭과 3인칭을 전환한다.

같은 씬과 카메라에서 E01 동작을 비교할 때는 위 호스트 명령에 `--e01-depth`를 붙인다. 동일 포트를 쓸 때는 먼저 이번 비교에 사용한 창을 ⌘Q로 닫는다. 개발 Mac에는 원래 E01 앱 `Builds/Mac/E01Baseline.app`도 보존한다. 경찰 평지 추격은 두 프로필 모두 29유닛/초, 도둑 질주는 22유닛/초다.

자동 실험 도구는 앱 빌드 기록의 기준 SHA를 검사한다. 저장된 앱의 빌드 시점 이후 Git HEAD가 바뀌었으면 먼저 `build-core-experience`를 실행한다.

```bash
python3 tools/phase0.py experiment-core --experiment-id E02-pursuit --depth-check pursuit --trials 3 --headless --port 8074
python3 tools/phase0.py experiment-core --experiment-id E02-timing --depth-check timing --trials 3 --headless --port 8074
python3 tools/phase0.py experiment-core --experiment-id E02-routes --route-check --trials 3 --headless --port 8074
python3 tools/phase0.py experiment-core --experiment-id E02-repeat --depth-check repeat --trials 2 --headless --port 8074
```

E02도 E01의 `result.json`과 원본 로그 형식을 사용한다. `E02_TRANSFER`는 입력 순간의 벽 체류 시간과 속도, `E02_POLICE`는 보이는 상태에서 선택한 우회와 다시 발견한 위치를 로그에 남긴다. 경찰의 예상 착지 지점은 기존 옥상과 경사로, 순찰 경유점을 이용한다.

[같은 벽 경로 3인칭 비교 영상](docs/media/core-parkour-e02/mac-wall-comparison.mp4)과 [E02 결과 요약과 원본 로그 경로](Evidence/CORE_PARKOUR_E02_RESULT.json)를 확인할 수 있다. 영상은 자동 입력으로 진행한 실제 Mac 게임 화면이다. 직접 비교할 때는 청록색 벽 경로를 따라 같은 방향으로 두 번 이동하고, 테라스 위에서 멈췄을 때와 북쪽 출구로 바로 내려갔을 때를 각각 시도한다.

## Core Experience v2 E01 경찰 속도 비교

E01 작업 트리에서 같은 앱, 맵과 기본 3인칭으로 경찰 평지 추격 속도만 바꾼다. A는 29유닛/초, B는 26유닛/초다. 도둑 질주 22유닛/초, 경찰 가속 92유닛/초², 예고 0.30초와 예고 중 전진 상한 29유닛/초는 두 실행에 공통이다.

```bash
cd "/Users/nam-youngjik/Documents/ChatGPT/project/.worktrees/core-balance-e01"
# A
python3 tools/phase0.py local-host --core-experience round --police-speed 29 --port 8062
# B
python3 tools/phase0.py local-host --core-experience round --police-speed 26 --port 8062
```

두 창을 순서대로 열어 Enter로 시작한다. 두 번째 실행 전에는 이번 비교에 사용한 창을 ⌘Q로 닫는다. 동일한 카메라로 비교하려면 양쪽에서 같은 시점을 유지한다. 시작 전에 `--first-person`을 양쪽에 붙이거나, 플레이 중 F2로 바꿀 수 있다. 옵션을 생략한 기본 경찰은 29유닛/초이며 [기존 Core 앱](../core-experience-v2/Builds/Mac/CoreExperienceV2.app)은 원래 작업 트리에 있다.

```bash
python3 tools/phase0.py build-core-experience
python3 tools/phase0.py experiment-core --experiment-id E01 --trials 5 --headless --port 8062
python3 tools/phase0.py experiment-core --experiment-id E01-routes --route-check --trials 3 --headless --port 8062
```

실험은 Unity 프로세스를 한 번에 하나씩 실행한다. 직선과 벽 경로에서 A·B 실행 순서를 교대하며, 지상 우회와 벽 타기 이동 시간은 경찰 없는 같은 출발점과 테라스 도착 구역을 사용한다. 각 실행에 생성되는 `Evidence/Raw/<실험 폴더>/result.json`에는 빌드와 실행 당시 설정, 적용값, 로그, 결과와 거리 표본이 연결된다. `scenario_timeout`은 게임에서 관측 제한 시간에 도달한 결과이고, `timed_out`은 Unity 프로세스가 제한 시간에 종료되지 않은 실행 실패다. `not_captured`는 직선 끝까지 검거되지 않았다는 뜻이며 `escaped`는 발견 이후 경찰이 수색을 종료하고 추적을 해제한 경우에 기록한다.

## Movement Playground v2 Mac 비교

동일한 104×102유닛 시장 골목에서 세 프로필을 실행한다. Finder에서 [MovementPlaygroundV2Motion.app](Builds/Mac/MovementPlaygroundV2Motion.app)을 열면 B의 경찰 없는 연습이 시작된다. 아래 명령은 C의 연습 창을 연다. A 또는 B를 실행하려면 마지막 인자를 각각 `a`, `b`로 바꾼다. 같은 포트로 프로필을 바꿀 때는 먼저 기존 게임 창을 ⌘Q로 닫는다. 앱이 없다면 Unity Editor에서 이 프로젝트를 닫고 작업 트리 루트에서 `python3 tools/phase0.py build-movement-playground`를 실행한다.

```sh
cd "/Users/nam-youngjik/Documents/ChatGPT/project/.worktrees/movement-playground"
python3 tools/phase0.py local-host --playground c
```

| 선택 | 이동 | 카메라 |
| --- | --- | --- |
| A | Player Experience v1 | 1인칭 |
| B | Movement Playground v2 | 1인칭 |
| C | Movement Playground v2 | 3인칭 |

- **B·C 벽 연결.** 청록색 골목 왼쪽 벽에 나란히 붙어 W+Shift로 달린 뒤 Space로 뛰어오른다. HUD에 WALL RUN이 뜬 뒤 왼쪽 벽의 굵은 금색 띠에서 Space를 다시 눌러 반대 벽으로 이동한다. 오른쪽 벽의 금색 띠에서 다시 Space를 눌러 시장 테라스에 올라간다. 지상 우회로의 금색 점선은 NPC도 이용하는 옆 경사로로 이어진다.
- **B·C 점프와 슬라이드.** 왼쪽 길의 낮은 울타리·화단은 달리면서 조금 앞에서 Space로 점프해 넘는다. 시작점 오른쪽의 JUMP TO GRAB 담장은 앞으로 가면서 가까이서 Space로 뛰면 손이 윗면에 닿을 때 잡고 넘어간다. Shift는 지상에서 질주하고, 점프 중에는 이미 가진 수평 속도로 이동한다. 평지나 주황색 내리막에서 W+Shift로 달리다 C를 누르면 속도가 짧게 붙고, 키를 놓아도 관성으로 앞으로 미끄러진다. 머리 위에 여유가 있을 때 Space로 점프로 전환할 수 있다.
- **추격.** 같은 프로필 명령에 `--playground-npc`를 붙이고 게임 창에서 Enter를 누른다. 기본 준비 60초, 수색 300초다. 짧은 비교는 각 프로필에 같은 `--prep-seconds 20`을 추가한다. UDP 7777이 사용 중이면 비어 있는 포트를 지정한다. 예를 들어 `--port 7998`을 추가한다.
- **체감 확인.** 시작점에서 A와 B의 방향 전환, 연속 벽·파쿠르·내리막을 비교한 뒤 B와 C에서 같은 경로를 다시 돈다. C는 카메라가 벽에 가까울 때 몸에 붙었다가 공간을 확보하면 다시 어깨 시점으로 돌아온다.

| 이동 설정 | v1 | v2 |
| --- | ---: | ---: |
| 걷기 / 평지 질주 (유닛/초) | 10 / 20 | 11 / 22 |
| 지상 가속 / 입력 해제 감속 (유닛/초²) | 108 / 150 | 145 / 185 |
| 일반 공중 조향 / 벽 점프 후 조향 (유닛/초²) | 38 | 18 / 58 |
| 수평 속도 상한 (유닛/초) | 20 | 34 |
| 슬라이드 시간 / 재사용 대기 (초) | 0.52 / 0.70 | 0.80 / 0.55 |
| 슬라이드 진입 보상 (유닛/초) | 0 | 최대 +4.5 |
| 슬라이드 마찰 / 경사 영향 (유닛/초²) | 23 / 0 | 3.84→12 / 57 × 진행 방향 경사 성분 |
| 질주 접근 시 파쿠르 시간 배율 설정 | 0.81 | 0.63 |

B·C에서 담장을 잡고 넘기는 0.80초, 손으로 턱을 잡고 올라서기는 0.66초를 최소 시간으로 둔다.

Unity Editor에서 `Assets/Scenes/MovementPlaygroundV2.unity`를 열면 맵을 편집할 수 있다. 계층의 `Market lane movement loop`에서 이동 수치와 주행 가능 벽을 수정한다. 기존 B-01과 PvP는 각자의 씬과 빌드를 사용한다.

## Player Experience v1 Mac 비교

`codex/player-experience-v1` 작업 트리에서 실행한다. 앱은 `Builds/Mac/PlayerExperienceV1.app`이며 새로 만들 때는 Unity Editor에서 프로젝트를 닫은 뒤 `python3 tools/phase0.py build-player-experience`를 실행한다. 기준과 개선판은 같은 앱과 B-01 공간을 사용한다.

```sh
# 경찰 없이 자유 이동
python3 tools/phase0.py local-host --b01 --experience baseline --free-move --port 7990
python3 tools/phase0.py local-host --b01 --experience v1 --free-move --port 7991
```

같은 조건을 비교하려면 한 창씩 실행하고 조작한다. 북쪽 산책로에서 더 북쪽으로 난 낮은 주황색 보를 향해 달린다. 개선판에서는 **W + Shift**로 속도를 붙이고 보 앞에서 **C**를 누른다. 보 아래에서 슬라이드가 끝나면 낮은 자세로 이동하며, 천장을 벗어나면 일어서서 달릴 수 있다. 옆 벽에 닿으면 슬라이드 추진이 멈춘다.

연속 파쿠르는 놀이터의 암석 발판과 이어지는 높은 데크에서 시험한다. 발판을 향해 달리다 **Space**로 올라가고, 발판에 닿은 뒤 다음 벽을 향해 Space를 다시 누르거나 높은 턱에 점프한 상태에서 누르고 있는다. 착지 뒤 다음 이동과 시야 전환이 얼마나 자연스러운지 비교한다.

```sh
# 기존 NPC 경찰을 사용하는 같은 장소의 비교 라운드
python3 tools/phase0.py local-host --b01 --experience baseline --prep-seconds 20 --port 7990
python3 tools/phase0.py local-host --b01 --experience v1 --prep-seconds 20 --port 7991
```

NPC 라운드는 각각 호스트 **Enter**로 시작한다. 예시 명령의 준비 시간은 테스트용으로 20초이며 명령에서 해당 옵션을 빼면 기존 라운드의 60초를 사용한다. 슬라이드 자세에서도 NPC는 평소 검거 범위로 판정한다.

Mac 두 프로세스를 비교할 때는 자유 이동 옵션을 빼고, 호스트와 참가자 모두 같은 비교 앱과 포트를 사용한다. 예를 들어 위 v1 호스트에 `python3 tools/phase0.py local-client --b01 --experience v1 --port 7991`로 접속한다.

## PvP Prototype v0.1 실행

`codex/pvp-ai-player-p1` 작업 트리에서 아래 명령을 실행한다. Mac 앱은 `Builds/Mac/PvpPrototypeV01.app`이다. 새로 빌드하려면 Editor를 닫고 `python3 tools/phase0.py build-pvp`를 실행한다. Unity에서는 기존 `Assets/Scenes/PvpPrototypeV01.unity`를 연다.

```sh
python3 tools/phase0.py local-host --pvp --port 7980
python3 tools/phase0.py local-client --pvp --port 7980
```

같은 Mac에서는 명령을 다른 터미널에서 각각 실행한다. 모든 창에서 **1**로 경찰, **2**로 도둑을 고르고 **0**으로 선택을 비울 수 있다. 경찰 1명과 도둑 1~3명이 선택하면 **호스트가 Enter**로 시작한다. 준비 60초에는 경찰이 역에서 대기하고, 이후 수색 300초가 시작된다.

역할을 바꾸려면 결과 화면에서 두 사람이 **0**을 누른 뒤, 이전 경찰은 **2**, 이전 도둑은 **1**을 누른다. 호스트가 **Enter**를 누르면 경찰 시작 위치와 도둑 배치가 새 역할에 맞게 다시 적용된다.

- 공통 조작은 WASD 이동, 마우스 시점, Shift 질주, Space 점프·파쿠르다.
- 경찰은 가까운 도둑을 바라보고 F로 잡는다. 도둑은 E로 물건을 사용하며, 감옥 양쪽에서 E를 1.2초 유지해 동료를 구출한다.
- 놀이터에서 서쪽으로 가면 숲길, 동쪽으로 가면 골목과 양쪽 입구가 있는 건물, 골목을 따라 남쪽으로 가면 감옥이 있다. 놀이터 데크와 골목 건물 위는 파쿠르로 접근할 수 있다.

### 같은 LAN의 Mac에서 접속

호스트와 친구가 같은 네트워크에서 같은 빌드를 실행한다. 호스트는 Mac의 **시스템 설정 → Wi-Fi → 세부사항 → TCP/IP**에서 IPv4 주소를 확인한다. 아래 `192.168.1.20`을 그 주소로 바꾼다. 접속이 막히면 같은 Wi-Fi 연결, 게스트망의 단말 간 접속 차단, 호스트의 UDP 포트와 macOS 방화벽에서 앱 수신 허용 여부를 확인한다.

```sh
# 호스트 Mac
python3 tools/phase0.py local-host --pvp --lan --port 7980

# 친구 Mac
python3 tools/phase0.py local-client --pvp --address 192.168.1.20 --port 7980
```

앱만 전달할 때는 이 작업의 로컬 배포본 `Builds/Mac/PvpPrototypeV01-LAN-Mac.zip`을 사용한다. 직접 다시 빌드한 앱은 Finder에서 `PvpPrototypeV01.app`을 압축할 수 있다. 양쪽 Mac에서 압축을 푼 뒤 앱이 있는 폴더를 터미널에서 열고 아래 명령을 실행한다. `192.168.1.20`에는 위에서 확인한 호스트 주소를 넣는다.

```sh
# 호스트 Mac
./PvpPrototypeV01.app/Contents/MacOS/U6-Multiplayer -phase0-role host -pvp-lan -phase0-port 7980

# 참가자 Mac
./PvpPrototypeV01.app/Contents/MacOS/U6-Multiplayer -phase0-role client -pvp-address 192.168.1.20 -phase0-port 7980
```

Windows 빌드가 준비되면 PowerShell에서 실행한다.

```powershell
.\PvpPrototypeV01.exe -phase0-role client -pvp-address 192.168.1.20 -phase0-port 7980
```

Windows 빌드에는 Unity 6000.3.5f2의 Windows Build Support가 필요하다. Unity Hub에서 같은 Editor 버전에 모듈을 추가한 뒤 Unity의 Build Profiles에서 Windows와 PvP 씬을 선택하거나 `python3 tools/phase0.py build-pvp-windows --editor <Unity 실행 파일>`을 실행한다. 결과 경로는 `Builds/Windows/PvpPrototypeV01.exe`이며 배포 시 같이 생성된 파일과 폴더를 함께 전달한다. [Unity Hub 모듈 추가](https://docs.unity.com/en-us/hub/add-modules)

Windows에서 호스트를 맡는 명령은 `.\PvpPrototypeV01.exe -phase0-role host -pvp-lan -phase0-port 7980`이다.

### 외부망 Relay 준비

Unity Cloud 프로젝트 연결과 서비스 사용 권한을 확인한 뒤 Multiplayer Services SDK, Authentication 및 Unity Transport로 Relay 연결을 구성할 수 있다. 호스트는 익명 인증 뒤 참가자 3명용 할당과 조인 코드를 만들고, 친구는 같은 프로젝트에서 인증해 코드로 들어온다. 기존 `RelayManager`가 인증과 할당의 참고 구현이고, 현재 PvP 앱의 연결 절차는 위 LAN 모드다. 서비스 연결과 외부망 검증은 승인 후 별도로 진행한다. [Unity Relay와 NGO 설정](https://docs.unity.com/en-us/mps-sdk/tutorials/relay-and-ngo)

2026년 12월 2일 확인한 Unity 공개 요금은 월평균 동시 접속 50까지 무료, 추가 평균 동시 접속당 USD 0.16이다. 대역폭 무료분은 월평균 동시 접속당 3GiB이며 월 상한은 150GiB다. 초과 전송은 미국·유럽 USD 0.09/GiB, 아시아·호주 USD 0.16/GiB다. 실제 비용은 조직의 월 합산 사용량으로 확인한다. [Unity Gaming Services 요금](https://unity.com/products/gaming-services/pricing)

### 플레이 기록 읽기

호스트 로그의 `PVP_EVENT` 뒤에 JSON 한 줄이 기록된다. `first_sight`와 `chase_start`/`chase_end`는 0.2초 간격 서버 시야 표본이며, 시야를 1.5초 잃으면 해당 추격을 종료한다. `capture`와 `rescue`는 확정된 서버 결과다. `parkour`는 착지 이벤트를 소유 클라이언트가 보고하고 서버가 참가 상태와 보고 간격을 확인한다. `zone_dwell`은 수색 중 구역 이동과 라운드 종료 시 기록한다. 창 실행 명령이 출력하는 호스트 로그 경로에서 `PVP_EVENT`를 검색한다.

### 다음 AI 플레이어에서 쓸 입력

[`ICharacterInputSource.ReadFrame()`](Assets/Scripts/CharacterInputFrame.cs)은 소유자의 한 프레임을 만든다. `Move`는 로컬 좌우·앞뒤, `LookDelta`는 플레이어 감도를 적용하기 전의 우회전·위보기 변화량이다. `held`는 달리기, 점프 유지와 E 구출처럼 누르고 있는 상태이고, `pressed`는 점프·집기·검거 같은 입력 시작을 해당 프레임에만 전달한다. `PlayerMovement.TrySetInputSource(source)`로 소유 캐릭터의 입력을 바꾸고 `null`로 사람 입력을 되돌린다.

이 인터페이스는 플레이 중인 캐릭터의 제어를 맡는다. 독립된 서버 소유 봇의 등록, 로스터와 역할 배정, 로컬 카메라 없이 시뮬레이션하는 수명 주기, 감지와 경로 결정은 다음 단계에서 다룬다. 현재 이동 동기화는 기존 소유자 권한을 사용하고 물건·검거·구출 시도는 기존 서버 검증을 거친다.

## 추격과 놀이터 개선 빌드 실행

`codex/chase-vertical-neighborhood` 작업 트리에서 실행한다. 기본 UDP 7777을 쓰는 기존 프로토타입 창이 있으면 먼저 닫는다. 기본 빌드는 `Builds/Mac/NeighborhoodChase.app`이다. 새로 빌드할 때는 Editor를 닫고 `python3 tools/phase0.py build-chase`를 실행한다.

```sh
python3 tools/phase0.py local-host --chase
```

두 창으로 할 때는 다른 터미널에서 `python3 tools/phase0.py local-client --chase`를 먼저 연결하고, 호스트에서 Enter로 시작한다. 혼자 할 때는 호스트만 실행한다. 준비 60초와 수색·추격 300초는 각각 조정할 수 있다. 아래 명령은 짧게 플레이할 때의 예다.

```sh
python3 tools/phase0.py local-host --chase --prep-seconds 10 --hunt-seconds 90
```

WASD와 Shift로 이동하고 Space로 점프하거나 파쿠르한다. 기존 E는 물건 집기와 던지기에 쓰인다. 감옥 양쪽의 색칠된 발판에서 E를 1.2초 유지하면 구금된 동료 한 명을 꺼낸다. 감옥 한쪽은 초록 울타리를 넘어 접근할 수 있다. 감옥에서는 동료 수를 보고 주위를 살필 수 있다. 시야를 끊으면 경찰이 마지막으로 본 장소를 확인하고 순찰로 돌아간다. 결과 화면에서 호스트 Enter로 바로 다음 준비 시간을 시작한다.

놀이터 옆 테라스 정면은 Space로 짧게 오르고 경찰은 옆 경사로로 따라온다. 같은 높이에 그대로 서 있거나 경사로 쪽으로 이동했을 때 경찰이 어떻게 따라오는지 비교할 수 있다. 흙빛 담장, 초록 대문과 화분이 있는 구역이 시각 개선 구간이다. 자동 추격과 화면 캡처는 아래처럼 실행한다.

```sh
python3 tools/phase0.py local-host --chase --pursuit-test --port 7892 --prep-seconds 2 --hunt-seconds 35
```

라운드 자동 검사는 같은 검증 포트에서 실행한다. 실제 경과 시간과 마감 시각의 동시 판정 시험을 함께 수행한다.

```sh
python3 tools/phase0.py local-host --chase --round-test --headless --port 7881 --prep-seconds 2 --hunt-seconds 35
python3 tools/phase0.py local-client --chase --round-test --headless --port 7881
```

기존 `--chase-test`와 `--stability`, `--movement-sample`은 각각 기존 추격·물건·이동 검사용 모드다.

## 메인 동네 맵 P1 실행

이 작업 트리에서 `python3 tools/phase0.py local-host --neighborhood`를 실행하고 호스트 창에서 Enter를 누른다. 경사로 수정 앱은 `Builds/Mac/MainNeighborhoodRamps.app`이다. 빌드가 필요하면 Unity Editor를 닫고 `python3 tools/phase0.py build-neighborhood`를 실행한다. 두 창으로 플레이할 때는 시작 전에 다른 터미널에서 `python3 tools/phase0.py local-client --neighborhood`를 실행한다.

준비 60초에 주택가를 동쪽으로 지나 `STREET`, `COVERED WALK`, `BACKYARD / SPACE` 갈림길을 찾아본다. 도로는 점프 없이 통과할 수 있고, 가운데 통로는 담장으로 경찰 시야를 끊는다. 뒷마당에서는 Space로 울타리를 넘고 파란 데크와 낮은 지붕을 연달아 오른 뒤 북쪽 경사로로 내려간다. 세 길 모두 북쪽 도로와 감옥으로 이어진다. 감옥 양쪽에서 E를 1.2초 유지해 동료를 구출한다. 감옥 동쪽은 기존 울타리를 넘어 접근할 수도 있다.

같은 갈림길에서 도로와 지붕을 각각 골라 보고, 지붕에 머물렀을 때 경찰이 따라오는지 확인한다. 실제 경로 선택과 추격의 긴장감은 플레이 결과로 남긴다.

```sh
python3 tools/phase0.py local-host --neighborhood --neighborhood-test --port 7896
python3 tools/phase0.py local-host --neighborhood --ramp-test --headless --port 7899
python3 tools/phase0.py local-host --neighborhood --round-test --headless --port 7897 --prep-seconds 2 --hunt-seconds 35
python3 tools/phase0.py local-client --neighborhood --round-test --headless --port 7897
```

## 도란마을 A-01 레벨 디자인 테스트

이 작업 트리에서 아래 명령을 실행하고 호스트 창에서 Enter를 누른다. 기본 포트 7777에 다른 게임 창이 열려 있으면 닫은 뒤 실행한다.

```sh
python3 tools/phase0.py local-host --doran --prep-seconds 20
```

남쪽 광장에서 앞쪽 공원, 왼쪽 적벽 골목, 오른쪽 옥상 길을 골라 북쪽 광장까지 이동한다. 옥상 길의 노란 낮은 턱은 Space로 일반 점프한다. 파란 담장 정면에서 Space를 눌러 올라서고, 바로 앞의 적벽을 향해 Space를 한 번 더 눌러 지붕에 오른다. 테라스 북쪽에는 계단이 있고, 동쪽 경사로도 걸어서 이용할 수 있다.

Unity에서 `Assets/Scenes/DoranVillageA01.unity`를 열면 구역별 블록아웃과 경로 표식을 편집할 수 있다. 처음 생성할 때는 `Chase Prototype > Create Doran Village A-01 test scene` 메뉴를 사용한다. 이 메뉴는 A-01 배치를 다시 생성하므로 기존 A-01 씬을 직접 편집한 경우에는 씬 파일을 먼저 보존한다. Mac 앱을 다시 빌드할 때는 파일을 저장하고 Unity Editor를 닫은 뒤 `python3 tools/phase0.py build-doran`을 실행한다.

```sh
python3 tools/phase0.py local-host --doran --doran-test --port 7903
```

## 보라매공원 B-01 풍경놀이터 실행

`codex/chase-vertical-neighborhood`의 작업 트리에서 실행한다. 기본 포트 7777에 다른 게임이 열려 있으면 그 창을 닫고 실행한다.

```sh
python3 tools/phase0.py local-host --b01 --prep-seconds 20
```

게임 창에서 Enter를 누른다. 서쪽 입구에서 앞으로 가면 밝은 공용 산책로, 오른쪽으로 돌면 주황 터널이 보인다. 터널을 나온 뒤 낮은 턱은 Space로 일반 점프한다. 높은 암석 앞에서 Space를 누르고, 착지한 자리에서 앞의 청록 데크를 향해 Space를 한 번 더 누른다. 지면에서 청록 데크 북쪽 벽을 바로 오를 때는 벽을 향해 W와 Space를 누른다. 데크 남쪽 계단과 동쪽 경사로는 걸어서 오르내릴 수 있다. 경찰은 경고음 초반에 도둑을 따라 방향을 바꾸고 이후 돌진 방향을 고정한다. 두 창으로 플레이할 때는 라운드를 시작하기 전에 다른 터미널에서 `python3 tools/phase0.py local-client --b01`을 실행한다.

현재 플레이테스트 앱은 `Builds/Mac/BoramaeParkB01QuickGrab.app`이다. 블록아웃 표시는 실행 명령에 `--b01-blockout`을 추가한다. Unity에서 `Assets/Scenes/BoramaeParkB01.unity`를 열면 충돌 지형과 아트 샘플을 편집할 수 있다. 새로 생성할 때는 `Chase Prototype > Create Boramae Park B-01` 메뉴를 사용한다. 이 메뉴는 현재 B-01 배치를 재생성하므로 씬에 직접 편집한 변경은 재생성 전에 보존한다. Mac 앱을 다시 빌드하려면 Unity Editor를 닫고 `python3 tools/phase0.py build-boramae`를 실행한다.

```sh
python3 tools/phase0.py local-host --b01 --b01-test --port 7920
python3 tools/phase0.py local-host --b01 --movement-sample --port 7922
python3 tools/phase0.py local-host --b01 --b01-tour --port 7923
```

캡처와 성능 검사는 한 창을 전경에 두고 실행한다. 첫 번째 명령은 블록아웃과 아트 이미지, 실제 1인칭 화면을 `Evidence/Raw/`에 남긴다. 두 번째 명령은 기존과 같은 45초 W/S 조건이고, 세 번째 명령은 B-01 공원 실경로를 따라가는 45초 표본이다. [Figma 배치](https://www.figma.com/design/Xd4FMBr652zCw4IsZ3OKUf?node-id=11-87)

## 필요한 검사만 실행

```sh
python3 tools/phase0.py compile
python3 tools/phase0.py navmesh
# 기존 시험 앱을 닫고 실행한다. 같은 역할을 중복 실행하지 않는다.
python3 tools/phase0.py local-host --headless
python3 tools/phase0.py local-client --headless --scenario
```

Mac 빌드는 실제 Physics 조준 회귀 검사 4개를 먼저 실행한다. headless 시나리오는 두 실제 프로세스의 NGO/물리 검증이며 수동 조작감이나 외부 Relay 검증은 아니다. 실행 PID와 로그 경로가 출력되며 원본 로그는 `Evidence/Raw/`, 짧은 기존 결과는 `Evidence/*.json`에 있다. Unity를 실행하지 않는 관리 문서 변경에 게임 빌드를 반복하지 않는다.

11/27 안정화 검사: 다른 검증 앱을 닫고 `local-host --headless --stability host`, 이어서 `local-client --headless --stability client`를 실행한다. 이후 같은 호스트에 `local-client --headless --stability reconnect`를 실행하면 슬롯 반환을 검사하고 클라이언트가 종료된다. `local-host --movement-sample`은 렌더링을 켜고 W/S를 20초 주입한다. 모두 `python3 tools/phase0.py` 뒤의 인자이며 수동 플레이 검증은 아니다.

수동 확인은 `local-host`만 실행한다. 게임 창에 포커스를 두고 중앙 +를 바닥 큐브에 맞춰 E 집기→E 던지기→다시 조준/E 재획득, 우클릭+마우스 회전, 벽에 접근해 자동 드롭 후 재획득을 확인한다. WASD/Shift/Space로 1분 이동하며 입력 지연과 끊김도 확인한다. 마친 앱은 창을 닫아 종료한다.

## 개발 시작과 종료

Codex에서 **“$game-daily Daily Start 실행”**, **“$game-daily Daily Close 실행”**으로 요청한다. 선택기에 보이지 않으면 `.agents/skills/game-daily/SKILL.md`를 지정한다. 자세한 절차는 이 Skill 한 곳에 둔다.

`python3 tools/dev_daily.py start`는 Git 사실을 읽기만 한다. Close는 Skill이 실제 근거를 검토한 뒤 날짜별 기록 `docs/daily/YYYY-MM-DD.md`와 상태 문서의 지정 블록만 갱신한다. 같은 내용의 재실행은 변경하지 않는다. 수동 기록은 블록 밖에 둔다. 현재 예약 자동화는 사용자 선택으로 보류했다.

## Git과 GitHub

- 추격과 놀이터 개선, 테라스 경사로 보정이 포함된 게임 소스는 `codex/chase-vertical-neighborhood`의 `1c81a45`다. 이전 v3 공유 커밋은 `7ccbff4`, v3 게임 소스는 `f1def6b`다.
- 사용자 승인으로 `main`을 최신 공유 스냅샷으로 fast-forward하고 main/개발 브랜치를 최초 push했다. 기본 브랜치는 main이다. 이후 main 반영도 기존 승인 규칙을 유지한다.
- 개인 `origin`: `https://github.com/jikyoung/cops-and-robbers.git`, 공개 범위 **비공개**. `upstream`은 Unity 공식 원격이며 push URL은 `DISABLED`다.
- 다음 게임 작업은 공유된 최신 main 또는 검증된 개발 기준점에서 `codex/<기능>` 브랜치를 만든다. 커밋은 `feat: 경찰 추격 기능 구현`처럼 Conventional Commits + 한글 설명을 사용한다. 기존 영어 커밋은 재작성하지 않는다.
- 이슈, PR, 리뷰, 개발 기록도 한글로 쓴다. 커밋, push, main 병합은 Daily 작업에 포함하지 않는다.

## ChatGPT에서 개발 상태 검토

창업 프로젝트에서 최신 소스와 개발 기록을 검토할 때 [추격과 놀이터 개선 브랜치](https://github.com/jikyoung/cops-and-robbers/tree/codex/chase-vertical-neighborhood)를 사용한다.

핵심 기능 완료/방향 변경 → PROJECT_STATE.md 갱신 → 기존 Daily Close로 `docs/daily/YYYY-MM-DD.md` 기록 → 별도 Git 작업에서 검토/커밋/허용된 push 순서로 유지한다. Daily 자체는 커밋/push하지 않으며 main 병합 등 승인 규칙도 유지한다. 원격에 올라간 내용만 ChatGPT가 읽을 수 있다.

ChatGPT의 GitHub 연결에서 저장소 `jikyoung/cops-and-robbers`와 브랜치 `codex/chase-vertical-neighborhood`를 지정한다. `PROJECT_STATE.md` 상단에 최신 구현 범위, 자동 검증 결과와 남은 사용자 검증이 있다. v3의 두 차례 밸런스 피드백과 당시 수치, 캐릭터 캡처는 `docs/chase-v3-playtest-review.md`를 참조한다.

## 출처와 라이선스

[Unity 공식 First Person Multiplayer 예제](https://github.com/Unity-Technologies/U6-First-Person-Multiplayer), 원본 `a69cb8d70da855fa8396f0d37068a8470430f640`에서 시작했다. 원본 README와 변경 전 파일은 Git 이력에서 확인할 수 있다. [LICENSE.md](LICENSE.md)의 Unity Companion License와 각 패키지 고지를 유지한다.

놀이터 미끄럼틀은 [Tiny Treats Fun Playground](https://tinytreats.itch.io/fun-playground), 주택은 [Kenney City Kit (Suburban)](https://kenney.nl/assets/city-kit-suburban), 경찰과 도둑의 기본 모델 및 이동 클립은 [Quaternius Ultimate Animated Character Pack](https://quaternius.com/packs/ultimatedanimatedcharacter)에서 가져왔다. 세 팩의 해당 무료 모델은 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)으로 배포된다. 게임에서 제복 색, 모자와 가방을 추가했다.
