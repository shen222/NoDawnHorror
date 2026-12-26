using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Collider))]
public class ZombieAI : MonoBehaviour
{
    private static readonly System.Collections.Generic.List<ZombieAI> activeEnemies = new System.Collections.Generic.List<ZombieAI>();
    internal static System.Collections.Generic.IReadOnlyList<ZombieAI> ActiveEnemies => activeEnemies;

    protected virtual void OnEnable() => activeEnemies.Add(this);
    protected virtual void OnDisable() => activeEnemies.Remove(this);

    [Tooltip("Enable encounter music for a specially scored enemy. Ordinary enemies use the area ambience.")]
    public bool useEncounterMusic;

    [Header("References")]
    public Transform player;
    public Animator animator; 
    NavMeshAgent agent;

    [Header("Sensors")]
    public float visionConeAngle = 45f;
    public float visionDistance = 8f;
    public float hearingRadius = 5f;

    [Header("Movement")]
    public float walkSpeed = 1.5f;
    public float turnSpeed = 120f;

    [Header("Combat")]
    public float attackRange = 1.5f;
    public int damage = 10;
    [Min(0f)] public float attackHitDelay = 0.5f;
    public float attackCooldown = 1.5f;
    [Tooltip("When assigned, the attack clip opens a contact window on this animated hand.")]
    [SerializeField] private Transform strikeHand;
    [SerializeField] private Transform leftStrikeHand;
    [SerializeField] private AudioClip swingSound;
    private Transform swingingHand;
    private Vector3 previousLeftPosition, previousRightPosition;
    [SerializeField, Min(.01f)] private float strikeRadius = .18f;

    [Header("Wandering")]
    [SerializeField, Min(0f)] private float wanderRadius;
    [SerializeField, Min(.1f)] private float wanderSpeed = .9f;
    private static readonly int Wander = Animator.StringToHash("Wander");
    private NavMeshPath wanderPath;
    private Vector3? home;
    private Vector3 wanderDestination;
    private bool wandering;
    private float nextWanderTime;
    private Transform resolvedPlayer;
    private HealthManager targetHealth;
    private Collider targetBody;
    private TankControls targetControls;
    private bool attacking, strikeOpen, strikeClosing, strikeConsumed;
    private Vector3 previousStrikePosition;
    private readonly Collider[] strikeHits = new Collider[8];

    [Header("Health")]
    public int maxHealth = 50;
    int currentHealth;

    [Header("AI Memory")]
    Vector3? lastKnownPosition = null;

    [Header("Sounds")]
    public AudioSource audioSource;
    public AudioClip[] footstepClips;
    public AudioClip signatureFootstep;
    [Min(0.01f)] public float soundMinDistance = 1.5f;
    [Min(0.02f)] public float soundMaxDistance = 18f;

    // Apply at runtime so existing scene overrides and spawned enemies get the fix.
    protected void ConfigureEnemyAudio()
    {
        if (audioSource == null) audioSource = GetComponentInChildren<AudioSource>(true);
        foreach (var source in GetComponentsInChildren<AudioSource>(true))
            ConfigureAudioSource(source);
        if (audioSource != null && audioSource.transform.IsChildOf(transform))
            ConfigureAudioSource(audioSource);
    }

    private void ConfigureAudioSource(AudioSource source)
    {
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = Mathf.Max(0.01f, soundMinDistance);
        source.maxDistance = Mathf.Max(source.minDistance + 0.01f, soundMaxDistance);
        source.dopplerLevel = 0f;
        source.spread = 0f;
    }


    [Header("Bullet hit reactions")]
    [Min(.1f)] public float bulletStaggerDuration = .4f;
    [Min(0)] public float bulletStaggerResistance = 1.2f;
    private float bulletStaggerEnds, nextBulletStagger;
    public float LastBulletHitAt { get; private set; } = float.NegativeInfinity;
    public virtual bool IsAlerted => CanBeShoved && (attacking || lastKnownPosition.HasValue ||
        IsShoved || IsBulletStaggered || Time.time - LastBulletHitAt < 2f);
    public bool IsBulletStaggered => CanBeShoved && Time.time < bulletStaggerEnds;

    public void TakeBulletHit(int amount, bool fullyFocused)
    {
        if (amount <= 0 || !CanBeShoved) return;
        LastBulletHitAt = Time.time;
        bool stagger = fullyFocused && !IsShoved && Time.time >= nextBulletStagger;
        float duration = Mathf.Max(.1f, bulletStaggerDuration);
        if (stagger)
        {
            bulletStaggerEnds = Time.time + duration;
            nextBulletStagger = bulletStaggerEnds + Mathf.Max(0, bulletStaggerResistance);
        }
        ApplyDamage(amount, stagger, duration);
    }

