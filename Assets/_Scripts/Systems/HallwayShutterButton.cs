using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class HallwayShutterButton : MonoBehaviour
{
    internal static readonly HashSet<HallwayShutterButton> Active = new HashSet<HallwayShutterButton>();

    [SerializeField] private MeshCollider shutter;
    [SerializeField] private Transform pressCap;
    [SerializeField, Min(.2f)] private float closeDistance = 2.02f;
    [SerializeField, Min(.5f)] private float closingSeconds = 5.8f;

    private Vector3 raisedPosition;
    private Bounds sweep;
    private float elapsed;
    private bool closing, closed;
    private CharacterController operatorController;
    private AudioSource motor;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry() => Active.Clear();

    private void Awake()
    {
        if (shutter == null || pressCap == null) return;
        raisedPosition = shutter.transform.position;
        sweep = shutter.bounds;
        // The last hallway approaches the shutter from positive world Z.
        sweep.Encapsulate(sweep.min - Vector3.up * closeDistance);
        sweep.Expand(new Vector3(0, 0, .16f));
        motor = MechanismAudio.Create(transform, "Closing shutter motor", shutter.bounds.center, 15f);
    }

    internal bool TryGetDistance(TankControls player, out float distance)
    {
        distance = float.PositiveInfinity;
        if (shutter == null || pressCap == null || closing || closed || player == null ||
            player.gameObject.scene != gameObject.scene)
            return false;
        // Accept a running press as soon as the player reaches the exit side.
        // The moving shutter still checks the full capsule before descending.
        Vector3 position = player.transform.position;
        if (position.z > sweep.min.z) return false;
        Vector3 offset = pressCap.position - (position + Vector3.up * 1.15f);
        if (Mathf.Abs(offset.y) > 1.1f) return false;
        offset.y = 0f;
        distance = offset.magnitude;
        return distance <= 2.15f;
    }

    internal bool TryClose(TankControls player)
    {
        if (Time.timeScale <= 0f || !TryGetDistance(player, out _)) return false;
        operatorController = player.GetComponent<CharacterController>();
        closing = true;
        pressCap.localPosition -= Vector3.forward * .014f;
        MechanismAudio.Play(motor, Resources.Load<AudioClip>("AreaAudio/Shutter"), .55f, closingSeconds);
        return true;
    }

    private void Update()
    {
        if (!closing || Time.deltaTime <= 0f) return;
        bool obstructed = operatorController != null && operatorController.enabled &&
            sweep.Intersects(operatorController.bounds);
        if (obstructed)
        {
            if (motor != null && motor.isPlaying) motor.Pause();
            return;
        }
        if (motor != null && !motor.isPlaying && motor.time > 0f) motor.UnPause();
        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / closingSeconds);
        shutter.transform.position = raisedPosition - Vector3.up * (closeDistance * Mathf.SmoothStep(0, 1, progress));
        if (progress < 1f) return;
        closing = false;
        closed = true;
        if (operatorController != null) operatorController.GetComponent<TankControls>().BeginDescent();
        if (motor != null) motor.Stop();
    }

    private void OnEnable() => Active.Add(this);
    private void OnDisable() { Active.Remove(this); if (motor != null) motor.Stop(); }
}
