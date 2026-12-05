using CopsAndRobbers.Phase0;
using UnityEngine;

// Attached to existing supports, so the landing cue follows the collider hit by the owner.
public sealed class VillaLandingSurface : MonoBehaviour
{
    public AudioClip LandingClip;

    internal static float ViewWeight(Vector3 position)
    {
        if (!MovementWorldFoundation.CoreFun) return 0;
        float distance = Mathf.Max(Mathf.Max(-37f - position.x, position.x - 1f), Mathf.Max(-26f - position.z, position.z - 1f));
        return 1f - Mathf.SmoothStep(0, 1, Mathf.Clamp01(distance / 5f));
    }
}
