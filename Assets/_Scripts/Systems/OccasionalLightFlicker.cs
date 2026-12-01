using UnityEngine;

[RequireComponent(typeof(Light))]
[DisallowMultipleComponent]
public sealed class OccasionalLightFlicker : MonoBehaviour
{
    private Light fixture;
    private float steadyIntensity;
    private float nextDip;

    private void OnEnable()
    {
        fixture = GetComponent<Light>();
        steadyIntensity = fixture.intensity;
        ScheduleDip();
    }

    private void ScheduleDip()
    {
        nextDip = Time.time + Random.Range(5f, 12f);
    }

    private void Update()
    {
        float elapsed = Time.time - nextDip;
        if (elapsed < 0f) return;

        const float duration = 0.65f;
        if (elapsed >= duration)
        {
            fixture.intensity = steadyIntensity;
            ScheduleDip();
            return;
        }

        float phase = Mathf.Sin(Mathf.PI * elapsed / duration);
        fixture.intensity = steadyIntensity * (1f - 0.42f * phase * phase);
    }

    private void OnDisable()
    {
        if (fixture != null) fixture.intensity = steadyIntensity;
    }
}
