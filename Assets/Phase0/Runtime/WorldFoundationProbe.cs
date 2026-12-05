#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace CopsAndRobbers.Phase0
{
    public sealed partial class MovementPlaygroundProbe
    {
        [Serializable]
        private sealed class WorldSettings
        {
            public string scene, buildGuid, test, camera;
            public bool foundation, headless;
            public float sprint, police, localHeight, localRadius, localStep, skin, slope, scale;
            public int width, height;
        }

        [Serializable]
        private sealed class WorldOutcomes
        {
            public bool curb, stairs, slope, slideBlocked, runningBlocked, agentNavStops, navCrossedSlide, lungeBlocked, noiseInvestigate, boundary;
            public int slideMeshes, wallContacts, turns, zones, reachable, reroutes;
            public float lungeTravel, lungeLimit, navWalkDistance, peakRise, wallPeak, fps, p95Ms, routeTime, stepOnGround;
            public bool slideDeckReached, slideDeckGrounded;
            public float slideWalkEndLocalZ;
            public string visitedZones;
        }

        private readonly WorldOutcomes _world = new();

        private IEnumerator RunWorldFoundation()
        {
            string[] args = Environment.GetCommandLineArgs();
            string test = args[Array.IndexOf(args, "-foundation-trial") + 1];
            Debug.Log("NEIGHBORHOOD_SETTINGS " + JsonUtility.ToJson(new WorldSettings
            {
                scene = gameObject.scene.name, buildGuid = Application.buildGUID, test = test,
                camera = _move.PlaygroundThirdPerson ? "third" : "first", foundation = MovementWorldFoundation.Active,
                sprint = MovementPlayground.Instance.SprintSpeed, police = CoreExperienceCourse.Current.PoliceSprint,
                localHeight = _controller.height, localRadius = _controller.radius, localStep = _controller.stepOffset,
                skin = _controller.skinWidth, slope = _controller.slopeLimit, scale = _player.transform.lossyScale.y,
                width = Screen.width, height = Screen.height, headless = Application.isBatchMode
            }));

            if (test is "roof" or "drop" or "obstacles" or "loop" or "gap" or "cover" or "tower")
            {
                if (_captureDirectory != null) _recorder = StartCoroutine(Record());
                yield return TestCoreFunOfficer(test);
                _recording = false;
                if (_recorder != null) yield return _recorder;
            }
            else if (test is "mission-alarm" or "mission-patrol") yield return TestMissionPolice(test);
            else if (test == "coverage" || test == "police-collision") yield return RunWorldOfficer(test == "coverage");
            else
            {
                yield return WaitUntil(() => _round.Status.Value.Phase == RoundPhase.Preparation, "foundation practice starts");
                if (test == "ground") yield return TestWorldGround();
                else if (test == "slide-climb") yield return TestSlideClimb();
                else if (test == "landing") yield return TestLandingInput();
                else if (test == "skyline") yield return TestWaterTowerRun();
                else if (test == "alley-baffle") yield return TestAlleyBaffle();
                else if (test == "villa-detail") yield return TestVillaPresentation();
                else if (test == "villa") yield return TestVillaApproach();
                else if (test == "alternate") yield return TestRepeatedWalls();
                else if (test == "transfer")
                {
                    if (_captureDirectory != null) _recorder = StartCoroutine(Record());
                    yield return TestCoreFunWall();
                    _recording = false;
                    if (_recorder != null) yield return _recorder;
                }
                else if (test == "walls") yield return TestWorldWalls();
                else if (test == "performance")
                {
                    yield return MeasureNeighborhoodPerformance();
                    _world.fps = _neighborhoodMetrics.fps;
                    _world.p95Ms = _neighborhoodMetrics.p95Ms;
                    _world.routeTime = 30;
                    Place(new Vector3(-5.4f, 3.4f, -29), new Vector3(-0.35f, 0, 1));
                    yield return new WaitForSeconds(0.55f);
                    Capture("playground-lane.png");
                }
                else throw new InvalidOperationException("Unknown world foundation test " + test);
            }
            Debug.Log("NEIGHBORHOOD_OUTCOME " + JsonUtility.ToJson(_world));
        }

        private IEnumerator TestSlideClimb()
        {
            var slide = GameObject.Find("Playground slide").GetComponentInChildren<MeshCollider>().transform;
            Vector3 start = slide.TransformPoint(new Vector3(0.04f, 0, 5.35f));
            start.y = 3.4f;
            Place(start, slide.TransformDirection(Vector3.back));
            yield return new WaitForSeconds(0.23f);
            float deadline = Time.time + 3f;
            Steer(Vector2.up);
            while (Time.time < deadline && slide.InverseTransformPoint(Position).z > 0.17f)
                yield return null;
            Steer(Vector2.zero);
            yield return new WaitForSeconds(0.26f);
            Vector3 feet = Position;
            feet.y = _move.PlaygroundFeet;
            Vector3 onSlide = slide.InverseTransformPoint(feet);
            _world.slideWalkEndLocalZ = onSlide.z;
            _world.slideDeckGrounded = _controller.isGrounded;
            _world.slideDeckReached = onSlide.z is > -0.75f and < 0.30f && onSlide.y is > 2.20f and < 2.51f &&
                                      Mathf.Abs(onSlide.x) < 0.35f && _world.slideDeckGrounded && !_move.IsVaulting;
            Debug.Log($"FOUNDATION_SLIDE_WALK localFeet={onSlide:F3} grounded={_world.slideDeckGrounded} reached={_world.slideDeckReached}");
            if (MovementWorldFoundation.Active)
                Check(_world.slideDeckReached, "walks up the slide and stops on the deck without jumping");
            Capture("slide-walk-deck.png");
        }

        private IEnumerator TestWorldGround()
        {
            Place(new Vector3(29, 3.4f, -32), Vector3.forward);
            yield return new WaitForSeconds(0.25f);
            Steer(Vector2.up);
            yield return new WaitForSeconds(1.36f);
            _world.curb = Position.z > -23.5f && !_move.IsVaulting;
            _world.stepOnGround = _controller.stepOffset;
            if (MovementWorldFoundation.Active)
                Check(_world.curb, $"walks across the 1.45-unit curb without Space, at {Position:F2}");

            Place(new Vector3(29, 3.4f, 39.5f), Vector3.back);
            yield return new WaitForSeconds(0.23f);
            Steer(Vector2.up);
            yield return new WaitForSeconds(2.3f);
            _world.stairs = Position.y > 12f && Position.z < 23;
            Check(_world.stairs, $"walks up the outdoor stairs without a jump, at {Position:F2}");

            Place(new Vector3(51.55f, 3.4f, 15), Vector3.left);
            yield return new WaitForSeconds(0.24f);
            Steer(Vector2.up);
            yield return new WaitForSeconds(2.65f);
            _world.slope = Position.y > 11.9f && Position.x < 37;
            Check(_world.slope, $"walks up the east ramp without a jump, at {Position:F2}");

            LocateWorldSlide(out var start, out var hit);
            if (MovementWorldFoundation.CoreFun) Debug.Log($"CORE_FUN_SLIDE start={start:F2} originalContact={hit.point:F2} normal={hit.normal:F2} modelPoint={hit.collider.transform.InverseTransformPoint(hit.point):F2}");
            Place(start + Vector3.up * 3.4f, Vector3.right);
            yield return new WaitForSeconds(0.23f);
            Steer(Vector2.up, Sprint);
            yield return new WaitForSeconds(1.1f);
            _world.runningBlocked = Position.x - start.x < hit.distance + 1.35f;
            Check(_world.runningBlocked, $"running does not cross chute: move={Position.x - start.x:F2} contact={hit.distance:F2} position={Position:F2}");

            start -= Vector3.right * 4f;
            Place(start + Vector3.up * 3.4f, Vector3.right);
            yield return new WaitForSeconds(0.25f);
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => _move.PlanarSpeed >= 18, "slide approaches solid chute");
            Press(Slide);
            yield return WaitUntil(() => _move.IsSliding, "slide starts before contact");
            yield return new WaitForSeconds(0.75f);
            _world.slideBlocked = Position.x - start.x < hit.distance + 5.6f;
            Check(_world.slideBlocked, $"slide stays on near side of chute at {Position:F2}");
            Place(new Vector3(72, 3.4f, -47), Vector3.right);
            yield return new WaitForSeconds(0.22f);
            Steer(Vector2.up, Sprint);
            yield return new WaitForSeconds(0.28f);
            Press(Jump);
            yield return new WaitForSeconds(0.66f);
            _world.boundary = Position.x < 80;
            Check(_world.boundary, "sprint jump stays inside the solid perimeter");
            Steer(Vector2.zero);
            if (MovementWorldFoundation.CoreFun)
            {
                var park = GameObject.Find("Children's park").transform;
                foreach (Transform crown in park)
                {
                    if (crown.name != "Tree crown" || crown.position.x > 0) continue;
                    var solid = crown.GetComponent<BoxCollider>();
                    Check(solid != null && solid.bounds.min.y > 8.30f &&
                        solid.Raycast(new Ray(crown.position - Vector3.right * 6f, Vector3.right), out _, 9f),
                        "raised west canopy clears the recorded standing pose and has a solid upper volume");
                    Debug.Log($"CORE_FUN_CANOPY lower={solid.bounds.min.y:F2} previousPlayerTop=8.26");
                }
            }
        }

        private void LocateWorldSlide(out Vector3 start, out RaycastHit hit)
        {
            var slide = GameObject.Find("Playground slide").transform;
            var meshes = slide.GetComponentsInChildren<MeshCollider>();
            _world.slideMeshes = meshes.Length;
            Check(meshes.Length > 0, "Neighborhood has baked slide collision meshes");
            Bounds bounds = meshes[0].bounds;
            foreach (var mesh in meshes)
            {
                Check(mesh.sharedMesh != null && mesh.sharedMesh.isReadable, "slide collision source is readable at runtime");
                bounds.Encapsulate(mesh.bounds);
            }
            Transform additions = MovementWorldFoundation.CoreFun ? GameObject.Find("Villa parkour approach").transform : null;
            for (float z = bounds.min.z + 1; z < bounds.max.z - 1; z += 0.5f)
            {
                start = new Vector3(bounds.min.x - 4.5f, 0, z);
                if (MovementWorldFoundation.CoreFun)
                {
                    // Select the original mesh contact used by the Foundation fixture. Added guards still collide during play.
                    hit = default;
                    float nearest = float.PositiveInfinity;
                    foreach (var candidate in Physics.CapsuleCastAll(start + Vector3.up * 1.75f, start + Vector3.up * 4.8f, 1.45f,
                        Vector3.right, 11, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        if (candidate.distance >= nearest || candidate.transform.IsChildOf(additions)) continue;
                        nearest = candidate.distance;
                        hit = candidate;
                    }
                    if (hit.collider != null && hit.collider.transform.IsChildOf(slide) && Mathf.Abs(hit.normal.y) < 0.35f) return;
                }
                else if (Physics.CapsuleCast(start + Vector3.up * 1.75f, start + Vector3.up * 4.8f, 1.45f,
                    Vector3.right, out hit, 11, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && hit.collider.transform.IsChildOf(slide) && Mathf.Abs(hit.normal.y) < 0.35f) return;
            }
            throw new InvalidOperationException("No reproducible slide contact");
        }

        private IEnumerator TestWorldWalls()
        {
            Place(new Vector3(-29.95f, 3.4f, -12.3f), Vector3.back);
            yield return new WaitForSeconds(0.24f);
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => _move.PlanarSpeed > 20, "approaches exterior masonry");
            float feet = _move.PlaygroundFeet;
            Steer(Vector2.up, Sprint | Jump);
            Press(Jump);
            yield return WaitUntil(() => _move.PlaygroundWallRunning, "held Space attaches to villa wall");
            Collider previous = null;
            float until = Time.time + 0.78f;
            while (_move.PlaygroundWallRunning && Time.time < until)
            {
                if (_move.PlaygroundWall != previous) { previous = _move.PlaygroundWall; _world.wallContacts++; }
                _world.turns = Mathf.Max(_world.turns, _move.SurfaceTurns);
                _world.wallPeak = Mathf.Max(_world.wallPeak, _move.PlanarSpeed);
                _world.peakRise = Mathf.Max(_world.peakRise, _move.PlaygroundFeet - feet);
                if (_world.turns > 0 && _world.wallContacts >= 2) break;
                yield return null;
            }
            Check(_world.wallContacts >= 2 && _world.turns > 0,
                $"crosses a masonry seam and exterior corner before release contacts={_world.wallContacts} turns={_world.turns} pos={Position:F2}");
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => _move.AirPose == PlaygroundAirPose.WallJump, "releasing Space pushes away");
            _world.wallPeak = Mathf.Max(_world.wallPeak, _move.PlanarSpeed);
            Steer(Vector2.up, Sprint | Jump);
            Press(Jump);
            yield return new WaitForSeconds(0.18f);
            Check(!_move.PlaygroundWallRunning, "cannot reattach immediately after release");
            Steer(Vector2.zero);
            while (!_controller.isGrounded)
            {
                yield return null;
                _world.peakRise = Mathf.Max(_world.peakRise, _move.PlaygroundFeet - feet);
                Check(Time.time < until + 3f, "lands after a bounded wall ride");
            }
            Check(_world.wallPeak <= 26.1f && _world.peakRise <= 5.45f, "wall speed and air rise remain bounded");
        }

        private IEnumerator RunWorldOfficer(bool coverage)
        {
            PoliceNpc police = null;
            yield return WaitUntil(() => (police = FindFirstObjectByType<PoliceNpc>()) != null && police.IsSpawned, "world officer spawns");
            var agent = police.GetComponent<NavMeshAgent>();
            Check(_round.Begin(), "start world round");
            yield return WaitUntil(() => _round.IsHuntOpen, "world hunt opens");
            Place(new Vector3(67, 3.4f, -59), Vector3.back);
            if (!coverage)
            {
                yield return TestWorldOfficerCollision(police, agent);
                yield break;
            }
            var zones = MovementWorldFoundation.Current.Zones;
            var seen = new System.Collections.Generic.HashSet<string>();
            var path = new NavMeshPath();
            foreach (Transform zone in zones)
            {
                if (NavMesh.SamplePosition(zone.position, out var mark, 2.2f, new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask }) &&
                    agent.CalculatePath(mark.position, path) && path.status == NavMeshPathStatus.PathComplete)
                    _world.reachable++;
            }
            float began = Time.time;
            while (Time.time - began < 49f)
            {
                foreach (Transform zone in zones)
                    if (Vector3.Distance(police.transform.position, zone.position) < 5.2f) seen.Add(zone.name);
                yield return null;
            }
            _world.zones = seen.Count;
            _world.visitedZones = string.Join(", ", seen);
            _world.routeTime = Time.time - began;
            if (MovementWorldFoundation.Active)
            {
                Check(_world.reachable == zones.Length && seen.Count >= 4,
                    $"patrol reaches distinct sectors without hidden target data, reachable={_world.reachable} visited={_world.visitedZones}");
                yield return WaitUntil(() => agent.hasPath && agent.remainingDistance > 5, "officer is travelling to an outstanding sector");
                int retries = police.WorldReroutes;
                agent.ResetPath();
                yield return WaitUntil(() => police.WorldReroutes > retries && agent.hasPath, "the officer reroutes a cleared path");
                _world.reroutes = police.WorldReroutes;
            }

            Place(new Vector3(-32, 3.4f, -16), Vector3.back);
            // The Core Fun porch occupies the former setup point. Start on the pavement beside it.
            Vector3 listener = MovementWorldFoundation.CoreFun ? new Vector3(-28, 0, -33) : new Vector3(-20, 0, -32);
            PositionPolice(police, agent, listener, Vector3.right);
            police.HoldWorldNavigationForProbe(true);
            var item = FindFirstObjectByType<PickupItem>();
            item.ResetForRound(new Vector3(-32, 4.95f, -19.5f));
            yield return new WaitForSeconds(0.22f);
            _move.LookAtPointForProbe(item.transform.position);
            Press(CharacterButton.Interact);
            yield return WaitUntil(() => item.HeldBy.Value == _player.OwnerClientId, "existing item is picked up by owner input");
            Press(CharacterButton.Interact);
            yield return WaitUntil(() => item.HeldBy.Value == ulong.MaxValue, "server releases the noise tin");
            police.HoldWorldNavigationForProbe(false);
            yield return WaitUntil(() => police.State.Value == PoliceState.Investigate, "real tin impact triggers investigation");
            _world.noiseInvestigate = police.TargetClientId.Value == ulong.MaxValue;
            Check(_world.noiseInvestigate, "noise investigation does not assign a hidden runner");
        }

        private IEnumerator TestWorldOfficerCollision(PoliceNpc police, NavMeshAgent agent)
        {
            LocateWorldSlide(out var entry, out var ray);
            float approach = Mathf.Max(0, ray.distance - 3.65f);
            Vector3 start = entry + Vector3.right * approach;
            police.HoldWorldNavigationForProbe(true);
            PositionPolice(police, agent, start, Vector3.right);
            Vector3 initial = police.transform.position;
            Vector3 target = start + Vector3.right * 10;
            _world.agentNavStops = agent.Raycast(target, out _);
            agent.speed = 8;
            if (NavMesh.SamplePosition(target, out var end, 2, new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask }))
                agent.SetDestination(end.position);
            float plane = entry.x + ray.distance + 1.2f;
            float now = Time.time;
            while (Time.time - now < 1.35f)
            {
                Vector3 at = police.transform.position;
                _world.navCrossedSlide |= at.x > plane && Mathf.Abs(at.z - initial.z) < 0.65f;
                yield return null;
            }
            _world.navWalkDistance = Vector3.Distance(police.transform.position, initial);
            if (MovementWorldFoundation.Active)
                Check(!_world.navCrossedSlide, $"ordinary navigation cannot cross the slide face, at {police.transform.position:F2}");

            PositionPolice(police, agent, start, Vector3.right);
            initial = police.transform.position;
            _world.lungeLimit = plane - initial.x;
            police.HoldWorldNavigationForProbe(false);
            police.StartWorldGrabForProbe(Vector3.right);
            yield return WaitUntil(() => police.State.Value == PoliceState.Miss, "forced empty lunge resolves without targets");
            _world.lungeTravel = police.transform.position.x - initial.x;
            _world.lungeBlocked = _world.lungeTravel <= _world.lungeLimit;
            if (MovementWorldFoundation.Active)
                Check(_world.lungeBlocked, $"lunge cannot cross slide travel={_world.lungeTravel:F2} limit={_world.lungeLimit:F2}");
        }
    }
}
#endif
