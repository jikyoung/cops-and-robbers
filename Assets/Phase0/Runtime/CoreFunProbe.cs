#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace CopsAndRobbers.Phase0
{
    public sealed partial class MovementPlaygroundProbe
    {
        private Camera _filmCamera;
        private Transform _filmOfficer;

        private void StartTraversalShot(PoliceNpc officer = null)
        {
            if (_captureDirectory == null || !MovementPlayground.HasArgument("-core-fun-film")) return;
            Camera source = null;
            foreach (var camera in Camera.allCameras) if (camera.enabled) source = camera;
            if (source == null) return;
            _filmOfficer = officer == null ? null : officer.transform;
            _filmCamera = new GameObject("Traversal recording camera").AddComponent<Camera>();
            _filmCamera.CopyFrom(source);
            _filmCamera.cullingMask |= 1 << LayerMask.NameToLayer("FPV Cull");
            _filmCamera.fieldOfView = 55f;
            _filmCamera.depth = source.depth + 5;
            _filmCamera.transform.position = officer == null ? new Vector3(-33, 11.3f, -32.5f) : new Vector3(42, 12, -21);
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (_filmCamera == null || _player == null) return;
            Vector3 focus = _filmOfficer != null ? Vector3.Lerp(Position, _filmOfficer.position + Vector3.up * 3.4f, 0.76f) : Position;
            _filmCamera.transform.LookAt(focus);
        }

        private IEnumerator RequestAirParkour()
        {
            yield return new WaitForSeconds(.045f);
            _held &= ~Jump;
            yield return new WaitForSeconds(.08f);
            _held |= Jump;
            Press(Jump);
        }

        private IEnumerator TestCoreFunWall()
        {
            StartTraversalShot();
            Vector3[] landings = new Vector3[2];
            float[] peaks = new float[2];
            for (int attempt = 0; attempt < 2; attempt++)
            {
                Place(new Vector3(-30, 3.4f, -6.5f), Vector3.back);
                yield return new WaitForSeconds(0.24f);
                Steer(Vector2.up, Sprint);
                yield return WaitUntil(() => _move.PlanarSpeed > 20, "villa sprint approaches wall");
                float feet = _move.PlaygroundFeet;
                Press(Jump);
                _held |= Jump;
                if (CompleteGameMode.Active) yield return RequestAirParkour();
                yield return WaitUntil(() => _move.PlaygroundWallRunning, "deliberate input attaches to villa wall");
                var first = _move.PlaygroundWall;
                yield return new WaitForSeconds(0.11f);
                if (attempt == 1)
                {
                    Look(new Vector3(-0.92f, 0.40f, -0.48f));
                    Capture("villa-wall.png");
                }
                Steer(Vector2.up, Sprint);
                yield return WaitUntil(() => _move.AirPose == PlaygroundAirPose.WallJump, "aimed release");
                Steer(Vector2.up, Sprint | Jump);
                Press(Jump);
                float deadline = Time.time + 3f;
                bool transfer = false, immediate = false;
                float peakSpeed = 0;
                while (!_controller.isGrounded && Time.time < deadline)
                {
                    peaks[attempt] = Mathf.Max(peaks[attempt], _move.PlaygroundFeet - feet);
                    peakSpeed = Mathf.Max(peakSpeed, _move.PlanarSpeed);
                    if (_move.PlaygroundWallRunning && _move.PlaygroundWall == first) immediate = true;
                    if (_move.PlaygroundWallRunning && _move.PlaygroundWall != first)
                    {
                        transfer = true;
                        Steer(Vector2.up, Sprint);
                    }
                    yield return null;
                }
                landings[attempt] = Position;
                Debug.Log($"CORE_FUN_WALL aim={attempt} landing={Position:F2} height={peaks[attempt]:F2} speed={peakSpeed:F2} transfer={transfer} repeated={immediate}");
                Check(!immediate && _controller.isGrounded && peakSpeed <= 26.1f && peaks[attempt] <= 7.15f, "bounded supported landing");
                if (attempt == 1) Check(transfer, "release, cross the alley and attach to distinct geometry");
            }
            Check(Mathf.Abs(landings[0].x - landings[1].x) > 3f && peaks[1] > peaks[0] + 0.3f, "camera and steering select a different landing and height");
        }

        private IEnumerator TestVillaApproach(bool placeAtStart = true)
        {
            if (placeAtStart) Place(new Vector3(0, 3.4f, -17.8f), Vector3.left);
            else Look(Vector3.left);
            yield return new WaitForSeconds(0.25f);
            Steer(Vector2.up);
            float end = Time.time + 15f;
            float nextJump = 0;
            int supports = 0;
            bool photographedGrip = false;
            while (Time.time < end)
            {
                if (_captureDirectory != null && !photographedGrip && _move.PlaygroundGripWeight > 0.6f)
                {
                    Capture("villa-ledge-grip.png");
                    photographedGrip = true;
                }
                if (_controller.isGrounded && !_move.IsVaulting)
                {
                    float feet = _move.PlaygroundFeet;
                    if (feet >= 12.9f && Position.x < -19f) { supports |= 8; break; }
                    if (Mathf.Abs(feet - 2.3f) < 0.35f) supports |= 1;
                    if (Mathf.Abs(feet - 6f) < 0.35f) supports |= 2;
                    if (Mathf.Abs(feet - 9.7f) < 0.35f) supports |= 4;
                    if (Time.time >= nextJump)
                    {
                        _held |= Jump;
                        Press(Jump);
                        nextJump = Time.time + 0.28f;
                    }
                }
                yield return null;
            }
            Steer(Vector2.zero);
            Debug.Log($"CORE_FUN_VILLA supports={supports} roofFeet={_move.PlaygroundFeet:F2} position={Position:F2}");
            Check((supports & 8) != 0 && (supports & 7) != 0, "player reaches the villa roof continuously from the playground via supported steps");
        }

        private IEnumerator TestAlleyBaffle()
        {
            var wall = GameObject.Find("Alley baffle").GetComponent<BoxCollider>();
            Bounds bounds = wall.bounds;
            int successes = 0;
            // Reuse the reported northern approach. On the long faces keep the camera along
            // the alley and use lateral input, as a player strafing onto the wall would.
            foreach (var approach in new[] {
                ("north", new Vector3(-33.417f, 3.4f, bounds.max.z + 2.10f), Vector3.back, Vector2.up),
                ("west", new Vector3(bounds.min.x - 2.15f, 3.4f, 3), Vector3.forward, Vector2.right),
                ("east", new Vector3(bounds.max.x + 2.15f, 3.4f, 3), Vector3.forward, Vector2.left) })
            {
                Place(approach.Item2, approach.Item3);
                yield return new WaitForSeconds(.35f);
                Steer(approach.Item4, Jump);
                Press(Jump);
                if (CompleteGameMode.Active) yield return RequestAirParkour();
                bool mantle = false;
                float deadline = Time.time + 2f;
                while (Time.time < deadline)
                {
                    mantle |= _move.IsVaulting;
                    if (!_move.IsVaulting && _controller.isGrounded && OnTop()) break;
                    yield return null;
                }
                Steer(Vector2.zero);
                yield return new WaitForSeconds(.65f);
                bool stood = _controller.isGrounded && OnTop();
                if (stood && approach.Item1 == "west")
                    CaptureOverview("alley-baffle-standing.png", bounds.center + new Vector3(-5.6f, 10f, 13f),
                        54, bounds.center + Vector3.up * 3f, true);
                bool passed = stood;
                if (stood && approach.Item1 == "north")
                {
                    Steer(Vector2.up);
                    yield return new WaitForSeconds(1.8f);
                    Steer(Vector2.zero);
                    yield return new WaitForSeconds(.5f);
                    passed = Position.z < bounds.min.z && _controller.isGrounded && _move.PlaygroundFeet < 1f;
                }
                if (passed) successes++;
                Debug.Log($"ALLEY_BAFFLE face={approach.Item1} stood={stood} passed={passed} mantle={mantle} end={Position:F2} size={bounds.size:F2}");
            }
            Check(successes == 3, "cross from the playground end and stand after both lateral approaches");

            bool OnTop() => Mathf.Abs(_move.PlaygroundFeet - bounds.max.y) < .25f &&
                Physics.Raycast(new Vector3(Position.x, bounds.max.y + .25f, Position.z), Vector3.down,
                    out var support, .55f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && support.collider == wall;
        }

        private IEnumerator TestVillaPresentation()
        {
            yield return WaitUntil(() => _move.ActivePlaygroundCamera != null, "owner playground camera ready for villa review");
            var gameplayCamera = _move.ActivePlaygroundCamera;
            bool record = _captureDirectory != null && MovementPlayground.HasArgument("-villa-record");
            VillaReviewAudio recording = null;
            if (record)
            {
                recording = VillaReviewAudio.RecordListener(gameplayCamera, 40);
                _recorder = StartCoroutine(Record());
            }
            CaptureOverview("villa-entrance.png", new Vector3(5, 7.6f, -35), 52,
                new Vector3(-14.5f, 6.8f, -17.7f), true);
            yield return TestVillaApproach();
            yield return new WaitForSeconds(.22f);
            Capture("villa-first-roof.png");
            Debug.Log($"VILLA_SHOT roof={Time.realtimeSinceStartupAsDouble:F3}");
            // Separate landings on real supports, driven by gravity and the normal owner controller.
            foreach (var target in new[] {
                (new Vector3(-7, 2.3f, -17.8f), "LandTimber"),
                (new Vector3(-15.7f, 9.7f, -17.8f), "LandMetal"),
                (new Vector3(-23, 13f, -12), "LandConcrete") })
            {
                Place(target.Item1 + Vector3.up * 6.6f, Vector3.forward);
                yield return null;
                yield return WaitUntil(() => _controller.isGrounded && Mathf.Abs(_move.PlaygroundFeet - target.Item1.y) < 0.35f, "land on selected villa material", 3f);
                yield return null;
                Check(_move.LastVillaLanding == target.Item2, "actual landing plays " + target.Item2 + " (received " + _move.LastVillaLanding + ")");
                float peak = 0;
                var sample = new float[512];
                float until = Time.realtimeSinceStartup + 0.28f;
                while (Time.realtimeSinceStartup < until)
                {
                    AudioListener.GetOutputData(sample, 0);
                    foreach (float amplitude in sample) peak = Mathf.Max(peak, Mathf.Abs(amplitude));
                    yield return null;
                }
                Debug.Log($"VILLA_LANDING timestamp={Time.realtimeSinceStartupAsDouble:F3} cue={_move.LastVillaLanding} mixPeak={peak:F4} at={Position:F2}");
            }
            // The straight line from the crate uses ordinary jumps. Approach the tall face
            // beside the door directly to exercise a real two-hand mantle as well.
            Place(new Vector3(-11.2f, 3.4f, -26), Vector3.forward);
            yield return new WaitForSeconds(.24f);
            Steer(Vector2.up);
            yield return WaitUntil(() => Position.z > -24.5f, "approach front porch");
            _held |= Jump;
            Press(Jump);
            if (CompleteGameMode.Active) yield return RequestAirParkour();
            yield return WaitUntil(() => _move.PlaygroundGripWeight > .65f, "bear weight on porch lip", 3f);
            if (!_move.PlaygroundThirdPerson)
                yield return WaitUntil(() => _player.GetComponent<VaultHands>()?.Planted == true, "first-person palms bear weight");
            yield return new WaitForEndOfFrame();
            var gripPose = _player.GetComponentInChildren<ChaseCharacterView>();
            var hands = _player.GetComponent<VaultHands>();
            var lipScreen = gameplayCamera.WorldToViewportPoint(_move.PlaygroundRightGrip);
            if (!_move.PlaygroundThirdPerson)
                Check(lipScreen.z > 0 && lipScreen.x > 0 && lipScreen.x < 1 && lipScreen.y > 0 && lipScreen.y < 1,
                    $"first-person loaded grip is in view ({lipScreen:F2})");
            Debug.Log($"VILLA_GRIP timestamp={Time.realtimeSinceStartupAsDouble:F3} screen={lipScreen:F2} pose={_move.AirPose} visible={gripPose?.VisibleAirPose} planted={hands?.Planted} left={_move.PlaygroundLeftGrip:F2} right={_move.PlaygroundRightGrip:F2}");
            Capture("villa-ledge-grip.png");
            yield return WaitUntil(() => !_move.IsVaulting && _controller.isGrounded, "stand on porch");
            yield return TestCoreFunWall();
            var camera = System.Array.Find(_player.GetComponentsInChildren<Camera>(), c => c.enabled);
            Check(camera != null && Vector3.Distance(camera.transform.position, Position) < 15, "local view stays with the owner");
            if (record)
            {
                _recording = false;
                yield return _recorder;
                recording.Finish(System.IO.Path.Combine(_captureDirectory, "game-audio.wav"));
                recording.GetComponent<AudioListener>().enabled = false;
                gameplayCamera.GetComponent<AudioListener>().enabled = true;
                Destroy(recording.gameObject);
            }
        }

        private IEnumerator TestWaterTowerRun(bool placeAtStart = true, bool stayOnRoof = false)
        {
            yield return TestVillaApproach(placeAtStart);
            CaptureOverview("rooftop-district.png", new Vector3(26, 46, -50), 29,
                new Vector3(-26, 11, 4));
            CaptureOverview("swallow-alley.png", new Vector3(-31, 8.8f, -45), 55,
                new Vector3(-36, 15, -9), true);
            Look(Vector3.forward);
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => Position.z > -3.2f, "reach the takeoff stripe", 5);
            Press(Jump);
            yield return WaitUntil(() => Position.z > 5.9f && _move.PlaygroundFeet > 12, "cross the roof gap above the alley", 4);
            Steer(Vector2.up);
            float until = Time.time + 15;
            float jumpAfter = Time.time + 0.1f;
            int supports = 0;
            while (Time.time < until)
            {
                // Brake before the north lip with normal owner input. A fast approach
                // from the east side can otherwise carry a standing runner off the roof.
                if (stayOnRoof && Position.z > 24.5f && _move.PlaygroundFeet > 22)
                    Steer(Position.z < 28.1f ? Vector2.up : Vector2.down);
                if (_controller.isGrounded && !_move.IsVaulting)
                {
                    float feet = _move.PlaygroundFeet;
                    if (Position.z > 25 && feet > 24) { supports |= 4; break; }
                    if (Mathf.Abs(feet - 16.6f) < 0.42f) supports |= 1;
                    if (Mathf.Abs(feet - 20.4f) < 0.42f) supports |= 2;
                    if (Time.time >= jumpAfter && !(stayOnRoof && feet > 24f))
                    {
                        _held |= Jump;
                        Press(Jump);
                        jumpAfter = Time.time + 0.27f;
                    }
                }
                yield return null;
            }
            Steer(Vector2.zero);
            Debug.Log($"ROOFTOP_ROUTE supports={supports} feet={_move.PlaygroundFeet:F2} at={Position:F2}");
            Check((supports & 4) != 0 && (supports & 3) != 0, "continuous run from the street to the water tower");
            Capture("rooftop-landing.png");
        }

        private IEnumerator TestRoofLoop(PoliceNpc police, NavMeshAgent agent, PlayerCaptureState capture)
        {
            Place(new Vector3(26.6f, 8.1f, -9.4f), Vector3.back);
            PositionPolice(police, agent, new Vector3(31.6f, 0, -22), Vector3.forward);
            yield return WaitUntil(() => police.TraversalPose.Value == PlaygroundAirPose.Rise, "runner sees officer start up the same wall");
            int falls = 0, climbs = 0;
            float deadline = Time.time + 26;
            while (!capture.Detained.Value && Time.time < deadline && falls < 4)
            {
                Look(Vector3.back);
                Steer(Vector2.up, Sprint);
                while (!capture.Detained.Value && Time.time < deadline && (Position.z > -17.6f || !_controller.isGrounded))
                    yield return null;
                if (capture.Detained.Value || Time.time >= deadline) break;
                Check(_move.PlaygroundFeet < 1f, "runner drops off south side to real ground");
                falls++;
                Look(Vector3.forward);
                Steer(Vector2.up, Sprint);
                while (!capture.Detained.Value && Time.time < deadline && Position.z < -16.8f) yield return null;
                Press(Jump);
                _held |= Jump;
                while (!capture.Detained.Value && Time.time < deadline &&
                    (Position.z < -9.6f || !_controller.isGrounded || _move.PlaygroundFeet < 4.45f)) yield return null;
                if (capture.Detained.Value || Time.time >= deadline) break;
                climbs++;
                Steer(Vector2.zero);
                yield return new WaitForSeconds(0.25f);
            }
            Steer(Vector2.zero);
            Debug.Log($"CORE_FUN_LOOP runnerDrops={falls} runnerReclimbs={climbs} officerClimbs={police.Climbs} officerDrops={police.Drops} detained={capture.Detained.Value} at={Position:F2} officerAt={police.transform.position:F2}");
            Check(falls > 0 && capture.Detained.Value, "the repeated same-building input is physically caught");
        }

        private IEnumerator TestRepeatedWalls()
        {
            Place(new Vector3(-30, 3.4f, -7f), Vector3.back);
            yield return new WaitForSeconds(0.25f);
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => _move.PlanarSpeed > 20f, "two-wall approach");
            float baseY = _move.PlaygroundFeet;
            _held |= Jump;
            Press(Jump);
            yield return WaitUntil(() => _move.PlaygroundWallRunning, "first wall attaches");
            int count = 0;
            float top = 0, peak = 0, deadline = Time.time + 4;
            Collider previous = null;
            while (!_controller.isGrounded && Time.time < deadline)
            {
                if (_move.PlaygroundWall is { } contact && contact != previous)
                {
                    previous = contact;
                    count++;
                    Vector3 outward = _move.DepthPoseWallNormal;
                    Look(outward + Vector3.back * 0.35f + Vector3.up * 0.68f);
                    Steer(Vector2.up, Sprint);
                }
                else if (!_move.PlaygroundWallRunning) Steer(Vector2.up, Sprint | Jump);
                top = Mathf.Max(top, _move.PlaygroundFeet - baseY);
                peak = Mathf.Max(peak, _move.PlanarSpeed);
                yield return null;
            }
            Debug.Log($"CORE_FUN_ALTERNATE wallContacts={count} rise={top:F2} peak={peak:F2} landed={_controller.isGrounded} feet={_move.PlaygroundFeet:F2}");
            Check(count >= 2 && count <= 3 && peak <= 26.05f && top <= 7.15f && _controller.isGrounded,
                "repeated opposite-wall inputs stay within airtime and actually land");
        }

        private IEnumerator TestLandingInput()
        {
            foreach (bool late in new[] { false, true })
            {
                Place(new Vector3(0, 3.4f, -48), Vector3.forward);
                yield return new WaitForSeconds(0.24f);
                Steer(Vector2.up, Sprint);
                yield return WaitUntil(() => _move.PlanarSpeed > 20, "sprint before jump");
                float ground = _move.PlaygroundFeet;
                Press(Jump);
                yield return WaitUntil(() => _move.PlaygroundFeet > ground + 1.4f, "jump leaves start plane");
                if (late) yield return WaitUntil(() => _move.PlaygroundFeet < ground + 0.95f, "descending toward landing");
                Check(!_controller.isGrounded, "slide input was airborne");
                Press(Slide);
                if (late)
                {
                    yield return WaitUntil(() => _move.IsSliding && _controller.isGrounded, "late slide input connects to ground");
                    Check(_move.PlanarSpeed >= 17f, "landing carries sprint into slide");
                    Capture("landing-slide.png");
                    yield return WaitUntil(() => !_move.IsLow && _move.PlanarSpeed > 18, "returns to running");
                }
                else
                {
                    yield return WaitUntil(() => _controller.isGrounded, "ordinary landing");
                    yield return new WaitForSeconds(0.10f);
                    Check(!_move.IsSliding, "expired early input leaves a running landing");
                }
                Debug.Log($"CORE_FUN_LANDING late={late} grounded={_controller.isGrounded} exitSpeed={_move.PlanarSpeed:F2}");
            }
        }

        private IEnumerator TestCoverSearch(PoliceNpc police, NavMeshAgent agent)
        {
            Place(new Vector3(0, 3.4f, -40), Vector3.forward);
            PositionPolice(police, agent, new Vector3(0, 0, -55), Vector3.forward);
            yield return WaitUntil(() => police.State.Value == PoliceState.Found, "confirmed unobstructed sight");
            Vector3 observed = police.LastObservedPosition;
            Place(new Vector3(-32, 3.4f, -13), Vector3.back);
            float lost = Time.time;
            yield return WaitUntil(() => police.State.Value is PoliceState.Search or PoliceState.CutOff, "search begins at last sight");
            yield return WaitUntil(() => police.SearchExit.HasValue, "officer selects a reachable passage beyond last sight");
            Vector3 edge = police.SearchExit.Value;
            Place(new Vector3(-35, 3.4f, -18), Vector3.left);
            yield return WaitUntil(() => FlatDistance(police.transform.position, edge) < 2.9f, "officer reaches the selected passage");
            yield return WaitUntil(() => police.State.Value == PoliceState.Released, "unsuccessful search expires", 8);
            Check(Vector3.Distance(observed, police.LastObservedPosition) < 0.4f && Time.time - lost >= 5f &&
                police.TargetClientId.Value == ulong.MaxValue, "hidden motion never refreshes the sighting");
            Debug.Log($"CORE_FUN_SEARCH_TEST observed={observed:F2} passage={edge:F2} lostSeconds={Time.time-lost:F2} hiddenTargetReleased=True");

            float FlatDistance(Vector3 a, Vector3 b) => Vector3.ProjectOnPlane(a - b, Vector3.up).magnitude;
        }

        private IEnumerator TestCoreFunOfficer(string test)
        {
            PoliceNpc police = null;
            yield return WaitUntil(() => (police = FindFirstObjectByType<PoliceNpc>()) != null && police.IsSpawned, "network officer spawns");
            var agent = police.GetComponent<NavMeshAgent>();
            var capture = _player.GetComponent<PlayerCaptureState>();
            Check(_round.Begin(), "start vertical chase round");
            yield return WaitUntil(() => _round.IsHuntOpen, "hunt starts");
            if (test == "cover")
            {
                yield return TestCoverSearch(police, agent);
                yield break;
            }
            if (test == "loop")
            {
                yield return TestRoofLoop(police, agent, capture);
                yield break;
            }
            StartTraversalShot(police);
            bool dropping = test == "drop";
            bool hopping = test == "obstacles";
            bool gap = test == "gap";
            Vector3 at = gap ? new Vector3(-23, 13.1f, -2) : dropping ? new Vector3(24.8f, 9.5f, 10) :
                hopping ? new Vector3(29, 0, -33) : new Vector3(29, 0, -23);
            Vector3 runner = gap ? new Vector3(-23, 16.4f, 9.5f) : dropping ? new Vector3(12, 3.4f, 10) :
                hopping ? new Vector3(29, 3.4f, -20) : new Vector3(29, 12.8f, -4.5f);
            if (test == "tower")
            {
                at = new Vector3(-23, 13.1f, 7.7f);
                runner = new Vector3(-23, 27.55f, 27.2f);
            }
            Place(runner, at - runner);
            PositionPolice(police, agent, at, Vector3.ProjectOnPlane(runner - at, Vector3.up));
            float deadline = Time.time + 13f;
            Vector3 previous = police.transform.position;
            float peak = previous.y, stepSpeed = 0;
            bool air = false, landed = false, sawGrip = false, wasAirborne = false;
            while (!capture.Detained.Value && Time.time < deadline)
            {
                yield return null;
                Vector3 pos = police.transform.position;
                var pose = police.TraversalPose.Value;
                bool airborne = pose is PlaygroundAirPose.Rise or PlaygroundAirPose.Grip or PlaygroundAirPose.Fall;
                if (pose != PlaygroundAirPose.Grounded)
                {
                    if (!air && pose == PlaygroundAirPose.Rise) Capture("police-takeoff.png");
                    if (pose == PlaygroundAirPose.Grip && !sawGrip) { Capture("police-climb.png"); sawGrip = true; }
                    air |= pose is PlaygroundAirPose.Rise or PlaygroundAirPose.Grip or PlaygroundAirPose.Fall;
                    landed |= pose == PlaygroundAirPose.Land;
                    if (wasAirborne) stepSpeed = Mathf.Max(stepSpeed, (pos - previous).magnitude / Mathf.Max(0.001f, Time.deltaTime));
                }
                peak = Mathf.Max(peak, pos.y);
                previous = pos;
                wasAirborne = airborne;
            }
            Debug.Log($"CORE_FUN_OFFICER case={test} climbs={police.Climbs} drops={police.Drops} hops={police.Hops} air={air} landed={landed} captured={capture.Detained.Value} yMax={peak:F2} maxStepSpeed={stepSpeed:F2} end={previous:F2} state={police.State.Value} seen={police.LastObservedPosition:F2}");
            Check(air && landed && stepSpeed > 0 && stepSpeed <= 16.5f && capture.Detained.Value, "continuous physical traversal, landing and ordinary server capture");
            if (test == "tower") Check(police.Climbs >= 3 && peak >= 24f, "officer climbed all three real roof levels");
            Check(dropping ? police.Drops > 0 : hopping || gap ? police.Hops > 0 : police.Climbs >= 2, "expected directly traversed obstacles");
        }
    }
}
#endif
