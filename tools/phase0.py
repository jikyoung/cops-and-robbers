#!/usr/bin/env python3
"""Repeatable local Unity checks. Never signs in, accepts terms, or enables Cloud billing."""
import argparse
import datetime
import pathlib
import plistlib
import shutil
import subprocess
import sys

ROOT = pathlib.Path(__file__).resolve().parents[1]
EDITOR = pathlib.Path('/Applications/Unity/Hub/Editor/6000.3.5f2/Unity.app/Contents/MacOS/Unity')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('action', choices=['check', 'compile', 'navmesh', 'build-mac', 'build-chase', 'build-windows', 'local-host', 'local-client'])
    parser.add_argument('--editor', type=pathlib.Path, default=EDITOR)
    parser.add_argument('--scenario', action='store_true', help='Opt-in scripted client interaction integration scenario')
    parser.add_argument('--headless', action='store_true', help='Run a network test process without rendering')
    parser.add_argument('--stability', choices=['host', 'client', 'reconnect'], help='Opt-in real-process item and reusable-slot checks')
    parser.add_argument('--movement-sample', action='store_true', help='Rendered W/S input sample (45 seconds in the chase scene)')
    parser.add_argument('--chase', action='store_true', help='Run the small police-chase build instead of the original sample')
    parser.add_argument('--chase-test', action='store_true', help='Opt-in real-process police checks')
    parser.add_argument('--round-test', action='store_true', help='Opt-in two-process v6 round checks')
    parser.add_argument('--pursuit-test', action='store_true', help='Opt-in main-map pursuit checks and game captures')
    parser.add_argument('--prep-seconds', type=int, choices=range(1, 3601), metavar='SECONDS', help='Host preparation duration')
    parser.add_argument('--hunt-seconds', type=int, choices=range(1, 3601), metavar='SECONDS', help='Host hunt duration')
    parser.add_argument('--port', type=int, default=7777, help='Loopback host/client port')
    args = parser.parse_args()
    if not 1 <= args.port <= 65535:
        parser.error('--port must be between 1 and 65535')
    if args.action == 'check':
        print(f'Editor installed: {args.editor.is_file()}')
        print(f'Mac build exists: {(ROOT / "Builds/Mac/Phase0.app").is_dir()}')
        return 0 if args.editor.is_file() else 2

    evidence = ROOT / 'Evidence/Raw'
    evidence.mkdir(parents=True, exist_ok=True)
    timestamp = datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
    log = evidence / f'{args.action}-{timestamp}.log'
    if args.action.startswith('local-'):
        app_name = 'NeighborhoodChase' if args.chase else 'Phase0'
        app = ROOT / f'Builds/Mac/{app_name}.app'
        info = app / 'Contents/Info.plist'
        if not info.is_file():
            build = 'build-chase' if args.chase else 'build-mac'
            print(f'Build missing. Run python3 tools/phase0.py {build} first.', file=sys.stderr)
            return 2
        if args.action == 'local-client':
            # A distinct bundle id lets macOS and UI tools select the client independently.
            source = app
            app = ROOT / f'Builds/Mac/{app_name}Client.app'
            if app.exists():
                shutil.rmtree(app)
            shutil.copytree(source, app, symlinks=True)
            info = app / 'Contents/Info.plist'
            with info.open('rb') as stream:
                client_info = plistlib.load(stream)
            client_info['CFBundleIdentifier'] = f'com.copsandrobbers.{app_name.lower()}.client'
            client_info['CFBundleName'] = app_name + 'Client'
            client_info['CFBundleDisplayName'] = app_name + 'Client'
            with info.open('wb') as stream:
                plistlib.dump(client_info, stream)
            subprocess.run(['codesign', '--force', '--deep', '--sign', '-', str(app)], check=True)
        with info.open('rb') as stream:
            executable = plistlib.load(stream)['CFBundleExecutable']
        command = [str(app / 'Contents/MacOS' / executable), '-phase0-role', args.action[6:],
                   '-phase0-port', str(args.port), '-screen-fullscreen', '0',
                   '-screen-width', '960', '-screen-height', '540', '-logFile', str(log)]
        if args.scenario:
            command.extend(['-phase0-scenario', 'interaction'])
        if args.stability:
            command.extend(['-phase0-stability', args.stability])
        if args.movement_sample:
            command.extend(['-phase0-scenario', 'movement'])
        if args.chase_test:
            command.append('-chase-test')
        if args.round_test:
            command.append('-round-test')
        if args.pursuit_test:
            command.extend(['-pursuit-test', '-pursuit-captures', str(evidence)])
        if args.prep_seconds is not None:
            command.extend(['-round-preparation', str(args.prep_seconds)])
        if args.hunt_seconds is not None:
            command.extend(['-round-hunt', str(args.hunt_seconds)])
        if args.headless:
            command.extend(['-batchmode', '-nographics'])
        process = subprocess.Popen(command, cwd=ROOT, start_new_session=True,
                                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        print(f'Started PID {process.pid}; startup and connection still need verification. Log: {log}')
        return 0

    if not args.editor.is_file():
        print(f'BLOCKED: Unity Editor not installed at {args.editor}', file=sys.stderr)
        return 2
    command = [str(args.editor), '-batchmode', '-nographics', '-quit', '-projectPath', str(ROOT), '-logFile', str(log)]
    if args.action == 'navmesh':
        command.remove('-quit')
        command.extend(['-executeMethod', 'Phase0Tools.RunNavMeshProbeBatch'])
    elif args.action == 'build-chase':
        command.extend(['-buildTarget', 'OSXUniversal', '-executeMethod', 'ChasePrototypeTools.BuildMac'])
    elif args.action != 'compile':
        target, method = ('OSXUniversal', 'BuildMac') if args.action == 'build-mac' else ('Win64', 'BuildWindows')
        command.extend(['-buildTarget', target, '-executeMethod', f'Phase0Tools.{method}'])
    print(f'Running {args.action}. Close this project in the Editor first. Log: {log}', flush=True)
    result = subprocess.run(command, cwd=ROOT)
    print(f'Unity exit code: {result.returncode}. Inspect the log before recording a pass.')
    return result.returncode


if __name__ == '__main__':
    sys.exit(main())
