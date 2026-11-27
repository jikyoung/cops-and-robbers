"""격리된 임시 Git 저장소에서 기록 보존/중복/날짜 경계를 검증한다."""
import datetime as dt
import os
from pathlib import Path
import subprocess
import tempfile
import unittest

import dev_daily as daily


class DailyTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.run_git('init', '-q', '-b', 'main')
        (self.root / 'PROJECT_STATE.md').write_text('# 상태\n\n사용자가 쓴 내용\n')
        self.commit('2026-11-25T23:55:00+09:00', 'chore: 기준')
        self.day = dt.date(2026, 11, 26)
        self.notes = {key: [] for key in ('completed', 'in_progress', 'decisions', 'resolved', 'open_issues', 'tests', 'next')}

    def run_git(self, *args, env=None):
        return subprocess.check_output(['git', '-C', str(self.root), '-c', 'user.name=Test',
                                        '-c', 'user.email=test@local.invalid', *args], text=True, env=env).strip()

    def commit(self, date, message):
        self.run_git('add', '.')
        env = dict(os.environ, GIT_AUTHOR_DATE=date, GIT_COMMITTER_DATE=date)
        self.run_git('commit', '-q', '-m', message, env=env)
        return self.run_git('rev-parse', '--short', 'HEAD')

    def test_close_twice_is_identical_and_never_commits(self):
        head = self.run_git('rev-parse', 'HEAD')
        first = daily.close(self.root, self.day, self.notes)
        record = self.root / 'docs/daily/2026-11-26.md'
        contents = record.read_bytes(), (self.root / 'PROJECT_STATE.md').read_bytes()
        self.assertEqual(len(first['changed']), 2)
        self.assertEqual(daily.close(self.root, self.day, self.notes)['changed'], [])
        self.assertEqual(contents, (record.read_bytes(), (self.root / 'PROJECT_STATE.md').read_bytes()))
        self.assertEqual(self.run_git('rev-parse', 'HEAD'), head)
        self.assertEqual(len(list(record.parent.glob('2026-11-26*.md'))), 1)

    def test_manual_sections_survive_changed_close(self):
        daily.close(self.root, self.day, self.notes)
        state = self.root / 'PROJECT_STATE.md'
        record = self.root / 'docs/daily/2026-11-26.md'
        state.write_text(state.read_text() + '\n수동 상태 메모\n')
        record.write_text(record.read_text() + '\n수동 일일 메모\n')
        self.notes['completed'] = ['확인된 작업']
        daily.close(self.root, self.day, self.notes)
        self.assertIn('수동 상태 메모', state.read_text())
        self.assertIn('수동 일일 메모', record.read_text())
        self.assertIn('확인된 작업', record.read_text())

    def test_korean_midnight_and_previous_record(self):
        (self.root / 'a.txt').write_text('a')
        included = self.commit('2026-11-26T00:05:00+09:00', 'feat: 오늘')
        (self.root / 'b.txt').write_text('b')
        excluded = self.commit('2026-11-27T00:01:00+09:00', 'feat: 내일')
        records = self.root / 'docs/daily'
        records.mkdir(parents=True)
        for day in ['2026-11-24', '2026-11-25', '2026-11-27']:
            (records / f'{day}.md').write_text('기록')
        snap = daily.snapshot(self.root, self.day)
        self.assertTrue(any(included in x for x in snap['commits_and_files']))
        self.assertFalse(any(excluded in x for x in snap['commits_and_files']))
        self.assertEqual(snap['previous_record'], 'docs/daily/2026-11-25.md')

    def test_start_is_read_only_and_preserves_status_spaces(self):
        state = self.root / 'PROJECT_STATE.md'
        state.write_text(state.read_text() + '수동 변경\n')
        before = state.read_bytes()
        head = self.run_git('rev-parse', 'HEAD')
        snap = daily.snapshot(self.root, self.day)
        self.assertIn(' M PROJECT_STATE.md', snap['status'])
        self.assertEqual(state.read_bytes(), before)
        self.assertEqual(self.run_git('rev-parse', 'HEAD'), head)
        self.assertFalse((self.root / 'docs').exists())

    def test_invalid_notes_or_marker_do_not_overwrite(self):
        state = self.root / 'PROJECT_STATE.md'
        before = state.read_bytes()
        self.notes['next'] = [{}] * 4
        with self.assertRaises(ValueError):
            daily.close(self.root, self.day, self.notes)
        self.assertEqual(state.read_bytes(), before)
        self.notes['next'] = []
        state.write_text(state.read_text() + daily.BEGIN)
        broken = state.read_bytes()
        with self.assertRaises(ValueError):
            daily.close(self.root, self.day, self.notes)
        self.assertEqual(state.read_bytes(), broken)


if __name__ == '__main__':
    unittest.main()
