using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
public sealed class GarageDoorPanel : MonoBehaviour
{
    internal static readonly HashSet<GarageDoorPanel> Active = new HashSet<GarageDoorPanel>();
    private static GarageDoorPanel cinematicPanel;
    public static bool IsPlaying => cinematicPanel != null;

    [Header("Panel and shutter")]
    public Transform interactionPoint;
    public Transform door;
    public StoryFocusShot openingShot;
    [Min(.25f)] public float interactionRange = InteractionReach.MaximumRange;
    [Min(.5f)] public float openingSeconds = 5f;
    [Tooltip("Distance and direction the shutter travels, in world space.")]
    public Vector3 openOffset = new Vector3(0, 2.9f, 0);
    [TextArea] public string confirmationText = "このボタンを押しますか？";
    [Header("Doorway sound")]
    [SerializeField] private AudioClip heelBehindDoor;

    [Header("Future enemy reveal")]
    [Tooltip("Runs once when the shutter is fully raised, while the camera still holds on the doorway.")]
    public UnityEvent onDoorFullyOpen = new UnityEvent();
    [Tooltip("Runs after the camera returns and player control is restored.")]
    public UnityEvent onCinematicFinished = new UnityEvent();

    public bool IsOpen { get; private set; }
    public bool IsOpening { get; private set; }
    public bool IsAvailable => isActiveAndEnabled && door != null && openingShot != null &&
        interactionPoint != null && !IsOpen && !IsOpening;

    private Vector3 closedPosition;
    private Vector3 travelInParent;
    private float elapsed;
    private AudioSource shutterAudio;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry()
    {
        Active.Clear();
        cinematicPanel = null;
    }

    private void Awake()
    {
        if (door != null) closedPosition = door.localPosition;
        if (openingShot == null) return;
        openingShot.onStarted.AddListener(BeginMotion);
        openingShot.onFinished.AddListener(FinishCinematic);
        openingShot.onCancelled.AddListener(CancelCinematic);
    }

    private void OnEnable() => Active.Add(this);

    internal bool TryGetDistance(TankControls player, out float distance)
    {
        distance = float.PositiveInfinity;
        if (!IsAvailable || player == null || player.gameObject.scene != gameObject.scene) return false;
        Vector3 eye = player.transform.position + Vector3.up;
        Vector3 delta = interactionPoint.position - eye;
        distance = delta.magnitude;
        if (!InteractionReach.Contains(delta, interactionRange)) return false;
        foreach (var hit in Physics.RaycastAll(eye, delta, distance, ~0, QueryTriggerInteraction.Ignore))
            if (!hit.transform.IsChildOf(player.transform) && !hit.transform.IsChildOf(transform) &&
                (transform.parent == null || hit.transform != transform.parent)) return false;
        return true;
    }

    public bool TryBeginOpening(TankControls player)
    {
        if (!TryGetDistance(player, out _) || Time.timeScale <= 0 || PlayerItemInteraction.BlocksPlayer ||
            PlayerInspection.BlocksPlayer || StoryCameraDirector.IsPlaying || player.IsQuickTurning) return false;
        openingShot.player = player;
        openingShot.playOnEnter = false;
        openingShot.lockPlayer = true;
        openingShot.blendInTime = 0;
        openingShot.holdDuration = Mathf.Max(.5f, openingSeconds) + (heelBehindDoor != null ? .9f : .4f);
        return openingShot.TryPlay();
    }

    private void BeginMotion()
    {
        cinematicPanel = this;
        elapsed = 0;
        travelInParent = door.parent != null ? door.parent.InverseTransformVector(openOffset) : openOffset;
        IsOpening = true;
        if (shutterAudio == null)
            shutterAudio = MechanismAudio.Create(transform, "Shutter drive", openingShot.subject.position, 15f);
        MechanismAudio.Play(shutterAudio, Resources.Load<AudioClip>("AreaAudio/Shutter"), .65f, openingSeconds);
    }

    private void Update()
    {
        if (!IsOpening || door == null) return;
        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / Mathf.Max(.5f, openingSeconds));
        door.localPosition = closedPosition + travelInParent * Mathf.SmoothStep(0, 1, progress);
        if (progress < 1) return;
        IsOpening = false;
        IsOpen = true;
        PlayDoorwayCue();
        if (shutterAudio != null) shutterAudio.Stop();
        onDoorFullyOpen.Invoke();
    }

    private void PlayDoorwayCue()
    {
        if (heelBehindDoor == null || openingShot.cameraAnchor == null || openingShot.subject == null)
            return;

        Vector3 direction = Vector3.ProjectOnPlane(
            openingShot.subject.position - openingShot.cameraAnchor.position, Vector3.up).normalized;
        Vector3 position = openingShot.subject.position + direction * 1.5f;
        var cue = new GameObject("Heel beyond the shutter");
        cue.transform.SetParent(transform, false);
        cue.transform.position = position;

        var source = cue.AddComponent<AudioSource>();
        source.clip = heelBehindDoor;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 2f;
        source.maxDistance = 13f;
        source.dopplerLevel = 0f;
        source.volume = .4f;
        source.Play();
        Destroy(cue, heelBehindDoor.length + .1f);
    }

    private void FinishCinematic()
    {
        if (cinematicPanel == this) cinematicPanel = null;
        onCinematicFinished.Invoke();
    }

    private void CancelCinematic()
    {
        if (shutterAudio != null) shutterAudio.Stop();
        if (IsOpening && door != null) door.localPosition = closedPosition;
        IsOpening = false;
        if (cinematicPanel == this) cinematicPanel = null;
    }

    private void OnDisable()
    {
        Active.Remove(this);
        if (cinematicPanel == this && openingShot != null)
        {
            var rig = FindFirstObjectByType<ExplorationCameraRig>();
            var director = rig != null ? rig.GetComponent<StoryCameraDirector>() : null;
            if (director != null) director.CancelShot();
        }
        CancelCinematic();
    }

    private void OnDestroy()
    {
        if (openingShot == null) return;
        openingShot.onStarted.RemoveListener(BeginMotion);
        openingShot.onFinished.RemoveListener(FinishCinematic);
        openingShot.onCancelled.RemoveListener(CancelCinematic);
    }
}
