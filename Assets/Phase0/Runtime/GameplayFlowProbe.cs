#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;

namespace CopsAndRobbers.Phase0
{
    public sealed partial class MovementPlaygroundProbe
    {
        private IEnumerator ProbeFeelFlow()
        {
            CompleteGameUI.Current.Accept();
            CompleteGameUI.Current.Accept();
            yield return WaitUntil(() => _round.Status.Value.Phase == RoundPhase.Preparation &&
                _move.ActivePlaygroundCamera != null, "flow route ready");
            if (_captureDirectory != null) _recorder = StartCoroutine(Record());
            Place(new Vector3(-5.8f, 3.4f, -34), Vector3.forward);
            yield return new WaitForSeconds(.35f);
            Steer(Vector2.up, Sprint);
            float began = Time.time;
            yield return WaitUntil(() => _move.PlanarSpeed >= 19.8f, "reach 90 percent of sprint speed");
            float response = Time.time - began;
            yield return WaitUntil(() => Position.z > -26, "run to the crate");
            float approach = _move.PlanarSpeed;
            _held |= Jump;
            Press(Jump);
            float end = Time.time + 2.5f, peak = 0, landSpeed = 0;
            bool airborne = false, vault = false;
            while (Time.time < end && Position.z < -5)
            {
                airborne |= !_controller.isGrounded;
                peak = Mathf.Max(peak, _move.PlaygroundFeet);
                vault |= _move.IsVaulting || _move.PlaygroundWallRunning;
                if (airborne && _controller.isGrounded && landSpeed == 0) landSpeed = _move.PlanarSpeed;
                yield return null;
            }
            Debug.Log($"FEEL_FLOW crate response90={response:F3} approach={approach:F2} land={landSpeed:F2} exit={_move.PlanarSpeed:F2} z={Position.z:F2} peak={peak:F2} vault={vault}");
            Check(airborne && landSpeed > 0 && Position.z >= -6 && !vault, "continuous sprint jump over low obstacle and onward");

            // A fixed second approach compares the displayed arm at grip and landing on the real porch.
            Place(new Vector3(-11.2f, 3.4f, -32), Vector3.forward);
            yield return new WaitForSeconds(.35f);
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => Position.z > -25.5f, "run to porch");
            var view = _player.GetComponentInChildren<ChaseCharacterView>();
            var arm = System.Array.Find(view.GetComponentsInChildren<Transform>(), t => t.name == "UpperArm.L");
            Check(arm != null, "visible arm on runner rig");
            var previousPose = _move.AirPose;
            var previousRotation = arm.localRotation;
            float transitionUntil = 0, maxDegrees = 0;
            bool measuring = true, gripped = false, supported = false;
            IEnumerator Sample()
            {
                while (measuring)
                {
                    yield return new WaitForEndOfFrame();
                    var pose = _move.AirPose;
                    if (pose != previousPose && (pose == PlaygroundAirPose.Grip || previousPose == PlaygroundAirPose.Grip))
                        transitionUntil = Time.time + .10f;
                    if (Time.time < transitionUntil)
                        maxDegrees = Mathf.Max(maxDegrees, Quaternion.Angle(arm.localRotation, previousRotation));
                    previousPose = pose;
                    previousRotation = arm.localRotation;
                }
            }
            var sample = StartCoroutine(Sample());
            _held |= Jump;
            Press(Jump);
            yield return new WaitForSeconds(.05f);
            _held &= ~Jump;
            yield return new WaitForSeconds(.08f);
            _held |= Jump;
            Press(Jump);
            end = Time.time + 1.7f;
            while (Time.time < end)
            {
                gripped |= _move.IsVaulting;
                supported |= gripped && _controller.isGrounded && _move.PlaygroundFeet > 5.75f;
                yield return null;
            }
            measuring = false;
            yield return sample;
            Debug.Log($"FEEL_FLOW porch gripped={gripped} supported={supported} exit={_move.PlanarSpeed:F2} maxArmFrameDeg={maxDegrees:F1} size={Screen.width}x{Screen.height}");
            Check(gripped && supported, "real porch grip and landing");

            // Start on the lower roof at the approach seen in the feedback image.
            Place(new Vector3(-11.1f, 9.40f, -17.8f), Vector3.left);
            yield return new WaitForSeconds(.35f);
            Steer(Vector2.up, Jump);
            Press(Jump);
            yield return new WaitForSeconds(.05f);
            _held &= ~Jump;
            yield return new WaitForSeconds(.08f);
            _held |= Jump;
            Press(Jump);
            bool canopyGrip = false, reached = false;
            end = Time.time + 1.8f;
            while (Time.time < end && !reached)
            {
                canopyGrip |= _move.IsVaulting;
                reached = _controller.isGrounded && Mathf.Abs(_move.PlaygroundFeet - 9.7f) < .3f;
                yield return null;
            }
            Steer(Vector2.zero);
            Debug.Log($"FEEL_FLOW canopy gripped={canopyGrip} reached={reached} at={Position:F2}");
            Capture("canopy.png");
            _recording = false;
            if (_recorder != null) yield return _recorder;
            Check(reached, "stand on the green canopy from the entrance roof");
        }
    }
}
#endif
