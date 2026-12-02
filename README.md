# 3D 경찰과 도둑

한국식 경찰과 도둑 놀이를 파쿠르와 동료 구출이 있는 캐주얼 3D 게임으로 만든다. Core Game Prototype v6는 한 동네에서 은신, 수색, 검거와 감옥 구출을 플레이하는 Mac 프로토타입이다.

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
