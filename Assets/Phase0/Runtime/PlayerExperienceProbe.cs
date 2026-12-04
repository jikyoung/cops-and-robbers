#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CopsAndRobbers.Phase0
{
    public sealed partial class PursuitProbe
    {
        private IEnumerator RunPlayerExperience()
        {
            bool improved = _round.ExperienceMovement.Value;
            string version = improved ? "v1" : "baseline";
            var controller = _player.GetComponent<CharacterController>();
            Require(_police.State.Value == PoliceState.Waiting, "movement sample starts with police waiting");
            yield return Prepare();

            Place(new Vector3(-45, 3.4f, 50), new Vector3(-34, 5.5f, 50));
            yield return new WaitForSeconds(0.4f);
            yield return Capture(version + "-beam-approach.png");

            Place(new Vector3(-58, 3.4f, 50), new Vector3(-34, 5.5f, 50));
            yield return new WaitForSeconds(0.18f);
            SetKeys(Key.W, Key.C);
            yield return new WaitForSeconds(0.15f);
            Require(!_movement.IsLow, "slide requires forward sprint");
            SetKeys(Key.W, Key.LeftShift);
            float started = Time.time;
            yield return WaitFor(() => _movement.PlanarSpeed >= 18f, "accelerate to 18 units per second");
            float acceleration = Time.time - started;
            started = Time.time;
            SetKeys(Key.S, Key.LeftShift);
            float previousX = _player.transform.position.x;
            yield return WaitFor(() => _player.transform.position.x < previousX - 0.1f, "reverse sprint direction");
            float reverse = Time.time - started;
            yield return new WaitForSeconds(0.22f);
            started = Time.time;
            SetKeys();
            yield return WaitFor(() => _movement.PlanarSpeed < 0.5f, "movement settles after releasing input");
            Debug.Log($"EXPERIENCE_CASE PASS {version} walk-to-18={acceleration:F3}s reverse={reverse:F3}s stop={Time.time - started:F3}s");

            Place(new Vector3(-58, 3.4f, 52), new Vector3(-42, 5.8f, 52));
            yield return new WaitForSeconds(0.18f);
            SetKeys(Key.W, Key.Space);
            yield return WaitFor(() => _player.transform.position.y > 4.2f, "jump clears the ground");
            SetKeys(Key.D);
            yield return WaitFor(() => _player.transform.position.z < 50.8f, "air input steers laterally");
            yield return WaitFor(() => controller.isGrounded && _player.transform.position.y < 3.6f, "jump lands on the original surface");
            SetKeys();
            Debug.Log($"EXPERIENCE_CASE PASS {version} jump, air steering, and grounded landing");

            Place(new Vector3(-54, 3.4f, 50), new Vector3(-34, 5.5f, 50));
            yield return new WaitForSeconds(0.16f);
            SetKeys(Key.W, Key.LeftShift);
            yield return WaitFor(() => _player.transform.position.x >= -43, "reach the slide entry at a sprint");
            float entrySpeed = _movement.PlanarSpeed;
            SetKeys(Key.W, Key.LeftShift, Key.C);
            if (improved)
            {
                yield return WaitFor(() => _movement.IsSliding, "sprint triggers slide on C");
                Require(_movement.PlanarSpeed <= entrySpeed + 0.2f, "slide never adds speed");
                yield return WaitFor(() => _player.transform.position.x > -38.8f, "slide reaches the beam");
                if (_captureDirectory != null && !Application.isBatchMode)
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(_captureDirectory, "v1-slide.png"));
                bool waitedForHeadroom = false;
                float deadline = Time.time + 2.5f;
                while (_player.transform.position.x < -28.5f && Time.time < deadline)
                {
                    waitedForHeadroom |= _movement.IsLow && !_movement.IsSliding;
                    yield return null;
                }
                Require(waitedForHeadroom && !_movement.IsLow && _player.transform.position.x >= -28.5f,
                    "the timer expires low under the beam, movement clears it and restores standing");
                Require(Mathf.Abs(controller.height - _movement.StandingHeight) < 0.01f, "standing capsule restores after clearance");
                Debug.Log("EXPERIENCE_CASE PASS v1 slide decelerates, waits for headroom, clears beam and returns to standing");
                SetKeys();
                Place(new Vector3(-54, 3.4f, 45.6f), new Vector3(-34, 5.5f, 45.6f));
                yield return new WaitForSeconds(0.16f);
                SetKeys(Key.W, Key.LeftShift);
                yield return WaitFor(() => _player.transform.position.x >= -40.7f, "reach support approach");
                SetKeys(Key.W, Key.LeftShift, Key.C);
                yield return WaitFor(() => _movement.IsSliding, "slide toward solid support");
                yield return WaitFor(() => !_movement.IsSliding, "slide exits on support contact");
                Require(_player.transform.position.x < -35.4f && _movement.PlanarSpeed < 2f, "solid support stops slide without tunnelling");
                Debug.Log("EXPERIENCE_CASE PASS v1 solid support cancels slide propulsion");
            }
            else
            {
                yield return new WaitForSeconds(0.6f);
                Require(!_movement.IsLow && _player.transform.position.x < -35.4f, "baseline standing capsule is blocked by the same beam");
                yield return Capture("baseline-beam-blocked.png");
                Debug.Log("EXPERIENCE_CASE PASS baseline standing capsule stops at the same low beam");
            }
            SetKeys();

            Place(new Vector3(1, 3.4f, 27.6f), new Vector3(1, 5.8f, 18));
            yield return new WaitForSeconds(0.24f);
            SetKeys(Key.W, Key.LeftShift);
            yield return WaitFor(() => VaultObstacle.TryFindPath(controller, Vector3.back, out var first) && first.Kind == VaultObstacle.MoveKind.Mantle,
                "sprint into the rock ledge approach");
            float approachSpeed = _movement.PlanarSpeed;
            started = Time.time;
            SetKeys(Key.W, Key.LeftShift, Key.Space);
            yield return WaitFor(() => _movement.IsVaulting, "sprint enters first mantle");
            SetKeys(Key.W, Key.LeftShift);
            yield return WaitFor(() => !_movement.IsVaulting && _player.transform.position.y > 8.05f, "first mantle land");
            float firstCarry = _movement.PlanarSpeed;
            if (improved)
                Require(firstCarry > 8f && firstCarry < approachSpeed, "mantle carries part of the entry sprint speed");
            yield return WaitFor(() => VaultObstacle.TryFindPath(controller, Vector3.back, out var next) && next.Kind == VaultObstacle.MoveKind.Mantle,
                "next wall is reachable after landing");
            SetKeys(Key.W, Key.LeftShift, Key.Space);
            yield return WaitFor(() => _movement.IsVaulting, "second mantle starts from the first landing");
            SetKeys();
            yield return WaitFor(() => !_movement.IsVaulting && controller.isGrounded && _player.transform.position.y > 11.25f,
                "second mantle reaches deck with a grounded landing");
            Debug.Log($"EXPERIENCE_CASE PASS {version} sprint-to-two-mantles={Time.time - started:F3}s entry={approachSpeed:F2} carry={firstCarry:F2}");
            yield return Capture(version + "-parkour-landing.png");

            if (improved)
            {
                _round.ResolveBoundaryForProbe(_player, _round.Status.Value.EndsAt);
                yield return WaitFor(() => _police.State.Value != PoliceState.Waiting, "NPC leaves its preparation state");
                Place(new Vector3(-52, 3.4f, 24), new Vector3(-38, 5.8f, 24));
                PutOfficer(new Vector3(-55, 0, 34), Vector3.back, stopped: true);
                yield return WaitFor(() => _police.State.Value == PoliceState.Chase, "NPC sees runner at the open tunnel entrance");
                SetKeys(Key.W, Key.LeftShift);
                yield return WaitFor(() => _player.transform.position.x >= -37.6f, "runner reaches tunnel cover");
                SetKeys();
                yield return WaitFor(() => _police.State.Value == PoliceState.Search, "tunnel cover breaks live sight");
                yield return Capture("v1-npc-search.png");
                Require(!_player.Detained.Value, "runner avoids capture behind cover");
                Debug.Log("EXPERIENCE_CASE PASS v1 runner moves into tunnel cover and breaks NPC pursuit");

                Place(new Vector3(-60, 3.4f, 50), new Vector3(-34, 5.5f, 50));
                yield return new WaitForSeconds(0.17f);
                SetKeys(Key.W, Key.LeftShift);
                yield return WaitFor(() => _movement.PlanarSpeed >= 18f, "sprint ready for capture eligibility check");
                SetKeys(Key.W, Key.LeftShift, Key.C);
                yield return WaitFor(() => _movement.IsSliding, "slide is active during capture check");
                Require(_round.TryDetain(_player) && _player.Detained.Value, "server can detain a player during an active slide");
                SetKeys();
                Debug.Log("EXPERIENCE_CASE PASS v1 active slide permits server detention");
            }
            Debug.Log($"EXPERIENCE_SUITE PASS {version}");
            Application.Quit(0);
        }
    }
}
#endif
