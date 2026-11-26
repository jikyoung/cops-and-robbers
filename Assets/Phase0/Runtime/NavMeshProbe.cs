using System.Collections;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace CopsAndRobbers.Phase0
{
    // Isolated technology experiment; no police gameplay or networking yet.
    public sealed class NavMeshProbe : MonoBehaviour
    {
        private string _status = "Preparing NavMesh";
        private NavMeshSurface _surface;
        public bool Finished { get; private set; }
        public bool Passed { get; private set; }

        private IEnumerator Start()
        {
            var geometry = new GameObject("Navigation geometry");
            geometry.transform.SetParent(transform);
            Box(geometry.transform, "Floor", new Vector3(0, -0.5f, 0), new Vector3(24, 1, 24));
            Box(geometry.transform, "Wall", new Vector3(0, 1.5f, 0), new Vector3(1, 3, 10));
            _surface = geometry.AddComponent<NavMeshSurface>();
            _surface.collectObjects = CollectObjects.Children;
            _surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            Physics.SyncTransforms();
            _surface.BuildNavMesh();

            if (!NavMesh.SamplePosition(new Vector3(-7, 0, 0), out var start, 2, NavMesh.AllAreas))
            {
                Fail("No walkable NavMesh at start");
                yield break;
            }

            var police = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            police.name = "Police navigation probe";
            police.transform.position = start.position;
            var agent = police.AddComponent<NavMeshAgent>();
            agent.speed = 4;
            agent.acceleration = 20;
            agent.stoppingDistance = 0.6f;

            var target = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            target.name = "Thief target (relocates after first arrival)";
            target.transform.localScale = Vector3.one * 0.7f;
            target.GetComponent<Collider>().enabled = false;

            var goals = new[] { new Vector3(7, 0, 0), new Vector3(-7, 0, -7) };
            for (int leg = 0; leg < goals.Length; leg++)
            {
                if (!NavMesh.SamplePosition(goals[leg], out var goal, 2, NavMesh.AllAreas))
                {
                    Fail($"Target {leg + 1} is off NavMesh");
                    yield break;
                }
                target.transform.position = goal.position + Vector3.up * 0.5f;
                float elapsed = 0;
                float travelled = 0;
                var previous = police.transform.position;
                bool arrived = false;
                while (elapsed < 20)
                {
                    if (!agent.isOnNavMesh || !agent.SetDestination(goal.position))
                    {
                        Fail("Agent cannot set destination");
                        yield break;
                    }
                    _status = $"Chase {leg + 1}/2: navigating around the wall";
                    yield return new WaitForSeconds(0.2f);
                    elapsed += 0.2f;
                    travelled += Vector3.Distance(previous, police.transform.position);
                    previous = police.transform.position;
                    // Agent transform is at capsule centre; the sampled goal is on the floor.
                    float horizontalDistance = Vector3.ProjectOnPlane(police.transform.position - goal.position, Vector3.up).magnitude;
                    if (!agent.pathPending && agent.pathStatus == NavMeshPathStatus.PathComplete &&
                        agent.remainingDistance <= agent.stoppingDistance + 0.3f && horizontalDistance < 0.9f && travelled > 2)
                    {
                        arrived = true;
                        Debug.Log($"PHASE0_NAV leg={leg + 1} PASS travelled={travelled:F2} elapsed={elapsed:F1}");
                        break;
                    }
                }
                if (!arrived)
                {
                    Fail($"Chase {leg + 1} timed out; path={agent.pathStatus}, position={police.transform.position:F3}, goal={goal.position:F3}, travelled={travelled:F2}, remaining={agent.remainingDistance:F2}, pending={agent.pathPending}, velocity={agent.velocity:F2}");
                    yield break;
                }
            }
            _status = "PASS: obstacle avoidance and chasing a relocated target";
            Passed = true;
            Finished = true;
            Debug.Log("PHASE0_NAV PASS legs=2 (isolated local experiment, not networked police)");
        }

        private static void Box(Transform parent, string name, Vector3 position, Vector3 scale)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent);
            box.transform.position = position;
            box.transform.localScale = scale;
        }

        private void Fail(string reason)
        {
            _status = "FAIL: " + reason;
            Finished = true;
            Debug.LogError("PHASE0_NAV FAIL " + reason);
        }

        private void OnGUI() => GUI.Label(new Rect(15, 15, 760, 45), _status);

        private void OnDestroy()
        {
            if (_surface != null) _surface.RemoveData();
        }
    }
}
