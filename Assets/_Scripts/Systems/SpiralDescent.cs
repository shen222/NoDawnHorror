using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

// Installed once by the final shutter, only after its motor reaches the closed stop.
[DefaultExecutionOrder(200)]
public sealed class SpiralDescent : MonoBehaviour
{
    private const float RevealSeconds = 4.2f;
    // Matching south-east landings in BloodPool.fbx, measured at the steel decking.
    private const float LowerDeck = -36.36658f;
    private const float UpperDeck = -26.16980f;
    private readonly Dictionary<Renderer, bool> hidden = new();
    private DialogueSequence reaction;
    private Camera view;
    private CinemachineBrain brain;
    private CameraObstacleAvoidance obstruction;
    private bool brainEnabled, obstructionEnabled;
    private float oldFov, oldNear, oldFar, elapsed, pitch;
    private bool oldCursorVisible;
    private CursorLockMode oldLock;
    private ShoulderAim settings;
    private HealthManager health;
    private CharacterController controller;
    private readonly Plane[] gatePlanes = new Plane[6];
    private bool lineStarted;
    internal bool InControl { get; private set; }
    public bool Walking { get; private set; }

    private void Awake()
    {
        settings = GetComponent<ShoulderAim>();
        health = GetComponent<HealthManager>();
        controller = GetComponent<CharacterController>();
        GetComponent<PlayerInspection>()?.ForceClose();
        GetComponent<TankControls>().InterruptForDamage();
        reaction = ScriptableObject.CreateInstance<DialogueSequence>();
        reaction.autoAdvance = true;
        reaction.lines = new[] { new DialogueSequence.Line { text = "ここは……どこ？", duration = 2.6f } };
    }

    private void LateUpdate()
    {
        if (health != null && health.IsDead) { enabled = false; return; }
        if (Time.timeScale <= 0 || PlayerInspection.BlocksPlayer) return;
        if (view == null)
        {
            var gateCamera = Camera.main;
            if (DialogueSystem.BlocksPlayer || StoryCameraDirector.IsPlaying || gateCamera == null) return;

            // The button is just outside the last trigger. Pin its authored shot
            // even if Cinemachine is still blending from the previous hallway.
            TakeCamera(gateCamera);
            var gateShot = GameObject.Find("CC-FInalStage HallCam 3");
            if (gateShot != null && gateShot.TryGetComponent<CinemachineCamera>(out var shot))
            {
                view.transform.SetPositionAndRotation(shot.transform.position, shot.transform.rotation);
                view.fieldOfView = shot.Lens.FieldOfView;
            }
        }

        if (!InControl)
        {
            GeometryUtility.CalculateFrustumPlanes(view, gatePlanes);
            if (GeometryUtility.TestPlanesAABB(gatePlanes, controller.bounds)) return;
            InControl = true;
            GetComponent<TankControls>().InterruptForDamage();
        }

        if (!Walking)
        {
            elapsed += Time.deltaTime;
            var dialogue = DialogueSystem.ActiveSystem;
            if (!lineStarted && elapsed >= .55f && elapsed < RevealSeconds - 2.6f && dialogue != null)
                lineStarted = dialogue.Play(reaction);

            float t = Mathf.SmoothStep(0, 1, elapsed / RevealSeconds);
            view.transform.SetPositionAndRotation(new Vector3(201.30f, Mathf.Lerp(-10.8f, -14.8f, t), 43.33f),
                Quaternion.Euler(90f, Mathf.Lerp(-14f, 8f, t), 0f));
            view.fieldOfView = Mathf.Lerp(73f, 80f, t);
            if (elapsed < RevealSeconds) return;
            BeginWalk();
        }

        view.transform.SetPositionAndRotation(transform.position + Vector3.up * 1.54f,
            transform.rotation * Quaternion.Euler(pitch, 0, 0));
    }

    private void TakeCamera(Camera camera)
    {
        view = camera;
        oldFov = view.fieldOfView;
        oldNear = view.nearClipPlane;
        oldFar = view.farClipPlane;
        oldLock = Cursor.lockState;
        oldCursorVisible = Cursor.visible;
        brain = view.GetComponent<CinemachineBrain>();
        obstruction = view.GetComponent<CameraObstacleAvoidance>();
        brainEnabled = brain != null && brain.enabled;
        obstructionEnabled = obstruction != null && obstruction.enabled;
        if (brain != null) brain.enabled = false;
        if (obstruction != null) obstruction.enabled = false;
        view.farClipPlane = Mathf.Max(oldFar, 110f);
    }

    private void BeginWalk()
    {
        Walking = true;
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (r is not MeshRenderer && r is not SkinnedMeshRenderer) continue;
            hidden[r] = r.forceRenderingOff;
            r.forceRenderingOff = true;
        }
        // Point down the first flight if she already passed the corner during closure.
        transform.rotation = Quaternion.Euler(0, transform.position.x < 197.5f ? 182f : 251f, 0);
        pitch = 12f;
        view.fieldOfView = settings.fieldOfView;
        view.nearClipPlane = .035f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    internal void Move(Vector2 input, float speed)
    {
        if (!controller.enabled) return;
        Vector2 look = GamepadControls.Look * (115f * Time.deltaTime);
        if (Application.isFocused)
            look += new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * settings.mouseSensitivity;
        transform.Rotate(0, look.x, 0);
        pitch = Mathf.Clamp(pitch + (settings.invertY ? look.y : -look.y), -80f, 83f);
        Vector3 direction = transform.forward * input.y + transform.right * input.x;
        controller.Move(direction * (speed * Time.deltaTime) + Vector3.down * .1f);

        // Wrap on the flat landing, outside the centre void. Preserve heading and foot clearance.
        Vector3 p = transform.position;
        if (p.y < LowerDeck - .3f || p.y > LowerDeck + .18f ||
            p.x < 204.25f || p.x > 206.7f || p.z < 37.55f || p.z > 40.65f) return;
        controller.enabled = false;
        transform.position = p + Vector3.up * (UpperDeck - LowerDeck);
        controller.enabled = true;
    }

    private void OnDisable()
    {
        foreach (var pair in hidden)
            if (pair.Key != null) pair.Key.forceRenderingOff = pair.Value;
        hidden.Clear();
        if (view == null) return;
        view.fieldOfView = oldFov;
        view.nearClipPlane = oldNear;
        view.farClipPlane = oldFar;
        if (brain != null) brain.enabled = brainEnabled;
        if (obstruction != null) obstruction.enabled = obstructionEnabled;
        if (Walking) { Cursor.lockState = oldLock; Cursor.visible = oldCursorVisible; }
    }

    private void OnDestroy()
    {
        if (reaction != null) Destroy(reaction);
    }
}

