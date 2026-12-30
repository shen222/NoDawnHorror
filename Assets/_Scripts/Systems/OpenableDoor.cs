using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class OpenableDoor : MonoBehaviour
{
    internal static readonly HashSet<OpenableDoor> Active = new HashSet<OpenableDoor>();

    [Tooltip("Allows the player to operate this door with the interact key.")]
    public bool playerCanOpen = true;
    public bool canClose = true;
    [SerializeField, Tooltip("Inventory key ID required to open this door.")] private string requiredKey;
    [Min(0.25f)] public float interactionRange = InteractionReach.MaximumRange;
    public bool swingAwayFromPlayer = true;
    [Range(-135f, 135f)] public float openAngle = 90f;
    [Min(10f)] public float degreesPerSecond = 150f;
    [Tooltip("The hinge position in this object's local space. Use zero when the pivot is already on the hinge.")]
    public Vector3 localHinge;
    [Tooltip("The solid box on the moving door leaf. It follows the door as it swings.")]
    public BoxCollider leafCollider;

    public event System.Action FullyOpened;

    public bool IsOpen => Mathf.Abs(currentAngle) > 1f && Mathf.Approximately(currentAngle, targetAngle);
    public bool IsMoving => !Mathf.Approximately(currentAngle, targetAngle);
    internal string PromptFor(TankControls player) => IsLockedFor(player)
        ? "E  調べる" : Mathf.Abs(targetAngle) > 1f ? "E  閉める" : "E  開ける";

    private bool IsLockedFor(TankControls player)
    {
        if (unlocked || string.IsNullOrWhiteSpace(requiredKey)) return false;
        var inventory = player != null ? player.GetComponent<KeyInventory>() : null;
        return inventory == null || !inventory.HasKey(requiredKey);
    }

    private Vector3 closedPosition, hingeInParent, centerInParent, axisInParent;
    private Quaternion closedRotation;
    private float currentAngle, targetAngle;
    private bool initialized, unlocked;
    private AudioSource doorAudio;
    private bool soundPending;
    private readonly Collider[] nearbyActors = new Collider[16];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry() => Active.Clear();

    private void Awake()
    {
        if (leafCollider == null) leafCollider = GetComponentInChildren<BoxCollider>();
        closedPosition = transform.localPosition;
        closedRotation = transform.localRotation;
        Transform parent = transform.parent;
        Vector3 hinge = transform.TransformPoint(localHinge);
        Vector3 center = leafCollider != null ? leafCollider.transform.TransformPoint(leafCollider.center) : transform.position + Vector3.up;
        hingeInParent = parent == null ? hinge : parent.InverseTransformPoint(hinge);
        centerInParent = parent == null ? center : parent.InverseTransformPoint(center);
        axisInParent = parent == null ? Vector3.up : parent.InverseTransformDirection(Vector3.up);
        initialized = true;
    }

    private void OnEnable() => Active.Add(this);
    private void OnDisable() => Active.Remove(this);

    internal bool TryGetDistance(TankControls player, out float distance)
    {
        distance = float.PositiveInfinity;
        if (!initialized || !playerCanOpen || !isActiveAndEnabled || player == null ||
            gameObject.scene != player.gameObject.scene || (!canClose && Mathf.Abs(targetAngle) > 1f) ||
            Mathf.Abs(openAngle) < 1f || leafCollider == null || !leafCollider.enabled) return false;
        var eye = player.transform.position + Vector3.up;
        var center = WorldPoint(centerInParent);
        var delta = center - eye;
        distance = delta.magnitude;
        if (!InteractionReach.Contains(delta, interactionRange)) return false;
        foreach (var hit in Physics.RaycastAll(eye, delta, distance, ~0, QueryTriggerInteraction.Ignore))
            if (!hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(player.transform)) return false;
        return true;
    }

    public bool TryUse(TankControls player) => TryUse(player, out _);

    internal bool TryUse(TankControls player, out string message)
    {
        message = null;
        if (IsMoving || !TryGetDistance(player, out _)) return false;
        if (IsLockedFor(player))
        {
            message = "鍵がかかっている。";
            return false;
        }
        unlocked = true;
        if (IsOpen) targetAngle = 0f;
        else
        {
            targetAngle = openAngle;
            if (swingAwayFromPlayer)
            {
                var towardOpening = WorldPoint(hingeInParent + Quaternion.AngleAxis(openAngle, axisInParent) * (centerInParent - hingeInParent)) - WorldPoint(centerInParent);
                if (Vector3.Dot(towardOpening, player.transform.position - WorldPoint(centerInParent)) > 0)
                    targetAngle = -openAngle;
            }
        }
        soundPending = true;
        return true;
    }

    private Vector3 WorldPoint(Vector3 point) => transform.parent == null ? point : transform.parent.TransformPoint(point);

    private void Update()
    {
        if (!IsMoving || Time.deltaTime <= 0) return;
        float next = Mathf.MoveTowards(currentAngle, targetAngle, Mathf.Min(5f, degreesPerSecond * Time.deltaTime));
        var rotation = Quaternion.AngleAxis(next, axisInParent);
        var oldPos = transform.localPosition;
        var oldRotation = transform.localRotation;
        transform.localPosition = hingeInParent + rotation * (closedPosition - hingeInParent);
        transform.localRotation = rotation * closedRotation;
        if (Occupied())
        {
            transform.localPosition = oldPos;
            transform.localRotation = oldRotation;
            return;
        }
        if (soundPending)
        {
            soundPending = false;
            if (doorAudio == null)
                doorAudio = MechanismAudio.Create(transform, "Door hinge", WorldPoint(hingeInParent) + Vector3.up, 9f);
            MechanismAudio.Play(doorAudio, Resources.Load<AudioClip>("AreaAudio/Gate"), .24f);
        }
        currentAngle = next;
        if (IsOpen) FullyOpened?.Invoke();
    }

    private bool Occupied()
    {
        if (leafCollider == null) return false;
        var leaf = leafCollider.transform;
        var center = leaf.TransformPoint(leafCollider.center);
        var half = Vector3.Scale(leafCollider.size * .5f, leaf.lossyScale);
        half = new Vector3(Mathf.Abs(half.x), Mathf.Abs(half.y), Mathf.Abs(half.z));
        int count = Physics.OverlapBoxNonAlloc(center, half, nearbyActors, leaf.rotation, ~0, QueryTriggerInteraction.Ignore);
        if (count == nearbyActors.Length)
            return System.Array.Exists(Physics.OverlapBox(center, half, leaf.rotation, ~0, QueryTriggerInteraction.Ignore), BlocksSwing);
        for (int i = 0; i < count; i++) if (BlocksSwing(nearbyActors[i])) return true;
        return false;
    }

    private bool BlocksSwing(Collider other) => !other.transform.IsChildOf(transform) &&
        (other is CharacterController || (other.attachedRigidbody != null && !other.attachedRigidbody.isKinematic));
}
