"""Record and compare the Core E01 Mac trial using the existing Unity probe."""
from collections import Counter
from datetime import datetime, timezone
import hashlib
import json
from pathlib import Path
import platform
import re
import statistics
import subprocess
import tempfile

CORE_APP = Path('Builds/Mac/CoreExperienceV2.app')
BUILD_RECORD = CORE_APP.with_suffix('.build.json')
PROBE_PASS = 'PLAYGROUND_SUITE PASS'
OUTCOMES = {'captured', 'escaped', 'not_captured', 'scenario_timeout', 'route_complete', 'route_incomplete', 'repeat_complete'}
PHYSICS_INPUTS = ('Assets', 'Packages', 'ProjectSettings')


def stamp():
    return datetime.now(timezone.utc).isoformat(timespec='seconds')


def git(root, *args):
    return subprocess.check_output(['git', *args], cwd=root)


def sha256_paths(root, paths):
    """Hash path names and contents, including deleted tracked inputs."""
    digest = hashlib.sha256()
    for relative in sorted(paths):
        path = root / relative
        digest.update(relative.encode() + b'\0')
        if path.is_file():
            content = path.read_bytes()
            if relative == 'ProjectSettings/ProjectSettings.asset':
                # Unity may add a trailing space to these empty YAML values when saving.
                content = re.sub(rb'(?m)^(  (?:cloudProjectId|projectName|organizationId):) +$', rb'\1', content)
            digest.update(hashlib.sha256(content).digest())
        else:
            digest.update(b'missing')
        digest.update(b'\0')
    return digest.hexdigest()


def source_snapshot(root):
    paths = set(git(root, 'ls-files', '-z', '--cached', '--others', '--exclude-standard',
                    '--', *PHYSICS_INPUTS).decode().strip('\0').split('\0'))
    source = {p for p in paths if Path(p).suffix in {'.cs', '.asmdef', '.asmref'}}
    changed = git(root, 'status', '--porcelain=v1', '-z', '--untracked-files=all', '--', *PHYSICS_INPUTS)
    return {
        'branch': git(root, 'branch', '--show-current').decode().strip(),
        'base_sha': git(root, 'rev-parse', 'HEAD').decode().strip(),
        'source_sha256': sha256_paths(root, source),
        'settings_assets_sha256': sha256_paths(root, paths - source),
        'working_tree_changed': bool(changed),
    }


def build_payload_sha256(root, app=CORE_APP):
    # Data identifies the playable code and scene across local re-signing.
    payload = root / app / 'Contents/Resources/Data'
    inputs = {p.relative_to(payload).as_posix() for p in payload.rglob('*') if p.is_file()}
    if not inputs:
        raise ValueError('Core build payload is missing')
    return sha256_paths(payload, inputs)


def write_json(path, data):
    temporary = path.with_suffix('.tmp')
    temporary.write_text(json.dumps(data, indent=2, ensure_ascii=False) + '\n')
    temporary.replace(path)


def record_build(root, log, inputs_before, app=CORE_APP):
    data = {
        'built_at_utc': stamp(),
        'application': app.as_posix(),
        'build_payload_sha256': build_payload_sha256(root, app),
        'build_inputs_before': inputs_before,
        'build_inputs_after': source_snapshot(root),
        'build_log': log.relative_to(root).as_posix(),
    }
    build_record = app.with_suffix('.build.json')
    write_json(root / build_record, data)
    print(f'Build record: {root / build_record}')


def read_events(log, prefix):
    return [json.loads(line.removeprefix(prefix)) for line in log.splitlines() if line.startswith(prefix)]


