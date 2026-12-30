using UnityEngine;

[RequireComponent(typeof(TankControls))]
public sealed class PlayerTorch : MonoBehaviour
{
    private TankControls player;
    private HealthManager health;
    private Light beam;

    public void Equip(Transform model, Light torchBeam)
    {
        player = GetComponent<TankControls>();
        health = GetComponent<HealthManager>();
        beam = torchBeam;
        beam.enabled = false;
        model.SetParent(transform, false);
        model.localPosition = new Vector3(-0.09f, 1.26f, 0.079f);
        model.localRotation = Quaternion.Euler(17f, 0f, 0f);
        foreach (var bone in player.GetComponentsInChildren<Transform>())
        {
            if (bone.name != "DEF-spine003") continue;
            // Preserve the pickup model size across the imported skeleton's 100x scale.
            model.SetParent(bone, true);
            model.localPosition = new Vector3(-0.0012233f, 0.0010829f, 0.0010541f);
            model.localRotation = Quaternion.Euler(5.5055f, -12.7307f, 2.7680f);
            break;
        }
        model.localScale *= 0.85f;
        beam.transform.rotation = transform.rotation;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.T) || GamepadControls.Torch) Toggle();
    }

    public void Toggle()
    {
        if (!beam || !player.isActiveAndEnabled || !health || health.IsDead || Time.timeScale <= 0 ||
            PlayerItemInteraction.BlocksPlayer || PlayerInspection.BlocksPlayer ||
            DialogueSystem.BlocksPlayer || StoryCameraDirector.IsPlaying) return;
        beam.enabled = !beam.enabled;
    }

    private void OnDisable()
    {
        if (beam) beam.enabled = false;
    }
}
