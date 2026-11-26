#!/usr/bin/env python3
"""Repeatable local Unity checks. Never signs in, accepts terms, or enables Cloud billing."""
import argparse
import datetime
import pathlib
import plistlib
import subprocess
import sys

ROOT = pathlib.Path(__file__).resolve().parents[1]
EDITOR = pathlib.Path('/Applications/Unity/Hub/Editor/6000.3.5f2/Unity.app/Contents/MacOS/Unity')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('action', choices=['check', 'compile', 'build-mac', 'build-windows', 'local-host', 'local-client'])
    parser.add_argument('--editor', type=pathlib.Path, default=EDITOR)
    args = parser.parse_args()
    if args.action == 'check':
        print(f'Editor installed: {args.editor.is_file()}')
        print(f'Mac build exists: {(ROOT / "Builds/Mac/Phase0.app").is_dir()}')
        return 0 if args.editor.is_file() else 2

    evidence = ROOT / 'Evidence/Raw'
    evidence.mkdir(parents=True, exist_ok=True)
    timestamp = datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
    log = evidence / f'{args.action}-{timestamp}.log'
    if args.action.startswith('local-'):
        app = ROOT / 'Builds/Mac/Phase0.app'
        info = app / 'Contents/Info.plist'
        if not info.is_file():
            print('BLOCKED: build the Mac sample first.', file=sys.stderr)
            return 2
        with info.open('rb') as stream:
            executable = plistlib.load(stream)['CFBundleExecutable']
        command = [str(app / 'Contents/MacOS' / executable), '-phase0-role', args.action[6:],
                   '-phase0-port', '7777', '-screen-fullscreen', '0',
                   '-screen-width', '960', '-screen-height', '540', '-logFile', str(log)]
        process = subprocess.Popen(command, cwd=ROOT, start_new_session=True,
                                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        print(f'Started PID {process.pid}; startup and connection still need verification. Log: {log}')
        return 0

    if not args.editor.is_file():
        print(f'BLOCKED: Unity Editor not installed at {args.editor}', file=sys.stderr)
        return 2
    command = [str(args.editor), '-batchmode', '-nographics', '-quit', '-projectPath', str(ROOT), '-logFile', str(log)]
    if args.action != 'compile':
        target, method = ('OSXUniversal', 'BuildMac') if args.action == 'build-mac' else ('Win64', 'BuildWindows')
        command.extend(['-buildTarget', target, '-executeMethod', f'Phase0Tools.{method}'])
    print(f'Running {args.action}. Close this project in the Editor first. Log: {log}', flush=True)
    result = subprocess.run(command, cwd=ROOT)
    print(f'Unity exit code: {result.returncode}. Inspect the log before recording a pass.')
    return result.returncode


if __name__ == '__main__':
    sys.exit(main())