def process_result(log, *, exit_code, timed_out=False, launch_error=None):
    suite_pass = sum(line.startswith(PROBE_PASS + ' ') for line in log.splitlines()) == 1
    failure_lines = [line for line in log.splitlines() if line.startswith((
        'PLAYGROUND_CASE FAIL', 'PHASE0_NET FAIL', 'InvalidOperationException:', 'NullReferenceException:'))]
    host_ready = any(line.startswith('PHASE0_NET start role=host ') and line.endswith('accepted=True')
                     for line in log.splitlines())
    result = {
        'process_started': launch_error is None, 'process_exit_code': exit_code,
        'process_timed_out': timed_out, 'host_ready': host_ready, 'suite_pass': suite_pass,
        'failure_lines': failure_lines, 'settings': None, 'samples': [], 'measured_outcome': None,
    }
    if launch_error:
        return result | {'test_status': 'launch_failed', 'reason': str(launch_error)}

    if timed_out:
        return result | {'test_status': 'timed_out', 'reason': 'the Unity process exceeded its wall-clock limit'}
    if exit_code != 0 or not host_ready or not suite_pass or failure_lines:
        return result | {'test_status': 'failed', 'reason': 'host, suite marker, or Unity exit status failed'}
    return result | {'test_status': 'passed'}


def parse_trial(log, **status):
    result = process_result(log, **status)
    if not result['process_started']:
        return result

    try:
        settings = read_events(log, 'CORE_E01_SETTINGS ')
        outcomes = read_events(log, 'CORE_E01_OUTCOME ')
        result['settings'] = settings[0] if len(settings) == 1 else None
        result['samples'] = read_events(log, 'CORE_E01_SAMPLE ')
        result['measured_outcome'] = outcomes[0] if len(outcomes) == 1 else None
    except (ValueError, TypeError) as error:
        return result | {'test_status': 'timed_out' if result['process_timed_out'] else 'failed', 'reason': str(error)}

    if result['test_status'] != 'passed':
        return result
    required_settings = COMPARE_SEPARATELY | {'scene', 'mode', 'players', 'sprint', 'buildGuid'}
    outcome = result['measured_outcome']
    if (not isinstance(result['settings'], dict) or not required_settings <= result['settings'].keys()
            or not isinstance(outcome, dict) or outcome.get('outcome') not in OUTCOMES
            or not set(METRICS) | {'misses', 'escaped'} <= outcome.keys() or len(result['samples']) < 2):
        return result | {'test_status': 'failed', 'reason': 'trial evidence is incomplete'}
    return result | {'test_status': 'passed'}


def trial_command(executable, log, mode, speed, port, headless):
    command = [str(executable), '-phase0-role', 'host', '-phase0-port', str(port),
               '-screen-fullscreen', '0', '-screen-width', '960', '-screen-height', '540',
               '-logFile', str(log), '-round-preparation', '3', '-round-hunt', '75',
               '-playground-test', '-core-e01-trial']
    if mode in {'straight', 'wall_escape'}:
        command += ['-core-straight' if mode == 'straight' else '-core-loop',
                    '-core-police-flat-speed', str(speed)]
    else:
        command.append('-core-practice')
        if mode == 'ground_route':
            command.append('-core-e01-ground-route')
    if headless:
        command += ['-batchmode', '-nographics']
    return command


def run_trial(root, executable, log, mode, variant, speed, port, headless, timeout, extra=()):
    command = trial_command(executable, log, mode, speed, port, headless) + list(extra)
    result = launch_trial(root, command, log, timeout, parse_trial)
    return result | {'variant': variant, 'mode': mode, 'requested_flat_chase_speed': speed}


def launch_trial(root, command, log, timeout, parser):
    try:
        process = subprocess.run(command, cwd=root, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
                                 timeout=timeout, check=False)
        status = {'exit_code': process.returncode}
    except subprocess.TimeoutExpired:
        status = {'exit_code': None, 'timed_out': True}
    except OSError as error:
        status = {'exit_code': None, 'launch_error': error}
    result = parser(log.read_text(errors='replace') if log.is_file() else '', **status)
    return result | {'raw_log': log.relative_to(root).as_posix(), 'command': command}


