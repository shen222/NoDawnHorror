using System.Collections.Generic;
using UnityEngine;

// Added by TankControls so existing player instances gain the action.
[DisallowMultipleComponent]
public sealed class PlayerShove : MonoBehaviour
{
    public KeyCode shoveKey = KeyCode.V;
    [Min(.1f)] public float reach = 1.65f;
    [Range(10, 180)] public float coneAngle = 110f;
    [Min(0)] public float pushDistance = 1.6f;
    [Min(.25f)] public float staggerDuration = 1.15f;
    [Min(.6f)] public float cooldown = 1.6f;
    public bool IsActive { get; private set; }
    public const float ActionDuration = .55f;
    public const float ContactTime = .18f;
    private TankControls controls;
    private HealthManager health;
    private Animator animator;
    private float elapsed, nextUse;
    private bool contacted;
    private readonly HashSet<ZombieAI> candidates = new();

    private void Awake()
    {
        controls = GetComponent<TankControls>();
        health = GetComponent<HealthManager>();
        var driver = GetComponent<AnimationDriver>();
        animator = driver != null ? driver.animator : GetComponentInChildren<Animator>();
    }
    private bool Blocked => controls == null || !controls.isActiveAndEnabled || Time.timeScale == 0 ||
        (health != null && (health.IsDead || health.IsHitStunned)) || PlayerInspection.BlocksPlayer || PlayerItemInteraction.BlocksPlayer ||
        DialogueSystem.BlocksPlayer || StoryCameraDirector.IsPlaying || GarageDoorPanel.IsPlaying;

    public bool TryShove()
    {
        if (Blocked || IsActive || Time.time < nextUse || controls.IsQuickTurning ||
            (controls.EquippedGun != null && controls.EquippedGun.IsReloading)) return false;
        if (animator == null || !animator.HasState(0, Animator.StringToHash("Shove"))) return false;
        controls.BeginShove();
        elapsed = 0; contacted = false; IsActive = true;
        nextUse = Time.time + Mathf.Max(ActionDuration, cooldown);
        animator.ResetTrigger("Shoot"); animator.ResetTrigger("Reload");
        animator.SetTrigger("Shove");
        return true;
    }

    private void Update()
    {
        if (!IsActive || Time.timeScale == 0) return;
        if (Blocked) { Cancel(); return; }
        elapsed += Time.deltaTime;
        if (!contacted && elapsed >= ContactTime)
        {
            contacted = true;
            var target = FindTarget();
            if (target != null)
            {
                Vector3 away = target.transform.position - transform.position;
                away.y = 0;
                if (away.sqrMagnitude < .0001f) away = transform.forward;
                target.TryShove(transform, away, pushDistance, staggerDuration);
            }
        }
        if (elapsed >= ActionDuration) IsActive = false;
    }

    public ZombieAI FindTarget()
    {
        Vector3 chest = transform.position + Vector3.up;
        candidates.Clear();
        foreach (var hit in Physics.OverlapSphere(chest, reach, ~0, QueryTriggerInteraction.Collide))
        {
            var enemy = hit.GetComponentInParent<ZombieAI>();
            if (enemy != null && enemy.isActiveAndEnabled && enemy.CanBeShoved && !enemy.IsShoved)
                candidates.Add(enemy);
        }
        ZombieAI nearest = null; float best = float.PositiveInfinity;
        foreach (var enemy in candidates)
        {
            Vector3 offset = enemy.transform.position - transform.position;
            if (Mathf.Abs(offset.y) > 1.5f) continue;
            offset.y = 0;
            if (Vector3.Angle(transform.forward, offset) > coneAngle * .5f) continue;
            var body = enemy.GetComponent<Collider>();
            if (body == null || !body.enabled) continue;
            Vector3 end = body.ClosestPoint(chest);
            float distance = Vector3.Distance(chest, end);
            if (distance > reach || distance >= best) continue;
            // Trace to the body centre as well as testing reach at its surface. A large hitbox can overlap a wall.
            Vector3 sight = body.bounds.center - chest;
            bool clear = true;
            foreach (var block in Physics.RaycastAll(chest, sight.normalized, sight.magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                if (block.transform == transform || block.transform.IsChildOf(transform)) continue;
                if (block.transform == enemy.transform || block.transform.IsChildOf(enemy.transform)) continue;
                clear = false; break;
            }
            if (clear) { nearest = enemy; best = distance; }
        }
        return nearest;
    }
    internal void Cancel()
    {
        IsActive = false;
        if (animator != null) animator.ResetTrigger("Shove");
    }
    private void OnDisable() => Cancel();
}
