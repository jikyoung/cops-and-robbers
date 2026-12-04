#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CopsAndRobbers.Phase0
{
    public sealed partial class PursuitProbe
    {
        private IEnumerator RunBoramaePark()
        {
            var arena = ChaseArena.Instance;
            var appearance = FindFirstObjectByType<BoramaeAppearance>();
            var art = appearance.transform.Find("Art sample");
            Require(art.GetComponentsInChildren<Collider>(true).Length == 0, "appearance variants share all collision");
            var floor = arena.transform.Find("Floor").GetComponent<BoxCollider>().bounds.size;
            Require(Mathf.Abs(floor.x - 140) < 0.01f && Mathf.Abs(floor.z - 112) < 0.01f, "B-01 playable slice is 140 by 112");
            var patrol = arena.GetRoundPatrol();
            float loop = 0;
            int high = 0;
            for (int i = 0; i < patrol.Length; i++)
            {
                loop += CompletePath(patrol[i], patrol[(i + 1) % patrol.Length]);
                if (patrol[i].y > 1)
                {
                    CompletePath(patrol[0], patrol[i]);
                    high++;
                }
            }
            foreach (int side in new[] { -1, 1 })
                CompletePath(patrol[0], arena.RescuePosition(side) - Vector3.up * 3.4f);
            Require(high == 4, $"police access to rock ledge, deck and both hills, high={high}");
            Debug.Log($"B01_CASE PASS {patrol.Length} patrol posts, {loop:F1}u loop, four high points and two rescue approaches");

            yield return Prepare();
            if (!Application.isBatchMode && _captureDirectory != null)
                yield return CaptureBoramaeViews(appearance);

            Place(new Vector3(-54, 3.4f, 39), new Vector3(28, 5.8f, 39));
            yield return new WaitForSeconds(0.2f);
            float began = Time.time;
            yield return MoveTo(35, 39);
            Debug.Log($"B01_ROUTE PASS public promenade 89u in {Time.time - began:F2}s");
            Place(new Vector3(-57, 3.4f, 24), new Vector3(-14, 5.8f, 24));
            yield return new WaitForSeconds(0.2f);
            began = Time.time;
            yield return MoveTo(-14, 24);
            Require(Mathf.Abs(_player.transform.position.y - 3.272f) < 0.35f, "player walked through the tunnel on the ground");
            Debug.Log($"B01_ROUTE PASS tunnel west-to-east 43u in {Time.time - began:F2}s");

            Place(new Vector3(1, 3.4f, 32.3f), new Vector3(1, 5.8f, 22));
            yield return new WaitForSeconds(0.2f);
            began = Time.time;
            var controller = _player.GetComponent<CharacterController>();
            Require(_movement.AvailableParkour == null, "the low B-01 curb has no mantle");
            SetKeys(Key.W, Key.Space);
            yield return WaitFor(() => _player.transform.position.y > 3.7f || _movement.IsVaulting, "jump starts near low curb");
            Require(!_movement.IsVaulting, "low curb uses normal jump");
            SetKeys(Key.W);
            yield return WaitFor(() => controller.isGrounded && _player.transform.position.z < 27.3f, "jump lands past low curb");
            SetKeys();
            yield return new WaitForSeconds(0.22f);
            yield return MoveTo(1, 22.55f);
            yield return ClimbBoramaeWall(8.05f, 18.65f);
            var first = _player.transform.position;
            yield return ClimbBoramaeWall(11.28f, 14.35f);
            var second = _player.transform.position;
            yield return WaitFor(() => controller.isGrounded, "deck landing is grounded");
            Debug.Log($"B01_ROUTE PASS curb jump and chained rock/deck mantles {first:F2}->{second:F2} in {Time.time - began:F2}s");

            Place(new Vector3(-8, 3.4f, 19.1f), new Vector3(-8, 7.5f, 16));
            yield return new WaitForSeconds(0.25f);
            Require(_movement.AvailableParkour == null, "the 8.3u deck wall is above grounded reach");
            SetKeys(Key.W, Key.Space);
            yield return WaitFor(() => _player.transform.position.y > 3.75f, "ordinary jump lifts player first");
            Require(!_movement.IsVaulting, "high wall requires the jump first");
            yield return WaitFor(() => _movement.IsVaulting, "held jump catches the high deck lip");
            SetKeys();
            yield return WaitFor(() => !_movement.IsVaulting && controller.isGrounded &&
                _player.transform.position.y > 11.25f && _player.transform.position.z < 14.4f,
                "jump mantle reaches stable footing on the upper deck from ground level");
            Debug.Log("B01_CASE PASS 8.3u deck wall is reachable by jumping into a mantle");

            Place(new Vector3(-17.7f, 3.4f, 33.1f), new Vector3(-17.7f, 6, 25));
            yield return WaitFor(() => _movement.AvailableParkour == VaultObstacle.MoveKind.ClimbOver,
                "the tunnel exit wall supports crossing to the far side");
            SetKeys(Key.Space);
            yield return WaitFor(() => _movement.IsVaulting, "high thin wall climb starts");
            SetKeys();
            yield return WaitFor(() => !_movement.IsVaulting && controller.isGrounded &&
                _player.transform.position.z < 26 && _player.transform.position.y < 3.7f,
                "climb crosses the 6.4u tunnel exit wall and lands on the far side");
            Debug.Log("B01_CASE PASS 6.4u exit wall can be climbed over to the far side");

            Place(new Vector3(-22, 3.4f, -29.5f), new Vector3(-22, 5.8f, 0));
            yield return new WaitForSeconds(0.15f);
            SetKeys(Key.W);
            yield return WaitFor(() => _player.transform.position.z > -9.8f && _player.transform.position.y > 11.2f,
                "stairs reach upper deck without jump");
            SetKeys();
            Debug.Log("B01_CASE PASS stair collision reaches flush deck");

            Place(new Vector3(7, 3.4f, 39), new Vector3(49, 5.8f, 39));
            yield return WaitFor(() => _round.Status.Value.Phase == RoundPhase.Hunt && _police.State.Value != PoliceState.Waiting,
                "B-01 Hunt starts", 65);
            PutOfficer(new Vector3(-12, 0, 39), Vector3.right);
            yield return WaitFor(() => _police.State.Value == PoliceState.Chase, "officer sees runner on public path");
            SetKeys(Key.W, Key.LeftShift);
            yield return new WaitForSeconds(0.53f);
            float gapStart = _player.transform.position.x - _police.transform.position.x;
            yield return new WaitForSeconds(0.72f);
            float gapEnd = _player.transform.position.x - _police.transform.position.x;
            SetKeys();
            Require(gapStart - gapEnd > 0.6f && _police.State.Value == PoliceState.Chase,
                $"the public path exposes a sprinting runner: {gapStart:F2}->{gapEnd:F2}");
            Debug.Log($"B01_CASE PASS exposed chase gap {gapStart:F2}->{gapEnd:F2}u");

            Place(new Vector3(-52, 3.4f, 24), new Vector3(-38, 5.8f, 24));
            PutOfficer(new Vector3(-55, 0, 34), Vector3.back, stopped: true);
            yield return WaitFor(() => _police.State.Value == PoliceState.Chase, "officer sees exposed tunnel entrance");
            yield return MoveTo(-37, 24);
            Require(Physics.Linecast(new Vector3(-55, 4.8f, 34), new Vector3(-37, 5.8f, 24), out var cover)
                && cover.collider.name.StartsWith("Tunnel"), "tunnel body blocks a sightline from the plaza");
            yield return WaitFor(() => _police.State.Value == PoliceState.Search, "tunnel breaks live pursuit");
            yield return WaitFor(() => _police.State.Value == PoliceState.Released, "search releases");
            Debug.Log($"B01_CASE PASS {cover.collider.name} blocks sight and live police searches and releases");

            Place(new Vector3(7, 3.4f, 39), new Vector3(20, 5.8f, 39));
            PutOfficer(new Vector3(2.7f, 0, 39), Vector3.right);
            yield return WaitFor(() => _police.State.Value == PoliceState.Windup, "grab warning from a standstill");
            double warningTime = _police.StateStart.Value;
            double reactionTime = NetworkManager.Singleton.ServerTime.Time + 0.23;
            bool reactionSent = false;
            while (!_player.Detained.Value && _police.State.Value != PoliceState.Miss &&
                NetworkManager.Singleton.ServerTime.Time < warningTime + 0.5)
            {
                if (!reactionSent && NetworkManager.Singleton.ServerTime.Time >= reactionTime)
                {
                    SetKeys(Key.D, Key.LeftShift);
                    reactionSent = true;
                }
                yield return null;
            }
            SetKeys();
            Require(_player.Detained.Value && _police.State.Value == PoliceState.Caught,
                "a stationary player cannot escape the first grab by reacting after 230ms");
            double captureDelay = (_police.StateStart.Value - warningTime) * 1000;
            Require(captureDelay <= 285, $"a nearby grab is resolved within 285ms of the warning: {captureDelay:F0}ms");
            Debug.Log($"B01_CASE PASS 230ms warning reaction caught on first lunge; warning-to-capture={captureDelay:F0}ms reactionSent={reactionSent}");

            yield return Prepare();
            yield return CheckBoramaeDeckDetention();
            Debug.Log("B01_SUITE PASS traversal, sight, collision and capture");
            Application.Quit(0);
        }

        private IEnumerator CheckBoramaeDeckDetention()
        {
            Place(new Vector3(0, 11.7f, 3), new Vector3(26, 8, 3));
            yield return WaitFor(() => _round.Status.Value.Phase == RoundPhase.Hunt && _police.State.Value != PoliceState.Waiting,
                "deck capture Hunt starts", 65);
            PutOfficer(new Vector3(23, 2.2f, 3), Vector3.left);
            float minGap = float.PositiveInfinity;
            float maxHeight = 0;
            float clock = Time.time;
            while (!_player.Detained.Value && Time.time - clock < 12)
            {
                Require(_police.State.Value != PoliceState.Miss, "first lunge cannot overshoot the stationary deck target");
                var position = _police.transform.position;
                maxHeight = Mathf.Max(maxHeight, position.y);
                if (position.y > 7.9f && position.x < 7.05f)
                    minGap = Mathf.Min(minGap, Vector3.ProjectOnPlane(_player.transform.position - position, Vector3.up).magnitude);
                yield return null;
            }
            Require(minGap < 5, $"officer enters shared deck from police bypass: maxY={maxHeight:F2}, gap={minGap:F2}");
            Require(_player.Detained.Value, "officer detains the stationary deck target");
            Debug.Log($"B01_CASE PASS police uses ramp and detains the stationary deck target on the first lunge, highest={maxHeight:F2}, gap={minGap:F2}");
        }

        private IEnumerator ClimbBoramaeWall(float height, float z)
        {
            var at = _player.transform.position;
            _movement.LookAtPointForProbe(at + new Vector3(0, 2.4f, -10));
            yield return WaitFor(() => _movement.AvailableParkour == VaultObstacle.MoveKind.Mantle, "rock or deck supports a mantle");
            SetKeys(Key.Space);
            yield return WaitFor(() => _movement.IsVaulting, "mantle starts");
            SetKeys();
            yield return WaitFor(() => !_movement.IsVaulting && _player.transform.position.y > height &&
                _player.transform.position.z < z, "mantle lands above the wall");
        }

        private IEnumerator CaptureBoramaeViews(BoramaeAppearance appearance)
        {
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            float scale = pipeline.renderScale;
            float shadows = pipeline.shadowDistance;
            try
            {
                pipeline.renderScale = 1;
                pipeline.shadowDistance = 80;
                appearance.ShowArt(false);
                yield return null;
                var position = new Vector3(32, 17.3f, 44);
                var target = new Vector3(-17, 4.1f, 13);
                CaptureBoramaeCamera("b01-blockout.png", position, target, false);
                appearance.ShowArt(true);
                yield return null;
                CaptureBoramaeCamera("b01-art.png", position, target, false);
                CaptureBoramaeCamera("b01-overhead.png", new Vector3(-2, 162, 5), new Vector3(-2, 0, 5), true);
            }
            finally
            {
                appearance.ShowArt(true);
                pipeline.renderScale = scale;
                pipeline.shadowDistance = shadows;
            }
            Place(new Vector3(-13.2f, 3.4f, 20.9f), new Vector3(-38, 4.0f, 24));
            yield return new WaitForSeconds(0.35f);
            yield return Capture("b01-first-person.png");
            Place(new Vector3(17, 3.4f, 30), new Vector3(-14, 5.9f, 12));
            yield return new WaitForSeconds(0.32f);
            yield return Capture("b01-playground-first-person.png");
        }

        private void CaptureBoramaeCamera(string name, Vector3 position, Vector3 target, bool top)
        {
            var shot = new GameObject("B-01 capture camera").AddComponent<Camera>();
            shot.enabled = false;
            shot.transform.SetPositionAndRotation(position, top ? Quaternion.Euler(90, 0, 0) : Quaternion.LookRotation(target - position));
            shot.fieldOfView = 64;
            shot.orthographic = top;
            shot.orthographicSize = 62;
            shot.farClipPlane = 260;
            var destination = RenderTexture.GetTemporary(1440, top ? 1080 : 900, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var pixels = new Texture2D(destination.width, destination.height, TextureFormat.RGB24, false);
            try
            {
                var request = new RenderPipeline.StandardRequest { destination = destination };
                Require(RenderPipeline.SupportsRenderRequest(shot, request), "URP supports the B-01 render request");
                RenderPipeline.SubmitRenderRequest(shot, request);
                RenderTexture.active = destination;
                pixels.ReadPixels(new Rect(0, 0, destination.width, destination.height), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(Path.Combine(_captureDirectory, name), pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(destination);
                Destroy(pixels);
                Destroy(shot.gameObject);
            }
        }

        private IEnumerator MeasureBoramaeTour()
        {
            Require(!Application.isBatchMode, "B-01 art performance requires rendering");
            bool comparison = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-experience-course") >= 0;
            yield return Prepare();
            Place(new Vector3(-54, 3.4f, 39), new Vector3(44, 5.8f, 39));
            yield return new WaitForSeconds(4);
            var route = new Vector3[]
            {
                new Vector3(48, 0, 39), new Vector3(64.8f, 0, -17), new Vector3(64.8f, 0, -43),
                new Vector3(-12, 0, -37), new Vector3(-61, 0, -33), new Vector3(-61, 0, 24),
                new Vector3(-38, 0, 24), new Vector3(-10.3f, 0, 24), new Vector3(-10.3f, 0, 39)
            };
            var samples = new List<float>();
            int focused = 0;
            int waypoint = 0;
            int visited = 0;
            float distance = 0;
            Vector3 previous = _player.transform.position;
            float started = Time.realtimeSinceStartup;
            if (comparison)
            {
                Require(_movement.TrySetInputSource(new TourInput()), "comparison uses the owner input interface");
            }
            else SetKeys(Key.W, Key.LeftShift);
            while (Time.realtimeSinceStartup - started < 45)
            {
                var current = _player.transform.position;
                if (Vector3.ProjectOnPlane(route[waypoint] - current, Vector3.up).magnitude < 2.2f)
                {
                    waypoint = (waypoint + 1) % route.Length;
                    visited++;
                }
                _movement.LookAtPointForProbe(route[waypoint] + Vector3.up * (current.y + 2.4f));
                distance += Vector3.ProjectOnPlane(current - previous, Vector3.up).magnitude;
                previous = current;
                yield return null;
                samples.Add(Time.unscaledDeltaTime * 1000);
                if (Application.isFocused) focused++;
            }
            if (comparison) _movement.TrySetInputSource(null);
            else SetKeys();
            float sum = 0;
            foreach (float sample in samples) sum += sample;
            samples.Sort();
            Debug.Log($"B01_TOUR frames={samples.Count} meanFps={1000 * samples.Count / sum:F1} " +
                $"p95ms={samples[(int)(samples.Count * 0.95f)]:F1} travelled={distance:F1}u " +
                $"focusedFrames={focused} size={Screen.width}x{Screen.height} waypointsVisited={visited}");
            Require(visited >= route.Length && distance > 450, "performance route includes at least one complete playground lap");
            Application.Quit(0);
        }

        private sealed class TourInput : ICharacterInputSource
        {
            public CharacterInputFrame ReadFrame() => new CharacterInputFrame(Vector2.up, Vector2.zero, CharacterButton.Sprint);
        }
    }
}
#endif
