#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;

namespace CopsAndRobbers.Phase0
{
    public sealed partial class MovementPlaygroundProbe
    {
        // Uses the round's own tin, public input and the actual view. The character
        // walks to the item. No possession, camera transform or RPC result is injected.
        private IEnumerator ProbeFeelItems()
        {
            var ui = CompleteGameUI.Current;
            ui.Accept();
            ui.Accept();
            yield return WaitUntil(() => _round.Status.Value.Phase == RoundPhase.Preparation &&
                _move.ActivePlaygroundCamera != null, "solo player ready");
            var tin = FindFirstObjectByType<PickupItem>();
            var interaction = _player.GetComponent<PlayerInteraction>();
            var origin = tin.transform.position;
            yield return WalkGround(origin + Vector3.back * 6.5f);
            yield return new WaitForSeconds(.4f);
            bool revised = MovementPlayground.HasArgument("-feel-expect-fix");
            foreach (bool third in new[] {true, false})
            {
                if (_move.PlaygroundThirdPerson != third) _move.TogglePlaygroundView();
                foreach (float offset in new[] {1.25f, 0f})
                {
                    var point = tin.transform.position;
                    _move.LookAtPointForProbe(point + Vector3.right * offset);
                    yield return new WaitForSeconds(.4f);
                    var viewport = _move.ActivePlaygroundCamera.WorldToViewportPoint(point);
                    bool hint = ui.TinHintForProbe;
                    string label = (third ? "third" : "first") + (offset > 0 ? "-near" : "-center");
                    Capture("item-" + label + ".png");
                    Press(CharacterButton.Interact);
                    yield return new WaitForSeconds(.15f);
                    bool held = interaction.HeldItem == tin && tin.HeldBy.Value == _player.OwnerClientId;
                    Debug.Log($"FEEL_ITEM case={label} distance={Vector3.Distance(_move.InteractRay.origin, point):F2} viewport={viewport:F3} hint={hint} held={held}");
                    if (revised || offset == 0) Check(hint && held, "prompt and server ownership " + label);
                    if (!held) continue;
                    Steer(Vector2.right);
                    yield return new WaitForSeconds(.15f);
                    Steer(Vector2.zero);
                    Check(tin.HeldBy.Value == _player.OwnerClientId, "carry while moving");
                    Look(Vector3.forward);
                    Press(CharacterButton.Interact);
                    yield return new WaitForSeconds(.65f);
                    Check(tin.HeldBy.Value == ulong.MaxValue && interaction.HeldItem == null, "throw releases " + label);
                    yield return WalkGround(tin.transform.position + Vector3.back * 6.5f);
                    yield return new WaitForSeconds(.45f);
                }
            }
            _move.LookAtPointForProbe(tin.transform.position);
            yield return new WaitForSeconds(.25f);
            Press(CharacterButton.Interact);
            yield return new WaitForSeconds(.2f);
            Check(tin.HeldBy.Value == _player.OwnerClientId, "reacquire after final throw");

            // Isolate geometry and range checks from the normal input route above.
            var eye = _move.InteractRay.origin;
            var forward = _player.transform.forward;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Pickup occlusion test fixture";
            wall.transform.SetPositionAndRotation(eye + forward * 3, Quaternion.LookRotation(forward));
            wall.transform.localScale = new Vector3(5, 6, .5f);
            tin.ResetForRound(eye + forward * 6);
            _move.LookAtPointForProbe(tin.transform.position);
            Physics.SyncTransforms();
            Press(CharacterButton.Interact);
            yield return new WaitForSeconds(.25f);
            tin.PickUpRpc();
            Check(!ui.TinHintForProbe && tin.HeldBy.Value == ulong.MaxValue, "wall blocks hint, E and direct server request");
            Destroy(wall);
            tin.ResetForRound(eye + forward * 24);
            _move.LookAtPointForProbe(tin.transform.position);
            yield return new WaitForSeconds(.25f);
            tin.PickUpRpc();
            Check(!ui.TinHintForProbe && tin.HeldBy.Value == ulong.MaxValue, "distant tin rejected by server");
            Debug.Log("FEEL_ITEM carry/throw/reacquire/occlusion/range PASS");
        }
    }
}
#endif
