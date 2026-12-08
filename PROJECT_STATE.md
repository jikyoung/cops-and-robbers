# 현재 개발 상태

## 2026-12-08 Neighborhood & Pursuit v3 · 직접 플레이 대기

**Mac 실행판을 준비했다.** `Builds/Mac/NeighborhoodPursuitV3.app`에서 혼자 플레이를 선택하면 경찰 2명·준비 9초·수색 120초로 시작한다. 안내 화면과 F3에서 경찰 1명·2명, 준비 9초·20초를 선택할 수 있다. [플레이 방법](README.md#neighborhood--pursuit-v3--mac-플레이) · [기존·신규 맵 비교](docs/media/neighborhood-pursuit-v3/map-comparison.jpg) · [이동 A/B](docs/media/neighborhood-pursuit-v3/movement-ab.mp4)

- 남서 세탁마당과 북동 시장지구대를 지상 두 길과 여섯 시장 옥상으로 연결했다. 서버·미니맵·경보가 공통 씬 지점을 읽는다. 두 경찰의 목격과 소리는 독립적이고, 마지막 추격이 풀릴 때만 회피를 집계한다. [구역 및 생성 코드](docs/world-chase-v2.md#neighborhood-v3) · [최종 Unity 씬](Assets/Scenes/NeighborhoodPursuitV3.unity)
- 최종 Mac에서 같은 북문으로 들어가 23초대에 훔친 두 녹화 판 중 북문 지상 귀환은 29.85초 검거, 시장 옥상 귀환은 42.87초에 3,000점이었다. 별도 남부 지상 경로도 점프 없이 42.11초에 귀환했다. 외곽 은신은 경찰 수와 관계없이 생존했다. [지상 귀환 시도](docs/media/neighborhood-pursuit-v3/ground-return.mp4) · [옥상 귀환 전체 플레이](docs/media/neighborhood-pursuit-v3/full-mission.mp4) · [19개 정상 입력 라운드와 구역별 수색 공백](Evidence/WORLD_CHASE_V2_POLICE.md#neighborhood-v3)
- 기존 63개 라운드 단언, 두 경찰 부분 해제·중복 검거, 일반 점프·공중 재입력, 통 집기·던지기, 메뉴·재시작과 로컬 PvP 1대1·1대3을 자동 실행했다. 녹화 없는 1152×648 비교 4회는 평균 59.2–59.7 FPS, p95 17.1–17.6 ms였다. 종료 시 Unity 메모리 할당 경고와 장시간 자원 사용은 남아 있다. 직전 빌드의 직접 피드백 6개를 반영했고, 새 판의 이동 손맛·경찰 위협·재도전 의사는 사용자 평가를 기다린다.
- 구현 기준 커밋은 `7c0ffca8aa9c187641dd020cd7d1248841c8fe64`다. 다른 채팅에서 검토할 소스·씬·영상과 검증 기록은 [GitHub 개발 브랜치](https://github.com/jikyoung/cops-and-robbers/tree/codex/neighborhood-pursuit-v3)에 모았다. Mac 앱과 원본 로그는 개발 Mac에 보관한다.

## 2026-12-08 이전 빌드 · Gameplay Feel & Tension

**새 Mac 빌드의 일반 플레이에서 트로피 귀환 승리 1판을 확인했다.** 준비를 포함해 39.85초, 3,000점, 추격 회피 0회였다. 경찰이 경보 지점에 도착해 서쪽 출구를 조사하는 동안 귀환했다. 이후 직접 평가에서 난도, 추격·귀환의 긴장감, 이동·파쿠르, 맵 크기와 단조로움, 전체 재미를 다음 작업의 문제로 지적했다. [직접 플레이 기록](Evidence/GAMEPLAY_FEEL_TENSION.md#새-빌드-직접-플레이)

GitHub 검토 브랜치는 `codex/gameplay-feel-tension`이다. MVP v1 기준 `c53ca04`에서 이어진 World & Chase v2와 Gameplay Feel & Tension의 소스를 두 Mac 앱의 빌드 입력에 각각 대조했다. [이전판 소스 a4a3324](https://github.com/jikyoung/cops-and-robbers/tree/a4a3324f4438c1f543483710195b1ae841e56ecd) · [플레이한 빌드 소스 edfb5dc](https://github.com/jikyoung/cops-and-robbers/tree/edfb5dc933332016ebe378b6d85907e4ddc305df) · [전체 변경 비교](https://github.com/jikyoung/cops-and-robbers/compare/a4a3324f4438c1f543483710195b1ae841e56ecd...edfb5dc933332016ebe378b6d85907e4ddc305df)

[피드백 6건과 검증표](Evidence/GAMEPLAY_FEEL_TENSION.md) · [이동 전후 영상](docs/media/gameplay-feel/movement-comparison.mp4) · [자동 입력 전체 라운드](docs/media/gameplay-feel/after-round.mp4) · [전체 맵과 경로](docs/world-chase-v2.md) · [Unity 씬](Assets/Scenes/CompleteGameMvpV1.unity) · [맵 생성 코드](Assets/Phase0/Editor/MovementWorldFoundationTools.cs) · [Mac 빌드 방법](README.md#gameplay-feel--tension-mac-비교)

- 사용자와 합의한 조작은 달리다가 Space를 한 번 누르면 즉시 일반 점프, 공중에서 다시 눌러 높은 턱 잡기와 벽 타기다. 동일한 빌라 상자 질주 시험에서 첫 누름을 유지해도 파쿠르 없이 착지·계속 달리기까지 22 u/s였다. 현관에서 초록 차양으로 재입력해 손 짚기·접지를 확인했다. 실제 뼈 자세 사이를 섞고 착지 중 달리기 보폭을 회복한다. [입력 조건](GAME_DESIGN.md#gameplay-feel--tension-싱글플레이)
- 양 시점의 조준 오차로 실패하던 통 집기, 이동, 던지기, 재집기를 실제 소지자 값과 확인했다. 미니맵·화면 표식·직선거리가 트로피 탈취 후 아지트로 전환된다. 개발용 F3에는 이동 5개·경찰 5개와 경보 출구 실험의 비교·저장·복원이 있다. [집기 화면](docs/media/gameplay-feel/after-pickup.jpg) · [귀환 안내](docs/media/gameplay-feel/return-objective.png) · [조절 패널](docs/media/gameplay-feel/tuning.png)
- 경찰 한 명이 경보 장소를 확인한 뒤 주변 출구 두 곳을 조사한다. 서쪽 탈취 후 은신은 이전판 140초 생존에서 새 판 26.94초 검거로 바뀌었다. 일반 서쪽 은신은 두 판 모두 생존했고, 같은 골목 반복은 각각 7회 회피했다. 지붕에 멈춰 있음을 끝까지 검사한 물탱크 시험은 이전판 115.91초·새 판 115.89초에 검거됐다. 첫 측정에서 지상으로 떨어진 판은 옥상 결과에서 제외했다. [경로별 결과와 한계](Evidence/GAMEPLAY_FEEL_TENSION.md#경찰과-귀환)
- Mac 앱을 일반 실행해 메인 메뉴를 확인했다. 키 입력·일시정지·F3, 실제 경찰, 기본 시간의 옥상 왕복, 동일 프레임 승패와 연속 재시작을 검증했다. M1 Air에서 같은 지상 귀환 경로를 1152×648로 각 두 번 실행한 결과 평균 FPS는 이전판 59.6~59.8, 최종판 59.6이었다. 두 버전 모두 렌더러 종료 경고가 남는다. [메인 메뉴 화면](docs/media/gameplay-feel/main-menu.png) · [실행 검증 및 성능](Evidence/GAMEPLAY_FEEL_TENSION.md#mac-실행-검증) · [직접 비교 순서](Evidence/GAMEPLAY_FEEL_TENSION.md#직접-비교하기)

다음 직접 평가에서는 달릴 때 의도한 점프가 나왔는지, 첫 귀환에서 방향을 망설인 곳이 있었는지, 경찰을 따돌린 뒤 다시 한 판 하고 싶은지 확인한다.

## 2026-12-06 World & Chase v2

`codex/world-chase-v2`는 원격과 로컬에서 대조한 `c53ca04fad5cfa694d4c48b83d315f6be8a6f803`에서 별도 작업 트리로 분기했다. v1에서 트로피를 든 채 생존한 사용자의 7개 의견은 아래 12월 6일 기록에 있다. 이번 빌드는 일반 점프 의도와 미션 거점 초기화를 수정한다. 맵·경찰·점수는 v1 조건으로 평가했다. [해당 소스](https://github.com/jikyoung/cops-and-robbers/tree/a4a3324f4438c1f543483710195b1ae841e56ecd) · [직접 조작 비교 방법](README.md#world--chase-v2-조작-비교)

### 입력과 거점의 변경 전후

| 조건 | 변경 전 | 변경 후 |
| --- | --- | --- |
| 맨땅에서 Space 또는 달리며 Shift + Space | 첫 입력 프레임에 이륙 | 같은 프레임에 이륙. 최종 빌드에서 약 3.96 u 상승 후 착지 |
| 빌라 벽을 따라 달리며 Space 약 78 ms | 벽에 붙고 키를 놓자 벽 도약 | 약 3.96 u 일반 점프, 벽 접촉 동작 없음 |
| 높은 턱 앞에서 앞으로 이동하며 Space 약 78 ms | 턱을 잡아 높이 약 6.26 u까지 올라감 | 턱을 잡지 않고 약 3.96 u 점프 |
| 공중에서 Space 유지·재입력 | 의도한 턱 잡기도 가능 | 두 방식 모두 턱에 올라감. 벽 이동 중 키를 놓으면 도약. Shift + C 이후 착지 확인 |
| Unity 6000.3.5f2 편집기에서 일반 씬 로드 | 필드에서 MaterialPropertyBlock 생성 시 예외. 트로피·아지트 모두 미생성 | Awake 안에서 재질 블록을 만들고 두 거점 생성 확인 |

기존 코드는 공중에서 0.45 u 이상 상승하면 방향 입력만으로 턱을 잡을 수 있었다. 벽 옆 질주에서는 높이와 속도 조건에 들어온 짧은 Space 입력도 벽 타기로 이어졌다. 수정한 싱글플레이에서는 점프를 즉시 시작하고 같은 입력을 0.14초 유지하거나 공중에서 새로 누르면 기존 등반 분기로 진입한다. 기존 이동 속도·점프 힘·소유권은 유지한다.

Mac 렌더링 창에서 출발 위치를 시험별로 배치하고 Input System의 페어링된 키보드에 상태 이벤트를 넣었다. 같은 턱에서 눌렀을 때의 0.24초 화면을 남겼다. 이 판을 직접 플레이한 사용자의 후속 의견 6건은 12월 8일 검증 기록에 담았다. [수정 전](docs/media/world-chase-v2/ledge-tap-before.png) · [수정 후](docs/media/world-chase-v2/ledge-tap-after.png)

**전달 앱 식별.** 빌드 GUID는 `c95537f4a51a4efab6fc20a0bebbf479`이다. Unity 빌드 오류 0건, Mac 앱 서명 검사 통과. 빌드 전후 소스·에셋 지문과 최종 작업 트리 지문이 일치했다. 보존한 v1 앱도 기존 빌드 기록과 페이로드 SHA-256이 일치했다. 당시 빌드 기록은 이전 작업 트리의 `Builds/Mac/CompleteGameMVP.build.json`에 있다.

**12월 6일 회귀 실행.** 같은 Mac의 독립 프로세스로 PvP 1대1 역할 교대·검거와 1대3 원격 점프·감옥·구출·보호·재시작을 확인했다. 최종 싱글플레이 앱에서는 가상 키보드의 점프 7조건과 슬라이드, 별도 경로 검사에서 벽 전환, 세 방향 턱 접근, 착지 두 조건을 확인했다. 렌더링 UI 시험은 단축 라운드와 별도 설정 키로 메뉴·설정·시점·일시정지·결과·재시작·메뉴 복귀를 검사했다. [12월 6일 검증 요약](docs/daily/2026-12-06.md)

최종 앱의 규칙 시험은 5판 63개 단언을 통과했다. 동시 판정은 위치·서버 시각을 통제한 시험이다. 위치 재배치 없이 도둑 입력으로 달린 별도 기본 라운드에서는 지상 접근 31.34초, 옥상 접근 31.32초에 서쪽 지상으로 귀환해 각각 3,000점을 받았다. 준비 20초를 포함한다. [그날의 라운드 검증](docs/daily/2026-12-06.md)

### 동네와 경찰 검토

현재 씬의 바닥은 160 × 140 u이고 캐릭터 폭은 약 3.19 u다. 질주 속도 22 u/s로 남북을 가로지르는 이론값은 6.36초다. 보존한 v1 Mac 빌드의 정상 입력으로는 빌라 지붕까지 6.71초, 물탱크 지붕까지 9.36초였다. 기본 준비 20초 안에 양쪽 루트 모두 거점까지 도착해 탈취가 열리기를 기다릴 수 있었다. [현재 평면도](docs/media/world-chase-v2/current-plan.png) · [실측·경로와 측정 한계](docs/world-chase-v2.md)

v1 이동·경찰 규칙을 사용한 계측에서 북서 외곽 대기는 두 판 모두 140초 생존했다. 물탱크에 안정적으로 선 두 판은 약 113초에 발견되어 약 116초에 검거됐다. 반복 골목에서는 두 판 모두 7회씩 따돌렸다. 탈취 후 은신은 생존·검거 각 한 판이었다. 이동과 체류 위치가 위협을 크게 바꿨다. [14판의 조건·방문·추격·결과](Evidence/WORLD_CHASE_V2_POLICE.md)

### 다음 검토

1. **후보 A를 먼저 검토한다.** 기존 면적에서 세탁소 골목, 마당, 시야를 끊는 교차로를 늘려 도주와 수색을 비교한다. 후보 B는 동쪽 주택가와 시장까지 넓혀 반대편 수색 공백이 커질 수 있다. 후보의 이동 시간은 경유점 거리로 추정했다. [고밀도 A](docs/media/world-chase-v2/dense-plan.png) · [확장형 B](docs/media/world-chase-v2/extension-plan.png)
2. **아지트와 경보를 같은 맵 위에서 점검한다.** 미니맵 목표와 서버 거점을 같은 씬 기준점에 연결한다. 한 명의 경찰이 경보 위치의 출구를 확인하도록 설계하고 고정 옥상 순찰과 비교한다. 준비 시간 비교, 두 번째 경찰과 실제 맵 제작은 검토 후 결정한다. [설계와 완료 기준](docs/world-chase-v2.md)
3. **수정한 입력을 직접 플레이한다.** 벽 옆의 짧은 점프, 의도한 벽 타기·도약을 같은 위치에서 번갈아 시도한다. 이동의 쾌감, 캐릭터 비율·그래픽·모션 품질은 각각 후속 평가한다. [후속 비교 항목](GAME_DESIGN.md#후속-품질-비교-항목)

## 2026-12-06 Complete Game MVP v1 직접 플레이와 공유 자료

점검 대상은 Mac 싱글플레이 빌드 `0a27380`이다. 구현 및 영상 기록은 로컬 브랜치 `codex/complete-game-mvp-v1`의 `9d72c92`에 있다.

| 상태 | 작업 | 확인한 내용 |
| --- | --- | --- |
| 구현 및 12월 5일 자동 검증 | 한 판의 흐름과 조작 | 메인 메뉴, 혼자 플레이, 안내, 준비, 수색, 결과, 재시작과 메뉴 복귀. 감도·음량·화질·시점·일시정지와 최고 점수 저장을 Mac에서 확인했다. |
| 구현 및 12월 5일 자동 검증 | 생존과 트로피 미션 | 20초 준비 후 120초 생존은 1,000점, 2초간 E로 탈취한 뒤 아지트 귀환은 3,000점, 검거는 0점이다. 5판 63개 규칙 검사를 통과했고 지상과 옥상 양쪽에서 귀환했다. |
| 구현 및 자동 검증 완료 | 경찰의 수색과 추격 | 7개 구역과 후반 물탱크 옥상 순찰, 추격 해제 후 고정된 경보 위치 조사를 확인했다. HUD와 소리로 이 변화를 전달한다. |
| 회귀 검증 완료 | 이동과 기존 멀티플레이 | 벽 이동·옥상 검거와 기존 PvP 2인 역할 교대·4인 구출을 확인했다. M1의 1280×720 지상 미션은 평균 59.4 FPS였다. |

**12월 6일 일반 실행에서 관찰한 한 판.** 메인 메뉴에서 안내를 거쳐 수색에 들어갔고, 이 판에서 트로피 탈취와 추격 회피 1회를 기록했다. 아지트 귀환 전에 140초가 끝나 일반 승리 1,000점으로 결과 화면에 도달했다. 근거는 Mac의 `~/Library/Logs/DefaultCompany/Doran Chase/Player.log`에 남은 `SOLO_RESULT Survived score=1000 playSeconds=140.00 escapes=1 stole=True`다.

### 사용자 직접 플레이 피드백

12월 6일 사용자가 Mac 빌드를 플레이하고 남긴 일곱 가지 의견이다.

1. **일반 점프.** 달리는 중 스페이스를 누르면 파쿠르가 자꾸 발동해 의도한 일반 점프를 하기 어려웠다.
2. **맵과 은신.** 맵이 작고 단조로웠다. 숨을 곳을 찾으라는 안내를 받아도 마땅한 장소가 보이지 않았다.
3. **이동의 재미.** 파쿠르, 벽타기, 슬라이딩에서 쾌감을 느끼지 못했다.
4. **아지트 길찾기.** 초록색과 남쪽이라는 안내만으로는 어디로 돌아가야 하는지 알기 어려웠다. 미니맵을 원했다.
5. **경찰의 위협.** 도망치기가 너무 쉬웠다. 트로피를 훔친 뒤에도 순찰 중으로 표시됐고, 숨어 있거나 옥상에 머무는 것만으로 충분하다고 느꼈다.
6. **귀환 동기.** 생존이 너무 쉬워 위험을 감수하며 보물을 목표 지점까지 가져갈 의욕이 생기지 않았다.
7. **시각적 완성도.** 캐릭터 디자인, 그래픽과 모션 전반의 품질에 불만을 표했다.

**편집기에서 추가로 관찰한 문제.** Unity 6000.3.5f2 배치 플레이 모드에서 미션 거점을 만들 때 `CompleteGameMap`의 필드 초기화 중 `MaterialPropertyBlock` 예외가 발생했다. 12월 5일 Mac 실행 빌드에서는 트로피 탈취와 귀환을 확인했다.

### 다음 검토

1. 달리기와 스페이스를 함께 입력할 때 일반 점프와 파쿠르를 선택하는 조건을 이동 코드와 대조한다.
2. 맵 전경과 옥상 경로 영상을 보며 아지트를 알아보기 어려운 지점, 경찰을 쉽게 피할 수 있는 위치, 귀환을 선택할 이유를 함께 검토한다.
3. 이동의 손맛과 시각 품질에 대한 의견도 보존하고 다음 플레이에서 비교할 항목을 정한다. 구체적인 수정 범위는 검토 후 결정한다.

| 공유 자료 | 확인할 내용 |
| --- | --- |
| [검증 결과](Evidence/COMPLETE_GAME_MVP_V1_RESULT.json) · [12월 6일 Daily](docs/daily/2026-12-06.md) | 12월 5일 Mac 자동 검증 조건과 12월 6일 직접 플레이 결과 |
| [맵 전체](docs/media/complete-game-mvp-v1/map-overview.png) · [플레이 화면](docs/media/complete-game-mvp-v1/) | 전체 배치, 옥상과 경찰 거점, 메뉴와 결과 화면 |
| [전체 플레이 영상](docs/media/complete-game-mvp-v1/full-round.mp4) | Mac 자동 입력으로 메뉴에서 옥상 경로를 거쳐 트로피 귀환 후 메뉴로 돌아간 한 판 |
| [씬](Assets/Scenes/CompleteGameMvpV1.unity) · [동네 배치](Assets/Phase0/Editor/NeighborhoodExperienceTools.cs) · [빌라와 옥상 생성](Assets/Phase0/Editor/MovementWorldFoundationTools.cs) · [트로피와 아지트 생성](Assets/Phase0/Runtime/CompleteGameMap.cs) | 씬의 기본 지형과 실행 중 추가되는 미션 거점 |
| [이동](Assets/Scripts/PlayerMovement.cs) · [경찰](Assets/Scripts/PoliceNpc.CompleteGame.cs) · [라운드](Assets/Scripts/CoreRound.Solo.cs) | 입력 처리, 수색과 경보, 서버 승패 판정 |

## 2026-12-05 Complete Game MVP v1

**Mac 앱 제공, 사용자 직접 플레이 대기.** 로컬 브랜치 `codex/complete-game-mvp-v1`의 기능 커밋은 `0a27380`, 출발점은 로컬과 GitHub에서 확인한 Core Fun v1 `9600282`다. 루트 작업 트리와 Core Fun 작업 트리의 미커밋 변경은 원래 위치에 보존했다.

[Mac 앱](Builds/Mac/CompleteGameMVP.app)을 열고 **혼자 플레이 → 라운드 시작**을 누른다. 준비 20초 뒤 120초를 버티면 1,000점이다. 파란 경찰 거점에서 E를 2초간 유지해 트로피를 훔치고 남쪽 초록 아지트에 들어가면 3,000점이다. 검거되면 0점이다. 결과 화면에서 다시 시작하거나 메뉴로 돌아간다. [실행과 조작](README.md#complete-game-mvp-v1-실행) · [실제 한 판 영상](docs/media/complete-game-mvp-v1/full-round.mp4)

| 확인한 항목 | 12월 5일 Mac 실행 결과 |
| --- | --- |
| 메뉴, 설정, 입력 | 일반 앱 실행에서 기본 포트가 점유된 상태로 메뉴와 호스트가 준비됐다. 별도 렌더링 시험에서는 마우스로 메뉴와 설정을 눌렀다. 실제 카메라 회전, 음량, 전체화면, URP 화질, 시점 변경을 확인했다. Esc로 일시정지하면 시계와 입력이 멈췄다. |
| 서버 판정 | 5판 63개 검사를 통과했다. E를 놓거나 범위를 벗어나면 탈취가 취소됐다. 트로피 소지 중에도 점프했다. 마감 전 같은 프레임의 검거와 귀환은 검거, 정확한 마감에는 소지 중이어도 생존이었다. 끝난 판의 결과는 한 번만 기록됐다. |
| 실제 시간과 경로 | 준비 20초와 수색 120초를 실제로 기다린 판에서 생존 1,000점이 나왔다. 지상과 옥상 미션은 소유자 입력으로 시작부터 끝까지 연속 주행해 각각 3,000점으로 귀환했다. 렌더링 영상의 옥상 라운드는 추격 회피 1회를 기록했다. |
| 경찰과 회귀 | 경찰은 7개 구역을 순찰하고 후반 물탱크 옥상을 조사한 뒤 지상으로 돌아왔다. 추격 중 경보는 목격을 덮어쓰지 않았고 추격 해제 후 고정 경보 위치를 조사했다. 기존 가림벽 정면·양측 착지, 벽 이탈과 경찰 옥상 검거도 통과했다. |
| 기존 PvP | 기존 맵을 이 브랜치에서 Mac 앱으로 별도 빌드했다. 2프로세스 역할 교대와 검거, 4프로세스 원격 파쿠르·감옥·동료 구출·보호·재시작을 확인했다. |
| 성능 | M1 MacBook Air, Metal 1280×720 창, 3인칭 기본 화질에서 녹화 없이 실행한 지상 미션은 평균 59.4 FPS, 95백분위 프레임 시간 17.6ms였다. |

기존 Core Fun 씬과 이동기, 서버 라운드와 경찰, 시야·청각·지형 이동, 유인용 통, 카메라와 음향을 재사용했다. UI와 트로피 미션, 시간대별 순찰은 새 싱글플레이 씬에서 동작한다. 같은 빌드의 입력·에셋 해시, 시각 주입과 위치 배치를 쓴 시험, 영상과 실제 시간 시험은 [검증 결과](Evidence/COMPLETE_GAME_MVP_V1_RESULT.json)에 기록했다.

다음 직접 플레이에서는 은신 한 판과 미션 한 판을 해 보고, 첫 갈림길에서 목적지를 알아볼 수 있는지, 경찰의 접근과 시야 상실을 구별할 수 있는지 확인한다. 트로피에 밀착하면 3인칭 캐릭터가 시야를 가릴 수 있다. 종료 시의 Unity 버퍼 정리 경고와 장시간 메모리 사용량은 후속 확인 대상이다. 체감과 재미는 사용자 평가 대기다.

## 2026-12-05 최신 변경 — 빌라 사이 연두색 가림벽

**현재 개발 브랜치** `jikyoung/cops-and-robbers`의 `codex/core-fun-v1`. 첫 빌라 그래픽, 손 모션, 카메라, 착지음과 옥상 경찰 추격을 포함한 기준 커밋은 `6128ab2`다. 이어서 수정한 대상은 붉은 빌라 사이 골목 중앙의 `Alley baffle`이다.

기존 맵에서 북쪽 끝으로 접근하면 턱을 잡지 못했고, 동쪽과 서쪽에서 옆으로 뛰면 반대편 지면까지 넘어갔다. 이 벽의 높이를 7.1에서 6.0으로 낮추고 폭을 3.0에서 4.8로 넓혔다. 서쪽으로 윗면을 확장해 동쪽 통로의 폭과 8.0유닛 길이를 유지했다. 이번 수정은 플레이어 속도와 점프 거리를 결정하는 코드를 변경하지 않았다.

Mac 자동 입력에서 원래 치수는 세 방향 모두 실패했다. 수정판은 화면을 켠 실행과 별도의 무화면 실행에서 각각 3/3 통과했다. 정면에서는 윗면에 섰다가 반대편 바닥에 도달했다. 두 측면에서는 옆 이동과 점프로 올라 키를 놓은 뒤 0.65초 후에도 같은 가림벽에 접지했다. 기존 옥상 간 도약, 물탱크 경로, 경찰 옥상 검거도 통과했다. 직접 조작감은 사용자 재확인 대기다. [측면으로 오른 뒤의 화면](docs/media/core-fun-v1/alley-baffle-standing.png), [수정 전후 검증 결과](Evidence/CORE_FUN_V1_RESULT.json).

다시 해보려면 Mac에서 `python3 tools/phase0.py local-host --core-fun practice`를 실행한다. 두 빌라 사이 연두색 벽의 짧은 면을 향해 W와 Space로 오르거나, 긴 면에 옆으로 붙어 A 또는 D와 Space로 오른 뒤 키를 놓는다. [최신 앱 빌드 및 실행 안내](README.md#최신-mac-개발판).

## 2026-12-05 첫 빌라 구간

사용자가 짚은 놀이터에서 첫 빌라 옥상까지의 구간을 다듬었다. 현관의 파란 주소판을 지나 나무 상자, 현관 턱, 철제 차양, 콘크리트 지붕을 밟는다. 턱을 오를 때 양손이 가장자리를 짚고, 벽을 따라 달릴 때 가까운 손을 벽에 댄다. 1인칭은 턱을 짚는 순간 손을 내려다보고 3인칭은 벽 바깥쪽으로 어깨 시점을 옮긴다. 세 착지음은 발밑 재질과 낙하 강도에 따라 재생한다. [개선판 Mac 앱](Builds/Mac/CoreFunVilla.app), [변경 전 Mac 앱](Builds/Mac/CoreFunRooftops.app), [두 앱의 조작 안내](README.md#첫-빌라-ab-플레이).

Mac 단일 호스트에서 변경 전후 질주가 모두 22유닛/초였고 두 방향 벽 도약의 상승량은 각각 2.50과 5.18유닛이었다. 두 빌드에서 첫 옥상과 6유닛 골목 건너편에 착지했다. 최종 빌드에서 1인칭 턱 접촉 위치가 화면 안에 들어왔고 세 착지음 모두 실제 출력에서 검출됐다. [실제 화면과 소리가 담긴 영상](docs/media/core-fun-v1/villa-approach.mp4), [현관 전경](docs/media/core-fun-v1/villa-entrance.png), [검증 결과](Evidence/CORE_FUN_V1_RESULT.json).

이번 조정의 직접 플레이 기준은 달리면서 다음 발판을 알아볼 수 있는지, 몸이 올라갈 때 손이 턱에 고정되어 보이는지, 차양과 지붕의 착지를 소리로 구별할 수 있는지다. 자동 입력 검증과 수동 조작감 평가는 따로 기록한다.

## 2026-12-04 물탱크 옥상과 제비 공장

2026-12-04 KST. 건물이 더 크고 파쿠르할 지점이 눈에 띄면 좋겠다는 플레이 의견을 반영했다. 새 [경찰 라운드 Mac 앱](Builds/Mac/CoreFunRooftops.app)을 열고 Enter를 누르면 시작한다. 종전 Core Fun 앱과 당시 측정치는 아래에 보존했다.

- 놀이터에서 보이는 상자와 차양의 잡을 면에 노란 띠를 칠했다. 13유닛 빌라에서 6유닛 골목을 뛰어넘어 16.6, 20.4, 24.2유닛의 옥상을 오르면 물탱크에 닿는다. 맞은편 공장은 높이 20.6유닛의 제비 벽화가 방향 표지다. [실제 맵의 경로 그림](docs/media/core-fun-v1/water-tower-route.png), [골목에서 보이는 벽화](docs/media/core-fun-v1/swallow-alley.png).
- Mac 자동 입력으로 지상부터 최고 옥상까지 연속 주행한 뒤 착지를 확인했다. 별도의 경찰 라운드에서 경찰이 높이 13의 아래 지붕부터 세 단을 직접 오르고 최고 옥상에서 검거했다. 기존 벽 이탈, 지붕 사이 경찰 점프, 엄폐 수색과 49초 7개 구역 순찰도 재실행했다. 서명과 빌드 해시를 확인했다. [회귀 결과와 원본 로그 위치](Evidence/CORE_FUN_V1_RESULT.json).
- 다음 직접 플레이에서는 첫 지붕에서 도약할 위치가 달리는 중에도 보이는지, 물탱크에서 경찰이 올라오는 것을 보고 다른 탈출로를 고를 수 있는지 확인한다.

## Core Fun v1 — Parkour & Pursuit

**2026-12-04 KST, Mac 빌드 준비 완료. 사용자 플레이 검증 대기.** 기존 Foundation에 주어진 평가는 전체 재미 2/5, 직선 도주 긴장감 1/5, 경찰 행동 이해도 1/5였다. 기존 평가 아홉 항목과 사용자가 확인한 동작은 [검증 결과](Evidence/CORE_FUN_V1_RESULT.json)에 수록했다. 이번 빌드의 재미 점수는 직접 플레이 후 기록한다.

로컬 `codex/core-fun-v1`은 Foundation의 로컬·원격 기준 `0a99d442e731`에서 분기했다. 원본 작업 트리와 앱을 보존했다. 개선판 빌드의 소스, 씬, 설정과 앱 해시를 대조했고 macOS 번들 서명 검사를 통과했다. [Foundation 기준 커밋](https://github.com/jikyoung/cops-and-robbers/commit/0a99d442e731f74590b5d50301a7db7b9c8dae92), [Mac 앱과 조작 안내](README.md#core-fun-v1-mac-플레이).

### 달라진 플레이와 근거

| 장면 | Foundation v1 | Core Fun v1에서 확인한 결과 |
| --- | --- | --- |
| 빌라 벽에서 이탈 | 고정된 접선 방향과 바깥 힘으로 밀어냈다. 같은 모퉁이 시험에서 벽 면 2개를 밟았다. | 같은 모퉁이에서는 벽 면 3개를 밟았다. 별도 골목 시험에서 벽을 따라 이탈하면 +2.50, 시선을 높여 맞은편을 겨냥하면 +5.18유닛까지 올라 두 번째 구조물에 붙고 다른 곳에 착지했다. |
| 반복 벽 점프와 착지 | 사용자 직접 시험에서 연속 벽과 반복 악용은 미확인이었다. | 대면 벽 재입력을 반복해 2회 접촉, +5.38유닛 뒤 지상 착지했다. 구현은 착지 전 최대 3회, 벽 이동 상승 7유닛, 평면 속도 26유닛/초를 제한한다. 착지 직전 C로 슬라이드 진입 후 달리기를 재개했다. |
| 평지와 감속 | 질주 도달 0.24초, 제동 거리 1.16유닛. | 질주 도달 0.25초, 제동 거리 1.83유닛. 기존 22유닛/초 질주와 경찰 평지 추격 29유닛/초를 사용했다. |
| 옥상과 반복 도주 | 공통 옥상 대기와 반복 골목 시험에서 우회 추격으로 검거했다. | 경찰이 4.7유닛 단 두 개를 직접 올라 옥상에서 검거했다. 별도 시작점에서 낮은 장애물, 빌라 사이 공중 점프, 9.4유닛 하강과 지상 검거를 확인했다. 두 번의 같은 건물 반복 시험에서 첫 낙하 후 다시 오른 도둑이 두 번째 낙하에서 잡혔다. 평지의 검거 예고 0.48초와 옆 회피도 확인했다. |
| 순찰과 수색 | 49초에 6/7구역 방문, 테라스로 향하다 정체 판정. | 같은 49초에 7/7구역을 방문하고 테라스 위에 실제 도착했다. 엄폐 시험에서는 마지막으로 본 자리와 이어지는 통로를 확인하고 약 5.7초 뒤 표적을 놓았다. 통 충돌음을 듣고 해당 위치를 조사했다. |
| 놀이터와 빌라 | 미끄럼틀 측면 질주 렌더링 재실행 1/2 통과. | 원본 충돌면과 같은 접근에서 질주와 슬라이드 3/3 통과. 미끄럼틀 정면 보행과 데크 착지 가능. 나무 수관 아랫면 높이 10.70유닛, 기존 겹침 표본의 캐릭터 꼭대기 8.26유닛. 놀이터에서 빌라 현관과 차양을 거쳐 높이 13유닛 옥상에 착지했다. |
| Mac 30초 지상 경로 | 59.47fps, 프레임 시간 p95 17.57ms. | 59.37fps, p95 17.56ms. 각각 Apple M1, 960×540, 3인칭 전경 60fps 제한, 동일 경유점에서 한 번 측정했다. |

서버 경찰은 직접 목격한 이동과 실제 소리를 이용한다. 가장자리를 내려온 상대와 그 착지점을 실제로 본 뒤에만 재접근 출구를 잠시 지킨다. 지상 경로는 NavMesh, 오르기는 플레이어와 공유하는 궤적, 점프와 낙하는 캡슐 검사와 착지 지지를 사용한다. 서버가 검거와 승패를 판정하고, 플레이어는 소유자 권한으로 이동한다. [이동과 입력](Assets/Scripts/PlayerMovement.WorldFoundation.cs), [경찰의 지형 추격](Assets/Scripts/PoliceNpc.Traversal.cs), [수색과 시야](Assets/Scripts/PoliceNpc.CoreExperience.cs), [공개 사례와 선택한 설계](GAME_DESIGN.md#core-fun-v1-파쿠르와-추격).

실제 로컬 호스트와 클라이언트에서 소유자 턱 오르기, 경찰 상승 및 착지(상대에서 최고 10.20유닛), 구금 중 이동 제한, 두 방향의 감옥 접근, E 구출·보호 및 경찰 승리를 확인했다. 별도 서버의 제한시간 종료에서 생존 도둑 승리도 확인했다. 자동 입력 1인칭·3인칭 화면과 외부 관찰 카메라의 실제 장면을 남겼다. [플레이 영상](docs/media/core-fun-v1/parkour-pursuit-mac.mp4), [벽을 건너는 도둑](docs/media/core-fun-v1/villa-transfer.png), [옥상을 오르는 경찰](docs/media/core-fun-v1/officer-climb.png), [놀이터에서 본 빌라](docs/media/core-fun-v1/playground-lane.png).

중간 빌드에서는 얇은 사다리 옆면 질주와 높은 위치에서 맞은편 벽 연결이 실패했고, 같은 건물을 네 번 반복해도 도둑이 잡히지 않았다. 첫 현관 배치에서는 일반 지상 경로까지 막혔다. 각각의 실패 로그, 수정 후 재실행, 들리는 통 시험의 배치 차이를 [검증 결과](Evidence/CORE_FUN_V1_RESULT.json)에 남겼다. 같은 날 이전 Foundation 작업의 상세 기록은 [기준 커밋의 Daily Close](https://github.com/jikyoung/cops-and-robbers/blob/0a99d442e731f74590b5d50301a7db7b9c8dae92/docs/daily/2026-12-04.md)에 있다.

### 직접 플레이에서 남은 판단

1. 경찰 없는 연습에서 두 방향으로 벽을 떠나고, 현관으로 옥상까지 올라가 본 뒤 이동을 다시 하고 싶은지 평가한다.
2. 경찰과 한 라운드를 하고 접근 소리와 검거 예고가 읽혔는지, 한 번 피했을 때 재미있었는지 평가한다. 손발 접촉과 1인칭 시야도 함께 볼 수 있다.
3. 특정 입력이나 장소에서 문제가 재현되면 그 경로를 조정하고 다시 검증한다. 현재 소스는 로컬 개발 브랜치에 있다.

## Foundation v1 개발 당시의 기준

갱신 2026-12-04 KST. Foundation 검토 브랜치는 비공개 저장소 `jikyoung/cops-and-robbers`의 [`codex/movement-world-foundation-v1`](https://github.com/jikyoung/cops-and-robbers/tree/codex/movement-world-foundation-v1)이다. 개발 기준은 [E02 개발 브랜치](https://github.com/jikyoung/cops-and-robbers/tree/codex/core-parkour-e02) `235aea4`다. 12월 3일 E02 자동 실험 기록은 당시 작업 트리의 기준 SHA `888f2c3d`를 담고 있으며 공유 소스 `722e5f1`의 입력 해시와 일치한다.

## 이전 기록 — Movement & World Foundation v1 놀이터 골목

**기존 자동 비교 18회와 별도 라운드·추격 회귀 통과. 미끄럼틀 정면 보행 개선 확인. 옆면 질주 편차 및 놀이터 나무 장식 겹침은 확인 상태로 남김. 사용자 직접 플레이 평가 대기.** [MW01 결과와 빌드 식별자](Evidence/MOVEMENT_WORLD_FOUNDATION_V1_RESULT.json).

기준은 E02 공유 SHA `235aea4`의 Neighborhood 미커밋 소스와 설정이다. Neighborhood 원본 작업 트리와 서명된 앱의 해시를 지난 기록과 대조했다. 사용자가 보고한 징후는 벽 타기 조작, 낮은 구조물 통과, 경찰의 미끄럼틀 관통과 순찰 편중, 카메라와 아트 품질이었다. [실행](README.md#movement--world-foundation-v1-mac-실행).

### 구현과 영향 범위

비교 기준은 E02 커밋 `235aea4` 위의 Neighborhood 기본 프로필이다. 같은 서명 앱에서 `-foundation-baseline`으로 Foundation의 지오메트리, 이동 처리, 전용 경찰 NavMesh와 순찰을 끄고 비교했다. E02 및 Neighborhood 원본 앱은 각각 별도 작업 트리에 있다. 도둑 질주 22유닛/초, 지면 가속·감속 90/120유닛/초², 특수 이동 상한 26유닛/초, 경찰 평지 추격 29유닛/초, 검거 예고 0.48초, 동네 준비·수색 20/120초는 양쪽에 적용된다. [빌드와 실효 설정](Evidence/MOVEMENT_WORLD_FOUNDATION_V1_RESULT.json).

| 영역 | 변경 전 → 변경 후 | 시스템과 영향 |
| --- | --- | --- |
| 오버워치 참고 이동 설계 | 공중에서 Space를 다시 눌러 단발 벽 차기 → Shift 질주 중 Space 유지로 벽에 붙고, 놓으면 밀어내기 | 공개 패치에 나온 모서리 연결과 버튼을 놓을 때의 점프에서 조작 원리를 가져왔다. 기존 `CharacterInputFrame`과 소유자 이동 권한으로 처리한다. [Blizzard 2018년 5월](https://overwatch.blizzard.com/en-us/news/patch-notes/live/2018/05/), [Blizzard 2020년 11월](https://us.forums.blizzard.com/en/overwatch/t/overwatch-retail-patch-notes-%E2%80%93-november-17-2020/566454). |
| 지형·충돌 | 로컬 Step Offset 0.30 → 서 있는 지상 0.50, 공중·낮은 자세 0.035. 윗면과 머리 위 여유를 확인하는 박스형 턱 보조 상한 1.55유닛 추가 | 캡슐 기본 높이 2, 반지름 0.5, 스케일 약 3.1921, Skin Width 0.08, Slope Limit 45°. 이동을 작은 충돌 검사 구간으로 나누고 실제 `CharacterController`로 움직인다. 보행 보조는 지상에서만 쓰며, 슬라이드는 낮은 캡슐을 사용한다. 높은 턱은 기존 점프·잡기 경로로 간다. [기본 이동](Assets/Scripts/PlayerMovement.cs), [턱 보조](Assets/Scripts/PlayerMovement.WorldFoundation.cs). |
| 연속 벽 타기 | 최소 진입 11유닛/초, 체공당 단발 → 최소 진입 13유닛/초, 체공당 최대 2회 부착 | 표면 방향을 갱신하며 0.11초 접촉 유예와 0.85초 공통 주행 시간을 적용한다. 주행 진입은 최대 질주 속도로 제한하고, 모서리에서 평면 운동량을 94% 유지한다. 밀어내기 설정은 수직 8.8→최대 8.2유닛/초, 바깥 방향 8→7유닛/초다. 상승 한도 5.3유닛과 재부착 대기 0.23초가 적용되며 인접한 같은 방향의 면을 다시 붙는 조건도 검사한다. 기존 벽 상태와 노멀을 모션에 전달한다. [벽 이동 구현](Assets/Scripts/PlayerMovement.WorldFoundation.cs), [이전 단발 벽 차기](Assets/Scripts/PlayerMovementPlayground.cs). |
| 경찰 공간 탐색·충돌 | 고정 경유점 → 7개 구역의 방문 이력·경로 비용으로 순찰. 굽기 반지름/높이 0.5/2 → 1.06/5.8 | 기존 에이전트 캡슐은 반지름 1, 높이 5.8이다. 경로 실패·정체 시 다른 구역을 고르고, 보통 이동과 돌진에 실제 콜라이더 캡슐 검사를 더했다. 시야를 잃으면 마지막 목격과 관측 방향을 쓰고, 통의 충돌을 들으면 그 지점을 조사한다. 서버가 NPC·검거·감옥·구출·승패를 판정한다. [NavMesh](ProjectSettings/NavMeshAreas.asset), [순찰과 충돌](Assets/Scripts/PoliceNpc.WorldFoundation.cs), [수색과 소리](Assets/Scripts/PoliceNpc.CoreExperience.cs). |
| 그래픽·모션·소리 | 기본 빌라 입면과 놀이터 → 보도, 담장 두겁, 처마·난간·입구, 미끄럼틀 받침과 지오메트리 추가. 방향광 색 (1, 0.94, 0.84), 그림자 강도 0.78 적용 | 놀이터 인접 골목의 기존 재질과 모듈을 재사용했다. 기존 리그의 실측 이동 속도·벽 노멀 기반 자세를 새 연속 접촉에 연결했고, 경찰 상태별 시선·발소리·큐를 이어 쓴다. 비교는 960×540, URP 렌더 스케일 0.75, 실시간 조명으로 진행했다. Baked GI와 Light Probe는 도입 후보로 남아 있다. [씬 생성기](Assets/Phase0/Editor/MovementWorldFoundationTools.cs), [캐릭터 자세](Assets/Scripts/ChaseCharacterView.cs), [경찰 소리](Assets/Phase0/Runtime/ChaseAudio.cs), [Unity Baked GI](https://docs.unity3d.com/ja/6000.0/ScriptReference/LightmapBakeType.Baked.html). |

E02 생성기는 미끄럼틀을 배치할 때 Collider를 제거했다. Neighborhood와 Foundation은 Doran에서 물려받은 런타임 읽기 가능한 MeshCollider 한 개를 사용하며 Foundation은 받침대도 추가했다. 충돌 비교는 지정된 옆면 접근에서 했다. [E02 생성기](Assets/Phase0/Editor/CoreExperienceTools.cs), [Doran 충돌 생성기](Assets/Phase0/Editor/DoranVillageTools.cs), [Unity Step Offset](https://docs.unity3d.com/kr/current/ScriptReference/CharacterController-stepOffset.html).

### 기존 자동 비교와 회귀

| 항목 | Neighborhood 기준 | Foundation |
| --- | --- | --- |
| 1.45유닛 턱 자동 통과 | 0/2 | 2/2 |
| 외부 계단과 동쪽 경사로 걷기 | 각 2/2 | 각 2/2 |
| 미끄럼틀 앞 도둑 질주·슬라이드, 외곽 점프 (헤드리스) | 각 2/2 통과 | 각 2/2 통과 |
| 미끄럼틀 앞 경찰 일반 이동 | 2/2 기준선 안에 정지 | 2/2 기준선 안에 정지 |
| 같은 접근에서 빈 검거 돌진 이동 거리 | 5.57유닛×2 | 4.03유닛×2 |
| 시야에 도둑이 없는 49초간 순찰 | 1/7구역×2 | 6/7구역×2 |
| 담장 뒤 던진 통을 조사하고 숨은 대상을 지정하지 않음 | 2/2 | 2/2 |

경찰 돌진의 미끄럼틀 접촉 기준선은 시작점에서 4.85유닛이다. 기존 NavMesh의 반지름 0.5·높이 2와 에이전트의 반지름 1·높이 5.8이 달랐다. 경찰 전용 NavMesh는 반지름 1.06·높이 5.8을 사용하며 실제 콜라이더로 검거 돌진을 잘라 낸다. [지형](Evidence/Raw/MW01-final-ground-ud58niar/result.json), [경찰 충돌](Evidence/Raw/MW01-final-police-collision-l18ih2tz/result.json).

빌라 담장은 두 번 모두 서로 다른 접촉 면을 2~3개 거쳤고 모서리를 한 번 돌았다. Space를 놓아 벽에서 밀려난 뒤 즉시 재부착이 차단됐고 착지했다. 이 경로에서 최고 수평 속도는 약 21.0유닛/초, 발 높이 증가는 약 2.41유닛이었다. 질주 22유닛/초 및 특수 이동 상한 26유닛/초를 사용했다. [벽 연결](Evidence/Raw/MW01-final-walls-zr0mt8vb/result.json).

새 순찰은 놀이터, 남쪽 교차점, 동쪽 골목, 북쪽 광장, 빌라 골목, 서쪽 주차장을 방문했다. 길찾기 조회상 7개 구역에 도달할 수 있었다. 테라스로 향하는 순찰은 정체를 감지해 다른 구역으로 전환했다. 별도 추격에서는 엄폐 후 수색, 재발견, 잡기 회피, 약 1.73초의 옥상 검거를 확인했다. [구역 순찰과 소리](Evidence/Raw/MW01-final-coverage-29_6unhv/result.json), [추격 원본](Evidence/Raw/MW01-final-core-pursuit-host.log).

두 Mac 로컬 프로세스에서 준비와 이동 설정, 원격 참가자의 턱 오르기와 착지, 실제 검거 후 감옥 제약, 구출과 보호, 승패가 동기화됐다. [호스트 ROUND_SUITE](Evidence/Raw/MW01-final-neighborhood-round-host.log), [참가자](Evidence/Raw/MW01-final-neighborhood-round-client.log).

**같은 Mac 성능과 화면.** Apple M1, 960×540, URP 스케일 0.75, 3인칭의 동일한 30초 경로를 기준→Foundation→Foundation→기준으로 실행했다. 기준은 **59.40~59.60 FPS**, p95 **17.05~17.58ms**, Foundation은 **59.41~59.47 FPS**, p95 **17.57ms**였다. 두 캡처는 같은 위치·방향에서 찍었다. [성능 원본](Evidence/Raw/MW01-final-perf-_5hruyw4/result.json), [기준 화면](docs/media/movement-world-foundation-v1/playground-lane-before.png), [개선 화면](docs/media/movement-world-foundation-v1/playground-lane-after.png).

### 실제 게임 화면과 대표 영상

19초 영상은 동일한 Foundation 게임 소스에 프레임 저장만 켠 임시 Mac 촬영 빌드의 자동 입력 화면이다. **0:00** 낮은 턱·계단·경사로와 미끄럼틀 접근, **0:08** 빌라 벽 접촉·모서리·밀어내기, **0:10** 경찰의 의심·검거 예고·회피와 옥상 검거가 이어진다. 원본 프레임에 맞춰 재생 시간을 적용했다. 영상은 무음이다. 미끄럼틀 질주 컷의 마지막 조건은 실패했으며, 벽과 추격 촬영은 `PLAYGROUND_SUITE PASS`였다. [대표 플레이 영상](docs/media/movement-world-foundation-v1/mac-foundation-playthrough.mp4), [벽 접촉 화면](docs/media/movement-world-foundation-v1/villa-wall-contact.png), [영상 실행 근거](Evidence/MOVEMENT_WORLD_FOUNDATION_V1_RESULT.json).

### 실패 기록과 직접 플레이에서 확인할 항목

**사용자 확인 — 화단 위 나무 수관.** 사진과 같은 위치에서 남은 플레이 좌표 `(-9.386, 5.072, -12.132)`를 Foundation 씬 복제본에서 확인했다. 플레이어 캡슐은 보이는 `Tree crown` 영역과 약 1.06유닛 겹쳤다. 수관은 `Trim`으로 생성되어 충돌체가 없고, 그 좌표에서 물리 OverlapCapsule도 충돌을 반환하지 않았다. 이 위치에서 장식 안으로 실제로 들어갈 수 있다. 이번 요청은 확인 및 공유이며, 해당 오브젝트의 설정은 검토 결과만 기록했다. [씬 생성 코드](Assets/Phase0/Editor/NeighborhoodExperienceTools.cs#L48-L51), [Trim 구현](Assets/Phase0/Editor/ChaseNeighborhoodTools.cs#L211-L215), [검사 결과](Evidence/MOVEMENT_WORLD_FOUNDATION_V1_RESULT.json).

**미끄럼틀 정면 보행 후속.** Foundation 씬의 미끄럼틀 중앙에 입구와 발판을 잇는 보행 충돌면을 추가했다. 960×540 같은 입력으로 기준은 0/2, 개선은 2/2 발판에 도착했고 점프 입력 없이 정지했다. 옆면 질주 재검사는 1/2 통과했고 경찰 돌진은 2/2 통과했다. 나무 장식 겹침은 이 미끄럼틀 수정과 별개다. [후속 실험](Evidence/MOVEMENT_WORLD_FOUNDATION_V1_RESULT.json).

**미끄럼틀 질주 충돌 재현.** Feature Close에서 원래 MW01 Mac 앱을 960×540으로 띄워 같은 접근을 다시 시험했다. 기준은 2/2 통과, Foundation은 2/2 실패했다. 도둑의 실측 전진 거리는 두 번 모두 11.79유닛으로 허용선 11.47유닛을 넘었다. 촬영 빌드에서도 12.08유닛이었다. 별도 헤드리스 회귀와 경찰 검거 돌진 결과는 위 표와 같다. 렌더링 시험은 도둑 질주 실패에서 종료되어 이후 슬라이드와 외곽 점프는 이 실행에서 확인하지 못했다. 접촉 원인과 다른 접근 각도는 후속 재현 대상이다. [렌더링 재검사](Evidence/Raw/MW01-close-rendered-lvr6ph9b/result.json).

중간 빌드에서 1.45유닛 턱이 막혔고, 도둑의 미끄럼틀 질주 한 번이 시험 허용 거리를 넘었다. 반대편 담장 시험에서는 모서리 전 장애물에 막혔고, 초기 경찰 돌진 4.93유닛은 4.85유닛 기준을 넘었다. 초기 순찰도 2개 구역에 머물렀다. 최종 빌드는 지면 보조 범위, 캡슐 여유와 경찰 NavMesh를 수정했고, 벽 연속 시험은 남쪽 빌라 모서리에서 검증했다. 기존에 막힌 구간의 벽 연결과 테라스 자율 순찰은 미해결이다. 외부 Relay·별도 Mac 기기, 장시간 벽 악용, 새 빌드의 직접 조작 및 청취는 미검증이다. [중간·최종 원본 경로](Evidence/MOVEMENT_WORLD_FOUNDATION_V1_RESULT.json).

1. **지형과 충돌** — 경찰 없이 놀이터와 빌라의 낮은 턱·계단·경사를 WASD로 오르고, 높은 턱은 Space로 뛰어 잡는다. 미끄럼틀 옆면을 걸어서, 달려서, C로 슬라이드해서 각각 접근한다.
2. **벽과 카메라** — 빌라 담장과 나란히 Shift로 달리고 Space를 눌러 모서리까지 간 뒤 놓는다. 같은 위치에서 급하게 놓는 경우와 비교하고, 같은 벽에 즉시 붙으려 할 때의 반응을 본다. V로 1·3인칭을 바꾸어 손발 접촉, 착지 전환, 카메라가 벽에 가까워질 때를 확인한다.
3. **수색과 소리** — 라운드에서 놀이터, 골목, 주차장 순으로 숨고 엄폐 뒤 통을 던진다. 순찰·발견·검거 예고를 발소리와 신호로 구분할 수 있는지, 같은 경로와 테라스에서 경찰이 어떻게 돌아오는지 본다. [Mac 실행](README.md#movement--world-foundation-v1-mac-실행).

### GitHub와 ChatGPT 검토

E02 `235aea4d75d1215e6038fd10fe29792d0695b682`를 기준으로 Neighborhood 기반과 Foundation을 두 기능 커밋으로 구성한다. 비공개 개발 브랜치의 `PROJECT_STATE.md`에서 현재 상태를 확인하고, `Evidence/MOVEMENT_WORLD_FOUNDATION_V1_RESULT.json`에서 실험별 빌드와 화면 증거를 확인한다. 서명 앱과 원본 로그는 로컬에서 조회한다. [Foundation 개발 브랜치](https://github.com/jikyoung/cops-and-robbers/tree/codex/movement-world-foundation-v1).

## Neighborhood Experience v1 한국형 동네 시험

**Mac 자동 검증 완료. 사용자 직접 플레이 평가 대기.** [24회 자동 비교 및 두 프로세스 결과](Evidence/NEIGHBORHOOD_EXPERIENCE_V1_RESULT.json).

`codex/neighborhood-experience-v1`의 로컬 개발 기준은 E02 공유 커밋 `235aea4`다. E02 소스, 씬, 기준 앱과 기존 자동 시험 기록을 원래 작업 트리에 보존했다. 새 동네의 목적은 숨고, 찾고, 쫓고, 피하고, 동료를 구하는 한 판의 재미를 비교하는 것이다. [Mac 실행과 비교](README.md#neighborhood-experience-v1-mac-실행).

- 160×140유닛 별도 씬에 도란마을의 빌라 골목과 놀이터, 주차 차량, 생활 엄폐물, 감옥 및 경찰이 오르는 계단·경사로를 연결했다. 비교 라운드는 준비 20초, 수색 120초다. 플레이어 프리팹의 서 있는 캡슐은 월드에서 높이 약 6.38유닛, 반지름 1.60유닛이다. 경찰은 최대 26유닛 시야로 관측하고 7.2유닛 안에서 같은 높이에 명확히 노출되면 즉시 발견 후보가 된다.
- 3인칭 기본 카메라에 기존 충돌 검사와 조준 방식을 유지했다. 가까운 골목에서는 카메라 거리를 줄이고 빠르게 이동할 때의 시야각 변화 폭을 낮췄다. 원래 E02 Mac 게임 창에 OS F2를 보내 3인칭→1인칭→3인칭이 전환됨을 확인했다. 실제 기능 키가 OS 밝기로 해석되는 환경은 직접 재현하지 못했으며 새 빌드는 V도 지원한다.
- 도둑 질주 22유닛/초를 유지하고 기본 관성 90/120, 특수 상한 26유닛/초를 비교 후보로 삼았다. 기본 파쿠르는 낮은 담 넘기, 기존 높은 턱 잡기, 한 번의 벽 차기와 슬라이드다. 동네 안의 E02 이동 비교는 카메라와 경찰 설정을 공유한다.
- 경찰 평지 29유닛/초를 유지한다. 통상 노출에서는 약 0.4초간 시선을 돌려 의심하고, 시야가 이어지면 발견한다. 가까운 명백한 노출은 바로 발견한다. 마지막 관측과 기존 수직 우회를 사용한다. 후보 검거 예고는 0.48초이며, 경찰 상태에 따라 얼굴 방향, 호루라기, 공간 발소리와 HUD가 달라진다.

### 관성 비교

같은 평지, 3인칭, 22유닛/초 질주와 자동 입력을 사용해 각 조건을 두 번 측정했다. 표는 두 실측의 중앙값이다. 최초 반응은 입력 후 0.5유닛/초 도달이다. 반전은 반대 입력 후 실제 변위가 방향을 바꿀 때까지다.

| 가속/감속 (유닛/초²) | 최초 반응 | 22유닛/초 도달 | 반전 | 정지 거리 | 반대 입력 직후 기존 방향 속도 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 145/185 | 0.027초 | 0.175초 | 0.092초 | 1.13유닛 | 16.46유닛/초 |
| 90/120 | 0.034초 | 0.266초 | 0.124초 | 1.83유닛 | 17.58유닛/초 |
| 50/70 | 0.017초 | 0.449초 | 0.192초 | 3.07유닛 | 19.82유닛/초 |

최초 반응은 약 1~2프레임 범위의 앱 측 관측이다. 기본 후보 90/120은 145/185보다 제동 거리가 길고 50/70보다 반전과 질주 도달이 빠르다. [관성 반복 원본](Evidence/Raw/N01-final-inertia-j2r9qlc2/result.json).

### 특수 이동과 경찰 비교

같은 테라스 내리막과 22유닛/초 진입에서 특수 이동 상한 24, 26, 34를 각각 두 번 시험했다. 급격한 진입 가속을 뺀 상태의 최고 속도 중앙값은 **24.00 / 26.00 / 33.86유닛/초**, 슬라이드 거리는 **18.81 / 20.08 / 23.29유닛**이다. 26을 기본 후보로 사용한다. [슬라이드 원본](Evidence/Raw/N01-final-slide-6oexhh75/result.json).

검거 예고 설정 0.30초와 0.48초에서 실제 예고 상태 지속 시간 중앙값은 각각 **0.308초 / 0.489초**였다. 모두 엄폐 중 발견 방지, 의심 도중 시야 끊기, 노출 지속 후 발견, 추격 중 시야 차단 후 재발견과 옆으로 달려 검거 피하기를 재현했다. 노출을 이어갔을 때 의심은 약 0.41~0.43초였다. 고지대 정지 도둑은 예고 설정당 2/2 검거됐으며 0.48초 설정의 중앙값은 1.71초였다. [경찰 비교 원본](Evidence/Raw/N01-final-pursuit-sesoxwrz/result.json).

3인칭 렌더링 시험 두 번에서 낮은 담을 일반 점프로 넘고 높은 턱의 기존 손잡기와 착지가 이어졌다. 벽 차기는 초당 약 19.53유닛의 수평 운동과 약 1.71유닛의 초기 측면 이격을 보였고, 한 번 떠 있는 동안 연속 부착은 발생하지 않았다. 엄폐물 앞 카메라 압축과 열린 공간에서 회복, 조준 방향을 보존한 F2→V 전환도 통과했다. [파쿠르 및 카메라 원본](Evidence/Raw/N01-final-parkour-cff9jap6/result.json).

골목 반복 시도는 두 번 모두 첫 바퀴의 경유점 네 곳을 지난 뒤 검거됐다. 지정 동선 및 이 실험에서 확인한 옥상에 관한 결과다. [반복 경로 원본](Evidence/Raw/N01-final-repeat-ktntt9up/result.json), [동네 전경](docs/media/neighborhood-experience-v1/overview.png), [빌라 골목](docs/media/neighborhood-experience-v1/villa-alley.png), [놀이터 입구](docs/media/neighborhood-experience-v1/playground.png).

**같은 Mac 성능.** Apple M1과 960×540 전경에서 같은 동네, 같은 3인칭과 30초 경로를 E02 이동→새 기본 이동→새 기본 이동→E02 이동 순으로 실행했다. E02 이동은 **50.98~51.21 FPS, p95 32.99~33.55 ms**, 새 기본 이동은 **52.67~54.81 FPS, p95 27.95~32.08 ms**였다. 네 실행 모두 경유점 21~22개와 전경 포커스를 확인했다. [Mac 성능 원본](Evidence/Raw/N01-final-perf-q9kdnr5k/result.json).

**기존 라운드와 로컬 네트워크.** 호스트와 참가자에서 준비·설정 복제, 참가자 턱 오르기와 착지, 경찰의 실제 검거와 감옥 이동, E 구출과 보호, 최종 경찰 승패 동기화를 통과했다. 마지막 재빌드는 결과가 전송될 때까지 검증 코드만 기다리게 했다. 성능과 비교 자동 시험에 사용한 앱도 로컬에 보존한다. [호스트 시험 원본](Evidence/Raw/N01-final-replication-neighborhood-round-host.log), [참가자 원본](Evidence/Raw/N01-final-replication-neighborhood-round-client.log).

직접 플레이에서는 같은 3인칭으로 조작감, 경찰 행동 이해도, 은신 긴장감, 회피 쾌감, 맵 탐색 의향과 재플레이 의향을 평가한다. 표시나 효과음의 체감은 그 플레이에서 확인한다. 최신 로컬 개발의 Git 공유는 승인 대기다.

## Core Experience v2 E02 벽 이동과 수직 추격

**Mac 자동 검증 완료. 사용자 직접 플레이 평가는 평균 1.9/5, 재플레이 의향 1/5였다.** 사용자는 E01 비교 후 경찰 평지 29유닛/초가 더 적절했다고 평가했다. E02는 29유닛/초와 도둑 질주 22유닛/초, 특수 이동 상한 34유닛/초를 유지한다. 기준 `888f2c3d`에서 E01의 미커밋 소스와 설정을 별도 작업 트리로 복제했다. [비교 실행](README.md#core-experience-v2-e02-벽-이동과-추격), [공유 검증 결과](Evidence/CORE_PARKOUR_E02_RESULT.json).

기존 Mac 앱 `Builds/Mac/E01Baseline.app`과 새 앱 `Builds/Mac/CoreExperienceV2.app`, `Evidence/Raw` 원본은 개발 Mac에 보관한다. GitHub에는 결과 요약과 화면 증거가 있다.

- **원인 재현.** 보존 E01 앱에서 벽 추격이 3/3 해제됐다. 기존 NavMesh로 고지대 세 곳에 모두 접근했다. 도둑이 벽을 타고 시야를 끊자 경찰이 마지막 지점으로 접근한 뒤 골목을 돌아 나오던 중 3.5초 기억이 만료됐다. E02 경찰은 관측한 상승 중 위치와 이동 방향에서 완전한 NavMesh 경로를 먼저 선택하고, 시야가 끊겨도 해당 출구를 최대 6.2초 확인한다. 지정 경로에서 북쪽 지상 출구로 우회했다. E01 재현 `Evidence/Raw/E02-baseline/result.json`, 고지대 접근 `Evidence/Raw/E02-baseline-nav.log`, E02 동선 원본 `Evidence/Raw/E02-pursuit-g5c2hxf0/wall_escape-E02-01.log`.
- **같은 빌드의 벽 추격 비교.** 같은 시작 간격 약 17.2유닛, 맵, 3인칭과 자동 입력에서 E01은 3/3 해제(5.53초 중앙값), E02는 3/3 재발견 및 검거(5.26초, 예고 4.93초)였다. E02 반복 루프 시도 두 번은 첫 우회를 마치는 도중 16.23~16.38초에 검거됐다. 별도 옥상 정지 시험에서는 1.33초에 검거했고, 엄폐 뒤 수색과 소리 유인 및 경고 후 옆으로 회피도 통과했다. 추격 `Evidence/Raw/E02-pursuit-g5c2hxf0/result.json`, 반복 시도 `Evidence/Raw/E02-repeat-x_orj9vp/result.json`, 옥상·수색·소리 `Evidence/Raw/E02-integration-host.log`.
- **같은 테라스 도착 구역, 경찰 없음.** 평지 우회 3/3의 중앙값은 5.72초, 120.04유닛, 최고 22.00유닛/초였다. 벽 연결 3/3은 2.55초, 66.83유닛, 최고 34.00유닛/초, 출발 대비 높이 +5.69유닛이었다. 기존 E01 원본의 벽 경로는 2.67초였다. 시간 차이에는 경로 길이도 포함된다. E02 경로 원본 `Evidence/Raw/E02-routes-1b61a57p/result.json`.

| 같은 벽 경로의 입력 | 테라스 도착 | 완료 시간 중앙값 | 출발 대비 최고점 중앙값 |
| --- | ---: | ---: | ---: |
| 이른 입력 약 0.10초 | 1/3 | 2.28초 (1회) | +2.57유닛 |
| 적정 입력 약 0.34초 | 3/3 | 2.32초 | +4.96유닛 |
| 늦은 입력 약 0.60초 | 0/3 |  | +3.48유닛 |
| 적정 입력 및 A/D로 밀기 | 3/3 | 2.90초 | +6.32유닛 |

모든 타이밍 실행은 측정을 마쳤다. 실패한 동선의 시간은 도착 통계에서 제외했다. 대표 첫 점프에서 벽을 떠나기 전과 후의 실속도는 이른 입력 28.28→28.68, 적정 입력 34.00→34.00, 늦은 입력 34.00→31.51유닛/초였다. 벽 점프 타이밍 원본 `Evidence/Raw/E02-timing-bfiooug1/result.json`.

| 위치 | 설정과 동작 | 영향 및 검사 |
| --- | --- | --- |
| [벽 이동 계산](Assets/Scripts/PlayerMovementParkourDepth.cs), [이동 연결](Assets/Scripts/PlayerMovementPlayground.cs) | 진입 15유닛/초와 부착 0.78초를 유지하고, 0.34초를 추진 중심으로 사용. 벽 이동 중 출발 대비 상승 상한 8.25유닛 및 무전진 공중 감속 | 두 벽과 테라스, 일반 점프, 장애물, 물리 경계와 슬라이드 |
| [캐릭터 뷰](Assets/Scripts/ChaseCharacterView.cs), [동작](Assets/Scripts/RunnerPose.cs), [벽 표시 복제](Assets/Scripts/PlayerNetworkBridge.cs) | 기존 캐릭터로 진행 방향과 접촉면을 반영하고 벽 달리기와 밀어내기 자세를 구분. 발걸음과 동작 재생을 속도에 연동 | 같은 이동과 조준의 F2 전환, 클라이언트 움직임 및 자세 복제 |
| [수직 경로 AI](Assets/Scripts/PoliceNpc.ParkourDepth.cs), [라운드 설정](Assets/Scripts/CoreRound.cs) | 1.45유닛 이상 띄워 보이고 관측 속도가 17유닛/초 이상일 때 경로를 선택. Core에서 서버가 E01/E02 프로필을 결정 | 기존 직선 검거, 도중 회피, 옥상 정지, 수색과 소리, 두 프로세스 라운드 및 구출 |

직선 검거, 두 프로세스 라운드·구출 11건과 물건 9건, 클라이언트 벽 이동·잡기·슬라이드와 호스트 표시, 이동·충돌 회귀 및 F2 비교가 통과했다. 렌더링한 벽 경로는 1인칭과 3인칭 각각 두 벽과 착지 후 재발견 및 검거로 이어졌다. 영상은 자동 입력으로 캡처한 실제 게임 화면이다. [Mac 비교 영상](docs/media/core-parkour-e02/mac-wall-comparison.mp4), [벽 타기 1인칭](docs/media/core-parkour-e02/wall-first-person.png), [벽 타기 3인칭](docs/media/core-parkour-e02/wall-third-person.png).

**Mac 성능.** Apple M1 Metal에서 960×540, 60FPS 목표, 포커스 유지, 경찰 없는 동일 30초 경로를 E01→E02→E02→E01 순서로 실행했다. E01은 59.73~59.80FPS 및 p95 17.02~17.18ms, E02는 59.73~59.87FPS 및 p95 16.72~17.14ms였다. 네 번 모두 경유점 28개를 통과했다. [실행 순서와 원본](Evidence/CORE_PARKOUR_E02_RESULT.json). 플레이 로비 UDP 8083 `Evidence/Raw/local-host-20261203-194509.log`에서 호스트 연결과 렌더링을 확인했다.

사용자는 3인칭을 선호하고 F2 전환 오류를 의심했다. 벽 타기 가속과 모션은 과하고 어색했으며 낮은 벽 연결에 재미가 부족했다. 최초 발견과 추격 기준을 파악하기 어려웠고 추격 전후의 재미도 약했다. 실제 플레이에서는 벽 타기나 장애물 넘기로 쉽게 벗어났다. Gemini 독립 리뷰는 카메라, 관성, 단순한 파쿠르, 경찰 행동 표현과 밀도 높은 한국형 원블록을 제안했다. 이 피드백을 위 Neighborhood 시험의 출발점으로 삼았다.

## Core Experience v2 E01 경찰 속도 실험

**Mac 자동 측정 완료. 사용자는 29유닛/초인 A가 더 적절하다고 평가했다.** E01은 `888f2c3d`의 별도 로컬 `codex/core-balance-e01`에서 실행했다. 기존 Core Experience 및 Movement Playground 작업 트리와 기준 앱을 보존했다. E01은 기존 씬·Prefab·이동 에셋을 그대로 사용했다. [요약 데이터](Evidence/CORE_BALANCE_E01_RESULT.json), [실행과 복귀](README.md#core-experience-v2-e01-경찰-속도-비교).

같은 Unity 6000.3.5f2 Mac 빌드에서 헤드리스 로컬 호스트 1인, 준비 3초, 수색 75초, 기본 3인칭 프로필로 실행했다. A/B 순서를 교대로 배정하고 직선과 벽 경로를 각각 5회씩 반복했다. 모든 실행이 설정 확인과 `PLAYGROUND_SUITE PASS`를 통과했다. 직선 출발 간격은 11.00유닛, 벽 경로는 17.18유닛이었다. 적용값은 도둑 평지 22유닛/초, 경찰 가속 92유닛/초², 예고 0.30초, 예고 중 전진 상한 29유닛/초, 돌진 39유닛/초와 0.22초로 양쪽이 같았다. 변경값은 평지 직접 추격 29와 26유닛/초 한 항목이다. [20회 원본 결과](Evidence/Raw/E01-xwn6n5zk/result.json).

| 관측 결과 | A 29유닛/초 | B 26유닛/초 |
| --- | ---: | ---: |
| 직선 경찰 실측 평균 / 최고 속도, 추격 상태 | 28.24 / 29.00 | 25.74 / 26.00 |
| 직선 도둑 실측 평균 / 최고 속도 | 21.12 / 22.00 | 21.41 / 22.00 |
| 직선 첫 예고 시각 | 1.38초 | 2.21초 |
| 직선 검거 횟수 및 검거 시각 | 5/5, 1.70초 | 5/5, 2.53초 |
| 벽 경로 경찰 실측 평균 / 최고 속도, 추격 상태 | 25.50 / 29.00 | 23.92 / 26.00 |
| 벽 경로 도둑 실측 평균 / 최고 속도 | 14.20 / 34.23 | 14.43 / 34.23 |
| 벽 경로 경찰 추적 해제 | 5/5, 5.52초 | 5/5, 5.43초 |
| 두 경로의 헛손질 합계 | 0회 | 0회 |

속도 단위는 유닛/초이며, 표의 수치는 실행별 측정값의 중앙값이다. 시각은 자동 입력 시작 기준이다. 직선 간격은 0.6초 구간 **10.13 / 11.00**, 1.0초 구간 **7.33 / 9.39**, 1.4초 구간 **4.52 / 7.80유닛** 순이었다. 간격은 0.2초 단위 원본 표본으로 추적했으며, 감옥 순간이동 프레임은 실제 이동과 간격에서 제외했다. 26유닛/초는 직선 검거를 약 0.83초 늦췄다. 이 표본의 벽 경로에서는 두 값 모두 경찰 수색 종료까지 도달했다.

경찰 없는 별도 확인에서 동일 출발점과 테라스 도착 구역으로 지상 우회와 벽 타기·벽 점프를 각각 3회 모두 완주했다. 지상 우회의 중앙값은 **5.72초 / 120.05유닛 / 최고 22.00유닛/초**, 벽 경로는 **2.67초 / 69.91유닛 / 최고 34.23유닛/초**였다. 34는 벽 진행 방향의 내부 속도 상한이고, 실측 수평 속도에는 벽 쪽 접촉 보정 이동이 포함된다. 경로별 이동 시간에는 경로 길이도 반영된다. [경로 비교 원본](Evidence/Raw/E01-routes-ktzu_qpq/result.json), [벽 이동 계산](Assets/Scripts/PlayerMovementPlayground.cs).

| 위치 | 변경과 영향 | 해당 검사 |
| --- | --- | --- |
| [CoreExperienceCourse](Assets/Phase0/Runtime/CoreExperienceCourse.cs), [경찰 추격](Assets/Scripts/PoliceNpc.cs) | Core 호스트 시작 시 29 또는 26을 선택해 평지 직접 추격에 적용 | E01 직선과 벽 추격, 기존 직선 검거 및 라운드 |
| [CoreBalanceProbe](Assets/Phase0/Runtime/CoreBalanceProbe.cs) | 실효값과 시작 위치, 실제 수평 속도·간격, 경찰 상태 전환을 기록 | E01 반복 측정과 동일 테라스 경로 확인 |
| [phase0](tools/phase0.py), [실험 실행기](tools/core_experiment.py) | 빌드 입력과 앱 해시, 런타임 ID, 원본 로그, PASS/실패/시간 초과를 연결 | 판독 자동 검사 6개, 실행 제한 시간 진단 |

Mac 빌드 오류 0개, 조준 4개, Python 검사 11개, 기존 직선 검거, 두 프로세스 라운드·구출 11개와 물건 9개 및 이동 상태 복제가 통과했다. 이동 상태 검사의 첫 실행은 실행기의 종료 조건 때문에 호스트가 먼저 끝날 때 참가자 완료 로그까지 기다리지 못했다. 양쪽 결과를 기다려 재실행했다. 프로세스 제한 시간을 의도적으로 0.01초로 설정한 별도 진단 8건은 모두 `timed_out`으로 기록됐다. [빌드](Evidence/Raw/build-core-experience-20261203-184206.log), [직선 회귀](Evidence/Raw/e01-regression-straight-host.log), [라운드](Evidence/Raw/e01-regression-round-host.log), [물건](Evidence/Raw/e01-regression-items-host.log), [이동 호스트](Evidence/Raw/e01-regression-retry-network-host.log), [이동 참가자](Evidence/Raw/e01-regression-retry-network-client.log), [시간 초과 진단](Evidence/Raw/E01-runner-timeout-hsuckkkw/result.json).

플레이용 B 로비는 UDP 8063에서 실제 평지 추격 26, 예고 중 전진 상한 29 및 960×540 렌더링을 확인했다. [B 로비](Evidence/Raw/local-host-20261203-185104.log).

기존 29유닛/초 설정의 복귀 기준은 원래 Core 앱이나 E01 앱의 기본 시작이다. 사용자 평가에서 A의 속도가 더 적절했고, E02에서 A를 기준으로 삼았다. 표의 자동 결과는 두 지정 경로에서 측정했다.

## Core Experience v2

**시장 골목 통합 프로토타입 구현. 사용자 플레이 검증 대기.** 12월 3일 Daily Start에서 기본 작업 폴더의 v4 및 별도 `codex/movement-playground-v2`의 최신 소스를 확인했다. 후자를 `888f2c3d` 기반의 별도 작업 트리에 복제했다. 기존 B-01, PvP, Movement Playground 씬과 원래 작업 트리 및 앱을 보존했다. [통합 씬](Assets/Scenes/CoreExperienceV2.unity), [Mac 실행과 모드](README.md#core-experience-v2-mac-실행).

- **이동과 맵.** 104×102유닛 골목에 두 지상 루프의 교차점, 벽 타기 양면과 테라스, 작은 옥상, 낮은 보, 경찰 경사로를 연결했다. 기존 공통 입력, 캐릭터 외형과 동작, 발소리, 착지음, 바람, FOV 및 카메라 충돌 처리를 재사용한다. 도둑의 질주 22유닛/초와 경찰의 평지 추격 29유닛/초는 씬에서 독립적으로 조정한다. 벽 경로의 상한은 34유닛/초다. F2는 같은 캐릭터의 표시 시점만 바꾼다.
- **경찰과 물건.** 서버가 마지막 시야와 관측된 진행 방향으로 출구를 한 번 선택한다. 직접 보이는 동안에만 진행 방향으로 짧게 앞을 막는다. 통은 기존 E 집기와 던지기를 쓴다. 첫 지형 충돌을 들으면 충돌 지점으로 움직이고 실제 발견 시 추격으로 바꾼다. 사전 경고의 초반 이후에는 잡는 방향을 고정한다.
- **라운드.** 통합 씬의 기본값은 준비 10초와 수색 75초다. 검거, 구금, 1.2초 E 구출, 3초 보호와 승패는 기존 서버 판정을 사용한다. 다른 씬의 기본 라운드는 준비 60초와 수색 300초다. [기획](GAME_DESIGN.md#core-experience-v2-시험-라운드).
- **이동 자동 검증.** 같은 지상 30유닛 질주에서 v1은 1.60초·20유닛/초, v2 1인칭과 3인칭은 약 1.43초·22유닛/초였다. 벽 교대와 테라스 착지는 5회 표본으로 반복했다. 일반 점프의 공중 가속 제한, 5.3유닛 담장 잡기, 슬라이드 충돌과 착지, 낮은 보 통과, 카메라와 조준을 확인했다. 경찰 없는 모드에서 두 지상 루프의 경유점 18개를 17.87초에 통과했다. [기준 이동](Evidence/Raw/final-movement-a-host.log), [1인칭](Evidence/Raw/final-movement-b-host.log), [3인칭](Evidence/Raw/verified-movement-c-host.log), [동선 및 시점 비교](Evidence/Raw/final-practice-practice-host.log).
- **추격 자동 검증.** 같은 서쪽 길에서 기존 경찰은 도둑이 끝 지점까지 가는 2.89초 동안 검거하지 못했다. 새 경찰은 발견 후 2.35초에 예고와 실제 검거를 완료했다. 다른 시험의 도둑은 벽을 두 번 연결해 34유닛/초로 달리고 테라스에 착지했다. 2.32초 뒤 시야를 끊고 경사로로 내려갔다. 지상 루프 추격에서는 첫 바퀴를 마치기 전에 검거됐다. 경찰은 접근 가능한 고지대 세 곳의 경로를 찾았고 정지한 옥상 도둑을 1.34초에 검거했다. [이전 직선](Evidence/Raw/verified-old-straight-old-host.log), [새 직선](Evidence/Raw/verified-straight-straight-host.log), [벽 경로](Evidence/Raw/verified-wall-loop-host.log), [지상 반복 시도](Evidence/Raw/verified-repeat-host.log).
- **수색과 소리 자동 검증.** 벽 뒤 이동 중 마지막 관측 위치가 고정됐고 수색은 종료됐다. 기존 경찰은 마지막 지점을 확인하고 같은 통 던지기에도 순찰을 유지했다. 새 경찰은 관측된 방향의 출구를 선택했고, 통이 떨어진 지점으로 이동했다. 충돌을 조사할 때는 숨은 도둑을 대상으로 지정하지 않았으며, 실제 시야가 열리자 다시 발견했다. 잡기 예고에 옆으로 질주해 피하면 헛손질과 회복이 나타났다. [기존 경찰](Evidence/Raw/final-round-old-host.log), [통합 라운드](Evidence/Raw/verified-round-host.log).
- **빌드와 회귀.** Unity 6000.3.5f2로 Mac 빌드 오류 0개, 물리 조준 4개, 로컬 두 프로세스 라운드·구출 11개와 물건 9개를 통과했다. 참가자가 실행한 벽 연결, 담장 잡기와 착지, 슬라이드 낮은 충돌체와 서기 복귀를 호스트에서 확인했다. 별도 Mac 앱으로 B-01의 이동·수색·데크 검거, PvP 1대1의 역할·검거·승패를 다시 실행했다. [통합 빌드](Evidence/Raw/build-core-experience-20261203-174244.log), [라운드](Evidence/Raw/verified-round-network-host.log), [물건](Evidence/Raw/verified-items-host.log), [이동 호스트](Evidence/Raw/verified-network-host.log), [이동 참가자](Evidence/Raw/verified-network-client.log), [B-01](Evidence/Raw/verified-b01-host.log), [PvP](Evidence/Raw/final-pvp-host.log).
- **Mac 성능과 시작.** M1 Mac에서 전경 단일 창 960×540, 60fps 제한과 같은 30초 경로를 사용했다. 기존 Movement Playground v2는 평균 59.64fps와 p95 17.34ms, 최종 통합판은 평균 59.67fps와 p95 17.27ms였다. 두 실행 모두 경유점 28개를 지나고 전 프레임이 전경이었다. 두 앱의 종료 로그에 Unity 임시 할당 경고가 남았다. 최종 앱은 로컬 서명 검사를 통과했다. 기본 UDP 7777에서 포트 충돌이 확인돼 기존 창을 유지하고 UDP 8050에서 통합 로비와 렌더링을 열었다. [이전 성능](Evidence/Raw/final-old-performance-host.log), [최종 성능](Evidence/Raw/verified-performance-host.log), [플레이 로비](Evidence/Raw/local-host-20261203-175036.log).
- **실행 자료.** [직선 추격과 벽 경로의 자동 입력 영상](docs/media/core-experience-v2/mac-chase.mp4), [맵 상단](docs/media/core-experience-v2/market-overview.png), [벽 타기](docs/media/core-experience-v2/wall-run.png), [1인칭](docs/media/core-experience-v2/first-person.png), [3인칭](docs/media/core-experience-v2/third-person.png), [출구 수색](docs/media/core-experience-v2/cutoff-search.png), [통 충돌 조사](docs/media/core-experience-v2/tin-investigation.png). 영상은 Mac의 실제 렌더링 창을 약 5초 캡처했다. 음성 트랙은 없다.
- **초기 검증에서 해결한 문제.** 평지 27유닛/초는 직선 끝에 도달했을 때 경고만 나온 경우가 있어 29로 조정했다. 두 프로세스의 슬라이드 검사는 새 감옥에 막히던 시험 위치를 빈 차선으로 옮겨 다시 통과했다. B-01의 첫 재검사에서는 두 번째 준비 시간 전에 실행 한도에 도달했고, 전체 시험을 다시 실행했다.

- **사용자 플레이 확인.** v1의 직접 평가 평균 1.5/5를 비교 기준으로 사용한다. 새 판에서 조작 편안함, 벽에서 벽으로 이동할 때의 쾌감, 잡기 회피와 통 유인의 이해도, 재플레이 의향을 확인한다. Mac 두 장치 간 실제 접속과 장시간 반복 플레이는 미검증이다. [Mac 플레이 방법](README.md#core-experience-v2-mac-실행).

## Movement Playground v2

**구현 및 Mac 자동 검증 완료. 최신판 직접 플레이 확인 대기.** 최종 앱은 `MovementPlaygroundV2Motion.app`이다. 로컬 `codex/movement-playground-v2` HEAD는 `888f2c3dff6e4c271879e01a1253cdc869f77209`이며, 이 실험의 변경분은 작업 트리에 있다. B-01, PvP 및 앞선 비교 앱을 보존했다. [Mac 실행과 조작](README.md#movement-playground-v2-mac-비교), [독립 Unity 씬](Assets/Scenes/MovementPlaygroundV2.unity).

### 구현과 사용자 피드백

- **A·B·C 비교.** 104×102유닛 골목에서 A(v1 1인칭), B(v2 1인칭), C(v2 3인칭)를 같은 지형에서 실행한다. B와 C의 이동은 같다. 평지 질주 상한은 22유닛/초이며, 표시된 벽을 연결하면 최대 34유닛/초까지 가속한다. 따로 마련한 지상 우회로로 NPC도 상층 테라스에 오를 수 있다.
- **슬라이드.** 이전판에서 앉는 것처럼 보였다는 직접 피드백을 받았다. 질주 중 C로 진입하면 관성이 이어지고 한쪽 다리와 손을 뻗는다. 발은 지면을 따라 움직이며, 창이 좁아지면 3인칭 카메라가 몸 쪽으로 당겨진다. [슬라이드 Unity 화면](docs/media/movement-playground-v2/c-slide-followup.png), [당시 자동 검증](Evidence/Raw/playground-slide-final-c.log).
- **점프와 담장.** 공중에서 걷거나 달리는 것처럼 보였다는 직접 피드백을 반영해 상승·하강·착지 자세를 나눴다. 일반 점프에서는 Shift로 공중 질주 가속이 생기지 않는다. 낮은 장애물은 일반 점프로 통과한다. 높은 담장은 공중에서 손이 윗면에 닿고 이동 경로와 착지면이 확보됐을 때 잡고 넘는다. [담장 Unity 화면](docs/media/movement-playground-v2/c-jump-grip.png), [하강 Unity 화면](docs/media/movement-playground-v2/c-jump-fall.png).

### 최종 앱 자동 검증

- **이동과 카메라.** C에서 걷다가 점프한 뒤 Shift를 눌러도 11.00유닛/초를 유지했고 착지 후 지상 질주가 재개됐다. 정지 점프 후 W+Shift의 공중 조향 속도는 5.50유닛/초였다. 낮은 울타리는 일반 점프로, 5.3유닛 담장은 공중 잡기로 넘어 반대편에 착지했다. 벽 연결·상층 착지 5/5회, 슬라이드 22.00→26.44유닛/초 및 입력 해제 후 약 19.8유닛 활주, 낮은 보 통과, 슬라이드 점프, 카메라 충돌·복귀 및 서버 물건 집기·던지기도 통과했다. 같은 앱의 A 이동 회귀도 통과했다. [C 로그](Evidence/Raw/playground-jump-final-c.log), [A 로그](Evidence/Raw/playground-jump-final-a.log).
- **NPC와 네트워크.** Feature Close에서 같은 최종 앱으로 3개 고지대 NavMesh 경로, 실제 시야 차단 뒤 NPC의 수색 전환, 상층 정지 표적 검거를 재확인했다. 한 Mac의 두 독립 프로세스에서 벽 연결 후 위치, 담장 잡기·착지, 슬라이드 자세와 충돌체 복귀를 호스트에서 받았다. [NPC](Evidence/Raw/playground-close-npc.log), [호스트](Evidence/Raw/playground-close-net-host.log), [참가자](Evidence/Raw/playground-close-net-client.log).
- **빌드와 시작.** Unity Mac 빌드 오류 0개, 로컬 앱 서명 검사를 통과했다. 3인칭 자유 이동 창의 UDP 7994 시작 로그를 확인했다. 기본 포트는 UDP 7777이다. [빌드](Evidence/Raw/playground-jump-final-build.log), [3인칭 시작](Evidence/Raw/local-host-20261203-171502.log).

### 직접 플레이에서 남은 확인

- 최초 v1 직접 플레이의 점수는 이동 재미 1/5, 파쿠르 쾌감 1/5, 조작 반응성 3/5, 경찰 회피 쾌감 1/5, 경로 탐색 의향 2/5, 재플레이 의향 1/5였다. v2 중간판에서 받은 슬라이드·공중 동작 피드백은 위 수정에 반영했다.
- 다음은 C에서 낮은 울타리 점프, 오른쪽 **JUMP TO GRAB** 담장, 평지 슬라이드의 접근 타이밍과 조작감을 확인하는 것이다. 이어 B와 C에서 NPC 회피, 카메라 편안함, 효과음 크기와 재플레이 의향을 비교한다. 벽 타기를 공통 능력으로 채택할지는 직접 플레이 후 결정한다.
- 최종 앱의 별도 성능 측정과 기기 간 네트워크 확인은 미검증이다. 로컬 두 프로세스에서는 같은 앱을 사용했다.

### 최초 비교 자료

최초 `MovementPlaygroundV2.app`에서 평지 30유닛 질주 A/B/C는 1.650/1.483/1.483초, 장애물 두 번은 2.194/1.700/1.701초였다. 당시 M1 MacBook Air의 전경 960×540에서 동일한 지상 경로를 각 30초씩 측정한 결과는 A 59.70fps/p95 17.22ms, B 59.70fps/17.27ms, C 59.65fps/17.26ms였다. [15초 비교 영상](docs/media/movement-playground-v2/abc-wall-slide.mp4), [전체 블록아웃](docs/media/movement-playground-v2/playground-overview.png), [A 성능](Evidence/Raw/playground-performance-a.log), [B 성능](Evidence/Raw/playground-performance-b.log), [C 성능](Evidence/Raw/playground-performance-c.log).

## Player Experience v1

- **기준과 보존.** Daily Start에서 `codex/pvp-ai-player-p1`의 기준 `888f2c3d`와 미공유 경로 87개를 확인했다. 기존 작업 트리와 앱은 보존했다. B-01 및 PvP 씬은 원본과 해시가 일치한다.
- **구현.** 같은 B-01 앱에서 기준 이동과 개선판을 고를 수 있다. 개선판은 지상 가속·감속과 반대 방향 제동을 조정하고, 공중에서 속도가 계속 쌓이지 않도록 제어한다. 검증된 파쿠르 충돌 경로를 따라 구간 사이 정지를 줄이고, 착지 뒤 접근 속도의 일부를 이어간다. 시선 보정, 착지 카메라 움직임과 짧은 로컬 효과음을 적용했다. 질주 중 C 슬라이드는 진입 속도에서 감속하며, 낮은 보 아래에서 시간이 끝나면 천장을 벗어날 때까지 낮은 자세로 움직인다. 기존 공통 입력과 소유자 이동 구조를 사용하며 서버는 평소 검거 거리와 시야로 판정한다. [Mac 실행과 조작](README.md#player-experience-v1-mac-비교).
- **같은 장소 자동 비교.** 걷기에서 18유닛/초까지 0.117→0.083초, 방향 반전 0.083→0.117초, 키를 뗀 뒤 정지 0.239→0.136초다. 두 번의 연속 오르기는 1.783→1.601초였고 첫 착지의 수평 속도는 6.50→13.00유닛/초였다. 두 프로필의 점프·공중 조향·착지, 개선판의 보 통과·천장 확인·고정 기둥 충돌, 엄폐로 인한 NPC 수색 전환과 슬라이드 중 서버 구금을 확인했다. [기준판 로그](Evidence/Raw/experience-background-course-baseline.log), [개선판 로그](Evidence/Raw/experience-background-course-v1.log).
- **NPC와 네트워크 회귀.** B-01 전체 추격 검사에서 산책로·터널·연속 파쿠르, NPC 시야 차단, 지상 및 데크 검거를 통과했다. 두 Mac 프로세스에서 파쿠르 착지와 슬라이드 자세, 보를 통과한 위치, 일어서기 상태를 호스트가 받았다. 라운드·아이템·구출을 포함해 13개 확인을 통과했다. 별도로 재빌드한 PvP 1대1의 역할 교대와 공통 입력 회귀도 통과했다. [NPC](Evidence/Raw/experience-confirmed-npc-v1.log), [호스트](Evidence/Raw/experience-confirmed-round-host.log), [참가자](Evidence/Raw/experience-confirmed-round-client.log), [PvP 회귀](Evidence/Raw/pvp-experience-regression-host.log).
- **M1 Mac 성능.** 같은 B-01 경로에서 전경 960×540 창, 60fps 상한으로 각각 45초를 측정했다. 기준판은 평균 59.7fps와 p95 17.2ms, 개선판은 평균 59.6fps와 p95 17.4ms였다. 두 표본은 모두 전경이며 각각 경유지 19곳을 통과했다. 공통 입력을 사용한 질주 경로의 표본이다. [기준판](Evidence/Raw/experience-settled-performance-baseline.log), [개선판](Evidence/Raw/experience-settled-performance-v1.log).
- **Unity 화면.** [같은 카메라 기준판](docs/media/player-experience-v1/baseline-beam-approach.png), [같은 카메라 개선판](docs/media/player-experience-v1/v1-beam-approach.png), [보 앞에서 멈춘 기준판](docs/media/player-experience-v1/baseline-beam-blocked.png), [슬라이드 중 1인칭](docs/media/player-experience-v1/v1-slide.png), [연속 파쿠르 착지](docs/media/player-experience-v1/v1-parkour-landing.png), [NPC 수색 전환](docs/media/player-experience-v1/v1-npc-search.png).
- **사용자 플레이 확인.** B-01 v1을 직접 플레이한 결과 이동 재미와 파쿠르 쾌감은 각각 1/5, 조작 반응성은 3/5였다. 상세 평가는 위 Movement Playground v2에 기록했다. [빌드](Evidence/Raw/build-player-experience-20261203-154535.log), [당시 연습 시작 로그](Evidence/Raw/local-host-20261203-155411.log), [비교 실행](README.md#player-experience-v1-mac-비교).

## PvP 및 AI 플레이어 P1

- **기준과 보존.** Daily Start에서 GitHub의 `codex/chase-vertical-neighborhood` HEAD `888f2c3d`와 로컬 `codex/pvp-prototype-v01`에서 진행한 PvP 소스·검증을 확인했다. 새 로컬 `codex/pvp-ai-player-p1` 작업 트리로 분리했다. PvP와 B-01 씬의 파일 해시는 원래 작업 트리와 일치한다.
- **공통 제어.** 사람 입력과 대체 입력이 `ICharacterInputSource`로 `CharacterInputFrame`을 공급한다. 소유 캐릭터의 `PlayerMovement`가 프레임당 한 번 읽고, 이동·질주·조준·점프·파쿠르와 `PlayerInteraction`의 집기·회전·던지기, F 검거와 E 구출이 같은 입력을 처리한다. 물건, 역할, 검거·구출과 승패는 기존 서버 판정을 쓴다. [공통 입력](Assets/Scripts/CharacterInputFrame.cs), [조작과 교대](README.md#pvp-prototype-v01-실행).
- **Mac 자동 검증.** Unity Mac 빌드가 오류 0개로 끝났다. 1대1에서 6개 검사가 통과했다. 공통 입력으로 움직임·조준·질주·검거를 실행하고, 준비 중 움직임·검거 제한, 경찰·도둑 교대 후 재시작, 구금 동기화와 양팀 승리를 확인했다. 1대3에서 6개 검사가 통과했다. 독립 프로세스 4개에서 다른 클라이언트의 데크 파쿠르 착지를 호스트가 받았고 경찰의 구출 요청은 거부됐으며 도둑의 E 구출과 3초 보호를 확인했다. 같은 Mac에서 실제 LAN IPv4 주소로 실행한 1대1도 통과했다. 자동 시험은 라운드 시간을 단축했다. 테스트 앱은 준비 60초와 수색 300초, 자동 석방 없음이 기본이다. [빌드](Evidence/Raw/build-pvp-20261202-173255.log), [1대1](Evidence/Raw/pvp-p1-verification-1v1-host.log), [1대3](Evidence/Raw/pvp-p1-verification-1v3-host.log), [LAN 호스트](Evidence/Raw/pvp-p1-verification-lan-host.log), [LAN 참가자](Evidence/Raw/pvp-p1-verification-lan-client-1.log).
- **기존 B-01 회귀.** 동일 작업 트리에서 별도로 빌드한 B-01의 NPC 추격·검거와 파쿠르가 통과했다. 첫 실행에선 프레임이 급락해 산책로 측정 지점을 건너뛰었으며 순차 실행에선 89유닛 동선을 통과했다. 두 프로세스의 물건 상호작용 9건에서 E 집기·던지기, 동시 집기, 물건 권한과 벽에 막혔을 때의 자동 드롭을 확인했다. 라운드 시험이 원격 캐릭터 생성 전에 진행되던 문제는 시험 코드에서 생성 확인을 추가해 해결했다. 재빌드 후 두 프로세스의 라운드 시험 12건이 통과했다. [최종 B-01 빌드](Evidence/Raw/build-boramae-20261202-182109.log), [NPC 회귀](Evidence/Raw/p1-b01-npc-retry.log), [물건 회귀](Evidence/Raw/p1-b01-items-retry-host.log), [라운드 회귀](Evidence/Raw/p1-b01-round-spawn-ready-host.log).
- **사용자 플레이 검증 보류.** 12월 2일 Mac 호스트·참가자 창의 Metal 렌더링과 UDP 7980 연결, ZIP 무결성을 확인했다. 동생의 실제 장치는 Windows로 확인돼 기기 간 플레이를 보류했다. [이전 작업의 Mac 앱 ZIP](../pvp-ai-p1/Builds/Mac/PvpPrototypeV01-LAN-Mac.zip), [호스트](Evidence/Raw/local-host-20261202-180345.log), [참가자](Evidence/Raw/local-client-20261202-180503.log), [Mac 플레이와 LAN 실행](README.md#같은-lan의-mac에서-접속).
- **다음 AI 제약.** 이 단계는 이미 소유되어 플레이 중인 캐릭터의 입력 교체까지다. 서버 소유 봇을 별도의 슬롯으로 등록하고 로컬 카메라 없이 실행하는 수명 주기, 센서와 행동 결정은 후속 작업이다. [입력 계약과 제약](README.md#다음-ai-플레이어에서-쓸-입력).

## PvP Prototype v0.1

- **작업 기준.** Daily Start에서 기존 공유 HEAD `888f2c3`와 B-01 미커밋 상태를 확인했다. `codex/pvp-prototype-v01`의 별도 작업 트리에 최신 로컬 소스를 복제했다. 원래 작업 트리의 B-01 씬, 생성 앱, 자동 검증과 사용자 플레이 로그를 보존했다.
- **역할과 라운드.** 1로 경찰, 2로 도둑, 0으로 선택을 비운다. 서버가 경찰 1명과 도둑 1~3명을 확인하고 호스트 Enter로 시작한다. 준비 60초에는 경찰 이동을 막고, 수색은 300초다. 경찰의 F는 서버가 역할, 거리, 방향, 높이와 시야 및 재사용 시간으로 판정한다. 도둑은 기존 아이템, 파쿠르, 감옥 양쪽 E 구출을 쓴다. 경찰의 물건과 구출 요청은 서버에서 거부한다.
- **독립 맵.** 340×280유닛 씬에 놀이터, 숲길, 골목, 두 입구 건물과 감옥을 연결했다. 양쪽 팀이 데크의 기존 파쿠르를 쓴다. [PvP 씬](Assets/Scenes/PvpPrototypeV01.unity).
- **호스트 로그.** `PVP_EVENT` JSON에 최초 조준 방향 내 시야 확보, 추격 시작·종료와 지속 시간, 서버 검거·구출, 구역 체류, 소유자가 보고한 파쿠르 완료를 남긴다. 시야와 추격은 서버의 기하 표본이다. [접속과 로그 안내](README.md#pvp-prototype-v01-실행).
- **Mac 자동 검증.** 최종 빌드 오류 0개. 1대1의 클라이언트 경찰과 1대3의 호스트 경찰 모두 실제 입력으로 이동하고 F로 검거했다. 담 너머 검거와 도둑의 검거 요청을 서버에서 거부했다. 도둑의 E 집기와 검거 때 드롭, 네 프로세스에서의 E 구출과 3초 재검거 보호, 양팀 승리와 역할을 유지하는 재시작을 확인했다. 테스트 시간은 준비 3초, 수색 90초, 도둑 승리 재시작 수색 1.5초다. 네 프로세스에서 숲길, 골목, 건물 내부와 감옥으로 걸었고 데크 파쿠르를 복제했다. 로그 JSON의 요청 이벤트 8종도 파싱했다. [최종 빌드](Evidence/Raw/build-pvp-20261202-165847.log), [1대1](Evidence/Raw/pvp-release-1v1-host.log), [1대3](Evidence/Raw/pvp-release-1v3-host.log).
- **호환과 접속.** 이 작업 트리에서 별도로 빌드한 B-01 NPC 추격·검거 회귀가 통과했다. 같은 Mac의 비루프백 LAN IPv4 주소로 다른 프로세스를 연결한 1대1도 통과했다. Windows 빌드 명령은 현재 설치에 Windows Build Support가 없어 모듈 검사에서 멈췄다. Relay 프로젝트 연결 요건과 공식 요금을 README에 정리했다. 실제 두 기기 LAN, 외부 Relay, Windows 실행과 친구 직접 플레이는 후속 검증 범위다. [B-01 NPC 회귀](Evidence/Raw/pvp-npc-b01-regression.log), [LAN 호스트](Evidence/Raw/pvp-release-lan-host.log), [LAN 클라이언트](Evidence/Raw/pvp-release-lan-client-1.log), [Windows와 Relay 절차](README.md#같은-lan의-mac에서-접속).
- **플레이 준비 완료.** UDP 7970에서 Mac 호스트와 클라이언트 창을 열고 연결과 렌더링을 확인했다. 한 창에서 1, 다른 창에서 2를 눌러 역할을 선택하고 호스트 Enter로 기본 60초 준비 라운드를 시작한다. [호스트](Evidence/Raw/local-host-20261202-170046.log), [클라이언트](Evidence/Raw/local-client-20261202-170052.log).

## B-01 Unity 화면 검토

12월 2일 Mac용 Unity 개발 빌드에서 풍경놀이터 140×112유닛 구간을 캡처했다. 상단뷰에서 산책로, 주황 터널, 상층 데크와 경찰 접근 경사로의 배치를 볼 수 있다. [리뷰 이미지 폴더](docs/media/boramae-b01/) · [맵 상단뷰](docs/media/boramae-b01/map-overview.png)

![보라매공원 B-01 데크와 터널 아트 샘플](docs/media/boramae-b01/art-sample.png)

- **동일 카메라 비교** — [블록아웃](docs/media/boramae-b01/blockout.png) · [아트 샘플](docs/media/boramae-b01/art-sample.png)
- **실제 1인칭 화면** — [놀이터](docs/media/boramae-b01/playground-first-person.png) · [터널 내부](docs/media/boramae-b01/tunnel-first-person.png) · [상층 데크](docs/media/boramae-b01/deck-first-person.png)

## 보라매공원 B-01 풍경놀이터

- **범위.** 12월 2일 Daily Start에서 공유 기준 `79db8bb`와 게임 코드 기준 `1c81a45`, 로컬 A-01 작업을 확인했다. B-01은 340×280유닛 후보의 남서쪽 풍경놀이터와 공용 가로 연결을 140×112유닛 독립 씬으로 구현했다. 북쪽 산책로, 주황 터널, 두 언덕, 낮은 턱에서 암석과 8.3유닛 데크까지 이어지는 파쿠르, 계단, 경찰 우회 경사로와 화단을 배치했다. 실제 풍경놀이터의 지형과 터널에서 출발해 게임 동선에 맞춰 위치와 비율을 잡았다. [Figma 설계](https://www.figma.com/design/Xd4FMBr652zCw4IsZ3OKUf?node-id=11-87), [서울시 풍경놀이터 소개](https://mediahub.seoul.go.kr/archives/2011397), [Unity 씬](Assets/Scenes/BoramaeParkB01.unity).
- **아트.** 블록아웃과 아트 샘플은 같은 충돌 지형을 사용한다. 청록 데크 외곽, 주황 아치, 밝은 콘크리트, 녹지와 조명으로 길과 시설을 구분했다. 베벨과 층을 나눈 데크 단면, 면을 나눈 언덕과 수목은 Unity 메시로 제작했다. 기존 CC0 미끄럼틀과 재질 일부를 재사용했다. Mac에서 기본은 아트 표시이며 `--b01-blockout`으로 블록아웃을 표시한다. [Mac 실행](README.md#보라매공원-b-01-풍경놀이터-실행)
- **이동과 경찰 자동 검증.** 최종 Mac 빌드는 오류 0개다. 실제 렌더링 창에서 공용 가로 89유닛 4.74초, 터널 43유닛 2.45초, 낮은 턱 점프와 암석·데크 연속 오르기 3.37초를 기록했다. 상층 착지와 계단의 지면 연결을 확인했다. 터널 셸로 경찰 시야가 끊겼을 때 수색과 추격 해제를 확인했고, 오래 노출된 길에서는 경찰이 도둑과의 간격을 16.98→15.15유닛으로 좁혔다. 순찰 14곳과 고지대 4곳, 감옥 양쪽에 NavMesh 경로가 있다. 경찰이 실제 추격에서 우회 램프로 데크 높이 8.42까지 올랐고, 정지 표적은 12초 안에 검거하지 못했다. A-01에서도 관찰한 이 검거 조건은 사용자 플레이와 함께 재확인 대상이다. [최종 B-01 실행](Evidence/Raw/local-host-20261202-152729.log), [빌드](Evidence/Raw/build-boramae-20261202-152627.log).
- **회귀.** 최종 B-01 앱으로 두 로컬 프로세스에서 라운드·구출 11항목과 물건 9항목을 통과했다. 첫 라운드 재현에서 남아 있던 순찰 경로가 경찰을 움직여 터널 시야 차단 시험을 방해했다. 자동 시험에서 워프 후 경로를 지우고 정지 배치를 한 뒤 재검증했다. 보존한 기존 놀이터 앱의 추격 회귀 9항목도 다시 통과했다. [B-01 라운드 호스트](Evidence/Raw/b01-round-host.log), [라운드 클라이언트](Evidence/Raw/b01-round-client.log), [물건 호스트](Evidence/Raw/b01-items-host.log), [기존 추격](Evidence/Raw/b01-regression-legacy-pursuit.log).
- **화면.** 같은 카메라 구도의 블록아웃과 아트, 맵 상단뷰 및 실제 1인칭 캡처를 [B-01 리뷰 화면](#b-01-unity-화면-검토)에 정리했다.

- **M1 성능.** Mac 단일 전경 창, 960×540, 60fps 제한에서 45초씩 측정했다. 같은 W/S 입력에서 A-01은 평균 59.5fps와 p95 17.3ms, B-01은 59.5fps와 17.4ms였다. 두 앱 모두 412.0유닛을 이동하며 2,677프레임을 전경에서 렌더링했다. B-01 아트 표시의 실제 공원 순환 입력은 891.0유닛과 경유점 19회, 평균 59.3fps와 p95 17.6ms, 전경 2,669/2,669프레임이었다. 포커스를 잃은 두 첫 표본은 제외했다. 이 표본은 자동 이동이며 준비 중 단일 창 조건이다. [A-01 동일 입력](Evidence/Raw/b01-perf-A01-matched-2.log), [B-01 동일 입력](Evidence/Raw/b01-perf-B01-matched-2.log), [B-01 공원 순환](Evidence/Raw/b01-perf-B01-tour-1.log).
- **첫 아트 샘플의 플레이 로비.** `BoramaeParkB01.app`을 포트 7777과 준비 20초로 열고 호스트 연결 및 렌더링을 확인했다. Enter를 눌러 시작한다. 터널 입구와 각 도주로가 처음에도 읽히는지, 낮은 턱 점프와 연속 착지의 조작감, 데크 위 추격 압박이 사용자 확인 대상이다. 로컬 작업 트리에 기록과 앱이 있다. [플레이 로비](Evidence/Raw/local-host-20261202-153432.log), [Mac 실행](README.md#보라매공원-b-01-풍경놀이터-실행).


### B-01 플레이 피드백 후 검거와 높은 담

- **사용자 피드백과 구현.** 경고음 직후 옆으로 피하면 경찰 추격의 긴장감이 약하고 높은 담에서 점프와 파쿠르가 이어지길 원했다. 기존 B-01 앱을 다시 실행해 데크 위 정지 표적의 검거 누락을 확인했다. 추가 진단에서 경찰이 돌진 시작 시 이미 정지 표적을 1.399유닛 지나쳤으며, 시야와 접촉 가능 높이는 유효했다. 예고 초반 조준 보정, 돌진 첫 프레임 검사, 몸이 겹치는 경우의 접촉 판정, 검거 즉시 이동 종료를 적용했다. 점프 상승 중 Space를 유지하거나 다시 누르면 도달 가능한 높은 모서리를 잡는다. [기존 앱 재현](Evidence/Raw/local-host-20261202-154249.log), [데크 진단](Evidence/Raw/b01-feedback-deck-diagnostic-7942.log).
- **두 프로세스 자동 검증.** `BoramaeParkB01Playtest.app` 빌드 오류 0개. 클라이언트 소유 캐릭터가 8.3유닛 벽을 올랐고 호스트와 착지 위치가 일치했다. 실제 경찰 검거 후 물건 드롭과 구금, 구출과 라운드 결과를 포함해 12항목을 통과했다. 별도 물건 회귀 9항목도 통과했다. [최종 빌드](Evidence/Raw/build-boramae-20261202-155259.log), [라운드 호스트](Evidence/Raw/b01-feedback-round-host.log), [라운드 클라이언트](Evidence/Raw/b01-feedback-round-client.log), [물건 호스트](Evidence/Raw/b01-feedback-items-host.log).

- **렌더링 자동 검증.** 경찰은 짧은 초반 옆걸음을 따라 첫 돌진에서 검거했다. 방향 고정 뒤 옆으로 전력질주한 사례는 탈출했다. 경찰이 경사로를 통해 데크에 올라 정지 표적을 첫 돌진에서 검거했다. 8.3유닛 데크 벽을 바닥에서 점프해 올랐고, 터널 출구의 6.4유닛 담을 넘어 반대편에 착지했다. 낮은 턱 일반 점프, 암석과 데크 연속 오르기, 터널 수색 전환도 다시 통과했다. [렌더링 실행](Evidence/Raw/b01-feedback-render.log).
- **첫 수정본 플레이.** 기본 포트 7777, 준비 20초, 960×540으로 열었다. 사용자 플레이에서 멈춰 있다가 경고음을 듣고 움직여도 피할 수 있다는 피드백이 이어졌다. 후속 타이밍 조정 결과는 아래에 기록했다. [플레이 로비](Evidence/Raw/local-host-20261202-155533.log).


### B-01 검거 타이밍 단축

- **사용자 피드백과 수정.** 멈춰 있다가 경고음을 듣고 움직여도 빠져나갈 수 있다는 피드백을 받았다. 경고를 0.40초에서 0.22초로 줄이고 돌진 속도를 초당 31에서 39유닛으로 올렸다. 돌진은 0.22초여서 이동 거리는 약 8.6유닛이다. 세 음 경고를 약 0.17초로 압축했다. [Mac 빌드](Evidence/Raw/build-boramae-20261202-160035.log).
- **실제 앱 자동 검증.** 이전 렌더링 시험에서는 230ms 뒤 옆으로 전력질주해 빠져나갔다. 같은 출발 위치로 새 앱을 실행하니 첫 돌진에서 경고 후 242ms에 구금했다. 이 프레임에서 예정한 옆달리기 입력은 아직 전송 전이었다. 데크 정지 표적 검거와 터널 시야 차단을 재확인했다. 두 프로세스에서 라운드·구출을 포함한 12항목, 물건 9항목이 통과했다. [이전 타이밍](Evidence/Raw/b01-feedback-render.log), [새 렌더링 실행](Evidence/Raw/b01-quick-grab-render.log), [라운드 호스트](Evidence/Raw/b01-quick-grab-round-host.log), [물건 호스트](Evidence/Raw/b01-quick-grab-items-host.log).
- **사용자 플레이 확인 및 마감.** `BoramaeParkB01QuickGrab.app`을 포트 7788, 준비 20초로 실행했다. 사용자는 직접 플레이한 뒤 “오 이제 거의 못피한다”라고 확인했다. 해당 플레이 로그에 실제 검거와 경찰 승리가 기록됐다. 현재 타이밍으로 이번 작업을 마감한다. 미리 경로를 바꿀 때의 회피 여지, 높은 담 조작감과 친구 여러 명이 함께하는 실전 라운드의 밸런스는 후속 플레이 확인 범위다. [사용자 플레이 앱 로그](Evidence/Raw/local-host-20261202-160455.log), [실행과 조작](README.md#보라매공원-b-01-풍경놀이터-실행).

## 도란마을 A-01 레벨 디자인 시뮬레이션

- **독립 블록아웃.** 로컬 `codex/chase-vertical-neighborhood`에서 공유 기준 `79db8bb`, 게임 소스 `1c81a45`와 이후 로컬 경사로 보정을 확인했다. 메인 맵과 기존 추격 씬 및 앱을 보존했다. 별도 160×120유닛 씬에 중앙 어린이공원, 서쪽 적벽 주택 골목, 동쪽 지붕과 테라스를 배치했다. 남쪽 광장에서 세 길이 갈라지고 북쪽 광장에서 합쳐진다. 기존 이동, 파쿠르, 경찰 AI와 라운드 시스템을 재사용한다. [Unity 씬](Assets/Scenes/DoranVillageA01.unity), [Mac 실행 및 편집](README.md#도란마을-a-01-레벨-디자인-테스트).
- **렌더링 자동 입력 실측.** 같은 남쪽 광장과 북쪽 광장 기준으로 공원 직선 4.56초, 적벽 골목 8.85초, 옥상 11.63초를 기록했다. 공원은 85유닛, 골목은 굽은 경유지를 따라 146.3유닛이다. 옥상은 울타리 넘기, 화단과 지붕 오르기, 테라스 계단을 연속으로 통과했다. 초기 계단은 개별 단의 충돌체에서 오르막 입력이 막혔다. 계단 외형에 연속된 충돌면을 붙인 뒤 점프 없이 양방향으로 이동했다. [최종 렌더링 실행](Evidence/Raw/local-host-20261202-134859.log), [초기 계단 재현](Evidence/Raw/local-host-20261202-134343.log).
- **경찰 접근과 시야.** 최종 빌드는 오류 0개였다. 렌더링 실행 중 포커스를 잃어 추격 입력이 멈춘 구간은 같은 앱의 무화면 자동 입력으로 재검증했다. 공원에서 경찰과 달리는 도둑 사이 간격이 17.08→15.24유닛으로 줄었다. 적벽 골목에서는 담장이 시야를 끊어 경찰이 수색으로 전환한 뒤 추적을 해제했다. NavMesh에서 순찰 15개 지점, 주요 고지대 3곳, 감옥 양쪽 접근을 확인했다. 순찰 한 바퀴는 484.5유닛이다. [빌드](Evidence/Raw/doran-a01-final-build.log), [최종 자동 검사](Evidence/Raw/local-host-20261202-135016.log).
- **플레이와 승인 대기.** 지붕과 테라스를 한 충돌면으로 이은 뒤에도 경찰은 동쪽 경사로로 지붕의 정지 표적 위치까지 접근했으나 14초 시험 동안 검거하지 못했다. 지붕이 추격 선택지로 작동하는지와 해당 정지 지점의 검거 문제를 직접 플레이에서 확인한다. 메인 맵에 반영할 범위는 그 결과와 설계 승인 이후 결정한다.
- **화면.** Unity 직교 카메라 상단뷰는 1440×1080이다. 노랑은 공원, 초록은 골목, 하늘색은 옥상 경로다. 실제 플레이어 카메라 화면 3장을 같은 앱에서 캡처했다. [상단뷰](Evidence/Raw/doran-a01-overhead.png), [공원](Evidence/Raw/doran-a01-park.png), [골목](Evidence/Raw/doran-a01-alley.png), [옥상](Evidence/Raw/doran-a01-rooftop.png).

### 도란마을 A-01 미끄럼틀과 연속 벽 오르기

- **사용자 피드백과 수정.** 미끄럼틀을 통과하는 문제와 낮은 턱에 파쿠르가 붙는 동작을 보고받았다. A-01 전용으로 미끄럼틀 외형을 따라 충돌 메시를 만들어 플레이어와 경찰 NavMesh에 연결하고 공원 직선에서 비켜 배치했다. 옥상 길의 낮은 턱은 1.45유닛, 옆 상자는 1.65유닛으로 두었다. 파란 담장은 4.7유닛, 적벽 옥상은 9.4유닛이며 첫 담장 착지점에서 다음 면을 곧바로 잡을 수 있는 간격이다. 높이에 맞춰 경찰 경사로와 테라스 계단도 조정했다.
- **자동 검증.** 최종 Mac 빌드 오류 0개. 초기 미끄럼틀 원본 메시가 런타임 NavMesh에서 제외돼 A-01에서 읽을 수 있는 동일 형상의 충돌 메시를 만들었다. 최종 앱에서 W 입력으로 미끄럼틀에 걸리고, 낮은 턱은 파쿠르 안내 없이 Space 일반 점프로 넘었다. 첫 담장에 착지한 위치에서 별도 이동 없이 다음 Space로 두 번째 담장을 탔다. 공원, 골목, 옥상 길과 계단 회귀를 통과했고 경찰은 높아진 옥상까지 접근했다. 이전에 보고한 옥상 정지 표적은 이번 14초 시험에서도 검거되지 않았다. [빌드](Evidence/Raw/doran-a01-parkour-final-build.log), [렌더링 자동 입력](Evidence/Raw/local-host-20261202-140506.log), [연속 오르기 화면](Evidence/Raw/doran-a01-wall-chain.png).
- **플레이 재확인 대기.** 수정 앱 `Builds/Mac/DoranVillageA01Parkour.app`을 준비 시간 20초로 열었다. 실제 플레이에서 높은 벽을 이어서 오르는 타이밍과 낮은 턱의 조작감을 확인한다. [Mac 실행](README.md#도란마을-a-01-레벨-디자인-테스트), [플레이용 로비](Evidence/Raw/local-host-20261202-140623.log).

## Neighborhood Prototype P1

**메인 동네 블록아웃 구현과 Mac 자동 검증 통과. 사용자 플레이 검증 대기.** 로컬 `codex/chase-vertical-neighborhood`의 공유 기준은 `79db8bb`, 이전 검증 게임 코드 기준은 `1c81a45`다. P1은 이 작업 트리의 로컬 변경이다. 기존 추격 씬과 앱, 기본 작업 폴더의 v4 변경은 보존했다.

- **기존 맵 조사.** 바닥은 84×70유닛이고, 8개 순찰 지점의 NavMesh 한 바퀴는 446.9유닛이다. 순찰 속도 5를 적용하면 약 89초다. 앞선 12월 2일 자동 입력에서 W/S 왕복 45초 동안 404.7유닛을 이동했다. 놀이터 엄폐물과 기존 중앙 벽은 시야를 끊고, 주요 고지대 8곳에는 경찰 접근로가 있다. 기존 테라스는 점프 없이 오를 수 있고 경찰도 실제 경사면을 따라 올라갔다. [기존 맵 경로 실측](Evidence/Raw/main-neighborhood-scene-final.log), [이전 이동](Evidence/Raw/local-host-20261202-013159.log), [이전 추격](Evidence/Raw/local-host-20261202-114959.log).
- **구현.** Work 연구의 340×280 후보를 참고하고 경찰 한 명의 순찰 속도 5, 발견 거리 26, 도둑 질주 20에 맞춰 첫 블록아웃을 136×112유닛으로 잡았다. 놀이터와 주택 골목에서 동쪽으로 가면 지상 도로, 시야를 가리는 통로, 울타리 → 데크 → 지붕의 파쿠르로 갈라진다. 세 길은 북쪽에서 합쳐져 감옥으로 이어진다. 추가한 고지대 2곳에는 기존 테라스와 같은 형태의 속이 찬 경찰 경사로가 있다. 상가와 학교는 북쪽에 외곽 구획을 잡았다. 기존 60초 준비, 300초 생존, 구금과 수동 구출 규칙을 재사용한다. [새 씬](Assets/Scenes/MainNeighborhood.unity), [플레이 방법](README.md#메인-동네-맵-p1-실행).
- **Mac 단일 창 자동 검증.** 같은 갈림길에서 같은 출구까지 도로 4.37초, 은신 통로 3.27초, 울타리 넘기와 두 번 오르기 7.25초를 기록했다. 파쿠르 시간은 화면 캡처 대기 0.4초를 포함한다. 출구에서 서쪽 구출 발판까지 실제 입력으로 6.52초에 도달했다. 통로 진입 후 경찰이 추격에서 수색으로 바뀌고 추적을 해제했다. 경사로 북쪽에 배치한 경찰이 지붕으로 직접 올라 2.20초에 정지한 도둑을 검거했다. [실행 로그](Evidence/Raw/local-host-20261202-122120.log), [뒷마당 화면](Evidence/Raw/main-neighborhood-yard.png).
- **순찰과 고지대 접근.** 새 순찰 21개 지점의 연속 구간과 고지대 10곳, 감옥 양쪽의 구출·석방 지점이 연결됐다. 경로 합계는 801.6유닛이며 5유닛/초로 환산한 순찰은 약 160초다. 실제 라운드의 순찰 간격은 추격과 수색에 따라 달라진다. [NavMesh 검사와 실제 추격 로그](Evidence/Raw/local-host-20261202-122120.log).
- **빌드와 두 프로세스 자동 회귀.** 최종 앱은 빌드 오류 0개, 물리 조준 4개, 라운드 11개, 물건 회귀 9개를 통과했다. 양쪽 감옥 접근과 동쪽 울타리 파쿠르, 검거와 아이템 드롭, 1.2초 구출과 보호, 승패와 재시작을 확인했다. 초기 시험에서 클라이언트 기동이 늦었고, 마감 시각을 비교하는 검사 메시지는 정확한 값을 전달하도록 라운드의 바이너리 직렬화를 재사용했다. 이후 두 프로세스로 재검증했다. 최종 앱의 기본 포트 7777 로비와 렌더링 시작도 확인했다. [최종 빌드](Evidence/Raw/build-neighborhood-20261202-122353.log), [라운드 호스트](Evidence/Raw/main-neighborhood-peer-round-host.log), [라운드 클라이언트](Evidence/Raw/main-neighborhood-peer-round-client.log), [물건 호스트](Evidence/Raw/main-neighborhood-peer-items-host.log), [물건 클라이언트](Evidence/Raw/main-neighborhood-peer-items-client.log), [플레이용 로비](Evidence/Raw/local-host-20261202-122607.log).
- **사용자 확인 대기.** 외길처럼 느껴지는 구간, 경찰에게 쫓길 때 세 길을 고르게 되는지, 지붕에서 체류할 때의 위협과 감옥 구출 동선은 플레이로 확인한다. 이 빌드의 피드백을 받은 뒤 P2를 시작한다.

### 메인 맵 경사로 접합부 보정

- **사용자 피드백과 재현.** 12월 2일 20초 준비로 실행한 메인 맵에서 사용자가 오르막 끝에 걸리고 일부는 통과할 수 없다고 보고했다. 플레이 로그에서 코트 경사로 상단에 머문 위치를 확인했다. 수정 전 빌드에 W와 W+Shift를 넣었을 때 10곳 중 7곳에서 양쪽 조건이 모두 막혔다. 코트는 W를 3.20초 입력해도 x=19.26에서 더 진행하지 못했다. [사용자 실행](Evidence/Raw/local-host-20261202-122758.log), [수정 전 자동 재현](Evidence/Raw/main-neighborhood-ramps-before.log).
- **구현.** 메인 맵에서 직선 경사판 7곳과 뒷마당 경사로 2곳을 속이 찬 메시로 구성했다. 발판 약 2유닛 전부터 같은 높이의 평평한 면으로 바뀐다. 주황 담장 쪽 입구는 중앙 벽 옆으로 옮겼다. 이전에 보정한 놀이터 테라스도 같은 시험에 포함했다.
- **자동 검증 및 사용자 재확인 대기.** Mac 자동 입력으로 10곳의 중앙 걷기와 중심에서 0.55유닛 벗어난 달리기를 확인했다. 20개 조건 모두 Space를 쓰지 않고 통과했으며, 코트는 W로 1.60초 만에 x=16.05에 도달했다. 초기 내리막 시험은 정지 목표를 넘겨 실패했다. 지상 착지와 북쪽 길 연결을 검사하도록 수정한 뒤 메인 맵 7항목을 모두 통과했다. 새 순찰 21개 지점과 고지대 10곳이 연결됐고, 순찰 경로 819.4유닛은 속도 5 기준 약 164초다. 두 프로세스 라운드 11개와 물건 9개도 통과했다. 수정 앱은 `Builds/Mac/MainNeighborhoodRamps.app`이며 기존 창은 이전 앱을 실행 중이다. [최종 빌드](Evidence/Raw/main-neighborhood-ramps-verified-build.log), [오르막](Evidence/Raw/local-host-20261202-124124.log), [메인 맵](Evidence/Raw/main-neighborhood-ramps-verified-p1.log), [라운드](Evidence/Raw/main-neighborhood-ramps-round-host.log), [물건](Evidence/Raw/main-neighborhood-ramps-items-host.log).

## 놀이터 테라스 경사로 보정

- **사용자 플레이와 재현.** 12월 2일 사용자가 경사로 옆을 경찰이 통과하는 경우와 오르막 끝에서 점프가 필요한 문제를 보고했다. 기존 빌드에서 같은 방향으로 W만 누르자 테라스 앞에서 멈췄고, 경사로 아래를 가로지르는 NavMesh 경로도 열려 있었다. [사용자 플레이 로그](Evidence/Raw/local-host-20261202-113744.log), [수정 전 자동 재현](Evidence/Raw/local-host-20261202-114516.log).
- **구현.** 해당 경사로의 옆면을 지면까지 채우고 상단에 테라스와 같은 높이의 평평한 진입부를 연결했다. 새 경사로 메시를 화면 표시와 충돌에 함께 쓰고 상단의 별도 턱을 제거했다.
- **Mac 자동 검증.** 수정 전 W 입력은 x=-25.15에서 멈췄고 수정 후에는 점프 없이 테라스 안쪽 x=-28.33에 도달했다. 경사로 아래로 가로지르는 경로가 막혔으며 경찰은 경사로 표면을 따라 y=7.08까지 올라와 검거했다. 새 검사를 포함한 추격 9개와 호스트·클라이언트 라운드 11개를 통과했다. 검거 시 아이템 드롭과 감옥 파쿠르, 구출도 확인했다. [Mac 빌드](Evidence/Raw/build-chase-20261202-114730.log), [추격](Evidence/Raw/local-host-20261202-114959.log), [라운드 호스트](Evidence/Raw/local-host-20261202-115116.log), [라운드 클라이언트](Evidence/Raw/local-client-20261202-115118.log).
- **사용자 재확인 대기.** 수정 빌드에서 경사로 상단의 조작감과 여러 방향에서 접근하는 경찰의 움직임을 직접 플레이로 확인한다. [Mac 실행 절차](README.md#추격과-놀이터-개선-빌드-실행).

## 추격과 놀이터 개선

**경찰 수직 경로, 추격 조정과 놀이터 옆 골목 시각 개선을 구현했다. Mac 자동 검증 통과, 사용자 플레이 검증 대기.** 12월 2일 Daily Start에서 v6의 추적 변경 20개와 미추적 소스·메타 4개, 12월 1일 자동 검증 및 사용자 실행 로그를 확인했다. 사용자는 전체 디자인이 밋밋하고 도망이 쉬우며, 높은 곳에 올라가면 경찰이 접근하지 못한다고 보고했다. [v6 플레이 로그](../core-game-v6/Evidence/Raw/local-host-20261201-210151.log).

- **수직 경로.** 코트 위 엄폐물, 두 주택 옥상, 연습 화단과 상자, 주황 담장, 놀이터 테라스, 중앙 엄폐벽 등 8곳에 실제 걷는 경사로와 필요한 발판을 연결했다. 같은 씬에서 개선 구역을 끄고 켜 NavMesh를 다시 구웠을 때 지상 출발점에서 완전 경로가 있는 고지대가 0/8에서 8/8로 늘었다. 일반 순찰로 코트 위 정지 도둑을 4.23초에 잡았다. 연습 상자에서 도둑은 손 짚고 0.88초에 올랐고, 이미 출발점에 둔 경찰은 경사로로 따라 올라 1.47초에 잡았다. 이때 한 렌더 프레임의 최대 이동은 0.71유닛이었다. 외곽 충돌 경계를 높여 지붕과 상자에서 맵 밖으로 뛰는 경로를 막았다.
- **추격.** 순찰 도착 기준을 정지 거리 1.8과 맞춰 다음 경유지로 넘어가도록 했다. 경찰 추격 속도 22.5, 도둑 질주 20을 유지했다. 가속도는 40→56, 회전은 360→540도로 조정하고 경사면 추격은 속도 12로 제한한다. 잡기 예고 0.40초, 돌진 31로 0.28초, 헛손질 회복 1.05초는 유지했다. 경찰은 시야 안에서 본 바닥을 기록하고 시야가 끊기면 그곳의 도달 가능한 길 끝까지 수색한다. 낮은 화단 위 도둑은 경찰이 바닥 가장자리에서 손이 닿을 때 붙잡을 수 있다.
- **시각 개선.** Work의 『경찰과 도둑 게임 기획 연구』 보고서 요약과 『개발 현황 점검』에서 정리한 아트 방향을 참고했다. 놀이터 옆 한 구역에 흙빛 담장, 초록 대문, 화분, 벤치, 생활 소품과 미끄럼틀을 배치했다. 따뜻한 조명, 경사로 디딤면과 잡을 수 있는 턱 표시, 경찰과 도둑의 실루엣을 다듬었다. 이동용 램프와 발판에 충돌체를 두고 장식 그룹은 충돌체 0개를 확인했다. 기존 Kenney, Quaternius, Tiny Treats 에셋과 재질을 재사용했다. [놀이터 옆 골목](Evidence/Raw/neighborhood-playground.png), [높은 곳 추격](Evidence/Raw/neighborhood-rooftop-pursuit.png).
- **Mac 자동 검증.** 빌드 오류 0개, 조준 4개. 일반 라운드를 단축한 새 추격 시험 8개에서 고지대, 낮은 화단, 골목 우회, 직선 거리 20.96→19.05유닛, 옆 회피에 따른 헛손질, 벽 너머 이동 중 마지막 관측 위치 유지와 수색 해제를 확인했다. 개선 맵 두 프로세스에서 v6 라운드·구출 11개, 물건 9개를 통과했다. 같은 빌드의 이전 맵 회귀 모드에서 기존 추격·파쿠르 21개, 외형 1개를 통과했다. 최초 시도에서 낮은 화단 가장자리에 먼저 닿은 돌진이 손 판정 활성화 직전에 끝났으며, 손이 닿는 시각의 검사로 수정한 뒤 전체를 다시 통과했다. [빌드](Evidence/Raw/build-chase-20261202-012936.log), [추격 검증](Evidence/Raw/local-host-20261202-013031.log), [라운드 호스트](Evidence/Raw/local-host-20261202-013049.log), [라운드 클라이언트](Evidence/Raw/local-client-20261202-013052.log), [물건](Evidence/Raw/neighborhood-items-host.log), [기존 추격](Evidence/Raw/neighborhood-legacy-chase-host.log).
- **변경 전후 성능.** 12월 2일 M1 Mac에서 전경 단일 창 960×540, W/S 45초 자동 입력 조건을 반복했다. v6 평균 59.6fps 및 p95 17.4ms, 개선 앱 평균 59.7fps 및 p95 17.1ms였다. 두 표본은 전 프레임이 전경이었고 기존 이동 회귀 모드에서 측정했다. [변경 전](Evidence/Raw/local-host-20261202-011834.log), [변경 후](Evidence/Raw/local-host-20261202-013159.log).
- **사용자 확인 대기.** 기본 60초 준비·300초 제한의 한 판에서 고지대 회피와 은신, 구출 밸런스와 골목 분위기를 다시 확인한다. 자동 검증은 고지대 8곳의 경로와 지정 시나리오이며, 사용자 체감과 장시간 3~4인 세션은 미검증이다. [Mac 실행 절차](README.md#추격과-놀이터-개선-빌드-실행).

다음 우선 작업은 1인과 로컬 2인 플레이에서 고지대에 멈췄을 때와 파쿠르로 경로를 바꿨을 때의 위협감을 비교하고, 놀이터 옆 구역의 색과 이동 표식을 확인하는 것이다.

## Core Game Prototype v6

**P1 라운드, P2 구금·구출, P3 최소 맵과 경찰 행동 표시 구현 및 Mac 자동 검증 통과. 사용자 플레이 검증 대기.** Daily Start에서 `codex/interaction-v5`의 미커밋 변경 14개와 v5 최종 Mac 검증 로그를 확인했다. 그 변경을 별도 v6 작업 트리에 그대로 복제하고 구현을 시작했다. v4와 v5 작업 트리 및 빌드는 보존한다.

- **라운드.** 호스트의 Enter로 Lobby → Preparation 60초 → Hunt 300초 → Result를 진행한다. 시간은 각각 조정할 수 있다. 서버 시계와 서버 참가 명단으로 단계, 남은 시간, 활동 도둑과 구금 인원, 승패를 복제한다. 경찰은 준비 중 대기한다. 마지막 활동 도둑이 검거되거나 이탈하면 경찰 승리, 제한시간에 활동 도둑이 남아 있으면 도둑 승리다. 진행 중 새 접속자는 다음 판에 참가한다. Enter 재시작은 참가 위치, 검거와 구출 상태, 물건과 경찰을 초기화한다.
- **구금과 구출.** 기존 돌진 잡기 성공 시 아이템을 떨어뜨리고 감옥으로 옮긴다. 구금 중 이동과 물건 사용을 막고 시야 조작과 팀 상태 표시는 유지한다. 활동 도둑이 한쪽 발판에서 E를 1.2초 유지하면 먼저 구금된 한 명이 해당 방향으로 나온다. 석방 후 보호는 3초다. E 해제, 범위 이탈, 검거 또는 라운드 종료로 취소된다. 승패와 구출은 서버가 판정하고 플레이어 이동의 기존 소유자 권한을 유지한다.
- **경계 순서.** 서버 마감 시각부터 시간 만료가 우선이며 검거·구출을 적용하지 않는다. 마감 전 같은 서버 프레임에서는 검거를 먼저 처리한다. 마지막 검거가 이뤄졌으면 즉시 경찰 승리를 확정하고 대기 중인 구출을 취소한다.
- **맵과 경찰.** 기존 v5 씬 서북쪽에 감옥 한 곳, 두 구출 발판과 동쪽 파쿠르 울타리를 추가했다. 순찰, 발견, 추격, 수색, 해제를 HUD와 캐릭터 표시, 효과음으로 구분한다. 순찰, 추격, 수색에 다른 음악을 쓴다. 기존 예고와 옆 회피, 헛손질은 유지했다. 감옥 주변에서 검거하거나 수색을 끝낸 경찰은 순찰 쪽으로 이동하고 2초 동안 새 대상을 탐색하지 않는다.
- **Mac 자동 검증.** 빌드 오류 0개와 조준 4개 통과. 렌더링 호스트와 무화면 클라이언트에서 라운드 11항목을 통과했다. 준비 이동과 검거 금지, Hunt 전환, 경찰 상태 복제, 실제 잡기와 물건 드롭, 구금 위치와 입력 차단, 양쪽 감옥 접근과 동쪽 파쿠르, 구출 성공·취소·보호, 감옥 앞 경찰 이탈, 마감 전 및 정확한 마감 시각 판정, 재시작, 중도 이탈, 싱글 즉시 패배 및 자연 타이머 생존 승리를 확인했다. 2초 준비, 35초 Hunt를 쓰고 마지막 솔로 생존은 1초 Hunt를 실제로 경과시켰다. 동시성 두 사례는 같은 서버 판정 함수에 정확한 시각을 넣어 확인했다. 초기 시험의 상태 메시지 직렬화와 복제 대기 시점을 보완한 후 전체를 다시 통과했다. [빌드](Evidence/Raw/build-chase-20261201-204145.log), [라운드 호스트](Evidence/Raw/local-host-20261201-204253.log), [라운드 클라이언트](Evidence/Raw/local-client-20261201-204301.log).
- **기존 기능 회귀.** 같은 앱의 검사용 모드에서 추격·파쿠르·동선 21항목, 캐릭터 표시 1항목, 물건 9항목을 통과했다. [추격 호스트](Evidence/Raw/core-v6-chase-regression-host.log), [추격 클라이언트](Evidence/Raw/core-v6-chase-regression-client.log), [물건 호스트](Evidence/Raw/core-v6-regression-host.log), [물건 클라이언트](Evidence/Raw/core-v6-regression-client.log).
- **기존 이동 표본.** 960×540 전경 단일 창에서 45초 W/S 자동 입력을 실행했다. 평균 59.5fps, p95 17.5ms, 전경 2680/2680프레임이었다. 이 수치는 기존 이동 회귀 모드의 표본이다. [이동 로그](Evidence/Raw/local-host-20261201-204446.log).
- **사용자 확인 대기.** 기본 60/300초 한 판의 속도, 경찰의 시청각 신호와 추격 압박, 실제 친구 여러 명의 구출 판단과 반복 플레이 경험은 미검증이다. 호스트 한 창 또는 로컬 두 창으로 플레이할 수 있다. Git 공유와 main 반영은 승인 절차를 따른다. [Mac 실행과 재현 절차](README.md#core-game-prototype-v6-실행).

다음은 사용자 플레이에서 은신 준비와 구출 판단, 감옥 동선에서의 체감을 확인하는 것이다. 이후 한 동네의 메인 맵과 장난·공동 미션 후보를 검토한다.

## Interaction Prototype v5 P1

**범용 파쿠르 구현과 Mac 자동 검증 통과. 사용자 플레이 검증 대기.** `7ccbff4`에서 별도 작업 트리를 만들고 미커밋 v4 전체를 복제해 시작했다. 기존 Unity 6000.3.5f2, 씬, 캐릭터, 로컬 네트워크를 사용한다.

- Space는 높이, 두께, 윗면 지지 공간과 착지면이 확인된 정적 구조물에서 동작을 고른다. 낮고 얇은 울타리는 `Vault`로 넘어 바닥에 착지한다. 충분히 넓은 화단과 상자는 `Climb up`으로 위에 서며, 얇은 키 높이 벽은 반대편 바닥이 열려 있을 때 `Climb over`로 넘는다. v4의 낮은 노란 턱, 기존 화단과 주택 골목 턱은 일반 점프를 유지한다.
- 진입, 상승, 통과, 착지의 캡슐 경로와 발을 디딜 면을 검사한다. 실시간 장애물은 기존 CharacterController 이동에서 동작을 멈춘다. 기존 손 연출을 재사용하며 물건을 들면 한 손만 짚는다. 착지하거나 막히면 손 연출과 카메라가 복귀한다.
- **자동 검증.** Mac 빌드 오류 0개, 조준 검사 4개. 렌더링 호스트와 무화면 클라이언트에서 추격·파쿠르·동선 21항목과 외형 1항목을 통과했다. 주황 벽을 넘은 클라이언트의 착지가 호스트에 복제됐다. 남쪽 연습 구간에서 울타리 → 화단 → 상자 순으로 연속 이동했고 상자는 바닥에서도 직접 올랐다. 지지면 없음, 착지 벽, 천장, 좁은 발판, 닿지 않는 높이, 가동 물체의 거부를 각각 확인했다. 동작 중 들어온 벽 앞에서 멈추고 지지면으로 내려왔다. 한 손으로 넘어도 아이템 소유자가 양쪽에서 일치했으며 착지 후 던질 수 있었다. 별도 두 프로세스에서 기존 물건 회귀 9개를 통과했다. [빌드](Evidence/Raw/build-chase-20261201-182121.log), [호스트](Evidence/Raw/local-host-20261201-182238.log), [클라이언트](Evidence/Raw/local-client-20261201-182246.log), [물건 호스트](Evidence/Raw/interaction-v5-final-items-host.log), [물건 클라이언트](Evidence/Raw/interaction-v5-final-items-client.log).
- **P2 비교 기준.** 경찰은 v4의 추격 22.5, 예고 0.40초, 돌진 31을 사용한다. 처음 발견할 때 대상 카메라까지 거리 26과 정면 좌우 65도, 시야 가림을 확인한다. 추격 중에는 정면 각도 제한이 없고 시야를 놓치면 마지막으로 본 위치를 최대 3초 동안 따른다. 현재 화면에는 이 구간을 별도로 설명하는 수색 상태가 없다.
- **이동 회귀.** 전경 단일 창 960×540에서 기존 W/S 입력을 45초 주입했다. 평균 59.6fps, p95 17.3ms, 전경 2685/2685프레임으로 기존 v4와 같은 평균과 p95를 기록했다. [이동 로그](Evidence/Raw/local-host-20261201-182339.log).
- **사용자 플레이 대기.** 먼저 남쪽 연습 구간의 울타리, 화단, 상자와 기존 주황 벽에서 손을 짚는 속도와 타이밍, 연속 이동이 경로 선택에 도움이 되는지 확인한다. 연습 구간은 기존 맵에 붙인 P1 시험 동선이다. 실제 플레이에서 느낀 조작감과 재미는 아직 기록되지 않았다. [Mac 실행과 재현 절차](README.md#interaction-prototype-v5-실행).

v5에서는 후속 메인 맵, 경찰 행동 가독성과 보물 탈출을 검토했다. v6에서 기본 라운드 방향을 한국식 경찰과 도둑과 동료 구출로 전환했다.

## Chase Prototype v4

**P1 추격과 P2 확장 맵 Mac 자동 검증 통과. 사용자 플레이 피드백 접수.** 12월 1일 v5 Daily Start에서 로컬 `codex/chase-v4`가 `7ccbff4` 위의 미커밋 변경 12개로 남아 있음을 확인했다. v4 빌드와 이전 자동 검증 로그를 대조했다. GitHub에서 확인한 공유 기준은 사용자가 보고한 v3의 `7ccbff4`다.

- **추격과 잡기.** 도둑 이동은 걷기 10, 달리기 20을 유지했다. 경찰 추격은 19에서 22.5로 높였다. v3는 예고 0.55초 동안 정지해 달리는 도둑이 약 11유닛 더 멀어졌고, 이후 17로 돌진해도 간격이 좁혀지지 않았다. v4는 0.40초 예고가 시작될 때 방향을 고정하고 그 방향으로 전진한다. 돌진은 31로 0.28초 동안 최대 8.68유닛이다. 도둑 캡슐의 실제 반경 1.60, 높이 6.38을 기준으로 중심이 잡기 축에서 약 1.80유닛 이상 옆으로 나가면 피할 수 있다. 돌진 중 이동 구간을 검사하고 NavMesh 경계에서 멈춘다. 헛손질 회복 1.05초와 호스트 검거, 기존 물건 드롭 및 2초 정지를 유지했다.
- **추격 비교.** 확장 맵의 같은 직선 구간에서 기존 잡기로 경찰 속도만 바꿨다. 경찰 19일 때 0.75초 동안 간격은 14.59→15.34유닛으로 벌어졌다. 22.5일 때는 12.95→11.08유닛으로 줄었지만, 가까이서 예고를 시작한 별도 시험에서는 두 설정 모두 계속 달린 도둑을 놓쳤다. 예고 종료 간격은 각각 13.81과 13.59유닛이었다. P1을 적용한 기존 맵에서는 예고 중 8.25유닛 전진하고 달리는 도둑을 잡았다. 최종 v4에서는 직선 간격이 12.17→10.30유닛, 잡기 예고 종료 간격은 3.93유닛이었고 직선 주자는 검거됐다. 옆으로 피한 클라이언트에게는 8.68유닛 돌진 후 헛손질했다. 수치는 시작 간격과 실행 시점에 따라 달라진다. [19 비교](Evidence/Raw/chase-v4-controlled-v3-host.log), [22.5 비교](Evidence/Raw/chase-v4-controlled-speed-only-host.log), [P1 기존 맵 확인](Evidence/Raw/chase-v4-p1-verified-host.log).
- **맵.** 기존 놀이터 골목의 바닥을 60×50에서 84×70으로 확장했다. 개방된 놀이터와 시야를 끊는 엄폐물, 기존 주황 벽과 화단, 두 주택 사이 점프 지름길, 출구 하나인 동쪽 막다른 길을 연결했다. 주택 바깥 양쪽에 경찰 우회로를 두고 순찰을 확장 구역까지 이었다. 경로 검사에서 주택 사이의 직선 16.0유닛에 대응하는 경찰 경로는 37.4유닛이었다. 자동 입력으로 낮은 턱을 뛰어넘었고 추격 중인 경찰이 실제로 주택 바깥을 돌아 턱의 반대편에 도달했다.
- **Mac 자동 검증.** 최종 Unity 6000.3.5f2 빌드 오류 0개, 조준 검사 4개 통과. 렌더링 호스트와 무화면 클라이언트에서 추격과 동선 16항목 및 외형 1항목을 통과했다. 클라이언트가 추격, 예고, 돌진, 헛손질, 검거를 보고했고 옆으로 피한 경우 소지품 유지와 검거 0회, 잡힌 경우 양쪽 검거 1회와 클라이언트 입력 차단 및 물건 드롭이 일치했다. 별도 두 프로세스에서 집기, 던지기, 드롭, 재획득 등 물건 회귀 9개를 통과했다. 원본은 [빌드](Evidence/Raw/build-chase-20261201-174422.log), [추격 호스트](Evidence/Raw/chase-v4-final-host.log), [추격 클라이언트](Evidence/Raw/chase-v4-final-client.log), [물건 호스트](Evidence/Raw/chase-v4-items-host.log), [물건 클라이언트](Evidence/Raw/chase-v4-items-client.log)에 있다.
- **Mac 성능.** 전경 단일 창 960×540, W/S 자동 입력 45초. 같은 날 v3는 평균 59.6fps, p95 17.2ms, 전경 2684/2684프레임이었다. v4는 평균 59.6fps, p95 17.3ms, 전경 2685/2685프레임이었다. [v3 측정](Evidence/Raw/local-host-20261201-173137.log), [v4 측정](Evidence/Raw/chase-v4-perf-host.log).
- **사용자 v4 플레이.** 직선 추격 위협감 2/5, 회피 쾌감 2/5, 파쿠르와 경로 선택 가치 1/5, 맵 탐색 욕구 1/5, 재플레이 의향 2/5. 맵이 작고 단순하게 느껴졌고, 지정된 벽 하나에서만 파쿠르가 되고 넘는 동작도 재미있지 않았다고 보고했다. 추격이 시작되고 끝나는 이유를 알기 어려웠고 보물도 단순했다. [v4 실행 기록](Evidence/Raw/local-host-20261201-175427.log).

**v4 공유 후보**는 로컬 `codex/chase-v4`의 다음 변경이다. 커밋과 최초 push는 승인 대기 상태다.

- 게임과 검증 변경은 `Assets/ChaseArt/Playground Lane.prefab`, `Assets/Phase0/Editor/ChasePrototypeTools.cs`, `Assets/Phase0/Runtime/ChaseArena.cs`, `Assets/Phase0/Runtime/ChasePrototypeProbe.cs`, `Assets/Prefabs/Police.prefab`, `Assets/Scenes/ChasePrototype.unity`, `Assets/Scripts/PoliceNpc.cs`, `tools/phase0.py`에 있다.
- 기록과 실행 안내는 `GAME_DESIGN.md`, `MVP_SCOPE.md`, `PROJECT_STATE.md`, `README.md`에 있다. 생성 앱과 원본 로그는 로컬에 보관한다.

다음 작업은 범용 파쿠르와 연속 동선 검증이다. 하나의 메인 맵에 구조물 활용, 보물과 탈출 경험을 쌓고 경찰 행동의 이유를 읽을 수 있게 한다.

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

아래 블록에는 현재 개발 브랜치의 가장 최근 Daily Close를 기록한다.

<!-- game-daily:begin -->
## 최근 개발 종료: 2026-12-08 (KST)
기록: [일일 개발 기록](docs/daily/2026-12-08.md). 기준 `7c0ffca`, 브랜치 `codex/neighborhood-pursuit-v3`.

다음 우선 작업:
1. 두 경찰·9초 준비에서 북문으로 들어가 지상과 옥상으로 한 판씩 귀환해 직접 비교한다. — 완료: 위협과 귀환 성취감, 다시 하고 싶은지에 대한 플레이어 의견이 있다. / 선행: 로컬 NeighborhoodPursuitV3.app
2. 같은 빌라 상자·현관·초록 차양을 F3 A/B로 비교한다. — 완료: 점프, 턱 연결, 카메라 중 어느 입력·동작이 더 편한지 사용자 의견이 있다. / 선행: 동일한 시점과 이동 경로
<!-- game-daily:end -->
