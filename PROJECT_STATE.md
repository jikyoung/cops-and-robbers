# Phase 0 상태

2026-11-26, Asia/Seoul. **Mac 핵심 실행 검증 통과. 수동 조작감과 외부 온라인 검증은 남아 있다.**

사용자 최신 범위: Mac 한 대에서만 진행. Windows 빌드, 친구의 외부 접속, Cloud 설정은 보류. 게임 전체나 다음 단계 기능은 구현하지 않았다.

## 실행 결과

| 항목 | 결과 | 실제 증거와 범위 |
|---|---|---|
| Mac 환경/도구 | 확인 | M1 Air, CPU 8/GPU 7코어, RAM 16GB, macOS 26.6.2, Rosetta 설치 |
| Unity 설치/라이선스 | 확인 | 6000.3.5f2 ARM64, Unity Personal 활성, MacStandaloneSupport만 설치 |
| import/C# 컴파일 | 통과, 부가 경고 있음 | 최초 compile-20261126-161559.log 종료 코드 0 |
| Mac 빌드/실행 | 통과 | 최종 build-mac-20261126-173933.log: Succeeded, errors=0, 실제 Metal/M1 실행 |
| 1인 실행/이동 | 확인 범위 있음 | 멀티 씬의 1인 로컬 호스트 실행. CUA W 입력으로 약 5.4m 이동. 별도 Singleplayer 데모 씬은 미실행 |
| 두 프로세스 접속/이동 | 통과 | 호스트+클라이언트 접속, 실제 W 이동 전파 및 자동 CharacterController 6m 이동 확인 |
| 물건 집기/던지기/재획득 | 수정 후 자동 검사 통과 | 실제 두 프로세스에서 동일 상호작용 코드 및 NGO 실행. 수동 E 재시험과 조작감은 미확인 |
| 물건 상태 동기화 | 통과한 사례 있음 | 양쪽 소지 순서 동일: 없음→클라이언트 1→없음→클라이언트 1→없음. 마지막 위치 차이 0.007m |
| NavMesh 장애물 우회/추격 | 로컬 실험 통과 | 두 목표 이동 PASS. 네트워크 경찰, 시야, 검거는 미구현 |
| 렌더링 성능 | 단일 창 정지 장면만 측정 | 960×540, 초기 로딩 후 약 59~60fps. 이동/파쿠르 중 체감과 두 렌더링 창 성능은 미검증 |
| Relay/외부 접속/4인/Windows | 보류 또는 미검증 | 사용자 지시로 Windows/외부 시험 제외. 최대 4인은 코드 분석 결과이며 실제 4인 시험 아님 |

원본 실행 로그는 `Evidence/Raw/`에 보존하고 Git에서 제외한다. 공유 가능한 짧은 측정 결과는 `Evidence/NETWORK_RESULT.json`, `Evidence/PERFORMANCE_RESULT.json`에 기록했다. 측정은 통과한 사례의 증거이며 일반적인 안정성/성능 보장은 아니다.

## 지금 사용할 파일과 실행 방법

- Editor: `/Applications/Unity/Hub/Editor/6000.3.5f2/Unity.app`
- Hub 4.0.2: `.phase0-tools/Unity Hub.app` (공식 ARM64 다운로드, 서명과 macOS 공증 확인). 사용자가 약관 동의와 로그인 직접 완료.
- Mac 앱: `Builds/Mac/Phase0.app`, 약 376MiB, ARM64+x86_64 universal Mono 개발 빌드.
- 현재 수정된 게임 창 하나만 실행해 두었다. WASD, 마우스, Shift, Space, E, 우클릭 회전. 원본에서 E로 내려놓는 동작은 힘을 가해 던지는 동작이며 별도 내려놓기는 아직 없다.
- 로컬 시험 메뉴에서는 PauseUI를 꺼 두었으므로 창 전환은 Cmd+Tab, 종료는 창 닫기를 사용한다.

```sh
python3 tools/phase0.py local-host
# 필요할 때만 두 번째 앱을 실행한다.
python3 tools/phase0.py local-client
# 자동 검사: 기존 시험 앱들을 닫은 후, 렌더링 없이 두 프로세스로 실행한다.
python3 tools/phase0.py local-host --headless
python3 tools/phase0.py local-client --headless --scenario
```

