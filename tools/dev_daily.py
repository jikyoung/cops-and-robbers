#!/usr/bin/env python3
"""게임 개발 기록: start는 읽기 전용, close는 지정된 Markdown 블록만 갱신한다."""
import argparse
import datetime as dt
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile
from zoneinfo import ZoneInfo

KST = ZoneInfo('Asia/Seoul')
ROOT = Path(__file__).resolve().parents[1]
BEGIN, END = '<!-- game-daily:begin -->', '<!-- game-daily:end -->'


def git(root, *args):
    return subprocess.check_output(['git', '--no-optional-locks', '-C', str(root), *args], text=True).rstrip('\n')


def outside_block(text):
    if BEGIN not in text and END not in text:
        return text.rstrip()
    if text.count(BEGIN) != 1 or text.count(END) != 1:
        raise ValueError('기록 블록 경계가 손상되어 쓰기를 중단합니다.')
    before, rest = text.split(BEGIN)
    _, after = rest.split(END)
    return (before.rstrip() + '\n' + after.lstrip()).rstrip()


def with_block(text, body):
    block = BEGIN + '\n' + body.rstrip() + '\n' + END
    if BEGIN not in text and END not in text:
        return text.rstrip() + '\n\n' + block + '\n'
    outside_block(text)  # 손상된 중복 블록을 덮어쓰지 않는다.
    before, rest = text.split(BEGIN)
    _, after = rest.split(END)
    return before + block + after


def write_if_changed(path, content):
    if path.exists() and path.read_text() == content:
        return False
    if path.is_symlink():
        raise ValueError(f'심볼릭 링크 대상에는 쓰지 않습니다: {path}')
    path.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.NamedTemporaryFile('w', encoding='utf-8', dir=path.parent, delete=False) as stream:
        temp = Path(stream.name)
        stream.write(content)
    os.replace(temp, path)
    return True


def snapshot(root, day):
    start = dt.datetime.combine(day, dt.time(), KST)
    end = start + dt.timedelta(days=1)
    log = git(root, 'log', f'--since={start.isoformat()}', f'--before={end.isoformat()}',
              '--format=%h|%cI', '--name-only')
    status = git(root, 'status', '--porcelain=v1', '--untracked-files=all')
    history = sorted((root / 'docs/daily').glob('????-??-??.md')) if (root / 'docs/daily').exists() else []
    previous = [p for p in history if p.stem < day.isoformat()]
    today = root / 'docs/daily' / f'{day}.md'
    return {'date_kst': str(day), 'branch': git(root, 'branch', '--show-current'),
            'head': git(root, 'rev-parse', '--short', 'HEAD'), 'status': status.splitlines(),
            'commits_and_files': log.splitlines(),
            'previous_record': str(previous[-1].relative_to(root)) if previous else None,
            'today_record': str(today.relative_to(root)) if today.exists() else None,
            'remotes': re.sub(r'(https?://)[^\s/@]+(?::[^\s/@]*)?@', r'\1[가림]@', git(root, 'remote', '-v')).splitlines()}


