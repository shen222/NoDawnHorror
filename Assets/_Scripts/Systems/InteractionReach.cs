using UnityEngine;

/// <summary>Limits physical interactions to arm's reach while retaining per-object shorter ranges.</summary>
internal static class InteractionReach
{
    internal const float MaximumRange = .9f;
    private const float MaximumHeightDifference = 1.1f;

    internal static float Limit(float configuredRange) => Mathf.Min(configuredRange, MaximumRange);

    internal static bool Contains(Vector3 offset, float configuredRange)
    {
        float range = Limit(configuredRange);
        return range > 0f && Mathf.Abs(offset.y) <= MaximumHeightDifference &&
            offset.x * offset.x + offset.z * offset.z <= range * range;
    }
}