실행 도구는 PID와 로그 경로를 출력한다. 같은 역할의 앱을 중복 실행하지 않는다. 클라이언트는 별도 bundle ID의 `Phase0Client.app` 시험용 복사본을 만들고 로컬 ad-hoc 서명한다. 외부 배포본이 아니다.

Editor를 닫은 상태에서 `python3 tools/phase0.py compile`, `navmesh`, `build-mac` 사용 가능. Mac 빌드는 조준 회귀 검사 4개를 먼저 실행한다. Editor 메뉴 `Phase0 > Create NavMesh probe scene`으로 NavMesh 실험을 직접 Play할 수도 있다. Windows 메뉴/명령은 후속용으로만 남기고 실행하지 않았다.

## 사용자 피드백과 수정

1. 사용자가 회색 맵 표시를 확인했지만 **E가 동작하지 않고 렉이 심함**을 보고했다. E 입력은 로그에 도달했으며, 가까운 물건을 내려다볼 때 자기 플레이어 충돌체가 먼저 맞았다.
2. `PlayerInteraction.FindPickupTarget`에서 거리순 RaycastAll 중 자기 하위 충돌체만 제외했다. 첫 외부 충돌체가 벽/다른 플레이어면 차단을 유지한다. 물건의 하위 충돌체도 인식한다. 실제 Physics 회귀 검사에서 자기 충돌체 제외, 벽 차단, 트리거 제외, 하위 물건 충돌체 인식 **4개 통과**.
3. 실제 네트워크 자동 시나리오에서는 CharacterController로 6m 이동하고, 조준한 다음 동일 `Interact()` 경로로 집기/던지기/재획득/마지막 드롭을 수행했다. `local-client-20261126-175302.log`에 4단계 및 최종 PASS, 호스트 로그에도 같은 소지 상태 순서가 남았다. OS 키보드/마우스의 수동 조작 시험을 대체했다고 표시하지 않는다.
4. 렉 완화를 위해 Retina, SSAO, 카메라 후처리를 비활성화하고 URP 렌더 스케일 0.75, 그림자 거리 20m, 활성 앱 60fps/비활성 앱 30fps 상한을 적용했다. `local-host-20261126-175353.log`에서 초기 로딩 후 정지 장면 약 59~60fps 확인. 체감 개선을 확정하지는 않았다.

CUA의 게임 캡처는 Unity 로고에 머물렀으나 사용자는 실제 회색 맵을 확인했고, 런타임에도 카메라 1개/splashFinished=True가 기록됐다. 한 차례 CUA 호출이 장시간 응답 후 연결 만료로 실패했다. 초기화 후 키보드 전달은 확인했지만 마우스 시점 자동 조작은 확인되지 않아 추가 수동 조작을 요구하지 않고 자동 시나리오로 검사했다.

## 환경/의존성과 코드 구조

- 작업 시작 여유 공간 약 57GiB, 설치 직후 약 49GiB, 이후 측정 약 45GiB. Git 2.50.1, Python, Homebrew, VS Code, Apple Command Line Tools 확인. 전체 Xcode/.NET SDK는 추가 설치하지 않고 Mono 빌드에 성공했다.
- 원본: https://github.com/Unity-Technologies/U6-First-Person-Multiplayer
- 원본 커밋: `a69cb8d70da855fa8396f0d37068a8470430f640`, 브랜치 `codex/phase0`. 로컬 Git 관리만 하며 공식 저장소로 push하지 않는다.
- NGO 2.12.0, Transport 2.6.0, Multiplayer Services 2.2.3, Vivox 16.11.0, Input System 1.17.0, Cinemachine 3.1.3, URP 17.3.0, AI Navigation 2.0.9, ProBuilder 6.0.9.
- PlayerMovement/설정 ScriptableObject/InputAction/Cinemachine/prefab이 함께 동작한다. PlayerNetworkBridge가 소유자 입력을 연결한다. 스크립트만 복사해 바로 동작하는 구조는 아니다.
- 플레이어와 CameraPoint NetworkTransform은 owner 권한, 물건은 server 권한과 HeldBy NetworkVariable 사용. README의 전체 서버 권한 설명과 구분한다.
- 별도 Singleplayer 씬에는 물건 상호작용이 연결되지 않아, 싱글 물건 시험도 멀티 씬의 로컬 호스트를 우선 사용했다.

원본 대비: 불필요한 AI Assistant(pre-release)/Unity Version Control 및 도달 불가능한 lock 항목 제외, 제작자 Cloud 연결 정보 제거, 존재하지 않는 빌드 씬 제거. Vivox는 기본 비활성화하고 Cloud 인증은 Host/Join 요청 때만 시작한다. 로컬 검증은 UGS를 초기화하지 않는다. 추가 서버/유료 서비스는 사용하지 않았다.

