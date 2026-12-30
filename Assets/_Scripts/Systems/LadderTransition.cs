using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class LadderTransition : MonoBehaviour
{
    internal static readonly HashSet<LadderTransition> Active = new HashSet<LadderTransition>();
    public Transform destination;
    [Min(.25f)] public float interactionRange = InteractionReach.MaximumRange;
    [TextArea] public string confirmationText = "下に降りますか？";
    public bool IsAvailable => isActiveAndEnabled && destination != null && destination.gameObject.scene == gameObject.scene;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry() => Active.Clear();
    private void OnEnable() => Active.Add(this);
    private void OnDisable() => Active.Remove(this);

    internal bool TryGetDistance(TankControls player, out float distance)
    {
        distance = float.PositiveInfinity;
        if (!IsAvailable || player == null || player.gameObject.scene != gameObject.scene) return false;
        Vector3 eye = player.transform.position + Vector3.up;
        Vector3 delta = transform.position - eye;
        distance = delta.magnitude;
        if (!InteractionReach.Contains(delta, interactionRange)) return false;
        foreach (var hit in Physics.RaycastAll(eye, delta, distance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(player.transform) || hit.transform.IsChildOf(transform) ||
                hit.transform == transform.parent || hit.distance >= distance - .15f) continue;
            return false;
        }
        return true;
    }

    public bool TryTravel(TankControls player)
    {
        if (!TryGetDistance(player, out _) || !player.isActiveAndEnabled || player.IsAiming ||
            player.IsQuickTurning || StoryCameraDirector.IsPlaying || PlayerInspection.BlocksPlayer || DialogueSystem.BlocksPlayer) return false;
        var health = player.GetComponent<HealthManager>();
        var controller = player.GetComponent<CharacterController>();
        if (health == null || health.IsDead || controller == null || !controller.enabled) return false;
        var rotation = Quaternion.Euler(0, destination.eulerAngles.y, 0);
        var scale = player.transform.lossyScale;
        float radius = controller.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        float height = Mathf.Max(controller.height * Mathf.Abs(scale.y), radius * 2);
        var center = destination.position + rotation * Vector3.Scale(controller.center, scale);
        var halfSegment = Vector3.up * (height * .5f - radius);
        float clearanceRadius = Mathf.Max(.01f, radius - controller.skinWidth * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z)));
        foreach (var collider in Physics.OverlapCapsule(center - halfSegment, center + halfSegment, clearanceRadius, ~0, QueryTriggerInteraction.Ignore))
            if (!collider.transform.IsChildOf(player.transform)) return false;
        Vector3 delta = destination.position - player.transform.position;
        controller.enabled = false;
        try { player.transform.SetPositionAndRotation(destination.position, rotation); }
        finally { controller.enabled = true; }
        Physics.SyncTransforms();
        foreach (var rig in FindObjectsByType<ExplorationCameraRig>(FindObjectsSortMode.None))
            if (rig.player == player) rig.NotifyPlayerTeleported(delta);
        return true;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(.6f, .8f, .65f);
        Gizmos.DrawWireSphere(transform.position, InteractionReach.Limit(interactionRange));
        if (destination != null)
        {
            Gizmos.DrawLine(transform.position, destination.position);
            Gizmos.DrawWireSphere(destination.position + Vector3.up * .8f, .3f);
        }
    }
}