def close(root, day, notes):
    fields = ('completed', 'in_progress', 'decisions', 'resolved', 'open_issues')
    for key in fields:
        if not isinstance(notes.get(key), list) or not all(isinstance(x, str) for x in notes[key]):
            raise ValueError(f'{key}: 문자열 목록이 필요합니다.')
    tasks = notes.get('next')
    if not isinstance(tasks, list) or len(tasks) > 3:
        raise ValueError('다음 작업은 최대 3개입니다.')
    for task in tasks:
        if not isinstance(task, dict) or any(not isinstance(task.get(k), str) or not task[k].strip() for k in ('task', 'done_when', 'prerequisite')):
            raise ValueError('각 작업에 task, done_when, prerequisite가 필요합니다.')
    tests = notes.get('tests')
    if not isinstance(tests, list) or any(not isinstance(t, dict) or any(not isinstance(t.get(k), str) for k in ('result', 'evidence', 'scope')) for t in tests):
        raise ValueError('검증 결과에는 result, evidence, scope가 필요합니다.')
    snap = snapshot(root, day)
    record = root / 'docs/daily' / f'{day}.md'
    state = root / 'PROJECT_STATE.md'
    state_before = state.read_text()
    record_before = record.read_text() if record.exists() else f'# {day} 개발 기록 (KST)\n'
    original_state = git(root, 'show', 'HEAD:PROJECT_STATE.md')
    # 자동 기록 자체가 다음 실행의 새 변경으로 잡히는 순환을 피한다.
    dirty = [x for x in snap['status'] if x[3:] != str(record.relative_to(root))]
    if outside_block(state_before) == outside_block(original_state):
        dirty = [x for x in dirty if x[3:] != 'PROJECT_STATE.md']
    lines = [f"기준: `{snap['head']}` / `{snap['branch']}`. Git 사실은 실행 시 수집하며 완료 여부는 아래 근거로 판정한다."]
    for label, key in [('완료', 'completed'), ('진행 중', 'in_progress')]:
        lines += ['', f'## {label}', *['- ' + x for x in notes[key]]] if notes[key] else ['', f'## {label}', '- 확인된 항목 없음']
    lines += ['', '## 주요 커밋과 변경 파일', '```text', *(snap['commits_and_files'] or ['해당 날짜 커밋 없음']), '```',
              '', '## 미커밋 변경', '```text', *(dirty or ['없음']), '```',
              '이 날짜 기록 자체와 상태 문서의 자동 블록만 바뀐 경우는 변경 집계에서 제외한다. 전체 상태는 Daily Start에서 확인한다.',
              '', '## 테스트와 실행 결과']
    lines += ['- ' + t['result'] + ' — 근거: ' + t['evidence'] + ' — 범위: ' + t['scope'] for t in tests] or ['- 새 실행 없음']
    for label, key in [('주요 결정', 'decisions'), ('해결한 문제', 'resolved'), ('미해결 문제', 'open_issues')]:
        lines += ['', f'## {label}', *(['- ' + x for x in notes[key]] or ['- 확인된 항목 없음'])]
    lines += ['', '## 다음 우선 작업 (최대 3개)']
    for i, task in enumerate(tasks, 1):
        lines += [f"{i}. {task['task']}", f"   - 완료 기준: {task['done_when']}", f"   - 선행 조건: {task['prerequisite']}"]
    record_after = with_block(record_before, '\n'.join(lines))
    summary = [f'## 최근 개발 종료: {day} (KST)', f"기록: [일일 개발 기록](docs/daily/{day}.md). 기준 `{snap['head']}`, 브랜치 `{snap['branch']}`.",
               '', '다음 우선 작업:']
    summary += [f"{i}. {t['task']} — 완료: {t['done_when']} / 선행: {t['prerequisite']}" for i, t in enumerate(tasks, 1)]
    state_after = with_block(state_before, '\n'.join(summary))
    # 다른 편집자가 읽은 뒤 내용을 바꿨다면 덮어쓰지 않는다.
    if state.read_text() != state_before or (record.exists() and record.read_text() != record_before):
        raise RuntimeError('동시 편집 감지: 기록 쓰기를 보류합니다.')
    changed = []
    for path, content in [(record, record_after), (state, state_after)]:
        if write_if_changed(path, content):
            changed.append(str(path.relative_to(root)))
    return {'date_kst': str(day), 'changed': changed, 'commit_created': False}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('action', choices=['start', 'close'])
    parser.add_argument('--date', type=dt.date.fromisoformat)
    parser.add_argument('--notes', type=Path, help='실제 근거를 확인한 종료 기록 JSON')
    args = parser.parse_args()
    day = args.date or dt.datetime.now(KST).date()
    if args.action == 'start':
        result = snapshot(ROOT, day)
    else:
        if args.notes is None:
            parser.error('close에는 검토한 --notes JSON이 필요합니다. Skill을 먼저 실행하세요.')
        result = close(ROOT, day, json.loads(args.notes.read_text()))
    print(json.dumps(result, ensure_ascii=False, indent=2))


if __name__ == '__main__':
    main()
