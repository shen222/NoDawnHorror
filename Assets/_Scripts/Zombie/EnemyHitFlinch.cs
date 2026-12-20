using System.Linq;
using UnityEngine;

// A small pose reaction layered over locomotion/attacks; never changes AI or navigation.
[DefaultExecutionOrder(11000), DisallowMultipleComponent]
public sealed class EnemyHitFlinch : MonoBehaviour
{
    private Transform bone;
    private float elapsed = 1f;
    private Quaternion baseRotation, appliedRotation;
    private bool applied;

    public void Play()
    {
        if (bone == null)
        {
            var bones = GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(s => s.bones).Where(b => b != null).Distinct();
            bone = bones.LastOrDefault(b => b.name.ToLowerInvariant().Contains("spine"));
        }
        elapsed = 0;
    }
    private void Update() => Restore();
    private void LateUpdate()
    {
        if (bone == null || elapsed >= .16f) return;
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / .16f);
        float angle = Mathf.Sin(t * Mathf.PI) * (1 - t) * 8f;
        baseRotation = bone.localRotation;
        Vector3 axis = bone.InverseTransformDirection(transform.right);
        appliedRotation = baseRotation * Quaternion.AngleAxis(-angle, axis);
        bone.localRotation = appliedRotation;
        applied = true;
    }
    private void Restore()
    {
        if (applied && bone != null && Quaternion.Angle(bone.localRotation, appliedRotation) < .01f)
            bone.localRotation = baseRotation;
        applied = false;
    }
    private void OnDisable() => Restore();
}
