# Phase 0 상태

갱신: 2026-11-26 (Asia/Seoul). **진행 중. 아직 실행 검증 완료가 아니다.**

## 현재 환경과 원본

- MacBook Air M1 (CPU 8코어, GPU 7코어), RAM 16GB, macOS 26.6.2. 작업 시작 시 여유 공간 57GiB.
- Git 2.50.1, Python 3, Homebrew, VS Code, Apple Command Line Tools 확인. Xcode 전체 앱과 .NET SDK는 확인되지 않음. Unity의 자체 C# 컴파일러를 사용하므로 별도 .NET SDK부터 설치하지 않는다.
- 시작 시 Unity Hub/Editor 없음. 공식 Hub 4.0.2 ARM64를 `.phase0-tools/Unity Hub.app`에 준비하고 서명 및 macOS 공증 확인. 사용자가 약관 동의와 로그인 완료. CLI에서 Unity Personal 활성 확인.
- 목표 Editor: 예제와 같은 **6000.3.5f2 / 3fa8bc678cb0 / ARM64**. Mac Mono부터 시험하고 Windows Build Support (Mono)만 추가. Android, iOS, WebGL, 전용 서버, IL2CPP는 현재 불필요.
- Editor+Windows Mono 예상 다운로드: 5,455,575,803 bytes (공식 CLI dry-run). 설치 후 용량과 빌드 캐시는 별도 측정 필요.
- 원본: https://github.com/Unity-Technologies/U6-First-Person-Multiplayer
- 원본 커밋: `a69cb8d70da855fa8396f0d37068a8470430f640`, 작업 브랜치 `codex/phase0`. 로컬에서만 관리하며 원본 저장소로 push하지 않는다.

## 확인 결과

| 항목 | 현재 결과 | 근거 / 남은 확인 |
|---|---|---|
| 하드웨어, 공간, 도구 | 확인 | system_profiler, df, 실행 파일 및 앱 목록 |
| 예제 코드, 라이선스, 의존성 | 정적 분석 | LICENSE.md, manifest, lock, 씬과 prefab GUID |
| Unity import/컴파일 | 대기 | Editor 설치 필요 |
| 기본 이동/싱글 | 미실행 | Singleplayer와 Multiplayer 로컬 호스트를 각각 시험 |
| 물건 상호작용 | 미실행 | 집기/던지기/재획득 및 경쟁 집기 |
| 두 프로세스 이동/물건 동기화 | 미실행 | loopback 도구만 준비됨 |
| 외부 인터넷 친구 접속 | 미실행 | 사용자 Cloud 연결 및 실제 친구 환경 필요 |
| NavMesh 이동/추격 | 미실행 | 별도 실험 코드만 준비됨 |
| Mac 빌드/실행 | 미실행 | Mono 개발 빌드부터 |
| Windows 빌드/실행 | 미실행 | Mac에서 Mono 생성과 Windows 실제 실행은 별도 판정 |

## 정적 분석에서 찾은 주의점

- PlayerMovement + ScriptableObject 설정, PlayerNetworkBridge, PlayerInput, Cinemachine, prefab을 함께 사용한다. 스크립트만 복사해 바로 동작하는 구조가 아니다.
- 플레이어와 CameraPoint NetworkTransform은 `AuthorityMode: 1` (owner), 물건은 `AuthorityMode: 0` (server). README의 전체 서버 권한 설명과 달리 플레이어 이동은 소유자 권한이다.
- PlayerInteraction은 Multiplayer Controller에만 연결되어 있다. 별도 Singleplayer 씬은 이동 데모다. 물건까지 싱글로 시험하려면 Multiplayer 씬의 로컬 호스트 경로가 우선이다.
- PickupItem.HeldBy는 서버 쓰기 NetworkVariable. 보유 위치/회전을 서버에서 계산한다. 물건 prefab에는 Rigidbody+NetworkTransform이 있으나 NetworkRigidbody는 없다. 클라이언트에서 떨어진 물건 물리와 위치 보정이 충돌하는지 실행 관찰 필요.
- DropRpc는 `AddForce(..., Impulse)`를 포함한다. 원본은 내려놓기/던지기가 분리되지 않았다.
- 요청자의 서버 거리/소지 검증이 없고 clientId를 RPC 인자로 받는다. 경쟁 집기 시 로컬 `_heldItem`을 서버 승인 전에 설정한다. 거리, 경쟁 집기, 자동 드롭 후 재획득 시험 필요.
- PlayerSpawnManager의 `_nextSpawnIndex`는 접속마다 증가하고 퇴장 시 복구되지 않는다. 같은 세션에서 반복 입퇴장 후 슬롯 소진 가능.
- LobbyController는 로컬 호스트(127.0.0.1, 임의 포트)를 먼저 시작하고 UGS+Vivox를 초기화한다. Cloud 미연결 시 비동기 예외, Host 버튼 초기화 경쟁 가능. 별도 loopback 실험은 이 컨트롤러와 Vivox PauseUI를 끈다.
- 유지보수자가 이슈/PR을 받지 않는 참조 예제다. 필요한 수정은 우리 프로젝트에서 책임져야 한다.

