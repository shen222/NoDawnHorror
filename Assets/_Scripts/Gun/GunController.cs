using System.Collections;
using UnityEngine;

public class Gun : MonoBehaviour
{
    [Header("Gun Settings")]
    public float fireRate = 0.8f;
    [Tooltip("Minimum seconds between shots, including guns with older prefab firing speeds.")]
    [Min(0.01f)] public float minimumShotInterval = 0.8f;
    public int magSize = 12;
    public int reserveAmmo = 48;
    public float reloadTime = 1.2f;

    [Header("Focused Aiming")]
    [Tooltip("Seconds of uninterrupted aiming needed for full damage.")]
    [Min(.1f)] public float focusTime = 2f;
    [Tooltip("Damage multiplier at full focus. Quick shots keep the projectile's normal damage.")]
    [Min(1f)] public float maximumFocusDamageMultiplier = 2f;

    [Header("References")]
    public Transform firePoint;
    public GameObject shootVFXPrefabA;
    public GameObject shootVFXPrefabB;
    public GameObject projectilePrefab;
    public Transform magazineEjectPoint;
    public GameObject magazinePrefab;
    public Animator characterAnimator;
    public Animator gunAnimator;
    public GameObject shellPrefab;
    public Transform shellEjectPoint;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip[] gunshotClips;
    public AudioClip reloadClip;
    public AudioClip emptyClip;

    private float nextFireTime;
    private int currentAmmo;
    private bool isReloading = false;
    private float reloadStartedAt;
    private HealthManager ownerHealth;
    private TankControls ownerControls;
    private float focusElapsed;
    private ShootingMode focusMode;

    // Recheck when firing so a blocked or lowered aim cannot spend stale focus.
    public float FocusProgress => CanFocus && focusMode == ownerControls.CurrentShootingMode ? Mathf.Clamp01(focusElapsed / Mathf.Max(.1f, focusTime)) : 0f;
    public float FocusDamageMultiplier => Mathf.Lerp(1f, Mathf.Max(1f, maximumFocusDamageMultiplier), FocusProgress);
    private bool CombatBlocked => Time.timeScale == 0f || PlayerInspection.BlocksPlayer ||
        PlayerItemInteraction.BlocksPlayer || DialogueSystem.BlocksPlayer || StoryCameraDirector.IsPlaying ||
        (ownerHealth != null && (ownerHealth.IsDead || ownerHealth.IsHitStunned)) ||
        (ownerControls != null && ownerControls.IsShoving);
    private bool CanFocus => isActiveAndEnabled && !CombatBlocked && !isReloading &&
        ownerControls != null && ownerControls.isActiveAndEnabled && ownerControls.IsAiming &&
        firePoint != null && projectilePrefab != null;

    public int CurrentAmmo => currentAmmo;
    public bool IsReloading => isReloading;
    internal float ReloadProgress => isReloading
        ? Mathf.Clamp01((Time.time - reloadStartedAt) / Mathf.Max(.01f, reloadTime)) : 0f;

    void Start()
    {
        currentAmmo = magSize;
        ownerHealth = GetComponentInParent<HealthManager>();
        ownerControls = GetComponentInParent<TankControls>();
        if (GetComponent<ClassicLaserSight>() == null) gameObject.AddComponent<ClassicLaserSight>();
        // The original gun prefab includes a visible green laser guide mesh.
        // Keep the muzzle transform for firing, but hide its guide in gameplay.
        if (firePoint != null)
        {
            var guide = firePoint.Find("Cylinder");
            if (guide != null)
            {
                var guideRenderer = guide.GetComponent<MeshRenderer>();
                if (guideRenderer != null && guideRenderer.sharedMaterial != null &&
                    guideRenderer.sharedMaterial.name == "Laser")
                    guideRenderer.enabled = false;
            }
        }
    }

    private void LateUpdate()
    {
        if (!CanFocus) { ResetFocus(); return; }
        if (focusMode != ownerControls.CurrentShootingMode) ResetFocus();
        focusMode = ownerControls.CurrentShootingMode;
        focusElapsed = Mathf.Min(focusElapsed + Time.deltaTime, Mathf.Max(.1f, focusTime));
    }

    private void ResetFocus() => focusElapsed = 0f;
    public void CancelFocus() => ResetFocus();
    private void OnDisable() => ResetFocus();

