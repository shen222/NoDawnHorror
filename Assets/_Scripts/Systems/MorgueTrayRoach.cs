using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

[DisallowMultipleComponent]
public sealed class MorgueTrayRoach : MonoBehaviour
{
    [SerializeField] private Animator rig;
    [SerializeField] private AnimationClip walking;
    [SerializeField] private Vector3[] patrolPoints;
    [SerializeField, Min(.01f)] private float metresPerSecond = .055f;
    [SerializeField, Range(0, 1)] private float walkPhase;

    private PlayableGraph graph;
    private AnimationClipPlayable clip;
    private float animationTime;
    private int nextPoint;

    private void OnEnable()
    {
        if (rig == null || walking == null || walking.length <= 0f || patrolPoints == null || patrolPoints.Length < 2)
            return;

        rig.applyRootMotion = false;
        rig.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        graph = PlayableGraph.Create("Morgue cockroach walk");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        clip = AnimationClipPlayable.Create(graph, walking);
        clip.SetApplyFootIK(false);
        clip.SetSpeed(0);
        var output = AnimationPlayableOutput.Create(graph, "Cockroach rig", rig);
        output.SetSourcePlayable(clip);
        graph.Play();
        animationTime = walking.length * walkPhase;
        nextPoint = 1;
        SetLegPose();
    }

    private void Update()
    {
        if (!graph.IsValid() || Time.deltaTime <= 0f) return;
        Vector3 target = transform.parent.TransformPoint(patrolPoints[nextPoint]);
        Vector3 direction = target - transform.position;
        if (direction.sqrMagnitude < .000016f)
        {
            nextPoint = (nextPoint + 1) % patrolPoints.Length;
            target = transform.parent.TransformPoint(patrolPoints[nextPoint]);
            direction = target - transform.position;
        }
        direction.y = 0f;
        if (direction.sqrMagnitude > .000001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 360f * Time.deltaTime);
        if (direction.sqrMagnitude > .000001f && Vector3.Dot(transform.forward, direction.normalized) < .70f)
            return;
        transform.position = Vector3.MoveTowards(transform.position, target, metresPerSecond * Time.deltaTime);
        animationTime += Time.deltaTime;
        SetLegPose();
    }

    private void SetLegPose()
    {
        clip.SetTime(Mathf.Repeat(animationTime, walking.length));
        graph.Evaluate(0);
    }

    private void OnDisable()
    {
        if (graph.IsValid()) graph.Destroy();
    }
}