주요 의존성: NGO 2.12.0, Transport 2.6.0(lock), Multiplayer Services 2.2.3, Vivox 16.11.0, Input System 1.17.0, Cinemachine 3.1.3, URP 17.3.0, AI Navigation 2.0.9, ProBuilder 6.0.9. 아직 import하지 않아 설치/컴파일 호환성은 미확인.

라이선스: Unity Companion License. 유효한 Unity 엔진 라이선스로 게임 제작/배포에 사용하는 조건이며 MIT처럼 엔진과 무관한 재사용 허가는 아니다. 원본 LICENSE와 저작권 고지를 유지한다. UCL은 게임 자체와 샘플 코드 파생물을 구분하며 샘플 수정물에 관한 Unity 권리 조항도 있다. 별도 패키지/콘텐츠 고지는 각각 유지한다. [공식 UCL](https://unity.com/legal/licenses/unity-companion-license).

## 원본 대비 준비한 변경

- 불필요한 AI Assistant(pre-release), Unity Version Control 직접 의존성과 도달 불가능한 lock 항목 제외. 최초 Editor 해석 결과는 별도 확인한다.
- 제작자의 Cloud ID/organization 연결 정보 제거. 없는 `Assets/Scenes/New Multiplayer.unity` 빌드 항목 제거.
- `Assets/Phase0/Runtime/LocalNetworkProbe.cs`: 명령행 옵션을 준 경우에만 127.0.0.1:7777 연결, UGS 없이 시작, 상태 로그. 일반 실행은 원본 동작 유지.
- `Assets/Phase0/Runtime/NavMeshProbe.cs`: 평지+벽+캡슐 에이전트, 두 목표 지점을 순차 추격. 실행 후에만 PASS/FAIL 출력.
- `Assets/Phase0/Editor/Phase0Tools.cs`: 실험 씬 생성 및 Mac/Windows Mono 개발 빌드 메뉴. 아직 C# 컴파일 미검증.
- RelayManager의 음성을 기본 비활성화하고 Cloud 인증을 Host/Join 요청 시로 지연. PauseUI/ProximityVoice에서 비활성 음성 접근을 건너뛴다. 로컬 싱글에서 Cloud 연결이 필요 없도록 준비했으나 실행 확인 전이다.
- `tools/phase0.py`: Editor 확인, 컴파일, Mac/Windows 빌드, loopback 두 프로세스 실행. Python 구문 검사 통과. manifest/lock 직접 버전 일치, 빌드 씬 파일 존재, 신규 GUID 중복 없음, Git whitespace 검사 통과. Unity 컴파일 통과를 뜻하지 않는다.

## 설치 후 바로 실행할 순서

1. Hub에 이 폴더를 기존 프로젝트로 추가하고 6000.3.5f2 ARM64로 연다. 패키지 해석 및 Console 컴파일 오류부터 확인한다.
2. `Assets/Scenes/Singleplayer.unity` Play → Start → WASD/마우스/Shift/Space/왼쪽 Ctrl. 이동만 확인한다.
3. Multiplayer 씬 Play → Start. E로 집기/던지기, 우클릭+마우스로 회전. 내려놓기 분리 기능은 원본에 없다.
4. `Phase0 > Build > Mac sample (Mono)`로 빌드. 아래처럼 앱 실행 파일을 두 프로세스로 시작한다. 둘 다 같은 프로젝트를 별도 Editor로 열지 않는다.

```sh
python3 tools/phase0.py local-host
python3 tools/phase0.py local-client
```

각 프로세스 PID와 시간별 로그 경로가 출력된다. 창을 닫은 뒤 종료를 확인한다. batch 컴파일/빌드는 프로젝트 Editor를 닫고 `python3 tools/phase0.py compile`, `build-mac`, `build-windows`로 실행할 수도 있다.

5. 두 창에서 번갈아 이동하고 동일 물건을 집고 던지고 재획득한다. 상대 위치/소지자/떨어진 위치, 동시 집기, 소지자 퇴장, 네 번 이상 재접속을 관찰한다. `PHASE0_NET` 로그의 같은 object ID를 비교한다. 연결 로그만으로 이동/물건 동기화를 통과시키지 않는다.
6. `Phase0 > Create NavMesh probe scene` → Play. 두 경로 도착과 `PHASE0_NAV PASS legs=2`를 확인한다. 로컬 NavMesh만 검증하며 네트워크 경찰, 시야, 검거는 포함하지 않는다.
7. `Phase0 > Build > Windows sample (Mono)` 생성. 친구 Windows에서 폴더 전체를 풀어 실행한다. .exe 생성 성공과 Windows 실행 성공을 구분한다. Mac/Windows 교차 Relay 플레이도 별도 시험한다.

## 외부 친구 접속 (아직 실행하지 않음)

사용자 조작: Editor의 Project Settings > Services에서 본인 Unity Cloud 프로젝트를 연결하고 Dashboard에서 Relay를 설정한다. 이 브랜치는 음성이 기본 비활성화되어 Vivox 설정을 요구하지 않는 경로로 준비했다. 실제 Relay 연결은 아직 미검증이다. 결제 정보 입력 및 유료 플랜 전환은 하지 않는다.

같은 커밋/설정으로 빌드한 앱을 각자 실행 → 호스트 Host → 참가 코드 전달 → 친구 Join → 호스트 Start. 로컬 실험용 `-phase0-role` 옵션은 외부 테스트에서 제거한다. Relay는 포트포워딩 없이 연결하는 경로이며 host 앱은 계속 실행해야 한다. 원본에는 호스트 이전이 없다. 연결 실패 시 코드 만료, Cloud ID/서비스 설정, 인증/음성 예외, 방화벽/인터넷 로그 순으로 확인한다. 친구가 개발용 Unity 계정으로 로그인하는 기능은 원본 게임 흐름에 없으며 익명 인증을 사용한다.

## 개발 방식 비교와 임시 판단

| 방식 | 이점 | 비용/판정 기준 |
|---|---|---|
| 예제 기반 유지 | 이동, 씬, 입력, UI, 물건, Relay가 이미 연결됨. 14일 일정에 유리 | 음성 결합, 권한/재접속/물리 문제를 작은 수정으로 해결할 수 있어야 함 |
| 새 URP 프로젝트에 선별 재사용 | 기능 범위와 서비스 결합을 단순하게 관리 | prefab, GUID, 카메라, InputAction, NGO 등록/씬 설정까지 이식 필요. 초기 설정 실패 위험이 큼 |

현재는 **예제 기반 검증을 먼저** 한다. import/두 프로세스/물건 문제가 작게 해결되면 유지하고, 수정 비용이 커지면 검증된 이동/상호작용 부분만 새 프로젝트에 재사용한다. 실행 증거 없이 최종 채택하지 않는다.

## 실패와 대안

- 샌드박스에서 GitHub DNS, DMG 마운트, 앱 실행, 바깥 `.git` 쓰기가 제한됨 → 권한 검토를 거친 도구 호출로 진행. 서명 검증도 샌드박스 밖에서 정상 확인. macOS 보안 설정은 변경하지 않음.
- 범용 Hub DMG URL 404 → 공식 ARM64 DMG로 성공.
- Unity 설치/사용자 약관/로그인이 선행 조건 → 사용자가 Hub 약관 동의와 로그인 완료, Personal 활성 확인. Editor 실제 설치 및 실행은 별도로 확인한다.

공식 근거: [예제](https://github.com/Unity-Technologies/U6-First-Person-Multiplayer), [6.3.5f2 및 플랫폼 모듈](https://unity.com/releases/editor/whats-new/6000.3.5f2), [6.3 시스템 요구사항](https://docs.unity.com/en-us/engine/6000.3/manual/get-started/install-and-upgrade/getting-started-installing-unity/system-requirements), [Relay+NGO](https://docs.unity.com/en-us/mps-sdk/tutorials/relay-and-ngo), [UGS 과금](https://docs.unity.com/en-us/services/pricing-and-billing). UGS 무료 한도 내 시험으로 제한하고 정확한 한도는 사용 전 Dashboard에서 확인한다.
