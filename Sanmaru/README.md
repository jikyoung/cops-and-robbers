# 창신동 봉제골 3.7.3 실행

## Mac에서 빌드

저장소의 `codex/sanmaru-3-7-3` 브랜치가 필요하다. 아래는 저장소 최상위에서 시작한다. Unity 6000.3.5f2, Mac Build Support와 활성화된 Unity 환경이 필요하다. 첫 실행 시 패키지 복원에 네트워크가 필요할 수 있다. 동일 프로젝트의 Unity 에디터를 먼저 닫아 둔다.

```sh
cd Sanmaru
unity="/Applications/Unity/Hub/Editor/6000.3.5f2/Unity.app/Contents/MacOS/Unity"
mkdir -p Checks/frames
"$unity" -batchmode -quit -projectPath "$PWD/UnitySan" -buildTarget StandaloneOSX \
  -executeMethod LabBuilder.Build -logFile "$PWD/Checks/build.log"
open "$PWD/Sanmaru373.app"
```

에디터에서는 `UnitySan`을 열고 [Training.unity](UnitySan/Assets/Gym/Training.unity)를 선택한다. [LabBuilder.Build](UnitySan/Assets/Editor/LabBuilder.cs)는 저장한 씬을 사용한다. 원시 캐릭터 데이터가 필요한 재생성 작업은 이 복원 절차에서 제외한다.

## 자유 연습

| 입력 | 동작 |
|---|---|
| WASD · Shift | 이동 · 달리기 |
| Space | 점프. 매달린 뒤 한 번 더 누르거나 유지하면 오른다. |
| F | 상황에 따라 넘기·슬라이딩·낙법. 매달린 상태에서는 놓기 |
| R · Tab | 같은 위치 재시작 · 캐릭터 교대 |
| M · H · G | 지도 · 안내 숨기기 · 전체 화면 |
| 1 · 2 · 3 · 4 | 남문시장 · 재단실 · 봉제실 · 공장 옥상 |
| 5 · 6 · 7 · 8 · 9 · 0 | 전망대 입구 · 정상 · 서쪽 옥상 · 철교 아래 · 감나무 마당 · 벽차기 |
| [ · ] · - · = | 계단 옆 · 전망대 낙하 · 주택 옥상 · 돌담 |

처음에는 숫자열의 `-`를 누른 뒤 시점을 유지한다. W와 Space를 함께 누르고 Space를 놓아 매달린다. 계속 누르고 있으면 바로 올라가므로 매달림만 보기 어렵다. `=`와 `]`로 비교해 본다. `-legacy356` 실행 옵션은 구버전 훈련장 비교용이다.

## 1대1

같은 네트워크에서 같은 버전을 실행한다. N으로 방을 만들고 참가자는 호스트의 내부 IPv4 주소와 여섯 자리 방 번호를 입력한다. 경기 종료 후 호스트가 Tab으로 교대하거나 R로 재경기한다. N으로 연결을 종료한다. 공개 매칭과 외부 Relay는 이번 확인 범위에 없다.

## 자동 검사

일반 플레이 앱을 종료한 뒤 위와 같은 Sanmaru 폴더에서 실행한다. 두 번째 검사는 한 맥에서 두 프로세스를 연결하며 시간을 단축한다.

```sh
app="$PWD/Sanmaru373.app/Contents/MacOS/Sanmaru373"
mkdir -p Checks/frames
"$app" -screen-fullscreen 0 -screen-width 1280 -screen-height 720 \
  -hillCheck "$PWD/Checks/frames" -logFile "$PWD/Checks/run.log"
grep -c '^PASS ' Checks/run.log
grep 'HILL CHECKS' Checks/run.log
"$app" -screen-fullscreen 0 -screen-width 800 -screen-height 450 \
  -duelTestHost -logFile "$PWD/Checks/host.log" &
host_pid=$!
sleep 1
"$app" -screen-fullscreen 0 -screen-width 800 -screen-height 450 \
  -duelTestGuest -logFile "$PWD/Checks/guest.log" &
guest_pid=$!
wait "$host_pid"
wait "$guest_pid"
grep 'DUEL PASS' Checks/host.log Checks/guest.log
```

[최근 결과와 한계](../PROJECT_STATE.md) · [플레이 피드백 요청](../GAME_OVERVIEW.md)
