import json
import unittest

import core_experiment as experiment


class TrialEvidenceTests(unittest.TestCase):
    def setup_evidence(self, speed=29):
        point = {'x': 0, 'y': 0, 'z': 0}
        return {
            'scene': 'CoreExperienceV2', 'mode': 'straight', 'players': 1, 'buildGuid': 'build-1',
            'sprint': 22, 'thiefStart': point, 'policeStart': point, 'thiefHeading': point,
            'policeHeading': point, 'initialGap': 11, 'preparationSeconds': 3, 'huntSeconds': 75,
            'police': {'flatChase': speed, 'warningSpeedLimit': 29, 'acceleration': 92},
        }

    def complete_log(self, outcome='not_captured'):
        measured = dict.fromkeys(experiment.METRICS, -1)
        measured.update(outcome=outcome, seconds=3, misses=0, escaped=False)
        return '\n'.join([
            'PHASE0_NET start role=host port=8062 accepted=True',
            'CORE_E01_SETTINGS ' + json.dumps(self.setup_evidence()),
            'CORE_E01_SAMPLE {"seconds": 0.1, "gap": 11}',
            'CORE_E01_SAMPLE {"seconds": 0.2, "gap": 12}',
            'CORE_E01_OUTCOME ' + json.dumps(measured),
            'PLAYGROUND_SUITE PASS profile=c',
        ])

    def test_uncaptured_and_scenario_timeout_are_measured_outcomes(self):
        for outcome in ('not_captured', 'scenario_timeout'):
            with self.subTest(outcome=outcome):
                result = experiment.parse_trial(self.complete_log(outcome), exit_code=0)
                self.assertEqual(result['test_status'], 'passed')
                self.assertEqual(result['measured_outcome']['outcome'], outcome)

    def test_process_started_is_not_a_test_pass(self):
        result = experiment.parse_trial('PHASE0_NET start role=host port=8062 accepted=True', exit_code=0)
        self.assertTrue(result['process_started'])
        self.assertFalse(result['suite_pass'])
        self.assertEqual(result['test_status'], 'failed')

    def test_process_timeout_preserves_partial_evidence_without_pass(self):
        truncated = self.complete_log().split('CORE_E01_OUTCOME')[0]
        result = experiment.parse_trial(truncated, exit_code=None, timed_out=True)
        self.assertEqual(result['test_status'], 'timed_out')
        self.assertTrue(result['host_ready'])
        self.assertIsNotNone(result['settings'])
        self.assertIsNone(result['measured_outcome'])

    def test_failure_line_overrides_pass_marker(self):
        result = experiment.parse_trial(self.complete_log() + '\nPLAYGROUND_CASE FAIL postcondition', exit_code=0)
        self.assertTrue(result['suite_pass'])
        self.assertEqual(result['test_status'], 'failed')

    def test_only_flat_speed_may_differ(self):
        reference = self.setup_evidence()
        trial = {'settings': self.setup_evidence(26), 'mode': 'straight', 'requested_flat_chase_speed': 26}
        self.assertIsNone(experiment.comparison_error(trial, reference))
        trial['settings']['police']['acceleration'] = 80
        self.assertEqual(experiment.comparison_error(trial, reference), 'non-variant police settings differ')
        trial['settings']['police']['warningSpeedLimit'] = 26
        self.assertEqual(experiment.comparison_error(trial, reference), 'warning speed limit differs from the baseline')

    def test_summary_preserves_observed_counts(self):
        complete = experiment.parse_trial(self.complete_log(), exit_code=0)
        timeout = experiment.parse_trial('', exit_code=None, timed_out=True)
        group = [t | {'mode': 'straight', 'variant': 'A'} for t in (complete, timeout)]
        summary = experiment.summarize(group)['straight:A']
        self.assertEqual(summary['outcomes'], {'not_captured': 1})
        self.assertEqual(summary['test_statuses'], {'passed': 1, 'timed_out': 1})
        self.assertEqual(summary['gap_by_elapsed_0_2s'][0]['n'], 1)


if __name__ == '__main__':
    unittest.main()