라이선스는 Unity Companion License. 유효한 Unity 엔진 라이선스로 게임 제작/배포에 사용하는 조건이며 MIT처럼 엔진과 무관한 재사용 허가는 아니다. 게임 자체와 샘플 코드 파생물의 권리 조항이 구분된다. 원본 LICENSE/저작권 및 패키지별 고지를 유지한다. [공식 UCL](https://unity.com/legal/licenses/unity-companion-license).

## 실패 기록과 남은 위험

- 최초 GitHub DNS/DMG 마운트/앱 실행/Git 쓰기 제한은 승인된 권한 호출로 해결. 범용 Hub URL 404는 ARM64 주소로 해결. 보안 설정을 변경하지 않았다.
- NavMesh 첫 실패: 18.09m 이동해 목표에 도착했지만 캡슐 중심과 바닥 목표 높이 1m를 함께 비교해 타임아웃. 수평 거리+remainingDistance 판정으로 수정한 재실행에서 17.24m/4.4초, 15.17m/4.0초 및 최종 PASS. 시간은 0.2초 샘플 누적값이며 성능 벤치마크가 아니다.
- Domain_Reload_Analyzer AD0001 내부 예외 경고, Cinemachine HDRP 샘플 참조 경고, batch 시작 시 Editor SearchDatabase 인덱서 예외가 있었다. 게임 코드 컴파일/빌드 성공 및 실제 실행 증거와 구분한다.
- 원본 PlayerSpawnManager는 반복 입퇴장 시 슬롯을 재사용하지 않는다. 실제 반복 재접속 시험/수정은 남아 있다.
- 경쟁 집기 시 로컬 보유 캐시를 서버 승인 전에 설정하며 서버의 요청자/거리 검증이 부족하다. 자동 드롭 후 캐시 정합성, 동시 집기, 소지자 퇴장 시험은 남아 있다.
- 물건에 NetworkRigidbody가 없으므로 장시간/지연 환경의 떨어진 물건 물리와 위치 보정은 추가 확인해야 한다. 이번 로컬 사례만 통과했다.
- 예제의 Terrain/그래픽 설정은 첫 Metal 빌드가 오래 걸렸다. 그래픽 설정 변경 시 일부 셰이더를 다시 컴파일했다. 작은 박스 맵으로 개발하는 편이 다음 반복 작업에 적합하다.

## 개발 방식 판단과 다음 최소 단계

| 방식 | 판단 |
|---|---|
| 현재 예제 기반 | 이동/입력/prefab/물건/NGO 연결을 실제로 재사용할 수 있어 14일 일정에 유리. 전체 Terrain과 부가 기능을 그대로 제품 범위로 삼지는 않는다. |
| 새 URP 프로젝트에 이식 | 서비스 결합을 단순화할 수 있지만 prefab/GUID/입력/카메라/네트워크 등록을 다시 연결해야 한다. 지금 바로 재작성할 이점은 확인되지 않았다. |

**현재 저장소의 검증된 코드와 prefab을 유지하고 작은 회색 박스 맵으로 이어가는 방식을 우선한다.** 다음 구현은 작은 맵 하나, 목표 물건 하나, 호스트 권한 경찰 한 명의 추격/접촉 검거, 60초 탐색→추격→탈출 승리의 최소 라운드다. 원본의 내려놓기/던지기 분리와 보유 상태 정합성을 먼저 정리한다. 감옥/구출은 그 라운드 이후 작은 단위로 추가한다. 이번에 구현하지는 않았다.

외부 접속은 후속 단계에서 본인 Cloud 프로젝트를 연결하고 Relay 설정 후, 호스트 Host→참가 코드→친구 Join→Start로 시험한다. 로컬 `-phase0-role` 인자를 제거하고 같은 커밋/Cloud 설정의 빌드를 사용해야 한다. 포트포워딩 대신 Relay 경로를 사용하며 호스트 이전은 원본에 없다. 결제 정보나 유료 플랜은 설정하지 않았다.

준비 첫 커밋 `5221fb6`. 사용자 Git 이름/이메일이 없어 이 작업 커밋에만 `Codex <codex@local.invalid>`를 사용하며 전역 Git 설정은 바꾸지 않았다.
