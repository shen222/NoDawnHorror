using UnityEngine;

public class HealthManager : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip bloodHitSFX;
    [SerializeField] private AudioClip reactionSFX;

    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 50;
    [SerializeField] private Animator animator;
    [SerializeField] private ParticleSystem bloodParticlePrefab;
    private int currentHealth;
    private Collider body;
    private TankControls controls;
    private float hitStunUntil;
    private static readonly int HitState = Animator.StringToHash("Base Layer.damage_head");
    private static readonly int DeathState = Animator.StringToHash("Base Layer.damage_death");

    public bool IsDead { get; private set; }
    public bool IsHitStunned => Time.time < hitStunUntil;
    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;

    public delegate void HealthChanged(int currentHealth, int maxHealth);
    public event HealthChanged OnHealthChanged;

    public delegate void Death();
    public event Death OnDeath;

    void Start()
    {
        if (animator == null) animator = GetComponent<Animator>();
        body = GetComponent<Collider>();
        controls = GetComponent<TankControls>();
        currentHealth = maxHealth;
        IsDead = false;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void TakeDamage(int amount) => TakeDamage(amount, transform.position + Vector3.up);

    public void TakeDamage(int amount, Vector3 contact)
    {
        if (IsDead || amount <= 0) return;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        if (currentHealth == 0)
        {
            IsDead = true;
            ReactToDamage(DeathState, "Death");
        }
        else
        {
            hitStunUntil = Time.time + .28f;
            ReactToDamage(HitState, "TakeDamage");
        }

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        SpawnBlood(contact);
        if (audioSource != null && reactionSFX != null) audioSource.PlayOneShot(reactionSFX);
        if (audioSource != null && bloodHitSFX != null) audioSource.PlayOneShot(bloodHitSFX, 2f);
        if (IsDead) OnDeath?.Invoke();
    }

    private void ReactToDamage(int state, string trigger)
    {
        if (controls != null) controls.InterruptForDamage();
        if (animator == null) return;
        if (!animator.HasState(0, state))
        {
            animator.SetTrigger(trigger);
            return;
        }
        animator.ResetTrigger("TakeDamage");
        animator.ResetTrigger("Death");
        animator.ResetTrigger("Shoot");
        animator.ResetTrigger("Reload");
        animator.ResetTrigger("Shove");
        animator.SetBool("IsAiming", false);
        animator.SetBool("QuickTurn", false);
        animator.CrossFadeInFixedTime(state, .06f, 0, 0f);
    }

    private void SpawnBlood(Vector3 contact)
    {
        if (bloodParticlePrefab == null) return;
        // Put the effect on the visible surface along the same view ray as the contact.
        var camera = Camera.main;
        if (camera != null && body != null)
        {
            Vector3 direction = contact - camera.transform.position;
            var ray = new Ray(camera.transform.position, direction.normalized);
            if (body.Raycast(ray, out var surface, direction.magnitude + .2f))
                contact = surface.point - ray.direction * .09f;
        }
        var blood = Instantiate(bloodParticlePrefab, contact, Quaternion.identity);
        blood.Play(true);
        Destroy(blood.gameObject, 5f);
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;

        currentHealth += amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        // send a debug message to the console
        Debug.Log("Healed for " + amount + " points. Current health: " + currentHealth);
    }

    public void ResetHealth()
    {
        currentHealth = maxHealth;
        IsDead = false;
        hitStunUntil = 0f;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }
}