def comparison_error(trial, reference, varying=()):
    actual = trial['settings']
    if actual.get('scene') != 'CoreExperienceV2' or actual.get('mode') != trial['mode'] or actual.get('players') != 1:
        return 'scene, mode or player count differs from the trial'
    if actual.get('sprint') != 22 or not actual.get('buildGuid'):
        return 'thief sprint or Unity build ID differs from the trial'
    if trial['requested_flat_chase_speed'] is not None:
        if actual['police'].get('flatChase') != trial['requested_flat_chase_speed']:
            return 'host did not apply the requested flat pursuit speed'
        if actual['police'].get('warningSpeedLimit') != 29:
            return 'warning speed limit differs from the baseline'
    if reference is None:
        return None
    for key in ('thiefStart', 'policeStart', 'thiefHeading', 'policeHeading'):
        if any(abs(actual[key][axis] - reference[key][axis]) > 0.025 for axis in 'xyz'):
            return f'{key} differs between attempts'
    for key in ('initialGap', 'preparationSeconds', 'huntSeconds'):
        if abs(actual[key] - reference[key]) > 0.025:
            return f'{key} differs between attempts'
    excluded = COMPARE_SEPARATELY | set(varying)
    observed = {k: v for k, v in actual.items() if k not in excluded}
    expected = {k: v for k, v in reference.items() if k not in excluded}
    if observed != expected:
        return 'non-variant runtime settings differ'
    police = {k: v for k, v in actual['police'].items() if k != 'flatChase'}
    baseline = {k: v for k, v in reference['police'].items() if k != 'flatChase'}
    return 'non-variant police settings differ' if police != baseline else None


COMPARE_SEPARATELY = {'thiefStart', 'policeStart', 'thiefHeading', 'policeHeading', 'initialGap',
                      'preparationSeconds', 'huntSeconds', 'police'}
METRICS = ('seconds', 'firstSightSeconds', 'firstWarningSeconds', 'captureSeconds', 'escapeSeconds',
           'thiefDistance', 'thiefMeanSpeed', 'thiefPeakSpeed', 'policeChaseMeanSpeed',
           'policeChasePeakSpeed', 'minGap', 'finalGap')


def summarize(trials):
    groups = {}
    for trial in trials:
        groups.setdefault(f"{trial['mode']}:{trial['variant']}", []).append(trial)
    result = {}
    for name, group in groups.items():
        completed = [t['measured_outcome'] for t in group if t['test_status'] == 'passed']
        medians = {}
        for metric in (*METRICS, 'peakRise', 'peakAirGain', 'wallVisits', 'reacquisitions', 'completedLoops'):
            values = [sample[metric] for sample in completed if sample.get(metric, -1) >= 0]
            if values:
                medians[metric] = {'value': round(statistics.median(values), 4), 'n': len(values)}
        distances = {}
        for trial in group:
            if trial['test_status'] != 'passed':
                continue
            per_trial = {}
            for sample in trial['samples']:
                if sample['gap'] >= 0:
                    bucket = int(sample['seconds'] * 5 + 0.00001)
                    per_trial.setdefault(bucket, sample['gap'])
            for bucket, gap in per_trial.items():
                distances.setdefault(bucket, []).append(gap)
        result[name] = {
            'attempts': len(group), 'test_statuses': dict(Counter(t['test_status'] for t in group)),
            'outcomes': dict(Counter(t['outcome'] for t in completed)),
            'misses': sum(t['misses'] for t in completed), 'escaped': sum(t['escaped'] for t in completed),
            'medians': medians,
            'gap_by_elapsed_0_2s': [{'from_seconds': index / 5, 'median_gap': round(statistics.median(values), 4),
                                      'n': len(values)} for index, values in sorted(distances.items())],
        }
    return result