    protected void PlayBulletFlinch()
    {
        if (IsShoved || IsBulletStaggered) return;
        var reaction = GetComponent<EnemyHitFlinch>();
        if (reaction == null) reaction = gameObject.AddComponent<EnemyHitFlinch>();
        reaction.Play();
    }

    private EnemyPushback pushback;
    public bool IsShoved => pushback != null && pushback.IsActive;
    public virtual bool CanBeShoved => !isDead;

    public bool TryShove(Transform source, Vector3 direction, float distance, float duration)
    {
        if (!isActiveAndEnabled || !CanBeShoved || IsShoved) return false;
        if (pushback == null) pushback = GetComponent<EnemyPushback>();
        if (pushback == null) pushback = gameObject.AddComponent<EnemyPushback>();
        var navigation = GetComponent<NavMeshAgent>();
        if (navigation == null || !navigation.enabled || !navigation.isOnNavMesh || direction.sqrMagnitude < .0001f) return false;
        OnShoved(duration);
        return pushback.Begin(this, source, direction, distance, duration);
    }

    protected virtual void OnShoved(float duration)
    {
        StopAllCoroutines();
        StopAttack();
        StopWandering();
        canAttack = true;
        if (animator != null)
        {
            animator.ResetTrigger("Attack");
            animator.SetBool("Pursue", false);
            animator.SetTrigger("Stunned");
        }
    }

    bool isDead = false;
    bool canAttack = true;
    protected virtual void Awake()
    {
        ConfigureEnemyAudio();
        agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponent<Animator>();
        currentHealth = maxHealth;
        if (wanderRadius > 0f)
        {
            wanderPath = new NavMeshPath();
            nextWanderTime = Time.time + Random.Range(.6f, 1.4f);
        }

        Collider collider = GetComponent<Collider>();
        collider.isTrigger = true; 
    }

    protected virtual void Update()
    {
        if (isDead || IsShoved || IsBulletStaggered || !canAttack || !agent.enabled || !agent.isOnNavMesh) return;
        home ??= transform.position;
        RefreshTarget();
        bool visible = CanSeePlayer();
        if (visible) lastKnownPosition = player.position;
        else if (!AliveTarget || lastKnownPosition.HasValue &&
                 Vector3.Distance(transform.position, lastKnownPosition.Value) <= .5f)
        {
            if (lastKnownPosition.HasValue && agent.hasPath) agent.ResetPath();
            lastKnownPosition = null;
        }

        if (visible && CanReachTarget())
        {
            StartCoroutine(PerformAttack());
            return;
        }

        if (lastKnownPosition.HasValue)
        {
            StopWandering();
            agent.speed = walkSpeed;
            agent.SetDestination(lastKnownPosition.Value);
            animator.SetBool("Pursue", true);
            return;
        }

        animator.SetBool("Pursue", false);
        // Footsteps can make her look over, but she needs a clear view to pursue.
        if (AliveTarget && targetControls != null &&
            (Mathf.Abs(targetControls.VerticalInput) > .15f || targetControls.IsQuickTurning) &&
            (player.position - transform.position).sqrMagnitude <= hearingRadius * hearingRadius)
        {
            if (wandering) agent.ResetPath();
            StopWandering();
            FacePlayer(false);
            return;
        }
        WanderNearHome();
    }

    private void WanderNearHome()
    {
        if (wanderPath == null)
        {
            if (agent.hasPath) agent.ResetPath();
            return;
        }
        if (wandering)
        {
            if (agent.pathPending) return;
            if (agent.hasPath && agent.pathStatus == NavMeshPathStatus.PathComplete &&
                Vector3.Distance(transform.position, wanderDestination) > agent.stoppingDistance + .16f) return;
            agent.ResetPath();
            StopWandering();
        }
        if (Time.time < nextWanderTime) return;
        nextWanderTime = Time.time + 1f;

        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        bool returning = (transform.position - home.Value).sqrMagnitude > wanderRadius * wanderRadius;
        for (int attempt = 0; attempt < 8; attempt++)
        {
            Vector2 offset = returning ? Vector2.zero : Random.insideUnitCircle * wanderRadius;
            Vector3 candidate = home.Value + new Vector3(offset.x, 0f, offset.y);
            if (!NavMesh.SamplePosition(candidate, out var point, .65f, filter) ||
                Mathf.Abs(point.position.y - home.Value.y) > .65f ||
                Vector3.Distance(point.position, home.Value) > wanderRadius ||
                Vector3.Distance(point.position, transform.position) < .85f ||
                !agent.CalculatePath(point.position, wanderPath) ||
                wanderPath.status != NavMeshPathStatus.PathComplete) continue;
            bool staysNearby = true;
            foreach (var corner in wanderPath.corners)
            {
                if (Mathf.Abs(corner.y - home.Value.y) > .65f ||
                    !returning && Vector3.Distance(corner, home.Value) > wanderRadius + .15f)
                {
                    staysNearby = false;
                    break;
                }
            }
            if (!staysNearby || !agent.SetPath(wanderPath)) continue;
            agent.speed = wanderSpeed;
            wanderDestination = point.position;
            wandering = true;
            animator.SetBool(Wander, true);
            return;
        }
    }

