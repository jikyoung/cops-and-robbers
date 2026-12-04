"""Neighborhood comparisons using the Core experiment build manifest and process evidence."""
from collections import defaultdict
import json
from pathlib import Path
import platform
from statistics import median
import tempfile

from core_experiment import (
    build_payload_sha256, launch_trial, process_result, read_events, sha256_paths, source_snapshot, stamp, write_json,
)

APP = Path('Builds/Mac/NeighborhoodExperienceV1.app')
FOUNDATION_APP = Path('Builds/Mac/MovementWorldFoundationV1.app')
DEFAULT = {'acceleration': 90, 'brake': 120, 'cap': 26, 'warning': 0.48, 'basic': True}


def variants(case):
    if case == 'inertia':
        return [(str(acceleration), ('-neighborhood-inertia', str(acceleration)),
                 DEFAULT | {'acceleration': acceleration, 'brake': brake})
                for acceleration, brake in ((145, 185), (90, 120), (50, 70))]
    if case == 'slide':
        return [(str(cap), ('-neighborhood-cap', str(cap)), DEFAULT | {'cap': cap}) for cap in (24, 26, 34)]
    if case == 'pursuit':
        return [('0.30', ('-neighborhood-warning-short',), DEFAULT | {'warning': 0.30}), ('0.48', (), DEFAULT)]
    if case == 'performance':
        legacy = DEFAULT | {'acceleration': 145, 'brake': 185, 'cap': 34, 'basic': False}
        return [('E02', ('-neighborhood-e02',), legacy), ('neighborhood', (), DEFAULT)]
    return [('default', (), DEFAULT)]


def parse(log, **status):
    result = process_result(log, **status)
    try:
        settings = read_events(log, 'NEIGHBORHOOD_SETTINGS ')
        outcomes = read_events(log, 'NEIGHBORHOOD_OUTCOME ')
    except ValueError as error:
        if result['test_status'] != 'passed':
            return result
        return result | {'test_status': 'failed', 'reason': str(error)}
    result['settings'] = settings[0] if len(settings) == 1 else None
    result['measured_outcome'] = outcomes[0] if len(outcomes) == 1 else None
    if result['test_status'] == 'passed' and (not result['settings'] or not result['measured_outcome']):
        result.update(test_status='failed', reason='Neighborhood runtime evidence is incomplete')
    return result


def summarize(trials):
    groups = defaultdict(list)
    for trial in trials:
        groups[trial['variant']].append(trial)
    summary = {}
    for variant, rows in groups.items():
        passed = [row['measured_outcome'] for row in rows if row['test_status'] == 'passed']
        metrics = {}
        for key in passed[0] if passed else ():
            values = [row[key] for row in passed]
            if any(values):
                if isinstance(values[0], str):
                    metrics[key] = sorted(set(values))
                else:
                    metrics[key] = sum(values) if isinstance(values[0], bool) else round(median(values), 4)
        summary[variant] = {'attempts': len(rows), 'passed': len(passed), 'metrics': metrics}
    return summary


def experiment(root, executable, args):
    foundation = bool(args.foundation_check)
    app = FOUNDATION_APP if foundation else APP
    scene = app.stem
    build = json.loads((root / app.with_suffix('.build.json')).read_text())
    source = source_snapshot(root)
    if any(source[key] != build['build_inputs_after'][key]
           for key in ('base_sha', 'source_sha256', 'settings_assets_sha256')):
        raise ValueError(f'{scene} sources or settings changed after the build. Rebuild the same scene.')
    if build_payload_sha256(root, app) != build['build_payload_sha256']:
        raise ValueError('Neighborhood app payload differs from its build record.')
    case = args.foundation_check or args.neighborhood_check
    if args.headless and case == 'performance':
        raise ValueError('Neighborhood performance requires a focused rendered app.')
    if foundation:
        choices = [('foundation', (), {'foundation': True})]
        if case != 'walls':
            choices.insert(0, ('neighborhood', ('-foundation-baseline',), {'foundation': False}))
    else:
        choices = variants(case)
    raw = root / 'Evidence/Raw'
    raw.mkdir(parents=True, exist_ok=True)
    folder = Path(tempfile.mkdtemp(prefix=f'{args.experiment_id}-', dir=raw))
    manifest = folder / 'result.json'
    report = {'experiment_id': args.experiment_id, 'case': case, 'started_at_utc': stamp(),
              'source_at_execution': source, 'build': build, 'controller_sha256': sha256_paths(
                  root, {'tools/phase0.py', 'tools/core_experiment.py', 'tools/neighborhood_experiment.py'}),
              'environment': {'os': platform.platform(), 'headless': args.headless, 'window': [960, 540]},
              'status': 'in_progress', 'trials': []}
    write_json(manifest, report)
    print(f'Experiment record: {manifest}', flush=True)
    reference = None
    for repetition in range(1, args.trials + 1):
        for label, flags, expected in choices if repetition % 2 else reversed(choices):
            log = folder / f'{case}-{label}-{repetition:02d}.log'
            command = [str(executable), '-phase0-role', 'host', '-phase0-port', str(args.port),
                       '-screen-fullscreen', '0', '-screen-width', '960', '-screen-height', '540',
                       '-logFile', str(log), '-playground-test',
                       '-foundation-trial' if foundation else '-neighborhood-trial', case]
            if case in ('pursuit', 'repeat', 'coverage', 'police-collision'):
                command.extend(['-round-preparation', '3', '-round-hunt', '120'])
            else:
                command.extend(['-core-practice', '-round-preparation', '70'])
            if args.headless:
                command.extend(['-batchmode', '-nographics'])
            if not args.headless and case == 'parkour':
                command.extend(['-neighborhood-key-trace', '-playground-captures', str(folder)])
            if not args.headless and foundation and case in ('performance', 'slide-climb'):
                command.extend(['-playground-captures', str(log.with_suffix(''))])
            trial = launch_trial(root, command + list(flags), log, args.trial_timeout, parse)
            trial.update(variant=label, repetition=repetition, requested_settings=expected)
            if trial['test_status'] == 'passed':
                settings = trial['settings']
                independent = set(expected) | ({'localStep'} if foundation else set())
                same = {key: value for key, value in settings.items() if key not in independent}
                applied = all(isinstance(settings.get(key), (float, int)) and abs(settings[key] - value) < 0.001
                              for key, value in expected.items())
                valid = applied and settings.get('sprint') == 22 and settings.get('police') == 29 \
                    and settings.get('scene') == scene and bool(settings.get('buildGuid'))
                if not valid or reference is not None and same != reference:
                    trial.update(test_status='failed', reason='runtime settings differ from the planned comparison')
                else:
                    reference = same
            report['trials'].append(trial)
            write_json(manifest, report)
            print(f'{case} {label}/{repetition}: {trial["test_status"]}', flush=True)
    report.update(summary=summarize(report['trials']), finished_at_utc=stamp(),
                  status='passed' if all(row['test_status'] == 'passed' for row in report['trials']) else 'failed')
    write_json(manifest, report)
    return 0 if report['status'] == 'passed' else 1
