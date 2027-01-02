using UnityEngine;
using System.Collections;
using Unity.VisualScripting;

public class TankControls : MonoBehaviour
{
    private CharacterController controller;
    private SpiralDescent descent;
    internal bool WatchingSpiral => descent != null && descent.enabled && descent.InControl && !descent.Walking;

    internal void BeginDescent()
    {
        if (descent == null) descent = gameObject.AddComponent<SpiralDescent>();
    }
    private MovementState movementState;
    private AnimationDriver animationDriver;
    private HealthManager health;
    private ShoulderAim shoulderAim;
    private PlayerShove shove;
    public bool IsShoving => shove != null && shove.IsActive;

    [SerializeField] private Gun gun;
    public Gun EquippedGun => gun;

    [Header("Shooting")]
    [Tooltip("Used outside camera zones and by zones set to Use Player Default.")]
    public ShootingMode defaultShootingMode = ShootingMode.ShoulderAim;
    [Range(1, 80)] public float classicAimPitchLimit = 45f;
    public ShootingMode CurrentShootingMode
    {
        get
        {
            if (shootingZone != null && shootingZone.isActiveAndEnabled)
            {
                if (shootingZone.shootingMode == CamSwitcher.ShootingModeOverride.Classic) return ShootingMode.Classic;
                if (shootingZone.shootingMode == CamSwitcher.ShootingModeOverride.ShoulderAim) return ShootingMode.ShoulderAim;
            }
            return defaultShootingMode;
        }
    }
    private CamSwitcher shootingZone;
    private float aimHorizontalInput;
    private bool gamepadAimLastFrame;

    internal void SetShootingZone(CamSwitcher zone)
    {
        shootingZone = zone;
        if (CurrentShootingMode == ShootingMode.Classic && shoulderAim != null)
            shoulderAim.ReturnToExplorationImmediately();
    }

    [Header("Movement Settings")]
    public float speed = 10f;
    public float turnSpeed = 100f;
    public float sprintMultiplier = 1.5f;
    public float backwardMultiplier = 0.6f;
    public AudioSource audioSource;
    public AudioClip[] footstepClips;
    private PlayerFootstepSurfaces footstepSurfaces;
    private AudioSource footstepSource;

    [Header("Quick Turn Settings")]
    public float quickTurnTime = 0.25f;
    public float quickTurnCooldown = 0.5f;

    public bool IsQuickTurning { get; private set; }
    public bool IsQuickTurnOnCooldown => quickTurnCooldownTimer > 0f;

    public float VerticalInput { get; private set; }
    public float HorizontalInput { get; private set; }
    public bool IsSprinting { get; private set; }
    public bool IsAiming { get; private set; }
    public float AimVerticalInput { get; private set; }
    public float AimAngle { get; private set; } = 0f;
    public float aimAngleSpeed = 50f;

