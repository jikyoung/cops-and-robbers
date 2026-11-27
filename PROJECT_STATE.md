# 현재 개발 상태

갱신: 2026-11-27 KST, 개발 브랜치 `codex/chase-v2` (`main` 기준 `3c36ba2`에서 분기). 전문가 피드백을 반영해 전체 라운드보다 30~60초 추격, 회피, 낮은 장애물 점프와 키 높이 벽 오르기, 경찰 헛손질의 재미를 먼저 확인한다. 기존 조작은 앞선 빌드에서 사용자 확인을 받았다. v2는 자동 검증을 마쳤고, 사용자의 결정으로 남은 체감 튜닝은 후속으로 미뤘다.

## Chase Prototype v2 Feature Close

**프로토타입 구현·자동 검증 통과. 사용자 체감 튜닝은 후속으로 보류.** 게임 기준 `d3b3549`에서 Unity 컴파일, 추격·장애물 검사 10개, 물건 회귀 9개를 통과했다. 사용자는 앞서 주황 벽 오르기가 된다고 확인했고, 이번에는 어색한 부분을 나중에 다루기로 했다. 플레이용 호스트 로그에는 검거와 벽 오르기 착지가 남아 있다. 예고·회피 타이밍, 사운드 청감과 전체 조작감은 개별 수동 통과로 기록하지 않는다. 상세 결과는 `Evidence/CHASE_V2_RESULT.json`의 `feature_close`에 있다.

이 기능 마감 기록은 사용자가 최초 push를 승인한 [개발 브랜치](https://github.com/jikyoung/cops-and-robbers/tree/codex/chase-v2)의 공유 스냅샷이다. 게임 기준은 `d3b3549`, 기본 브랜치 `main`의 기준은 `3c36ba2`다.

1. 다음 기능 범위를 정할 때 이 검증된 빌드를 기준으로 사용한다.
2. 후속 튜닝 때 어색한 동작을 구체적으로 재현하고 해당 조작과 소리를 다시 확인한다.

## 구현과 검증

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

핵심 기능 완료/방향 변경 때 이 문서를 갱신하고 기존 Daily Close로 실제 구현/검사/미해결 문제/다음 작업을 기록한다. 커밋/push/main 반영은 승인 범위 내 별도 Git 작업이며 Daily가 자동 실행하지 않는다. ChatGPT 창업 프로젝트에서는 GitHub 저장소 접근 허용 후 현재 v2는 `codex/chase-v2` 브랜치의 이 문서와 관련 코드를 읽는다. 날짜별 기록은 docs/daily에 둔다. GitHub 원격 문서 확인은 완료했지만 ChatGPT 커넥터를 통한 읽기 성공은 아직 확인하지 못했다. 원본 로그/빌드는 로컬에만 있다.

아래 자동 블록은 v2 방향 변경 전의 일일 기록이다. 현재 우선순위는 v2 수동 테스트와 그 결과에 따른 튜닝이다. 로컬 경찰 조작 비교는 검토만 했으며 범위와 예비 비용은 MVP_SCOPE.md에 정리했다.

<!-- game-daily:begin -->
## 최근 개발 종료: 2026-11-27 (KST)
기록: [일일 개발 기록](docs/daily/2026-11-27.md). 기준 `a74f6f5`, 브랜치 `codex/police-chase`.

다음 우선 작업:
1. 경찰 추격 프로토타입 수동 피드백 확인 및 필요한 튜닝 — 완료: 발견/엄폐/추격/접촉 검거/드롭·회복을 직접 플레이하고 문제와 수정 결과를 자동 검증과 구분해 기록 / 선행: d8c37ba Mac ChasePrototype 빌드와 사용자 플레이 피드백
2. 60초 탐색부터 탈출 팀 승리까지 최소 라운드 연결 — 완료: 서버가 탐색→추격 전환, 후보 목표/출구, 소지자 탈출의 팀 승리를 한 번만 확정하고 두 프로세스에 표시 / 선행: 경찰 체감 확인과 GAME_DESIGN.md 확정 규칙. 감옥/구출/성장 등은 별도
3. 창업 프로젝트에서 GitHub 기반 개발 상태 조회 확인 — 완료: ChatGPT가 main의 PROJECT_STATE.md와 최신 일일 기록을 읽고 기준 커밋 및 미검증 사항을 제시 / 선행: ChatGPT GitHub 앱에서 jikyoung/cops-and-robbers 접근 허용. GitHub 원격 업로드/문서 일치는 확인 완료
<!-- game-daily:end -->
