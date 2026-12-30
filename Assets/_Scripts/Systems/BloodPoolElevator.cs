using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-650)]
[DisallowMultipleComponent]
public sealed class BloodPoolElevator : MonoBehaviour
{
    [System.Serializable]
    public sealed class Gate
    {
        public Transform left, right;
        public BoxCollider blocker;
        private Vector3 leftClosed, rightClosed;
        public void Bind() {
            if (left != null) leftClosed = left.localPosition;
            if (right != null) rightClosed = right.localPosition;
        }
        public void Apply(Vector3 slide, float amount) {
            if (left != null) left.localPosition = leftClosed - left.parent.InverseTransformVector(slide) * amount;
            if (right != null) right.localPosition = rightClosed + right.parent.InverseTransformVector(slide) * amount;
            if (blocker != null) blocker.enabled = amount < .999f;
        }
    }

    [System.Serializable]
    public sealed class Landing
    {
        public Transform dock, callPoint;
        public Gate gate;
        public BoxCollider bridge;
    }

    public enum Phase { Closed, Opening, Open, Closing, Travelling }
    internal static readonly HashSet<BloodPoolElevator> Active = new HashSet<BloodPoolElevator>();
    public Transform car, ridePanel;
    public BoxCollider cabin;
    public Gate cabinGate;
    public Landing[] landings;
    [Min(.1f)] public float gateSeconds = .8f;
    [Min(.1f)] public float travelSeconds = 6f;
    [Min(.1f)] public float slideDistance = .98f;
    [Min(.25f)] public float interactionRange = InteractionReach.MaximumRange;

    public Phase State { get; private set; }
    public int CurrentFloor { get; private set; }
    private float gateAmount, progress;
    private int destination;
    private TankControls rider, requestingPlayer;
    private CharacterController riderController;
    private Vector3 depart;
    private bool ready;
    private AudioSource mechanism, pipe;
    private AudioClip gateSound, motorSound, pipeSound;
    private TankControls listenerTarget;
    private float nextPipe;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry() => Active.Clear();
    private void OnEnable() => Active.Add(this);
    private void OnDisable()
    {
        Active.Remove(this);
        if (mechanism != null) mechanism.Stop();
        if (pipe != null) pipe.Stop();
    }

    private void Awake()
    {
        ready = car != null && cabin != null && cabinGate != null && cabinGate.blocker != null && ridePanel != null &&
            landings != null && landings.Length == 2;
        if (!ready) return;
        foreach (var stop in landings)
            if (stop == null || stop.dock == null || stop.callPoint == null || stop.gate == null || stop.gate.blocker == null)
            { ready = false; return; }
        foreach (var stop in landings) stop.gate.Bind();
        cabinGate.Bind();
        car.position = landings[0].dock.position;
        gateSound = Resources.Load<AudioClip>("AreaAudio/Gate");
        motorSound = Resources.Load<AudioClip>("AreaAudio/LiftMotor");
        pipeSound = Resources.Load<AudioClip>("AreaAudio/PipeSettle");
        mechanism = MechanismAudio.Create(car, "Cage mechanism", car.position + Vector3.up, 12f);
        pipe = MechanismAudio.Create(transform, "Lower landing pipe", landings[1].callPoint.position + Vector3.up, 10f);
        nextPipe = Time.time + 8f;
        ApplyGates();
    }

    public bool IsInside(TankControls player)
    {
        if (!ready || player == null) return false;
        return cabin.bounds.Contains(player.transform.position + Vector3.up * .85f);
    }

