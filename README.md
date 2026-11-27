# 3D 경찰과 도둑

NPC 경찰을 피해 물건을 가져와 탈출하는 협동 게임을 만든다. 현재 Chase Prototype v2는 작은 박스 맵에서 수십 초간 추격, 잡기 회피와 낮은 벽 넘기의 재미를 검증하는 단계다.

- [확정 기획](GAME_DESIGN.md): 게임 규칙과 방향
- [개발 범위](MVP_SCOPE.md): 이번 작업과 제외 범위
- [현재 상태](PROJECT_STATE.md): 검증 결과, 미해결 문제, 다음 작업
- [개발 지침](AGENTS.md): Codex가 작업 전에 적용할 핵심 규칙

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

## Chase Prototype v2 실행

프로젝트 루트에서 `python3 tools/phase0.py local-host --chase --port 7797`을 실행한다. 손 짚기가 들어간 `Builds/Mac/ChasePrototypeV2Parkour.app`을 사용한다. 빌드가 없으면 Editor를 닫고 `python3 tools/phase0.py build-chase`를 실행한다. 두 번째 로컬 창은 `local-client --chase --port 7797`로 같은 포트에 접속한다.

빨간 경찰이 노란색으로 바뀌고 방향 표시와 예고음이 나오면 A/D나 Shift로 옆으로 피한다. 경찰은 표시한 방향으로 돌진하며, 헛손질하면 보라색으로 기울어진 채 회복한다. 잡히면 물건을 떨어뜨리고 2초 동안 이동·상호작용이 멈춘다. 주황색 낮은 벽을 바라보고 가까이 가서 `SPACE Vault` 표시가 뜨면 Space를 누른다. 멈춰 있어도 손을 짚고 넘어가며, 빈 바닥에서는 일반 점프를 한다. 파란 벽과 높은 상자로 시야를 가릴 수 있다. 발견·경고·성공·실패 효과음과 기본/추격 음악은 프로젝트 코드에서 합성한다.

경찰 자동 검사는 `local-host --chase --port 7797 --headless --chase-test`, 이어서 `local-client --chase --port 7797 --headless --chase-test`다. 모든 인자는 `python3 tools/phase0.py` 뒤에 붙인다. 예고 거리·시간, 돌진 속도·시간, 잡기 거리와 실패 회복은 Unity의 Police 프리팹에 있는 Grab tuning에서 바꾸고 다시 빌드할 수 있다.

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

- Chase Prototype v2는 로컬 `codex/chase-v2`에서 개발한다. 원격 공유 기준 `main`과 v1 브랜치 `codex/police-chase`는 `3c36ba2`다.
- 사용자 승인으로 `main`을 최신 공유 스냅샷으로 fast-forward하고 main/개발 브랜치를 최초 push했다. 기본 브랜치는 main이다. 이후 main 반영도 기존 승인 규칙을 유지한다.
- 개인 `origin`: `https://github.com/jikyoung/cops-and-robbers.git`, 공개 범위 **비공개**. `upstream`은 Unity 공식 원격이며 push URL은 `DISABLED`다.
- 다음 게임 작업은 공유된 최신 main 또는 검증된 개발 기준점에서 `codex/<기능>` 브랜치를 만든다. 커밋은 `feat: 경찰 추격 기능 구현`처럼 Conventional Commits + 한글 설명을 사용한다. 기존 영어 커밋은 재작성하지 않는다.
- 이슈, PR, 리뷰, 개발 기록도 한글로 쓴다. 커밋, push, main 병합은 Daily 작업에 포함하지 않는다.

## ChatGPT에서 개발 상태 검토

공유 대상은 [비공개 jikyoung/cops-and-robbers](https://github.com/jikyoung/cops-and-robbers)다. 생성/origin 연결/main 반영/최초 push와 원격 문서 일치 확인을 완료했다. 공유 기준은 `main`, 개발 브랜치는 `codex/police-chase`다.

핵심 기능 완료/방향 변경 → PROJECT_STATE.md 갱신 → 기존 Daily Close로 `docs/daily/YYYY-MM-DD.md` 기록 → 별도 Git 작업에서 검토/커밋/허용된 push 순서로 유지한다. Daily 자체는 커밋/push하지 않으며 main 병합 등 승인 규칙도 유지한다. 원격에 올라간 내용만 ChatGPT가 읽을 수 있다.

ChatGPT의 GitHub 저장소 접근 목록에 해당 비공개 저장소를 허용한다. 창업 프로젝트에서 저장소 URL과 main을 지정해 `PROJECT_STATE.md`, 최신 일일 기록, 필요할 때 `MVP_SCOPE.md`/`GAME_DESIGN.md`를 읽고 기준 커밋을 함께 제시하도록 요청한다. 연결이 완료돼도 로컬 파일이나 과거 대화가 자동 복사되지는 않는다. GitHub API 원격 확인과 ChatGPT 커넥터의 실제 조회 성공은 별도로 확인한다.

## 출처와 라이선스

[Unity 공식 First Person Multiplayer 예제](https://github.com/Unity-Technologies/U6-First-Person-Multiplayer), 원본 `a69cb8d70da855fa8396f0d37068a8470430f640`에서 시작했다. 원본 README와 변경 전 파일은 Git 이력에서 확인할 수 있다. [LICENSE.md](LICENSE.md)의 Unity Companion License와 각 패키지 고지를 유지한다.
