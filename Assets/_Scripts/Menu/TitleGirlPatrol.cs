using UnityEngine;

// A staged patrol for the title screen using the same walk animation as the in-game girl.
public sealed class TitleGirlPatrol : MonoBehaviour
{
    [SerializeField] private Transform girl, pointA, pointB;
    [SerializeField, Min(.1f)] private float walkSpeed = .78f;
    private static readonly int Wander = Animator.StringToHash("Wander");
    private Animator animator;
    private Transform destination;
    private float wait;

    private void Start()
    {
        if (girl == null || pointA == null || pointB == null) { enabled = false; return; }
        animator = girl.GetComponentInChildren<Animator>();
        if (animator == null) { enabled = false; return; }
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        girl.position = pointA.position;
        destination = pointB;
        animator.SetBool(Wander, true);
    }

    private void Update()
    {
        if (wait > 0)
        {
            wait -= Time.deltaTime;
            if (wait > 0) return;
            animator.SetBool(Wander, true);
        }

        Vector3 ahead = destination.position - girl.position;
        ahead.y = 0;
        if (ahead.sqrMagnitude > .001f)
            girl.rotation = Quaternion.RotateTowards(girl.rotation, Quaternion.LookRotation(ahead), 95f * Time.deltaTime);
        if (ahead.sqrMagnitude > .001f && Vector3.Dot(girl.forward, ahead.normalized) < .55f)
        {
            animator.SetBool(Wander, false);
            return;
        }

        animator.SetBool(Wander, true);
        girl.position = Vector3.MoveTowards(girl.position, destination.position, walkSpeed * Time.deltaTime);
        if ((girl.position - destination.position).sqrMagnitude > .0025f) return;

        animator.SetBool(Wander, false);
        wait = 1.25f;
        destination = destination == pointA ? pointB : pointA;
    }
}