    internal bool TryGetUse(TankControls player, out float distance, out int floor, out string prompt)
    {
        distance = float.PositiveInfinity; floor = -1; prompt = "";
        if (!ready || !isActiveAndEnabled || player == null || player.gameObject.scene != gameObject.scene ||
            (State != Phase.Open && State != Phase.Closed)) return false;
        Vector3 eye = player.transform.position + Vector3.up;
        if (IsInside(player))
        {
            Vector3 panelOffset = ridePanel.position - eye;
            distance = panelOffset.magnitude;
            prompt = "E  移動する";
            return State == Phase.Open && InteractionReach.Contains(panelOffset, interactionRange);
        }
        for (int i = 0; i < landings.Length; i++)
        {
            Vector3 to = landings[i].callPoint.position - eye;
            float d = to.magnitude;
            if (!InteractionReach.Contains(to, interactionRange) || d >= distance) continue;
            bool obstructed = false;
            foreach (var hit in Physics.RaycastAll(eye, to, d, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(player.transform)) { obstructed = true; break; }
            if (obstructed) continue;
            floor = i; distance = d;
        }
        if (floor < 0 || (floor == CurrentFloor && State == Phase.Open)) return false;
        prompt = floor == CurrentFloor ? "E  開ける" : "E  エレベーターを呼ぶ";
        return true;
    }

    public bool TryUse(TankControls player)
    {
        if (!TryGetUse(player, out _, out int floor, out _)) return false;
        requestingPlayer = player;
        if (floor < 0)
        {
            rider = player;
            riderController = player.GetComponent<CharacterController>();
            destination = 1 - CurrentFloor;
            SetPhase(Phase.Closing);
        }
        else if (floor == CurrentFloor) SetPhase(Phase.Opening);
        else
        {
            destination = floor;
            if (State == Phase.Open) SetPhase(Phase.Closing);
            else BeginTravel();
        }
        return true;
    }

    private void BeginTravel()
    {
        depart = car.position;
        CurrentFloor = -1;
        progress = 0;
        SetPhase(Phase.Travelling);
        ApplyGates();
    }

    private bool AtThreshold()
    {
        // Disabled colliders have empty bounds; use the configured doorway box directly.
        var box = landings[CurrentFloor].gate.blocker;
        Vector3 center = box.transform.TransformPoint(box.center);
        Vector3 half = Vector3.Scale(box.size * .5f, box.transform.lossyScale);
        var nearby = Physics.OverlapBox(center, new Vector3(Mathf.Abs(half.x), Mathf.Abs(half.y), Mathf.Abs(half.z) + .26f),
            box.transform.rotation, ~0, QueryTriggerInteraction.Ignore);
        foreach (var c in nearby) if (c is CharacterController) return true;
        return requestingPlayer != null && !IsInside(requestingPlayer) && rider != null;
    }

    private void Update()
    {
        if (!ready || Time.deltaTime <= 0) return;
        TickPipe();
        if (State == Phase.Opening)
        {
            gateAmount = Mathf.MoveTowards(gateAmount, 1f, Time.deltaTime / gateSeconds);
            ApplyGates();
            if (gateAmount >= 1f) { SetPhase(Phase.Open); requestingPlayer = null; }
        }
        else if (State == Phase.Closing)
        {
            if (AtThreshold() || (rider != null && !IsInside(rider)))
            {
                rider = null; riderController = null; requestingPlayer = null;
                SetPhase(Phase.Opening);
                return;
            }
            gateAmount = Mathf.MoveTowards(gateAmount, 0f, Time.deltaTime / gateSeconds);
            ApplyGates();
            if (gateAmount <= 0f) BeginTravel();
        }
        else if (State == Phase.Travelling)
        {
            progress = Mathf.Min(1f, progress + Time.deltaTime / travelSeconds);
            if (mechanism != null)
                mechanism.volume = .62f * Mathf.Clamp01(Mathf.Min(progress, 1f - progress) * 9f);
            Vector3 old = car.position;
            car.position = Vector3.Lerp(depart, landings[destination].dock.position, Mathf.SmoothStep(0f, 1f, progress));
            if (rider != null && riderController != null && riderController.enabled)
            {
                riderController.enabled = false;
                rider.transform.position += car.position - old;
                riderController.enabled = true;
            }
            Physics.SyncTransforms();
            if (progress >= 1f)
            {
                CurrentFloor = destination;
                rider = null; riderController = null;
                SetPhase(Phase.Opening);
                ApplyGates();
            }
        }
    }

    private void SetPhase(Phase phase)
    {
        if (State == phase) return;
        State = phase;
        switch (phase)
        {
            case Phase.Opening:
            case Phase.Closing:
                MechanismAudio.Play(mechanism, gateSound, phase == Phase.Opening ? .72f : .58f, gateSeconds);
                break;
            case Phase.Travelling:
                MechanismAudio.Play(mechanism, motorSound, .04f, loop: true);
                break;
        }
    }

    private void TickPipe()
    {
        if (pipeSound == null || Time.time < nextPipe) return;
        if (listenerTarget == null) listenerTarget = FindFirstObjectByType<TankControls>();
        if (listenerTarget == null ||
            (listenerTarget.transform.position - pipe.transform.position).sqrMagnitude > 100f)
        {
            nextPipe = Time.time + 2f;
            return;
        }
        MechanismAudio.Play(pipe, pipeSound, .7f);
        nextPipe = Time.time + Random.Range(16f, 30f);
    }

    private void ApplyGates()
    {
        Vector3 slide = transform.right * slideDistance;
        float amount = Mathf.SmoothStep(0f, 1f, gateAmount);
        for (int i = 0; i < landings.Length; i++)
        {
            bool docked = CurrentFloor == i && State != Phase.Travelling;
            landings[i].gate.Apply(slide, docked ? amount : 0f);
            if (landings[i].bridge != null) landings[i].bridge.enabled = docked;
        }
        cabinGate.Apply(slide, CurrentFloor >= 0 ? amount : 0f);
    }
}