    public void TryShoot()
    {
        if (CombatBlocked || isReloading) return;
        if (projectilePrefab == null || firePoint == null) return;

        if (!CanShoot()) return;

        Shoot();
    }

    private bool CanShoot()
    {
        if (Time.time < nextFireTime)
            return false;

        if (currentAmmo <= 0)
        {
            PlayOutOfAmmoSFX();
            return false;
        }

        return true;
    }

    private void Shoot()
    {
        bool fullyFocused = FocusProgress >= .999f;
        float damageMultiplier = FocusDamageMultiplier;
        ResetFocus();
        if (characterAnimator != null) characterAnimator.SetTrigger("Shoot");
        if (gunAnimator != null) gunAnimator.SetTrigger("Shoot");

        if (shellPrefab != null && shellEjectPoint != null)
            Destroy(Instantiate(shellPrefab, shellEjectPoint.position, shellEjectPoint.rotation), 20f);

        nextFireTime = Time.time + Mathf.Max(fireRate, minimumShotInterval);

        currentAmmo--;

        PlayShootSFX();

        Quaternion shotRotation = firePoint.rotation;
        Vector3 shotOrigin = firePoint.position;
        // Match the animated muzzle and laser in both modes, including recoil.
        var shot = Instantiate(projectilePrefab, shotOrigin, shotRotation);
        var projectile = shot.GetComponent<Projectile>();
        if (projectile != null)
        {
            projectile.damage = Mathf.Max(1, Mathf.RoundToInt(projectile.damage * damageMultiplier));
            var playerControls = GetComponentInParent<TankControls>();
            Transform owner = playerControls != null ? playerControls.transform :
                ownerHealth != null ? ownerHealth.transform : transform.root;
            projectile.Initialize(owner, fullyFocused);
        }

        GameObject selectedVFX = Random.value > 0.5f ? shootVFXPrefabA : shootVFXPrefabB;

        if (selectedVFX != null && firePoint != null)
        {
            GameObject vfx = Instantiate(selectedVFX, shotOrigin, shotRotation);

            // Randomly adjust the scale
            float randomScale = 1f + Random.Range(-0.1f, 0.1f);
            vfx.transform.localScale *= randomScale;

            Destroy(vfx, 2f);
        }
    }

    public void TryReload()
    {
        if (CombatBlocked || isReloading) return;
        if (currentAmmo == magSize) return;
        if (reserveAmmo <= 0) return;

        ResetFocus();
        StartCoroutine(ReloadRoutine());
    }

    private IEnumerator ReloadRoutine()
    {
        if (characterAnimator != null) characterAnimator.SetTrigger("Reload");
        if (gunAnimator != null) gunAnimator.SetTrigger("Reload");
        reloadStartedAt = Time.time;
        isReloading = true;

        if (magazinePrefab != null && magazineEjectPoint != null)
            Destroy(Instantiate(magazinePrefab, magazineEjectPoint.position, magazineEjectPoint.rotation), 20f);

        PlayReloadSFX();

        yield return new WaitForSeconds(reloadTime);

        if (ownerHealth != null && ownerHealth.IsDead)
        {
            isReloading = false;
            yield break;
        }

        int needed = magSize - currentAmmo;
        int ammoToLoad = Mathf.Min(needed, reserveAmmo);

        currentAmmo += ammoToLoad;
        reserveAmmo -= ammoToLoad;

        isReloading = false;
    }

    public void AddReserveAmmo(int amount)
    {
        reserveAmmo += amount;
    }

    private void PlayShootSFX()
    {
        if (audioSource == null || gunshotClips == null || gunshotClips.Length == 0)
            return;

        AudioClip clip = gunshotClips[Random.Range(0, gunshotClips.Length)];

        audioSource.pitch = Random.Range(0.98f, 1.02f);
        audioSource.PlayOneShot(clip);
    }

    private void PlayReloadSFX()
    {
        if (audioSource == null || reloadClip == null)
            return;

        audioSource.pitch = 1f;
        audioSource.PlayOneShot(reloadClip);
    }

    private void PlayOutOfAmmoSFX()
    {
        if (audioSource == null || emptyClip == null)
            return;

        audioSource.pitch = 1f;
        audioSource.PlayOneShot(emptyClip);
    }
}