    private void StopWandering()
    {
        if (!wandering) return;
        wandering = false;
        nextWanderTime = Time.time + Random.Range(.85f, 1.65f);
        animator.SetBool(Wander, false);
    }

    private IEnumerator PerformAttack()
    {
        canAttack = false;
        attacking = true;
        strikeConsumed = false;
        if (strikeHand != null) previousRightPosition = HandPosition(strikeHand);
        if (leftStrikeHand != null) previousLeftPosition = HandPosition(leftStrikeHand);
        StopWandering();
        agent.ResetPath();
        agent.isStopped = true;
        animator.SetBool("Pursue", false);
        FacePlayer(true);
        animator.SetTrigger("Attack");

        yield return new WaitForSeconds(attackHitDelay);
        if (strikeHand == null && CanReachTarget())
        {
            targetHealth.TakeDamage(damage);
        }
        yield return new WaitForSeconds(attackCooldown);

        StopAttack();
        if (isDead || IsShoved) yield break;
        if (agent.enabled && agent.isOnNavMesh) agent.isStopped = false;
        canAttack = true;
    }

    // The girl clip opens and closes this window around the forward sweep.
    public void OpenStrikeWindow() => BeginSwing(strikeHand, previousRightPosition);
    public void OpenLeftStrikeWindow() => BeginSwing(leftStrikeHand, previousLeftPosition);

    private void BeginSwing(Transform hand, Vector3 previous)
    {
        if (!attacking || hand == null) return;
        swingingHand = hand;
        previousStrikePosition = previous;
        strikeConsumed = false;
        strikeClosing = false;
        strikeOpen = true;
        if (audioSource != null && swingSound != null) audioSource.PlayOneShot(swingSound, .25f);
    }

    public void CloseStrikeWindow() => strikeClosing = true;
    private static Vector3 HandPosition(Transform hand) => hand.position + hand.up * .09f;

    private void LateUpdate()
    {
        if (!attacking || strikeHand == null || Time.timeScale == 0f) return;
        previousRightPosition = HandPosition(strikeHand);
        if (leftStrikeHand != null) previousLeftPosition = HandPosition(leftStrikeHand);
        if (!strikeOpen || swingingHand == null) return;
        if (strikeClosing) strikeOpen = false;
        Vector3 position = HandPosition(swingingHand);
        if (strikeConsumed || !AliveTarget || targetBody == null) return;
        // Sweep between samples so a fast hand cannot pass through the player between frames.
        int count = Physics.OverlapCapsuleNonAlloc(previousStrikePosition, position, strikeRadius,
            strikeHits, 1 << targetBody.gameObject.layer, QueryTriggerInteraction.Ignore);
        previousStrikePosition = position;
        if (strikeClosing) strikeOpen = false;
        for (int i = 0; i < count; i++)
        {
            if (strikeHits[i] != targetBody || !ClearPathToTarget()) continue;
            Vector3 towardsBody = targetBody.bounds.center - position;
            Vector3 origin = position - towardsBody.normalized * strikeRadius;
            Vector3 direction = targetBody.bounds.center - origin;
            Vector3 contact = targetBody.Raycast(new Ray(origin, direction.normalized), out var hit, direction.magnitude)
                ? hit.point
                : targetBody.ClosestPointOnBounds(position);
            strikeConsumed = true;
            targetHealth.TakeDamage(damage, contact);
            return;
        }
    }

    private void StopAttack()
    {
        attacking = false;
        strikeOpen = false;
        strikeClosing = false;
    }

    public virtual void TakeDamage(int amount) => ApplyDamage(amount, true, 1f);

