#!/usr/bin/env python3
"""Repeatable local Unity checks. Never signs in, accepts terms, or enables Cloud billing."""
import argparse
import datetime
import ipaddress
import os
import pathlib
import plistlib
import re
import shutil
import subprocess
import sys

import core_experiment
import neighborhood_experiment

ROOT = pathlib.Path(__file__).resolve().parents[1]
EDITOR = pathlib.Path('/Applications/Unity/Hub/Editor/6000.3.5f2/Unity.app/Contents/MacOS/Unity')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('action', choices=['check', 'compile', 'navmesh', 'experiment-core', 'build-mac', 'build-chase', 'build-neighborhood', 'build-doran', 'build-boramae', 'build-player-experience', 'build-movement-playground', 'build-core-experience', 'build-neighborhood-experience', 'build-foundation', 'build-core-fun', 'build-complete-game', 'build-neighborhood-pursuit', 'build-pvp', 'build-pvp-windows', 'build-windows', 'local-host', 'local-client'])
    parser.add_argument('--editor', type=pathlib.Path, default=EDITOR)
    parser.add_argument('--scenario', action='store_true', help='Opt-in scripted client interaction integration scenario')
    parser.add_argument('--headless', action='store_true', help='Run a network test process without rendering')
    parser.add_argument('--stability', choices=['host', 'client', 'reconnect'], help='Opt-in real-process item and reusable-slot checks')
    parser.add_argument('--movement-sample', action='store_true', help='Rendered W/S input sample (45 seconds in the chase scene)')
    maps = parser.add_mutually_exclusive_group()
    maps.add_argument('--chase', action='store_true', help='Run the preserved chase prototype')
    maps.add_argument('--neighborhood', action='store_true', help='Run the main neighborhood blockout')
    maps.add_argument('--doran', action='store_true', help='Run the separate Doran Village A-01 test scene')
    maps.add_argument('--b01', action='store_true', help='Run the Boramae Park B-01 playground slice')
    maps.add_argument('--pvp', action='store_true', help='Run PvP Prototype v0.1')
    maps.add_argument('--playground', choices=['a', 'b', 'c'], help='Movement Playground A: v1 FPV, B: v2 FPV, C: v2 third person')
    maps.add_argument('--core-experience', choices=['round', 'practice', 'straight', 'loop'],
                      help='Core Experience v2 scene and chase setup')
    maps.add_argument('--neighborhood-experience', choices=['round', 'practice'],
                      help='Run Neighborhood Experience v1')
    maps.add_argument('--core-fun', choices=['round', 'practice'], help='Run Core Fun v1')
    maps.add_argument('--foundation', choices=['round', 'practice'], help='Run Movement & World Foundation v1')
    parser.add_argument('--foundation-check', choices=['ground', 'slide-climb', 'walls', 'police-collision', 'coverage', 'performance'])
    parser.add_argument('--regenerate-core-fun-scene', action='store_true')
    parser.add_argument('--regenerate-foundation-scene', action='store_true')
    parser.add_argument('--neighborhood-check', choices=['inertia', 'slide', 'parkour', 'pursuit', 'repeat', 'performance'],
                        help='Run one Neighborhood comparison through the existing experiment recorder')
    parser.add_argument('--neighborhood-inertia', choices=['145', '90', '50'])
    parser.add_argument('--neighborhood-cap', choices=['24', '26', '34'])
    parser.add_argument('--neighborhood-short-warning', action='store_true')
    parser.add_argument('--neighborhood-e02', action='store_true', help='Use E02 movement on the Neighborhood map')
    parser.add_argument('--regenerate-neighborhood-scene', action='store_true')
    parser.add_argument('--regenerate-core-scene', action='store_true', help='Rebuild the Core Experience scene before the Mac build')
    parser.add_argument('--core-test', action='store_true', help='Run the selected Core Experience mode with scripted local input')
    parser.add_argument('--police-speed', type=int, choices=[29, 26], help='Core E01 host flat pursuit speed')
    parser.add_argument('--experiment-id', default='E01', help='Identifier for the Core balance record')
    parser.add_argument('--trials', type=int, default=5, help='Repetitions per E01 scenario and variant')
    parser.add_argument('--trial-timeout', type=float, default=40, help='E01 per-process wall-clock limit in seconds')
    parser.add_argument('--depth-check', choices=['pursuit', 'timing', 'repeat'],
                        help='E02 trials at the fixed 29 u/s police speed')
    parser.add_argument('--route-check', action='store_true', help='Measure the two non-pursuit routes to the same terrace goal')
    parser.add_argument('--e01-depth', action='store_true', help='Use the previous parkour and pursuit profile on the same Core scene')
    parser.add_argument('--old-police', action='store_true', help='Use the previous police logic on the same Core Experience course')
    parser.add_argument('--first-person', action='store_true', help='Start Core Experience in first person')
    parser.add_argument('--playground-npc', action='store_true', help='Enable police and normal rounds in Movement Playground')
    parser.add_argument('--lan', action='store_true', help='Allow same-network IPv4 connections to the PvP host')
    parser.add_argument('--address', type=ipaddress.IPv4Address, help='Host LAN IPv4 address for a PvP client')
    parser.add_argument('--pvp-test', type=int, choices=[2, 4], help='Number of independent players for PvP integration checks')
    parser.add_argument('--b01-test', action='store_true', help='Verify B-01 routes and capture the art comparison')
    parser.add_argument('--b01-tour', action='store_true', help='Measure a 45-second rendered B-01 art route')
    parser.add_argument('--b01-blockout', action='store_true', help='Show B-01 blockout visuals with the same physical geometry')
    parser.add_argument('--experience', choices=['baseline', 'v1'], help='Use the B-01 Player Experience comparison app')
    parser.add_argument('--free-move', action='store_true', help='Start solo B-01 with no police or timer')
    parser.add_argument('--chase-test', action='store_true', help='Opt-in real-process police checks')
    parser.add_argument('--round-test', action='store_true', help='Opt-in two-process v6 round checks')
    parser.add_argument('--pursuit-test', action='store_true', help='Opt-in original chase map pursuit checks and game captures')
    parser.add_argument('--neighborhood-test', action='store_true', help='Opt-in main neighborhood route and patrol checks')
    parser.add_argument('--ramp-test', action='store_true', help='Opt-in main neighborhood uphill access checks')
    parser.add_argument('--doran-test', action='store_true', help='Opt-in Doran route, sightline, patrol and camera checks')
    parser.add_argument('--prep-seconds', type=int, choices=range(1, 3601), metavar='SECONDS', help='Host preparation duration')
    parser.add_argument('--hunt-seconds', type=int, choices=range(1, 3601), metavar='SECONDS', help='Host hunt duration')
    parser.add_argument('--port', type=int, default=7777, help='Loopback host/client port')
    args = parser.parse_args()
    if not 1 <= args.port <= 65535:
        parser.error('--port must be between 1 and 65535')
    if args.lan and (not args.pvp or args.action != 'local-host'):
        parser.error('--lan requires local-host --pvp')
    if args.address is not None and (not args.pvp or args.action != 'local-client'):
        parser.error('--address requires local-client --pvp')
    if args.pvp_test and (not args.pvp or not args.action.startswith('local-')):
        parser.error('--pvp-test requires local-host or local-client with --pvp')
    if args.pvp and (args.scenario or args.stability or args.movement_sample or args.chase_test or args.round_test or args.pursuit_test):
        parser.error('PvP uses its own validation mode')
    if args.neighborhood_test and (args.action != 'local-host' or not args.neighborhood):
        parser.error('--neighborhood-test requires local-host --neighborhood')
    if args.ramp_test and (args.action != 'local-host' or not args.neighborhood or args.neighborhood_test):
        parser.error('--ramp-test requires local-host --neighborhood without --neighborhood-test')
    if args.neighborhood and (args.chase_test or args.pursuit_test):
        parser.error('--chase-test and --pursuit-test require the preserved chase map')
    if args.doran_test and (args.action != 'local-host' or not args.doran):
        parser.error('--doran-test requires local-host --doran')
    if args.doran and (args.chase_test or args.pursuit_test or args.round_test):
        parser.error('Doran Village has its own level design test')
    if (args.b01_test or args.b01_tour or args.b01_blockout) and not args.b01:
        parser.error('B-01 options require --b01')
    if args.b01_test and args.b01_tour:
        parser.error('Run B-01 validation and performance sampling separately')
    if args.experience and (not args.b01 or not args.action.startswith('local-')):
        parser.error('--experience requires a local host or client with --b01')
    if args.free_move and (not args.experience or args.action != 'local-host'
                          or args.stability or args.scenario or args.movement_sample
                          or args.b01_test or args.b01_tour or args.round_test):
        parser.error('--free-move requires a solo comparison host')
    if args.playground and not args.action.startswith('local-'):
        parser.error('--playground requires a local host or client')
    if args.playground_npc and not args.playground:
        parser.error('--playground-npc requires --playground')
    if args.regenerate_core_scene and args.action != 'build-core-experience':
        parser.error('--regenerate-core-scene requires build-core-experience')
    if (args.core_experience or args.core_test or args.old_police or args.first_person and not args.core_fun) and (
            not args.core_experience or not args.action.startswith('local-')):
        parser.error('Core Experience options require local-host or local-client with --core-experience')
    if args.core_test and (args.action != 'local-host' or args.round_test):
        parser.error('--core-test requires a single local host without --round-test')
    if args.e01_depth and (not args.core_experience or not args.action.startswith('local-')):
        parser.error('--e01-depth requires a Core Experience local host or client')
    if args.police_speed is not None and (
            args.action != 'local-host' or args.core_experience not in ('round', 'straight', 'loop')
            or args.old_police or args.core_test or args.round_test or args.stability):
        parser.error('--police-speed requires an ordinary Core Experience police host')
    if args.depth_check and (args.action != 'experiment-core' or args.route_check):
        parser.error('--depth-check requires experiment-core without --route-check')
    if args.neighborhood_experience and not args.action.startswith('local-'):
        parser.error('--neighborhood-experience requires a local host or client')
    if any([args.neighborhood_inertia, args.neighborhood_cap, args.neighborhood_short_warning, args.neighborhood_e02]) and (
            not args.neighborhood_experience or args.action != 'local-host'):
        parser.error('Neighborhood profiles are selected by the local host')
    if args.neighborhood_check and (args.action != 'experiment-core' or args.depth_check or args.route_check):
        parser.error('--neighborhood-check requires experiment-core without other cases')
    if args.regenerate_neighborhood_scene and args.action not in ('build-neighborhood-experience', 'build-neighborhood-pursuit'):
        parser.error('--regenerate-neighborhood-scene requires a neighborhood build')
    if args.core_fun and not args.action.startswith('local-'):
        parser.error('--core-fun requires a local host or client')
    if args.foundation and not args.action.startswith('local-'):
        parser.error('--foundation requires a local host or client')
    if args.foundation_check and (args.action != 'experiment-core' or args.neighborhood_check or args.depth_check or args.route_check):
        parser.error('--foundation-check requires experiment-core without other cases')
    if args.regenerate_core_fun_scene and args.action != 'build-core-fun':
        parser.error('--regenerate-core-fun-scene requires build-core-fun')
    if args.regenerate_foundation_scene and args.action != 'build-foundation':
        parser.error('--regenerate-foundation-scene requires build-foundation')
    if args.action == 'experiment-core':
        if (not re.fullmatch(r'[A-Za-z0-9][A-Za-z0-9_-]{0,31}', args.experiment_id)
                or args.trials < 2 or not 0 < args.trial_timeout < float('inf')):
            parser.error('core experiments require a valid ID, at least two repetitions and a finite positive timeout')
        if args.prep_seconds is not None or args.hunt_seconds is not None or args.core_experience:
            parser.error('experiment-core sets the scenario and round times for both variants')
        try:
            if args.foundation_check:
                return neighborhood_experiment.experiment(ROOT, app_executable(ROOT / neighborhood_experiment.FOUNDATION_APP), args)
            if args.neighborhood_check:
                return neighborhood_experiment.experiment(ROOT, app_executable(ROOT / neighborhood_experiment.APP), args)
            return core_experiment.experiment(ROOT, app_executable(ROOT / core_experiment.CORE_APP), args)
        except (OSError, ValueError) as error:
            print(f'Core experiment blocked: {error}', file=sys.stderr)
            return 2
    if args.action == 'check':
        print(f'Editor installed: {args.editor.is_file()}')
        print(f'Mac build exists: {(ROOT / "Builds/Mac/Phase0.app").is_dir()}')
        return 0 if args.editor.is_file() else 2

    evidence = ROOT / 'Evidence/Raw'
    evidence.mkdir(parents=True, exist_ok=True)
    timestamp = datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
    log = evidence / f'{args.action}-{timestamp}.log'
    if args.action.startswith('local-'):
        if args.pvp:
            app_name, build = 'PvpPrototypeV01', 'build-pvp'
        elif args.core_fun:
            app_name, build = 'CoreFunAlley', 'build-core-fun'
        elif args.foundation:
            app_name, build = 'MovementWorldFoundationV1', 'build-foundation'
        elif args.neighborhood_experience:
            app_name, build = 'NeighborhoodExperienceV1', 'build-neighborhood-experience'
        elif args.core_experience:
            app_name, build = 'CoreExperienceV2', 'build-core-experience'
        elif args.playground:
            app_name, build = 'MovementPlaygroundV2Motion', 'build-movement-playground'
        elif args.experience:
            app_name, build = 'PlayerExperienceV1', 'build-player-experience'
        elif args.b01:
            app_name, build = 'BoramaeParkB01QuickGrab', 'build-boramae'
        elif args.doran:
            app_name, build = 'DoranVillageA01Parkour', 'build-doran'
        elif args.neighborhood:
            app_name, build = 'MainNeighborhoodRamps', 'build-neighborhood'
        elif args.chase:
            app_name, build = 'NeighborhoodChase', 'build-chase'
        else:
            app_name, build = 'Phase0', 'build-mac'
        app = ROOT / f'Builds/Mac/{app_name}.app'
        info = app / 'Contents/Info.plist'
        if not info.is_file():
            print(f'Build missing. Run python3 tools/phase0.py {build} first.', file=sys.stderr)
            return 2
        if args.action == 'local-client' and not args.headless:
            # A distinct bundle id lets macOS and UI tools select the client independently.
            source = app
            instance = f'-{os.getpid()}' if args.pvp or args.experience or args.playground or args.core_experience or args.neighborhood_experience or args.foundation or args.core_fun else ''
            app = ROOT / f'Builds/Mac/{app_name}Client{instance}.app'
            if app.exists():
                shutil.rmtree(app)
            shutil.copytree(source, app, symlinks=True)
            info = app / 'Contents/Info.plist'
            with info.open('rb') as stream:
                client_info = plistlib.load(stream)
            client_info['CFBundleIdentifier'] = f'com.copsandrobbers.{app_name.lower()}.client{instance}'
            client_info['CFBundleName'] = app_name + 'Client' + instance
            client_info['CFBundleDisplayName'] = app_name + 'Client' + instance
            with info.open('wb') as stream:
                plistlib.dump(client_info, stream)
            subprocess.run(['codesign', '--force', '--deep', '--sign', '-', str(app)], check=True)
        command = [str(app_executable(app)), '-phase0-role', args.action[6:],
                   '-phase0-port', str(args.port), '-screen-fullscreen', '0',
                   '-screen-width', '960', '-screen-height', '540', '-logFile', str(log)]
        if args.lan:
            command.append('-pvp-lan')
        if args.address is not None:
            command.extend(['-pvp-address', str(args.address)])
        if args.pvp_test:
            command.extend(['-pvp-test', str(args.pvp_test)])
            if args.action == 'local-host':
                if args.prep_seconds is None:
                    args.prep_seconds = 3
                if args.hunt_seconds is None:
                    args.hunt_seconds = 90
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
        if args.neighborhood_test:
            command.extend(['-neighborhood-test', '-neighborhood-captures', str(evidence)])
            if args.prep_seconds is None:
                args.prep_seconds = 45
        if args.ramp_test:
            command.append('-ramp-test')
            if args.prep_seconds is None:
                args.prep_seconds = 120
        if args.doran_test:
            command.extend(['-doran-test', '-doran-captures', str(evidence)])
            if args.prep_seconds is None:
                args.prep_seconds = 45
        if args.b01_test:
            command.extend(['-b01-test', '-b01-captures', str(evidence)])
            if args.prep_seconds is None:
                args.prep_seconds = 40
        if args.b01_tour:
            command.append('-b01-tour')
            if args.prep_seconds is None:
                args.prep_seconds = 65
        if args.b01_blockout:
            command.append('-b01-blockout')
        if args.experience:
            command.append('-experience-course')
        if args.experience == 'v1':
            command.append('-player-experience')
        if args.core_experience:
            if args.core_test:
                command.extend(['-playground-test', '-core-test', '-playground-captures', str(evidence)])
            if args.core_experience != 'round':
                command.append('-core-' + args.core_experience)
            if args.first_person:
                command.append('-core-first')
            if args.old_police:
                command.append('-core-legacy-police')
            if args.e01_depth:
                command.append('-core-e01-depth')
            if args.police_speed is not None:
                command.extend(['-core-police-flat-speed', str(args.police_speed)])
        if args.core_fun and args.first_person:
            command.append('-core-first')
        if args.foundation == 'practice' or args.core_fun == 'practice':
            command.append('-core-practice')
        if args.neighborhood_experience:
            if args.neighborhood_experience == 'practice':
                command.append('-core-practice')
            if args.neighborhood_inertia:
                command.extend(['-neighborhood-inertia', args.neighborhood_inertia])
            if args.neighborhood_cap:
                command.extend(['-neighborhood-cap', args.neighborhood_cap])
            if args.neighborhood_e02:
                command.append('-neighborhood-e02')
            if args.neighborhood_short_warning:
                command.append('-neighborhood-warning-short')
            command.append('-neighborhood-key-trace')
        if args.playground == 'a':
            command.append('-playground-v1')
        if args.playground == 'c':
            command.append('-playground-third')
        if args.playground_npc:
            command.append('-playground-npc')
        if args.free_move:
            command.append('-experience-free')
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
    elif args.action == 'build-neighborhood':
        command.extend(['-buildTarget', 'OSXUniversal', '-executeMethod', 'ChasePrototypeTools.BuildMainNeighborhoodMac'])
    elif args.action == 'build-doran':
        command.extend(['-buildTarget', 'OSXUniversal', '-executeMethod', 'ChasePrototypeTools.BuildDoranVillageMac'])
    elif args.action == 'build-boramae':
        command.extend(['-buildTarget', 'OSXUniversal', '-executeMethod', 'ChasePrototypeTools.BuildBoramaeMac'])
    elif args.action == 'build-player-experience':
        command.extend(['-buildTarget', 'OSXUniversal', '-executeMethod', 'ChasePrototypeTools.BuildPlayerExperienceMac'])
    elif args.action == 'build-neighborhood-pursuit':
        command.extend(['-buildTarget', 'OSXUniversal', '-executeMethod', 'ChasePrototypeTools.BuildNeighborhoodPursuitMac'])
        if args.regenerate_neighborhood_scene:
            command.append('-regenerate-neighborhood')
    elif args.action == 'build-complete-game':
        command.extend(['-buildTarget', 'OSXUniversal', '-executeMethod', 'ChasePrototypeTools.BuildCompleteGameMac'])
    elif args.action == 'build-core-fun':
        command.extend(['-buildTarget', 'OSXUniversal', '-executeMethod', 'ChasePrototypeTools.BuildCoreFunMac'])
        if args.regenerate_core_fun_scene:
            command.append('-core-fun-regenerate')
    elif args.action == 'build-foundation':
        command.extend(['-buildTarget', 'OSXUniversal', '-executeMethod', 'ChasePrototypeTools.BuildMovementWorldFoundationMac'])
        if args.regenerate_foundation_scene:
            command.append('-foundation-regenerate')
    elif args.action == 'build-neighborhood-experience':
        command.extend(['-buildTarget', 'OSXUniversal', '-executeMethod', 'ChasePrototypeTools.BuildNeighborhoodExperienceMac'])
        if args.regenerate_neighborhood_scene:
            command.append('-neighborhood-regenerate')
    elif args.action == 'build-core-experience':
        command.extend(['-buildTarget', 'OSXUniversal', '-executeMethod', 'ChasePrototypeTools.BuildCoreExperienceMac'])
        if args.regenerate_core_scene:
            command.append('-core-regenerate')
    elif args.action == 'build-movement-playground':
        command.extend(['-buildTarget', 'OSXUniversal', '-executeMethod', 'ChasePrototypeTools.BuildMovementPlaygroundMac'])
    elif args.action == 'build-pvp':
        command.extend(['-buildTarget', 'OSXUniversal', '-executeMethod', 'ChasePrototypeTools.BuildPvpMac'])
    elif args.action == 'build-pvp-windows':
        playback_roots = [
            args.editor.parent.parent / 'PlaybackEngines',
            args.editor.parent / 'Data' / 'PlaybackEngines',
        ]
        if not any((path / 'WindowsStandaloneSupport').is_dir() for path in playback_roots):
            print('BLOCKED: install Windows Build Support for this Unity Editor.', file=sys.stderr)
            return 2
        command.extend(['-buildTarget', 'Win64', '-executeMethod', 'ChasePrototypeTools.BuildPvpWindows'])
    elif args.action != 'compile':
        target, method = ('OSXUniversal', 'BuildMac') if args.action == 'build-mac' else ('Win64', 'BuildWindows')
        command.extend(['-buildTarget', target, '-executeMethod', f'Phase0Tools.{method}'])
    print(f'Running {args.action}. Close this project in the Editor first. Log: {log}', flush=True)
    recorded_app = {'build-core-experience': core_experiment.CORE_APP,
                    'build-neighborhood-experience': neighborhood_experiment.APP,
                    'build-neighborhood-pursuit': pathlib.Path('Builds/Mac/NeighborhoodPursuitV3.app'),
                    'build-complete-game': pathlib.Path('Builds/Mac/CompleteGameMVP.app'),
                    'build-core-fun': pathlib.Path('Builds/Mac/CoreFunAlley.app'),
                    'build-foundation': neighborhood_experiment.FOUNDATION_APP}.get(args.action)
    build_inputs = core_experiment.source_snapshot(ROOT) if recorded_app else None
    result = subprocess.run(command, cwd=ROOT)
    if build_inputs is not None and result.returncode == 0:
        core_experiment.record_build(ROOT, log, build_inputs, recorded_app)
    print(f'Unity exit code: {result.returncode}. Inspect the log before recording a pass.')
    return result.returncode


def app_executable(app):
    with (app / 'Contents/Info.plist').open('rb') as stream:
        name = plistlib.load(stream)['CFBundleExecutable']
    return app / 'Contents/MacOS' / name


if __name__ == '__main__':
    sys.exit(main())