def trial_plan(args):
    if args.depth_check == 'pursuit':
        return {'wall_escape': [('E01', 29, ('-core-e01-depth',)), ('E02', 29, ())]}
    if args.depth_check == 'timing':
        return {'wall_route': [(style, None, (f'-core-e02-{style}',)) for style in ('early', 'window', 'late', 'angled')]}
    if args.depth_check == 'repeat':
        return {'wall_escape': [('repeat', 29, ('-core-e02-repeat',))]}
    if args.route_check:
        return {mode: [('route', None, ())] for mode in ('ground_route', 'wall_route')}
    return {mode: [('A', 29, ()), ('B', 26, ())] for mode in ('straight', 'wall_escape')}


def experiment(root, executable, args):
    build = json.loads((root / BUILD_RECORD).read_text())
    source = source_snapshot(root)
    identity = ('base_sha', 'source_sha256', 'settings_assets_sha256')
    if any(source[key] != build['build_inputs_after'][key] for key in identity):
        raise ValueError('Core sources or settings changed after the build. Run build-core-experience.')
    if build_payload_sha256(root) != build['build_payload_sha256']:
        raise ValueError('Core build payload differs from its build record. Run build-core-experience.')

    raw = root / 'Evidence/Raw'
    raw.mkdir(parents=True, exist_ok=True)
    folder = Path(tempfile.mkdtemp(prefix=f'{args.experiment_id}-', dir=raw))
    plan = trial_plan(args)
    report = {
        'schema_version': 1, 'experiment_id': args.experiment_id, 'run_id': folder.name,
        'started_at_utc': stamp(), 'source_at_execution': source, 'build': build,
        'controller_sha256': sha256_paths(root, {'tools/phase0.py', 'tools/core_experiment.py'}),
        'environment': {'os': platform.platform(), 'machine': platform.machine(), 'port': args.port,
                        'headless': args.headless, 'requested_window': [960, 540]},
        'plan': {'repetitions_per_variant': args.trials, 'process_timeout_seconds': args.trial_timeout,
                 'cases': list(plan), 'depth_check': args.depth_check},
        'status': 'in_progress', 'trials': [],
    }
    report_path = folder / 'result.json'
    write_json(report_path, report)
    print(f'Experiment record: {report_path}', flush=True)
    references = {}
    build_guid = None
    for mode, variants in plan.items():
        for index in range(1, args.trials + 1):
            order = variants if index % 2 == 1 else list(reversed(variants))
            for variant, speed, extra in order:
                log = folder / f'{mode}-{variant}-{index:02d}.log'
                trial = run_trial(root, executable, log, mode, variant, speed, args.port, args.headless, args.trial_timeout, extra)
                trial['repetition'] = index
                if trial['test_status'] == 'passed':
                    try:
                        varying = ('parkourDepth',) if args.depth_check == 'pursuit' else ()
                        reason = comparison_error(trial, references.get(mode), varying)
                        if args.depth_check and trial['settings'].get('parkourDepth') != (variant != 'E01'):
                            reason = 'host did not apply the requested parkour profile'
                    except (KeyError, TypeError) as error:
                        reason = f'invalid runtime settings: {error}'
                    actual_guid = trial['settings']['buildGuid']
                    if build_guid is not None and build_guid != actual_guid:
                        reason = 'Unity build ID changed between trials'
                    if reason:
                        trial.update(test_status='failed', reason=reason)
                    else:
                        build_guid = actual_guid
                        references.setdefault(mode, trial['settings'])
                report['trials'].append(trial)
                write_json(report_path, report)
                outcome = (trial['measured_outcome'] or {}).get('outcome', '-')
                print(f"{mode} {variant}/{index}: {trial['test_status']} outcome={outcome}", flush=True)

    report['summary'] = summarize(report['trials'])
    report['build_guid'] = build_guid
    report['finished_at_utc'] = stamp()
    report['status'] = 'passed' if all(t['test_status'] == 'passed' for t in report['trials']) else 'failed'
    write_json(report_path, report)
    return 0 if report['status'] == 'passed' else 1
