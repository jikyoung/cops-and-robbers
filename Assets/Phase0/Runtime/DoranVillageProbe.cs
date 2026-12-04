#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace CopsAndRobbers.Phase0
{
    public sealed partial class PursuitProbe
    {
        private IEnumerator RunDoranVillage()
        {
            var arena = ChaseArena.Instance;
            var floor = arena.transform.Find("Floor").GetComponent<BoxCollider>().bounds.size;
            Require(Mathf.Abs(floor.x - 160) < 0.01f && Mathf.Abs(floor.z - 120) < 0.01f, "actual floor is 160 by 120");
            var patrol = arena.GetRoundPatrol();
            float patrolLength = 0;
            int elevated = 0;
            for (int i = 0; i < patrol.Length; i++)
            {
                patrolLength += CompletePath(patrol[i], patrol[(i + 1) % patrol.Length]);
                if (patrol[i].y > 1)
                {
                    CompletePath(patrol[0], patrol[i]);
                    elevated++;
                }
            }
            Require(elevated == 3, $"all 3 design platforms accessible to patrol, count={elevated}");
            foreach (int side in new[] { -1, 1 })
                CompletePath(patrol[0], arena.RescuePosition(side) - Vector3.up * 3.4f);
            Debug.Log($"DORAN_CASE PASS floor={floor.x:F0}x{floor.z:F0}; patrol={patrol.Length} posts, {patrolLength:F1}u; " +
                $"elevated={elevated}/3; both rescue approaches connected");

            yield return Prepare();
            yield return CheckDoranSlideCollision();
            var markers = GameObject.Find("Doran route markers").transform;
            var start = markers.Find("Park/Point 1").position;
            var finish = markers.Find("Park/Point 2").position;
            float roofHeight = GameObject.Find("Connected roof and terrace collision").GetComponent<BoxCollider>().bounds.max.y;
            var rooftop = new Vector3(29, roofHeight, 15);
            Place(start + Vector3.up * 3.4f, finish + Vector3.up * 5.8f);
            yield return new WaitForSeconds(0.2f);
            float began = Time.time;
            yield return MoveTo(finish.x, finish.z);
            Debug.Log($"DORAN_ROUTE PASS central park seconds={Time.time - began:F2}, ground=85u");

            Place(start + Vector3.up * 3.4f, new Vector3(-34, 5.8f, -36));
            yield return new WaitForSeconds(0.2f);
            began = Time.time;
            float alleyDistance = 0;
            Vector3 previous = start;
            foreach (Transform waypoint in markers.Find("Alley"))
            {
                if (!waypoint.name.StartsWith("Point ") || waypoint.position == start) continue;
                yield return MoveTo(waypoint.position.x, waypoint.position.z);
                alleyDistance += Vector3.Distance(previous, waypoint.position);
                previous = waypoint.position;
            }
            Debug.Log($"DORAN_ROUTE PASS brick alley seconds={Time.time - began:F2}, planned={alleyDistance:F1}u");

            Place(start + Vector3.up * 3.4f, new Vector3(29, 5.8f, -38));
            yield return new WaitForSeconds(0.2f);
            began = Time.time;
            yield return MoveTo(29, -38);
            yield return MoveTo(29, -29.05f);
            yield return JumpDoranCurb();
            yield return MoveTo(29, -13.55f);
            yield return TraverseObstacle(VaultObstacle.MoveKind.Mantle, -9.65f, 7.65f);
            var firstLanding = _player.transform.position;
            yield return TraverseObstacle(VaultObstacle.MoveKind.Mantle, -5.6f, roofHeight + 2.9f);
            Debug.Log($"DORAN_CASE PASS back-to-back wall mantles from first landing {firstLanding:F3} to {_player.transform.position:F3}");
            yield return MoveTo(rooftop.x, rooftop.z);
            _movement.LookAtPointForProbe(new Vector3(29, _player.transform.position.y + 2.4f, 43));
            SetKeys(Key.W);
            yield return WaitFor(() => _player.transform.position.z > 38.6f && _player.transform.position.y < 3.9f,
                "roof route reaches street via the terrace stairs");
            SetKeys();
            yield return new WaitForSeconds(0.27f);
            yield return MoveTo(29, 42);
            yield return MoveTo(finish.x, finish.z);
            Debug.Log($"DORAN_ROUTE PASS rooftops seconds={Time.time - began:F2}, normal curb jump, two consecutive wall mantles and stairs");

            Place(new Vector3(29, 3.4f, 39.55f), new Vector3(29, 5.8f, 16));
            yield return new WaitForSeconds(0.15f);
            SetKeys(Key.W);
            yield return WaitFor(() => _player.transform.position.z < 21.8f && _player.transform.position.y > roofHeight + 2.9f,
                "walk uphill on the connected stairs without Space");
            SetKeys();
            Debug.Log("DORAN_CASE PASS stairs also climb from the north ground to the terrace without jumping");

            if (!Application.isBatchMode && _captureDirectory != null)
            {
                CaptureDoranOverview();
                Place(new Vector3(5.5f, 3.4f, -19), new Vector3(13.5f, 5.1f, -3));
                yield return new WaitForSeconds(0.35f);
                yield return Capture("doran-a01-parkour-park.png");
                Place(firstLanding, new Vector3(29, roofHeight + 2.6f, -4));
                yield return new WaitForSeconds(0.32f);
                yield return Capture("doran-a01-wall-chain.png");
                Place(rooftop + Vector3.up * 3.4f, new Vector3(4, 3.8f, 4));
                yield return new WaitForSeconds(0.28f);
                yield return Capture("doran-a01-parkour-rooftop.png");
            }

            Place(new Vector3(1.5f, 3.4f, -19), new Vector3(1.5f, 5.8f, 30));
            yield return WaitFor(() => _round.Status.Value.Phase == RoundPhase.Hunt && _police.State.Value != PoliceState.Waiting,
                "Doran hunt starts", 65);
            PutOfficer(new Vector3(1.5f, 0, -38), Vector3.forward);
            yield return WaitFor(() => _police.State.Value == PoliceState.Chase, "police sees runner in the open park");
            SetKeys(Key.W, Key.LeftShift);
            yield return new WaitForSeconds(0.53f);
            float gapStart = _player.transform.position.z - _police.transform.position.z;
            yield return new WaitForSeconds(0.72f);
            float gapEnd = _player.transform.position.z - _police.transform.position.z;
            SetKeys();
            Require(gapStart - gapEnd > 0.6f && !_player.Detained.Value && _police.State.Value == PoliceState.Chase,
                $"open park exposes sprinting player to closing pursuer: {gapStart:F2}->{gapEnd:F2}");
            Debug.Log($"DORAN_CASE PASS park sprint pursuer closes gap={gapStart:F2}->{gapEnd:F2}u");

            Place(new Vector3(-34, 3.4f, -29), new Vector3(-34, 5.8f, -10));
            PutOfficer(new Vector3(-13, 0, -29), Vector3.left, stopped: true);
            yield return WaitFor(() => _police.State.Value == PoliceState.Chase, "officer sees exposed alley entrance");
            yield return MoveTo(-34, -13);
            Require(Physics.Linecast(new Vector3(-13, 4.8f, -29), new Vector3(-34, 5.8f, -13), out var blocked)
                && blocked.collider.name == "Brick house", "brick row physically blocks the sight ray");
            yield return WaitFor(() => _police.State.Value == PoliceState.Search, "brick row breaks actual police pursuit");
            yield return WaitFor(() => _police.State.Value == PoliceState.Released, "search loses the unobserved runner");
            Debug.Log("DORAN_CASE PASS entering alley blocks sight, triggers Search and ends in Released");

            Place(new Vector3(29, roofHeight + 3.4f, 2), new Vector3(48, 8, 15));
            PutOfficer(new Vector3(47.5f, 2.35f, 15), Vector3.left);
            float closestGap = float.PositiveInfinity;
            Vector3 closestPosition = default;
            float chaseStart = Time.time;
            while (!_player.Detained.Value && Time.time - chaseStart < 14)
            {
                var position = _police.transform.position;
                if (position.y > roofHeight - 0.5f && position.x > 23 && position.x < 35 && position.z > -7 && position.z < 7)
                {
                    float gap = Vector3.ProjectOnPlane(_player.transform.position - position, Vector3.up).magnitude;
                    if (gap < closestGap)
                    {
                        closestGap = gap;
                        closestPosition = position;
                    }
                }
                yield return null;
            }
            Require(closestGap < 5,
                $"officer physically reaches the rooftop within grab-warning range: gap={closestGap:F2}, end={_police.transform.position:F2}");
            Debug.Log($"DORAN_CASE PASS east-ramp pursuit reaches rooftop at {closestPosition:F2}, planar gap={closestGap:F2}u");
            Debug.Log($"DORAN_CAPTURE detained={_player.Detained.Value} after={Time.time - chaseStart:F2}s");
            Debug.Log("DORAN_SUITE PASS level design simulation");
            Application.Quit(0);
        }

        private IEnumerator CheckDoranSlideCollision()
        {
            var slide = GameObject.Find("Playground slide").transform;
            var colliders = slide.GetComponentsInChildren<MeshCollider>();
            Require(colliders.Length > 0, "slide has physical mesh colliders");
            Bounds bounds = colliders[0].bounds;
            foreach (var collider in colliders)
            {
                Require(collider.sharedMesh != null && collider.sharedMesh.isReadable, "runtime NavMesh can read the slide collision mesh");
                bounds.Encapsulate(collider.bounds);
            }

            Vector3 start = default;
            RaycastHit contact = default;
            bool found = false;
            for (float z = bounds.min.z + 1; z < bounds.max.z - 1; z += 0.6f)
            {
                start = new Vector3(bounds.min.x - 4.5f, 0, z);
                if (Physics.CapsuleCast(start + Vector3.up * 1.75f, start + Vector3.up * 4.8f, 1.45f,
                    Vector3.right, out contact, 11, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && contact.collider.transform.IsChildOf(slide) && Mathf.Abs(contact.normal.y) < 0.35f)
                {
                    found = true;
                    break;
                }
            }
            Require(found, "the slide blocks a character-sized capsule approaching from the park");
            Place(start + Vector3.up * 3.4f, start + Vector3.up * 5.8f + Vector3.right * 10);
            yield return new WaitForSeconds(0.18f);
            SetKeys(Key.W);
            yield return new WaitForSeconds(1.4f);
            SetKeys();
            float travelled = _player.transform.position.x - start.x;
            Require(travelled > 1 && Mathf.Abs(travelled - contact.distance) < 1.0f,
                $"walking into the slide stops at its collision surface: travelled={travelled:F2}, predicted contact={contact.distance:F2}");
            Debug.Log($"DORAN_CASE PASS slide blocks character movement after {travelled:F2}u; mesh colliders={colliders.Length}");
        }

        private IEnumerator JumpDoranCurb()
        {
            var controller = _player.GetComponent<CharacterController>();
            _movement.LookAtPointForProbe(new Vector3(29, _player.transform.position.y + 2.4f, -20));
            yield return new WaitForSeconds(0.2f);
            Require(_movement.AvailableParkour == null && controller.isGrounded, "low curb does not offer a parkour action");
            float ground = _player.transform.position.y;
            SetKeys(Key.W, Key.Space);
            yield return WaitFor(() => _player.transform.position.y > ground + 0.4f || _movement.IsVaulting, "jump starts");
            Require(!_movement.IsVaulting, "low curb uses the ordinary jump");
            SetKeys(Key.W);
            yield return WaitFor(() => controller.isGrounded && _player.transform.position.z > -24.15f,
                "normal jump lands beyond the curb");
            SetKeys();
            yield return new WaitForSeconds(0.18f);
            Debug.Log("DORAN_CASE PASS low curb clears with the ordinary Space jump and no parkour");
        }

        private void CaptureDoranOverview()
        {
            var camera = new GameObject("Doran test overhead camera").AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = 66;
            camera.farClipPlane = 280;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.21f, 0.25f, 0.25f);
            camera.transform.SetPositionAndRotation(new Vector3(0, 166, 0), Quaternion.Euler(90, 0, 0));
            var destination = RenderTexture.GetTemporary(1440, 1080, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var pixels = new Texture2D(destination.width, destination.height, TextureFormat.RGB24, false);
            try
            {
                var request = new RenderPipeline.StandardRequest { destination = destination };
                Require(RenderPipeline.SupportsRenderRequest(camera, request), "URP supports capture from the overhead test camera");
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = destination;
                pixels.ReadPixels(new Rect(0, 0, destination.width, destination.height), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(Path.Combine(_captureDirectory, "doran-a01-parkour-overhead.png"), pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(destination);
                Destroy(pixels);
                Destroy(camera.gameObject);
            }
        }
    }
}
#endif