    private float quickTurnCooldownTimer = 0f;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        movementState = GetComponent<MovementState>();
        animationDriver = GetComponent<AnimationDriver>();
        health = GetComponent<HealthManager>();
        shoulderAim = GetComponent<ShoulderAim>();
        if (shoulderAim == null) shoulderAim = gameObject.AddComponent<ShoulderAim>();
        if (gun == null) gun = GetComponentInChildren<Gun>();
        shove = GetComponent<PlayerShove>();
        if (shove == null) shove = gameObject.AddComponent<PlayerShove>();
        if (FindFirstObjectByType<ExplorationCameraRig>() == null)
        {
            var rig = new GameObject("Exploration Camera Rig").AddComponent<ExplorationCameraRig>();
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(rig.gameObject, gameObject.scene);
            rig.player = this;
        }
    }

    void Update()
    {
        if (Time.timeScale == 0f || PlayerInspection.BlocksPlayer || DialogueSystem.BlocksPlayer || StoryCameraDirector.BlocksPlayer || (health != null && health.IsDead))
        {
            VerticalInput = HorizontalInput = AimVerticalInput = 0f;
            IsSprinting = IsAiming = false;
            shoulderAim.EndAim();
            return;
        }
        if (health != null && health.IsHitStunned)
        {
            if (controller.enabled) controller.Move(Vector3.down * .1f);
            return;
        }
        if (descent != null && descent.enabled && descent.InControl)
        {
            if (!descent.Walking) return;
            Vector2 move = GamepadControls.Move;
            if (move.sqrMagnitude <= .01f)
                move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            move = Vector2.ClampMagnitude(move, 1f);
            VerticalInput = move.y;
            HorizontalInput = move.x;
            IsSprinting = move.y > .1f && (Input.GetKey(KeyCode.LeftShift) || GamepadControls.SprintHeld);
            float multiplier = IsSprinting ? 1.35f : move.y < 0 ? backwardMultiplier : 1f;
            descent.Move(move, speed * multiplier);
            return;
        }
        if (IsShoving) { VerticalInput = HorizontalInput = AimVerticalInput = 0f; IsSprinting = false; return; }
        if (shove != null && (Input.GetKeyDown(shove.shoveKey) || GamepadControls.Shove) && shove.TryShove()) return;
        HandleInput();
        HandleQuickTurn();
        HandleMovement();
        HandleAiming();
    }

    internal void BeginShove()
    {
        IsAiming = IsSprinting = false;
        VerticalInput = HorizontalInput = AimVerticalInput = 0;
        if (shoulderAim != null) shoulderAim.EndAim();
        if (gun != null) gun.CancelFocus();
    }

    internal void InterruptForDamage()
    {
        BeginShove();
        if (shove != null) shove.Cancel();
    }

    private void HandleInput()
    {
        VerticalInput = Input.GetAxis("Vertical");
        HorizontalInput = Input.GetAxis("Horizontal");
        Vector2 stick = GamepadControls.Move;
        if (stick.sqrMagnitude > .01f)
        {
            VerticalInput = stick.y;
            HorizontalInput = stick.x;
        }
        IsSprinting = (Input.GetKey(KeyCode.LeftShift) || GamepadControls.SprintHeld) && VerticalInput > 0.1f;
        bool heldAim = GamepadControls.AimHeld;

        if (StoryCameraDirector.IsPlaying) IsAiming = false;
        else if (heldAim || gamepadAimLastFrame) IsAiming = heldAim && !IsQuickTurning;
        else if (Input.GetKeyDown(KeyCode.Space) && !IsQuickTurning)
            IsAiming = !IsAiming;
        gamepadAimLastFrame = heldAim;

        AimVerticalInput = 0f;
        aimHorizontalInput = 0f;
        if (IsAiming)
        {
            if (CurrentShootingMode == ShootingMode.Classic)
            {
                Vector2 aim = heldAim ? GamepadControls.Look : new Vector2(HorizontalInput, VerticalInput);
                aimHorizontalInput = aim.x;
                AimVerticalInput = aim.y;
            }
            VerticalInput = HorizontalInput = 0f;
            IsSprinting = false;
        }
    }

    private void HandleQuickTurn()
    {
        // Reduce cooldown timer
        if (quickTurnCooldownTimer > 0f)
            quickTurnCooldownTimer -= Time.deltaTime;

        // Quick Turn input — only if allowed
        if (!IsQuickTurning && !IsAiming && (Input.GetKeyDown(KeyCode.Q) || GamepadControls.QuickTurn) && quickTurnCooldownTimer <= 0f)
        {
            StartCoroutine(QuickTurnCoroutine());
        }
    }

    private void HandleMovement()
    {
        if (IsQuickTurning) return;
        if (IsAiming)
        {
            // Mouse controls facing; aiming never translates the player.
            return;
        }
        else if (movementState.CanMove)
        {
            // Handle rotation
            transform.Rotate(0, HorizontalInput * turnSpeed * Time.deltaTime, 0);

            // Determine movement speed
            float currentSpeed = CalculateMovementSpeed();

            // Apply movement
            Vector3 moveDir = transform.forward * VerticalInput * currentSpeed;
            controller.Move(moveDir * Time.deltaTime - Vector3.up * 0.1f); // Gravity adjustment
        }
    }

    private void HandleAiming()
    {
        if (IsAiming)
        {
            if (CurrentShootingMode == ShootingMode.Classic)
            {
                shoulderAim.ReturnToExplorationImmediately();
                UpdateClassicAim(aimHorizontalInput, AimVerticalInput, Time.deltaTime);
            }
            else
            {
                if (!shoulderAim.UpdateAim()) { IsAiming = false; return; }
                AimAngle = -shoulderAim.Pitch;
            }

            if (gun != null && (Input.GetKeyDown(KeyCode.J) || Input.GetMouseButtonDown(0) || GamepadControls.Fire))
            {
                gun.TryShoot();
            }

            if (gun != null && (Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.R) || GamepadControls.Reload))
            {
                gun.TryReload();

            }

        }
        else shoulderAim.EndAim();
    }

    internal void UpdateClassicAim(float horizontal, float vertical, float deltaTime)
    {
        // Turning is relative to the character, independent of the authored camera.
        transform.Rotate(0, horizontal * turnSpeed * deltaTime, 0);
        AimAngle = Mathf.Clamp(AimAngle + vertical * aimAngleSpeed * deltaTime,
            -classicAimPitchLimit, classicAimPitchLimit);
    }

    private void OnDisable()
    {
        IsAiming = false;
        if (shoulderAim != null) shoulderAim.EndAim();
    }

    private float CalculateMovementSpeed()
    {
        if (VerticalInput > 0.1f)
            return IsSprinting ? speed * sprintMultiplier : speed;
        else if (VerticalInput < -0.1f)
            return speed * backwardMultiplier;

        return 0f;
    }

    public void PlayFootstep()
    {
        if (Time.timeScale == 0f) return;
        if (footstepSurfaces == null) footstepSurfaces = new PlayerFootstepSurfaces(transform);
        AudioClip clip = footstepSurfaces.ClipUnderFoot(controller);
        if (clip == null && footstepClips != null && footstepClips.Length > 0)
            clip = footstepClips[Random.Range(0, footstepClips.Length)];
        if (clip == null) return;
        if (footstepSource == null)
        {
            var emitter = new GameObject("Player Footsteps");
            emitter.transform.SetParent(transform, false);
            footstepSource = emitter.AddComponent<AudioSource>();
            footstepSource.playOnAwake = false;
            footstepSource.spatialBlend = 0f;
        }
        footstepSource.PlayOneShot(clip, .08f);
    }

    private IEnumerator QuickTurnCoroutine()
    {
        IsQuickTurning = true;

        Quaternion startRot = transform.rotation;
        Quaternion endRot = transform.rotation * Quaternion.Euler(0f, 180f, 0f);

        float elapsed = 0f;

        while (elapsed < quickTurnTime && (health == null || !health.IsDead && !health.IsHitStunned))
        {
            if (StoryCameraDirector.BlocksPlayer || DialogueSystem.BlocksPlayer) { yield return null; continue; }
            float t = elapsed / quickTurnTime;
            transform.rotation = Quaternion.Slerp(startRot, endRot, t);

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (health == null || !health.IsDead && !health.IsHitStunned) transform.rotation = endRot;

        // Start cooldown
        quickTurnCooldownTimer = quickTurnCooldown;
        IsQuickTurning = false;
    }
}
