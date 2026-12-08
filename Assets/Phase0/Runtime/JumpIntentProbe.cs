#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CopsAndRobbers.Phase0
{
    public sealed partial class MovementPlaygroundProbe
    {
        private IEnumerator TestJumpIntent()
        {
            var keyboard = LocalNetworkProbe.PairTestInput(_player);
            Check(_move.TrySetInputSource(null), "restore human input bindings");
            // Exercise the physical key bindings, including long first presses at a wall.
            CompleteGameUI.Current.Accept();
            CompleteGameUI.Current.Accept();
            yield return WaitUntil(() => _round.Status.Value.Phase == RoundPhase.Preparation, "preparation starts");
            yield return new WaitForSeconds(0.5f);

            void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            foreach (string scenario in new[] { "standing", "sprint", "wall-tap", "ledge-tap", "ledge-repress", "ledge-hold", "wall-hold", "wall-repress" })
            {
                bool wall = scenario.StartsWith("wall");
                bool ledge = scenario.StartsWith("ledge");
                bool sprint = wall || scenario == "sprint";
                Keys();
                var baffle = GameObject.Find("Alley baffle").GetComponent<BoxCollider>().bounds;
                var position = wall ? new Vector3(-30, 3.4f, -6.5f) :
                    ledge ? new Vector3(-33.417f, 3.4f, baffle.max.z + 2.10f) : new Vector3(0, 3.4f, -46);
                Place(position, wall || ledge ? Vector3.back : Vector3.forward);
                yield return new WaitForSeconds(0.3f);
                if (sprint)
                {
                    Keys(Key.W, Key.LeftShift);
                    yield return WaitUntil(() => _move.PlanarSpeed > 20, "reach sprint");
                }
                if (sprint) Keys(Key.W, Key.LeftShift, Key.Space);
                else if (ledge) Keys(Key.W, Key.Space);
                else Keys(Key.Space);
                int startFrame = Time.frameCount;
                float start = Time.time;
                float initialFeet = _move.PlaygroundFeet;
                float rise = 0;
                bool vault = false, ride = false, push = false, released = false, repressed = false;
                int takeoff = -1;
                while (Time.time - start < 2.2f)
                {
                    yield return null;
                    float age = Time.time - start;
                    rise = Mathf.Max(rise, _move.PlaygroundFeet - initialFeet);
                    if (!_controller.isGrounded && takeoff < 0) takeoff = Time.frameCount - startFrame;
                    vault |= _move.IsVaulting;
                    ride |= _move.PlaygroundWallRunning;
                    push |= _move.AirPose == PlaygroundAirPose.WallJump;
                    if (scenario == "ledge-tap" && age < 0.35f && age - Time.deltaTime < 0.24f && age >= 0.24f)
                        Capture("short-jump-by-ledge.png");
                    bool twice = scenario.EndsWith("repress");
                    float releaseAt = scenario.EndsWith("hold") ? .55f : twice ? .045f : .078f;
                    if (!released && age >= releaseAt)
                    {
                        released = true;
                        if (sprint) Keys(Key.W, Key.LeftShift);
                        else if (ledge) Keys(Key.W);
                        else Keys();
                    }
                    if (twice && released && !repressed && age > 0.13f)
                    {
                        if (wall) Keys(Key.W, Key.LeftShift, Key.Space);
                        else Keys(Key.W, Key.Space);
                        repressed = true;
                    }
                    if (wall && repressed && ride && age > .28f) Keys(Key.W, Key.LeftShift);
                    if (age > 0.38f && _controller.isGrounded && !_move.IsVaulting && !_move.PlaygroundWallRunning) break;
                }
                Debug.Log($"JUMP_INTENT case={scenario} takeoffFrames={takeoff} peak={rise:F2} vault={vault} wall={ride} push={push} grounded={_controller.isGrounded}");
                Check(takeoff >= 0 && takeoff <= 2 && rise > 0.45f && _controller.isGrounded, "prompt jump and landing " + scenario);
                if (scenario == "wall-repress") Check(ride && push, "second press attaches; release pushes off");
                else if (scenario == "ledge-repress") Check(vault, "intentional ledge " + scenario);
                else Check(!vault && !ride && !push, "ordinary jump " + scenario);
            }

            Keys();
            Place(new Vector3(2, 3.4f, -17.8f), Vector3.left);
            yield return new WaitForSeconds(.3f);
            Keys(Key.W, Key.LeftShift);
            yield return WaitUntil(() => Position.x < -.8f, "sprint toward delivery crate");
            Keys(Key.W, Key.LeftShift, Key.Space);
            bool automatedVault = false;
            float crateDeadline = Time.time + 2f;
            while (Position.x > -7 && Time.time < crateDeadline)
            {
                automatedVault |= _move.IsVaulting || _move.PlaygroundWallRunning;
                yield return null;
            }
            Check(Position.x <= -7 && _move.PlaygroundFeet > 2.1f && !automatedVault, "held first jump crosses crate");
            Debug.Log($"FEEL_CRATE x={Position.x:F2} feet={_move.PlaygroundFeet:F2} vault={automatedVault}");
            Keys();
            Place(new Vector3(0, 3.4f, -46), Vector3.forward);
            yield return new WaitForSeconds(0.3f);
            Keys(Key.W, Key.LeftShift);
            yield return WaitUntil(() => _move.PlanarSpeed > 20, "slide approach");
            Keys(Key.W, Key.LeftShift, Key.C);
            yield return WaitUntil(() => _move.IsSliding, "Shift+C starts slide");
            Keys();
            yield return WaitUntil(() => !_move.IsSliding && _controller.isGrounded, "slide ends on ground");
            Debug.Log("JUMP_INTENT slide=True landing=True");
        }
    }
}
#endif
