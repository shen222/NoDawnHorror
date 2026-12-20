using UnityEngine;
using UnityEngine.AI;

// Shared by the zombie, scissors enemy and dog. Navigation and scenery both constrain the push.
[DisallowMultipleComponent]
public sealed class EnemyPushback : MonoBehaviour
{
    public bool IsActive { get; private set; }
    private ZombieAI enemy;
    private NavMeshAgent agent;
    private Transform source;
    private Vector3 direction;
    private float elapsed, distance, duration, travelled;
    private bool oldRotation;

    public bool Begin(ZombieAI target, Transform from, Vector3 away, float metres, float staggerSeconds)
    {
        agent = GetComponent<NavMeshAgent>();
        if (IsActive || agent == null || !agent.enabled || !agent.isOnNavMesh) return false;
        away.y = 0;
        if (away.sqrMagnitude < .0001f) return false;
        enemy = target; source = from; direction = away.normalized;
        elapsed = travelled = 0;
        distance = Mathf.Max(0, metres); duration = Mathf.Max(.25f, staggerSeconds);
        oldRotation = agent.updateRotation;
        agent.ResetPath(); agent.isStopped = true; agent.velocity = Vector3.zero;
        agent.updateRotation = false;
        IsActive = true;
        return true;
    }

    private void Update()
    {
        if (!IsActive || Time.timeScale == 0) return;
        if (enemy == null || !enemy.CanBeShoved || agent == null || !agent.enabled || !agent.isOnNavMesh)
        { Finish(); return; }
        agent.isStopped = true;
        elapsed += Time.deltaTime;
        float wanted = distance * Mathf.SmoothStep(0, 1, elapsed / .24f);
        float step = wanted - travelled;
        travelled = wanted;
        if (step > 0)
        {
            Vector3 from = transform.position;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (NavMesh.Raycast(from, from + direction * step, out var edge, filter))
                step = Mathf.Min(step, Mathf.Max(0, Vector3.Distance(from, edge.position) - .04f));
            float radius = Mathf.Max(.05f, agent.radius);
            float height = Mathf.Max(radius * 2 + .1f, agent.height);
            foreach (var hit in Physics.CapsuleCastAll(from + Vector3.up * (radius + .05f),
                from + Vector3.up * (height - radius), radius, direction, step + .03f, ~0, QueryTriggerInteraction.Collide))
            {
                var other = hit.collider;
                if (other.transform == transform || other.transform.IsChildOf(transform)) continue;
                if (source != null && (other.transform == source || other.transform.IsChildOf(source))) continue;
                if (other.isTrigger && other.GetComponentInParent<ZombieAI>() == null) continue;
                step = Mathf.Min(step, Mathf.Max(0, hit.distance - .03f));
            }
            if (step > 0) agent.Move(direction * step);
        }
        if (elapsed >= duration) Finish();
    }

    private void Finish()
    {
        if (!IsActive) return;
        IsActive = false;
        if (agent != null) agent.updateRotation = oldRotation;
        if (enemy != null && enemy.CanBeShoved && agent != null && agent.enabled && agent.isOnNavMesh)
            agent.isStopped = false;
    }
    private void OnDisable() => Finish();
}
