---
name: game-daily
description: 3D 경찰과 도둑 프로젝트의 Daily Start와 Daily Close를 실행한다. 개발 시작 요약이나 종료 기록 요청에 사용하며 게임 기능 구현에는 적용하지 않는다.
---

# 게임 개발 시작과 종료

이 저장소의 루트에서 실행한다. `GAME_DESIGN.md`와 `ProjectSettings/ProjectVersion.txt`가 있는지 확인한다. 작업 중인 다른 편집과 충돌하면 쓰기를 보류한다. 게임 코드 수정, Unity 실행/빌드, 커밋, push, 병합, 브랜치나 원격 변경은 이 Skill의 권한에 포함되지 않는다.

## Daily Start — 읽기 전용

1. `python3 tools/dev_daily.py start`로 한국 시간 날짜, Git 상태, 오늘 커밋, 이전 기록 경로를 확인한다.
2. `PROJECT_STATE.md`, 출력된 이전 기록, 오늘 기록이 있으면 그 기록을 읽는다. 전날 기록이 없으면 이전 기록 날짜를 명시하며 내용을 만들지 않는다.
3. 다음 작업과 관련된 미커밋 diff와 증거만 확인한다. 과거 테스트를 오늘 실행한 것처럼 쓰지 않는다.
4. 우선 작업 최대 3개, 첫 시작 방법, 완료 기준과 막힌 선행 조건을 한글로 간결히 보고한다. 파일을 변경하지 않는다.

## Daily Close — 기록만 갱신

1. 먼저 Daily Start의 사실 수집을 수행한다. 오늘 커밋/변경 파일과 미커밋 diff, 실제 테스트 결과, 세션의 결정/실패를 대조한다. 파일 존재만으로 기능 완료를 추정하지 않는다.
2. 임시 경로에 검토한 JSON을 쓴다. 아래 필드는 모두 필요하며 없는 내용은 빈 목록을 쓴다.
   - 문자열 목록: `completed`, `in_progress`, `decisions`, `resolved`, `open_issues`.
   - `tests`: `result`, `evidence`, `scope` 문자열을 갖는 목록. 근거 경로/날짜, 자동/수동, 실제 실행/기존 기록 재확인/미검증을 구분한다.
   - `next`: 최대 3개. 각 항목은 `task`, `done_when`, `prerequisite` 문자열을 갖는다. 선행 조건이 없으면 명시적으로 없다고 쓴다.
3. `python3 tools/dev_daily.py close --notes <임시_JSON_경로>`를 실행한다. 날짜는 기본적으로 Asia/Seoul의 오늘이며, 다른 날짜 요청이 있을 때만 `--date YYYY-MM-DD`를 사용한다.
4. `docs/daily/YYYY-MM-DD.md`와 `PROJECT_STATE.md`의 `game-daily` 블록을 확인한다. 블록 밖 수동 기록은 보존한다. 결과가 `changed: []`면 변경 없음으로 보고한다.
5. 마지막 Git 상태를 읽고 실제 변경 경로를 한글로 보고한다. 기록을 이유로 커밋하거나 게임 기능을 수정하지 않는다.

같은 날짜는 같은 파일을 갱신한다. 자동 생성 시각을 매번 넣지 않는다. 변경 없는 재실행은 파일과 Git HEAD를 그대로 유지해야 한다. 도구는 Git 사실 수집과 블록 갱신만 수행하며, 완료/진행 중 판정은 근거를 확인한 에이전트가 책임진다.

## 예약 실행

현재 사용자 선택은 수동 실행만 사용하고 예약은 보류다. 나중에 요청되면 Codex Automations 도구로 설정한다. 별도 서버, cron, CI를 만들거나 예약을 임의 활성화하지 않는다. 로컬 프로젝트 접근과 문서 쓰기 권한을 확인하고, 다른 개발 작업과 충돌하는 실행은 읽기 요약만 반환한다.