    protected virtual void ApplyDamage(int amount, bool stagger, float duration)
    {
        if (isDead || amount <= 0) return;
        currentHealth = Mathf.Max(0, currentHealth - amount);
        if (currentHealth == 0)
        {
            StopAllCoroutines();
            StopAttack();
            StopWandering();
            Die();
        }
        else if (stagger)
        {
            StopAllCoroutines();
            StopAttack();
            StopWandering();
            canAttack = false;
            if (animator != null)
            {
                animator.SetBool("Pursue", false);
                animator.ResetTrigger("Attack");
                animator.SetTrigger("Stunned");
            }
            if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
            StartCoroutine(RecoverFromStun(duration));
        }
        else PlayBulletFlinch();
    }
    public void PlayFootstep()
    {
        if (audioSource == null || (signatureFootstep == null && (footstepClips == null || footstepClips.Length == 0))) return;

        AudioClip clip = signatureFootstep != null ? signatureFootstep : footstepClips[Random.Range(0, footstepClips.Length)];
        audioSource.PlayOneShot(clip, signatureFootstep != null ? .08f : .24f);
    }

    IEnumerator RecoverFromStun(float duration)
    {
        yield return new WaitForSeconds(duration);
        while (IsShoved) yield return null;
        if (!isDead && agent.enabled && agent.isOnNavMesh) { agent.isStopped = false; canAttack = true; }
    }

    void Die()
    {
        isDead = true;
        if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
        animator.SetTrigger("Dead");
        
        // Disable the collider
        Collider collider = GetComponent<Collider>();
        collider.enabled = false;
        
        //after a delay
       
        
        
        //sink into the ground
        StartCoroutine(SinkIntoGround());
        
        
        
    }
    
    IEnumerator SinkIntoGround()
    {
        float sinkDuration = 2f;
        float sinkSpeed = 0.5f;
        float elapsedTime = 0f;
        float delayBeforeSink = 3f;

        Vector3 initialPosition = transform.position;
        Vector3 targetPosition = initialPosition - new Vector3(0, 1f, 0);
        
        yield return new WaitForSeconds(delayBeforeSink);
        
        while (elapsedTime < sinkDuration)
        {
            transform.position = Vector3.Lerp(initialPosition, targetPosition, (elapsedTime / sinkDuration));
            elapsedTime += Time.deltaTime * sinkSpeed;
            yield return null;
        }

        transform.position = targetPosition;
        Destroy(gameObject);
    }

    private void RefreshTarget()
    {
        if (resolvedPlayer == player) return;
        resolvedPlayer = player;
        targetHealth = player != null ? player.GetComponentInParent<HealthManager>() : null;
        targetBody = targetHealth != null ? targetHealth.GetComponent<Collider>() : null;
        targetControls = targetHealth != null ? targetHealth.GetComponent<TankControls>() : null;
    }

    private bool AliveTarget => player != null && targetHealth != null && !targetHealth.IsDead;

    private bool CanSeePlayer()
    {
        if (!AliveTarget) return false;
        Vector3 offset = player.position - transform.position;
        if (Mathf.Abs(offset.y) > 1.2f) return false;
        offset.y = 0;
        return offset.sqrMagnitude <= visionDistance * visionDistance &&
            Vector3.Angle(transform.forward, offset) <= visionConeAngle * .5f && ClearPathToTarget();
    }

    private bool CanReachTarget()
    {
        if (!AliveTarget) return false;
        Vector3 offset = player.position - transform.position;
        if (Mathf.Abs(offset.y) > .75f) return false;
        offset.y = 0f;
        return offset.sqrMagnitude <= attackRange * attackRange && ClearPathToTarget();
    }

    private bool ClearPathToTarget()
    {
        Vector3 from = transform.position + Vector3.up * 1.05f;
        Vector3 to = targetBody != null ? targetBody.bounds.center : player.position + Vector3.up;
        Vector3 direction = to - from;
        foreach (var hit in Physics.RaycastAll(from, direction.normalized, direction.magnitude,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(player) ||
                hit.transform.IsChildOf(targetHealth.transform)) continue;
            return false;
        }
        return true;
    }

    private void FacePlayer(bool immediately)
    {
        Vector3 offset = player.position - transform.position;
        offset.y = 0f;
        if (offset.sqrMagnitude < .0001f) return;
        var rotation = Quaternion.LookRotation(offset);
        transform.rotation = immediately ? rotation : Quaternion.RotateTowards(transform.rotation, rotation, turnSpeed * Time.deltaTime);
    }

    void OnDrawGizmos()
    {
        // Draw vision cone
        Gizmos.color = Color.yellow;
        Vector3 leftBoundary = Quaternion.Euler(0, -visionConeAngle / 2, 0) * transform.forward * visionDistance;
        Vector3 rightBoundary = Quaternion.Euler(0, visionConeAngle / 2, 0) * transform.forward * visionDistance;
        Gizmos.DrawRay(transform.position, leftBoundary);
        Gizmos.DrawRay(transform.position, rightBoundary);
        Gizmos.DrawWireSphere(transform.position, visionDistance);
    
        // Draw hearing radius
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, hearingRadius);
    
        // Draw attack range
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}

