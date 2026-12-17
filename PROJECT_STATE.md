# 현재 개발 상태

## 2026-12-18 KST 산마루 재봉골 3.4 뒤뜰 추격

[3.4 원본 백업](https://github.com/jikyoung/cops-and-robbers/commit/26b3d86230c1d0bbfb5791c3048fa3f7ed03eb12)은 비공개 `codex/sanmaru-chase-v3-4`의 `26b3d86`이다. 원격 SHA와 GitHub의 PROJECT_STATE.md, TagRound.cs를 대조했다. 뒤뜰 추격 실험은 `codex/sanmaru-yard-chase`에서만 진행했다. 원본 앱과 구별하려면 이 작업 폴더에서 실행한다.

```sh
open "디자인/산마루 재봉골/추격전 v3.4/SanmaruChaseV34.app"
```

**플레이 검증 대기.** 오른쪽 **뒤뜰 추격**을 누르면 까치와 호랑이 AI가 5.66m 간격으로 대기한다. 이동하면 60초 추격이 시작된다. 왼쪽에 실가게 입구를 처음 지날 때의 시간과 지난 기록 차이가 나온다. 이 기록은 승패에 영향을 주지 않는다. `R`은 같은 조건에서 재도전, `Tab`은 일반 실가게 추격에서 경찰로 교대, `7`과 `8`은 기존 추격이다. 맵, 캐릭터 성능, AI 경로와 판정은 유지했다.

1. `Shift + W`로 직진해 갈색 계단에서 왼쪽으로 올라가고 하역대를 가로질러 실가게로 꺾어 본다.
2. 첫 주황 선에서 `Space`를 유지하고 벽을 디딜 때 `A`를 더한다. 올라선 뒤에는 `Shift + W`만 유지하다 다음 주황 선에서 `A + Space`를 다시 눌러 대각선으로 건넌다. 셔터 앞에서 `F`로 슬라이딩한다.
3. 벽을 놓치면 오른쪽 벽을 따라 계단으로 복귀한다. 실패 직후 다시 시도하고 싶은지, 가장 답답한 순간이 어디인지 듣고 한 곳만 조정한다.

### 12월 18일 Mac 검증

- Mac 게임 창에 도구로 키를 입력해 계단으로 달렸다. 실가게 4.55초, 검거 4.8초, R 재도전 후 60초 대기와 4.55초 기록 유지를 화면으로 확인했다. 창 조작 도구는 W와 Space를 동시에 보내지 못해 맞은벽은 앱 내 자동 입력으로만 확인했다.
- 같은 출발점에서 실가게 시작선(z=1.32, 셔터 폭 안)을 처음 통과한 시간이다. 60Hz 모의 입력에서 계단은 4.55초, 맞은벽 후 대각선 점프는 4.03초, 벽을 놓친 뒤 계단 복귀는 4.62초였다. 30, 60, 120Hz에서 대각선은 모두 검거 전에 셔터를 통과했다. 계단과 복귀는 셔터 근처에서 잡혔다. 고정 입력으로 얻은 사례이며 사용자 성공률이나 60초 생존 결과는 아니다.
- [초기 비교](Evidence/Raw/sanmaru34-20261218/route1.log)의 실가게 앞 청록선(z=-1.05) 부근에서는 맞은벽 성공 후 직진이 계단보다 늦었다. [왼쪽 대각선 점프](Evidence/Raw/sanmaru34-20261218/route2.log)를 확인하고 두 번째 점프 안내를 바꿨다. 최종 합류 기록은 출발선이 같은 세 경로가 모두 실가게 진입 폭 안에 들어오는 지점에서 잰다.
- [로컬 빌드](Evidence/Raw/sanmaru34-20261218/trial-final-build.log) 오류 0개. [단일 앱 자동 검사](Evidence/Raw/sanmaru34-20261218/trial-final.log) 668건 통과. 같은 Mac의 [호스트](Evidence/Raw/sanmaru34-20261218/duel-host.log)와 [게스트](Evidence/Raw/sanmaru34-20261218/duel-guest.log)에서 기존 1대1 검거, 교대, 탈출과 특수 동작 전송을 자동 확인했다. 뒤뜰 추격은 혼자 하는 AI 연습이다. 두 기기 대전과 사용자의 조작감은 미검증이다.

---

## 2026-12-18 KST 산마루 재봉골 3.4

원본 백업 브랜치 `codex/sanmaru-chase-v3-4`의 개발 기준은 [산마루 재봉골 3.4의 UnitySan](디자인/산마루%20재봉골/추격전%20v3.4/UnitySan)이다. 저장소 최상위의 Unity 프로젝트와 아래 이전 기록은 `7ccbff4` 시점의 놀이터 골목이다. 상위 작업 폴더의 Chase v4 수정, 새벽시장, 도란동은 이번 백업 범위에서 제외했다.

### Mac에서 복원하고 실행하기

Unity 6000.3.5f2에서 아래 경로의 `UnitySan`을 열어 `Assets/Gym/Training.unity`를 실행한다. Mac 앱은 메뉴의 **Training > Build Mac app** 또는 저장소 루트에서 아래 명령으로 만든다. 같은 경로에 기존 앱이 있다면 새 checkout에서 빌드한다.

```sh
cd '디자인/산마루 재봉골/추격전 v3.4'
/Applications/Unity/Hub/Editor/6000.3.5f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -quit -projectPath "$PWD/UnitySan" -buildTarget StandaloneOSX \
  -executeMethod LabBuilder.Build -logFile "$PWD/build-mac.log" &&
open SanmaruChaseV34.app
```

- 소스 140개를 보존했다. UnitySan의 Assets와 .meta, Packages, ProjectSettings, Motion의 Extract.py와 MeshyActions.glb다. 게임 실행에 필요한 ChaseMotion.bytes도 포함한다. 까치 프리팹과 메시가 있으므로 별도 원본 없이 빌드할 수 있다. 프리팹을 삭제하고 최초 변환을 다시 하는 데 필요한 Source/Magpie.bin은 3.4 원본 폴더에도 없다.
- 12월 18일 Git에서 꺼낸 140개 파일이 원본과 바이트 단위로 일치했다. 임시 폴더에서 Python과 NumPy로 다시 만든 모션 데이터도 일치했다. Unity 캐시 없이 LabBuilder.Build로 Mac 앱을 빌드해 오류 0건과 서명 검사를 확인했다.
- 12월 18일 복원한 Mac 앱에서 `-checkTrack`으로 단일 프로세스 자동 검사 642건 통과, 실패 0건을 확인했다. 로컬 로그는 `Evidence/Raw/sanmaru34-20261218/restore-build.log`와 `run.log`다. 입력 주기 30, 60, 120Hz는 모의 입력 기준이다.
- 12월 17일 기존 기록에는 같은 Mac에서 두 앱으로 대전한 결과가 있다. 다른 기기에서의 대전과 사용자의 직접 조작감은 미검증이다. 앱, ZIP, 영상, 원본 로그와 Unity 캐시는 로컬에만 둔다.

### 다음 플레이

1. `,` 재단대와 `.` 맞은벽을 `Tab`으로 교대하며 연습한다. `Shift + W`로 달리고 재단대는 주황 선에서 `F`, 맞은벽은 주황 선에서 `Space`를 유지한 채 벽을 디딜 때 `A`를 더한다. 실패하면 계단으로 올라간다.
2. `7` 경찰과 `8` 도둑으로 AI를 상대한다. 같은 출발 위치에서 일반 길, 맞은벽 성공, 실패 후 복귀의 합류 시간과 추격 간격을 비교한다.
3. 다시 도전하고 싶은지 확인한 뒤 가장 답답했던 한 곳만 수정한다. 맵 크기와 기존 판정은 유지한다.

---

## 이전 기록

갱신: 2026-11-27 KST. v3 공유 브랜치는 `codex/chase-v3-art`, 게임 기준 커밋은 `f1def6b`다. 기존 v2 검토 기준은 `codex/chase-v2`의 `a6d2d00`이다.

## Chase Prototype v3 최소 아트

- 기존 놀이터 골목 씬에 Tiny Treats 미끄럼틀 1종, Kenney 주택 1종(2채), Quaternius 제복 경찰과 가방을 멘 도둑을 적용했다. 무료 CC0 원본과 출처는 [README](README.md#출처와-라이선스)에 정리했다. 북쪽 울타리는 배경을 보여 주고 주황 벽과 노란 턱은 기존 동선의 표식으로 남는다. v2와 비교해 씬 충돌체 9개, 플레이어 충돌 컴포넌트 2개, 경찰 NavMeshAgent 설정이 동일하다.
- FBX의 자동 Humanoid 매핑에서 발 뼈가 인식되지 않아 두 인물의 원본 Generic 골격과 각자의 대기·걷기·달리기 클립을 사용했다. 외형은 복제된 이동을 따르며 루트 모션은 꺼져 있다. 경찰 모자 띠·몸 기울기·팔 뻗기가 기존 서버 상태에 맞춰 보인다. 도둑의 전신과 팀 색 가방 패치는 상대 시점에 표시한다.
- 최종 Mac 빌드 오류 0개. 렌더링 호스트와 클라이언트에서 추격·장애물 10항목 및 아트 검사, 별도 두 프로세스에서 물건 회귀 9항목을 통과했다. 실제 장면과 1인칭 손 짚기를 캡처했다. 로컬 로그는 `Evidence/Raw/build-chase-20261127-184014.log`, `chase-v3-hands-7825-{host,client}.log`, `chase-v3-items-7826-{host,client}.log`다.
- 960×540 단일 창 45초 W/S 입력 표본 평균 59.7fps, p95 17.2ms, 전경 2688/2688프레임, 이동 411.0m (전체 표본이 전경). 원본은 `Evidence/Raw/chase-v3-render-7828-host.log`다.
- 사용자는 첫 v3 플레이에서 경찰을 피하기가 너무 쉽다고 느꼈고, 골목 구조물의 디테일을 더 원했다.
- 후속 플레이 빌드는 경찰 추격 속도를 12에서 19로 높였다. 도둑 달리기는 20, 잡기 예고는 0.55초다. 주황 벽 너머 왼쪽에 낮은 화단을 추가했다. 도둑은 일반 점프로 지름길을 타고 경찰은 NavMesh로 양옆을 돌아간다.
- 후속 Mac 빌드는 오류 0개로 생성했다. 추격·장애물 12항목과 아트 검사에서 직선 질주 중 경찰 속도 19와 근거리 유지, 화단 우회 경로와 도둑의 일반 점프 통과를 확인했다. 물건 회귀 9개도 통과했다. 원본 로그는 `Evidence/Raw/build-chase-planter.log`, `Evidence/Raw/chase-v3-hands-7830-{host,client}.log`, `Evidence/Raw/chase-v3-items-7831-{host,client}.log`다.
- 사용자 후속 플레이에서도 경찰을 피하기가 조금 쉬웠다. 현재 수치로 더 플레이하고 직선 추격, 예고 후 회피, 화단 지름길 중 어느 구간이 쉬운지 확인한다. 밸런스 기준과 캐릭터 정면·측면·후면은 [v3 플레이 리뷰](docs/chase-v3-playtest-review.md)에 정리했다.

## Chase Prototype v2 Feature Close

**프로토타입 구현·자동 검증 통과. 사용자 체감 튜닝은 후속으로 보류.** 게임 기준 `d3b3549`에서 Unity 컴파일, 추격·장애물 검사 10개, 물건 회귀 9개를 통과했다. 사용자는 앞서 주황 벽 오르기가 된다고 확인했고, 이번에는 어색한 부분을 나중에 다루기로 했다. 플레이용 호스트 로그에는 검거와 벽 오르기 착지가 남아 있다. 예고·회피 타이밍, 사운드 청감과 전체 조작감은 개별 수동 통과로 기록하지 않는다. 상세 결과는 `Evidence/CHASE_V2_RESULT.json`의 `feature_close`에 있다.

이 기능 마감 기록은 사용자가 최초 push를 승인한 [개발 브랜치](https://github.com/jikyoung/cops-and-robbers/tree/codex/chase-v2)의 공유 스냅샷이다. 게임 기준은 `d3b3549`, 기본 브랜치 `main`의 기준은 `3c36ba2`다.

후속 튜닝 때 사용자가 어색하게 느낀 동작을 재현하고 해당 조작과 소리를 다시 확인한다.

## v2 기준 구현과 검증

| 영역 | 구현 상태 | 확인된 실행 증거 / 남은 검증 |
|---|---|---|
| 이동/장애물 넘기 | 낮은 노란 장애물은 일반 점프. 키의 약 82~115% 높이인 지정 벽에 유효 경로가 있으면 손 짚고 오르기. 주황 벽은 6.5 유닛, 캐릭터 캡슐은 약 6.38 유닛 | 낮은 장애물 달리기 + 점프, 키 높이 벽에서 호스트·클라이언트 손 짚기/착지 복제, 파란 엄폐물 충돌을 자동 확인. 수동 체감은 확인 대기 |
| 물건 집기/회전/던지기/재획득 | 서버 승인 기반 보유, 요청자/거리/벽/단일 소지 검증. 클라이언트 물리는 kinematic | 기존 검사와 사용자 수동 E/회전/자동 드롭 후 재획득 통과. v2에서도 안정화 9항목 회귀 통과. 내려놓기 분리 없음 |
| 로컬 멀티플레이 | 승인 때 슬롯 예약, 퇴장 때 반환 | 11/27 동일 호스트에 실제 클라이언트 프로세스 6회 재접속, 모두 slot=1 재사용. 소지자 퇴장 시 드롭 확인. 실제 4인/외부 Relay/지연 환경 미검증 |
| 박스 맵/경찰/검거 | 호스트 NavMesh 순찰/발견/추격, 노란 예고 → 방향 고정 돌진 → 잡기 또는 헛손질/회복. 성공 시 기존 드롭과 2초 정지 | 두 프로세스에서 예고 복제, 실제 돌진, 옆 회피 시 물건 유지와 헛손질, 성공 시 드롭과 정지, 회복 확인. Police 프리팹에서 조정 |
| 최소 연출 | 파란 엄폐물·노란 낮은 장애물·키 높이 주황 벽, 잡기 방향 표시, 상태별 경찰 동작, 자체 합성 효과음과 순찰/추격 음악 | 외부 음원·에셋 추가 없음. 청감과 예고 가독성은 수동 확인 대기 |
| 게임 상태 | Lobby/Playing만 구현 | 60초 탐색, 무작위 목표/출구, 감옥/구출, 팀 승패, 분노/포인트/순위는 미구현 |
| Mac 빌드/성능 | ChasePrototypeV2Climb 앱, 오류 0 | 이전 v2에서 단일 960×540 전경 창 W/S 자동 입력 45초 평균 59.6fps, p95 17.4ms. 높이 구분 빌드는 렌더링 동작을 확인했고 동일 성능 표본은 재측정 전 |
| 별도 싱글/음성/Windows | 경로 일부 있음 또는 비활성 | 별도 Singleplayer 데모 씬은 미실행. 음성은 비활성, Windows와 외부 시험은 사용자 지시로 보류 |

높이 구분: 사용자 피드백을 반영해 낮은 장애물은 점프하고 키 높이 벽에서만 손을 짚도록 바꿨다. 이 빌드의 추격·높이별 조작 10항목과 물건 회귀 결과는 기존 결과 파일의 height_split에 기록한다.

이전 손 짚기 후속 작업: 사용자 지적대로 주황 벽 통과 여부만으로 일반 점프와 차이가 없었다. 준비 표시와 정지 상태 Space, 손을 얹고 밀어 넘는 1인칭 동작으로 보강했다. 기존 결과 파일의 parkour_followup에 추격·벽 넘기 9항목, 물건 9항목, 렌더링 캡처를 기록했다. 사용자가 직접 확인할 다음 항목은 손이 짚이는 타이밍과 카메라 움직임이다.

v2 증거: `Evidence/CHASE_V2_RESULT.json`. Mac 빌드 오류 0, 조준 회귀 4개, 두 프로세스 추격·벽 넘기 8개, 물건 회귀 9개 통과. 첫 45초 이동 표본은 포커스 전환으로 30fps 백그라운드 제한이 섞여 제외했고 재측정은 전 프레임이 포커스 상태였다. 이번 v2 결과는 자동 실행이다.

v1 증거: `Evidence/INTERACTION_STABILITY_RESULT.json`, `Evidence/MOVEMENT_PERFORMANCE_RESULT.json`. 원본은 `Evidence/Raw/`의 `build-mac-20261127-130449.log`, `local-*-20261127-130558.log` (안정화 9항목), `reconnect-20261127-{1..6}.log`, `local-*-20261127-130723.log` (기존 회귀, 이동6.03m), `local-host-20261127-130802.log` (이동 성능). 검증 앱은 전부 종료했다. 첫 안정화 시도는 테스트 바닥 착지 전 조준으로 경쟁 집기가 실패했으며, 착지 후 조준/가시 대상 선행 검사를 추가한 뒤 전체 통과했다. 자동 입력을 수동 플레이로 기록하지 않는다.

v1 경찰 증거: `Evidence/POLICE_PROTOTYPE_RESULT.json`; 원본 `build-chase-20261127-132717.log`, `local-*-20261127-132830.log` (경찰5항목), `local-*-20261127-132908.log` (물건 회귀9항목), `local-host-20261127-133001.log` (렌더링 이동). 순찰 준비 중 사전 발견과 발견 확인 전 조기 검거로 시험이 각각 실패했다. 초기 배치/워프 후 정지 검사를 보완하고 현재 캡슐 치수의 접촉 거리 계산 후 전체 통과했다. 실패 원본도 보존했다. 위 경찰 검사는 스크립트 기반이며 수동 플레이가 아니다.

이전 11/26 증거: `Evidence/NETWORK_RESULT.json`, `Evidence/PERFORMANCE_RESULT.json`; 원본은 Git 제외된 `Evidence/Raw/`의 `build-mac-20261126-173933.log`, `local-*-20261126-175302.log`, `navmesh-20261126-162759.log`. 독립 NavMesh는 오늘 재실행하지 않았다. 첫 NavMesh 실패는 캡슐 중심/바닥 높이를 함께 비교한 도착 판정 오류였으며 수평 거리+remainingDistance 수정 후 통과했다.

## 환경과 구조

- 경로: `/Users/nam-youngjik/Documents/ChatGPT/project`. M1 Air, RAM 16GB, macOS 26.6.2, Rosetta. 이번 감사에서 여유 공간 약 45GiB 확인.
- Unity 6000.3.5f2 ARM64 및 MacStandaloneSupport. C#/URP 17.3.0, NGO 2.12.0, Transport 2.6.0, Multiplayer Services 2.2.3, Input System 1.17.0, Cinemachine 3.1.3, AI Navigation 2.0.9, ProBuilder 6.0.9. Vivox 16.11.0은 기본 비활성화. 원본 issuer/appconfig 메타데이터가 남아 있지만 tokenKey는 빈 값이며, 추후 서비스 연결 시 본인 설정 확인이 필요하다.
- 플레이어와 CameraPoint 이동은 owner 권한, 물건/경찰 AI/검거/현재 게임 상태는 server 권한이다. 경찰 클라이언트는 NetworkTransform과 상태만 표시한다. 별도 Chase Player 프리팹이 기존 컨트롤러를 재사용하며 PlayerCaptureState.TryCapture가 잡기 성공의 확정 지점이다. 승패는 아직 없다.
- Mac Mono 빌드는 전체 Xcode나 별도 .NET SDK 추가 없이 성공했다. 실행 방법은 README.md, 규칙은 GAME_DESIGN.md, 범위는 MVP_SCOPE.md에 둔다.

## 미해결 문제와 병목

1. 기존 보유/요청자/거리 문제는 수정하고 수동 사용자 확인까지 받았다. v2 예고의 가독성, 회피 여유, 헛손질 동작과 키 높이 벽 오르기의 체감 및 지연 환경 결과는 남아 있다.
2. 슬롯 반환은 수정했고 같은 호스트에 6회 재접속을 통과했다. 실제 4인 동시 접속/입장 취소 등 전체 접속 안정성 검증은 남아 있다.
3. NetworkRigidbody를 추가하지 않고 클라이언트 Rigidbody를 kinematic으로 두어 이중 시뮬레이션을 막았다. 서버 NetworkTransform을 유지하며 지연/장시간의 물리 보정은 미검증이다.
4. 기존 E 실패/렉은 수정 후 사용자가 정상이라고 확인했다. 현재 Retina/SSAO/후처리 끔, 렌더 스케일0.75, 그림자20m, 전경60/배경30fps다. v2는 단일 렌더링 이동 수치를 확인했으며 수동 체감은 별도다.
5. CUA 게임 캡처가 로고에 머물렀고 마우스 조작 전달이 확인되지 않았다. 사용자는 실제 회색 맵을 확인했다. 자동 검사를 수동 검증으로 바꾸어 기록하지 않는다.
6. Terrain 빌드 비용을 피하기 위해 원본 씬은 유지하고 별도 작은 박스 맵을 만들었다. 경찰 튜닝은 이 맵에서 진행한다.
7. Domain_Reload_Analyzer 내부 경고, Cinemachine HDRP 참조 경고, batch SearchDatabase 인덱서 예외가 기존 로그에 있다. 빌드/자동 시나리오 통과와 구분하며 현시점 수정 대상으로 확대하지 않는다.

## P0 운영 환경과 Git

- 감사 시작 시 `codex/phase0`, `f0a1f07`, 작업 트리 깨끗함. 이전 로컬 커밋은 `5221fb6`, `f0a1f07`이며 영어 이력은 재작성하지 않았다.
- P0는 `codex/p0-ops`, 안정화는 `codex/interaction-stability`, v1은 `codex/police-chase`, v2 로컬 개발은 `codex/chase-v2`. 기존 브랜치를 보존했다. 사용자 승인 후 `main`을 원본 `a69cb8d`에서 공유 스냅샷으로 fast-forward했고 원격 기본 브랜치도 main이다. 향후 main 반영은 기존 승인 규칙을 유지한다.
- `origin`: `https://github.com/jikyoung/cops-and-robbers.git` (개인 비공개). Unity 공식 원격은 `upstream`이며 push URL은 계속 `DISABLED`다.
- 로컬 gh의 jikyoung 인증, 개인 저장소 읽기와 HTTPS Git 실제 쓰기를 확인했다. 원격 private=true/default_branch=main과 두 브랜치 조회가 성공했다. ChatGPT GitHub 연결 권한은 로컬 gh 인증과 별개다.
- 11/27 공식 upstream을 `fetch --unshallow --no-tags`로 읽어 전체 이력을 확보했다. shallow=false, 게임 HEAD d8c37ba까지14커밋이며 이후 운영/공유 문서 커밋이 이어진다. 이력 재작성/강제 push는 하지 않았다.
- 비공개 저장소: [jikyoung/cops-and-robbers](https://github.com/jikyoung/cops-and-robbers). 최초 공유 `a74f6f5`의 main/codex/police-chase 커밋과 PROJECT_STATE.md/11월27일 일일 기록을 GitHub API로 읽어 로컬과 내용 일치를 확인했다. 이 완료 기록도 같은 두 브랜치에 함께 반영하며 최신 문서 커밋은 원격 브랜치에서 확인한다. 사용자 Git 작성자 설정은 바꾸지 않고 Codex 로컬 작성자를 사용했다.
- 재생성 디렉터리/원본 로그/빌드는 Git 제외. 새 비밀 파일 무시 규칙 추가. 추적 파일 478개 검사에서 명백한 키 형식 발견 없음(완전한 보안 보장은 아님). Unity가 무시하는 숨김 `.sample.json`을 제외한 에셋의 .meta 존재 확인.
- 원본 소개용 `.github/media/multi.gif`가 약 62MiB로 가장 크다. 기존 파일/이력은 보존했고 LFS나 이력 재작성은 추가하지 않았다. 새 대용량 원본 영상은 커밋 전에 별도 검토한다.
- 일상 작업은 프로젝트 Skill `game-daily`와 `tools/dev_daily.py`를 사용한다. 예약은 사용자 선택으로 보류했으며 별도 서버/cron/CI를 만들지 않는다. 수동 검증 결과와 다음 작업은 아래 최신 기록 블록에서 연결한다.

핵심 기능 완료나 방향 변경 때 이 문서를 갱신하고 Daily Close로 일일 기록을 남긴다. ChatGPT 창업 프로젝트에서 v3를 검토할 때 `codex/chase-v3-art`의 이 문서와 [플레이 리뷰](docs/chase-v3-playtest-review.md)를 참조한다. 원본 로그와 빌드는 로컬에 보관한다.

아래 블록은 첫 v3 아트 빌드의 Daily Close 기록이다. 이후 화단 빌드 결과와 사용자 피드백은 문서 상단에 있다.

<!-- game-daily:begin -->
## 최근 개발 종료: 2026-11-27 (KST)
기록: [일일 개발 기록](docs/daily/2026-11-27.md). 기준 `a6d2d00`, 브랜치 `codex/chase-v3-art`.

다음 우선 작업:
1. v3 30~60초 사용자 추격 플레이 — 완료: 경찰 구분, 노란 예고와 옆 회피, 주황 벽 손 짚기에서 본 점을 기록한다. / 선행: 기본 포트의 v3 Mac 빌드
2. 피드백 반영 후 Feature Close 마감 — 완료: 재현된 문제에 필요한 수정을 검증하고 사용자 결과를 PROJECT_STATE에 반영한다. / 선행: 사용자 플레이 결과
3. 승인된 v3 변경 공유 — 완료: 승인 범위에서 커밋·최초 push 후 개발 브랜치의 문서와 SHA를 확인한다. / 선행: 기능 마감과 사용자 Git 승인
<!-- game-daily:end -->
