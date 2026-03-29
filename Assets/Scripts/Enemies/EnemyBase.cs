using System.Collections;
using UnityEngine;
using Core;
using EchoOfTheWorld.Progression;
/// update loop, player detection, ground/edge checks, stagger, death, and drops.
/// Subclasses override the four abstract state methods and optionally OnStagger.
/// 
/// Assumed external contracts (defined by Combat/Core agents):
///   IDamageable  — bool IsDead; void TakeDamage(DamageInfo); void Die();
///   DamageInfo   — struct { int Damage; Vector2 KnockbackForce; Vector2 KnockbackDirection; GameObject Source; }
///   GameEvents   — static void RaiseEnemyDied(EnemyBase enemy)
///   GeoManager   — static void AddGeo(int amount)
///   WorldStateManager — static void RegisterKill(string enemyID)
///   BestiaryManager   — singleton with RegisterSighting(string) / RegisterKill(string)
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Animator))]
public abstract class EnemyBase : MonoBehaviour, IDamageable
{
    // ──────────────────────────────────────────────────────────── Data & Components

    [SerializeField] protected EnemyData data;

    protected EnemyStateMachine stateMachine;
    protected Rigidbody2D       rb;
    protected SpriteRenderer    spriteRenderer;
    protected Animator          animator;
    protected AudioSource       audioSource;

    // ──────────────────────────────────────────────────────────── Runtime State

    protected int   currentHealth;
    protected float staggerAccumulator;
    protected bool  isBestiarized;
    protected bool  isDying;
    protected float attackCooldownTimer;
    protected float staggerTimer;
    protected float contactDamageCooldown;

    /// <summary>1 = facing right, -1 = facing left.</summary>
    protected int facingDirection = 1;

    /// <summary>Set to true while a coroutine is running an action sequence (alert, attack).</summary>
    protected bool isPerformingAction;

    protected Transform playerTransform;

    // ──────────────────────────────────────────────────────────── Inspector Config

    [Header("Ground / Edge Detection")]
    [SerializeField] protected Transform groundCheckPoint;
    [SerializeField] protected Transform edgeCheckPoint;
    [SerializeField] protected Vector2   groundCheckSize    = new Vector2(0.5f, 0.1f);
    [SerializeField] protected float     edgeCheckDistance  = 0.6f;
    [SerializeField] protected LayerMask groundLayer;
    [SerializeField] protected LayerMask playerLayer;

    [Header("Prefabs")]
    [SerializeField] protected GameObject geoPickupPrefab;
    [SerializeField] protected GameObject soulOrbPrefab;
    [SerializeField] protected GameObject deathParticlesPrefab;
    [SerializeField] protected GameObject hitParticlesPrefab;

    // ──────────────────────────────────────────────────────────── Constants

    private static readonly Color FlashColor = new Color(1f, 0.15f, 0.15f, 1f);
    private Coroutine flashCoroutine;

    // ══════════════════════════════════════════════════════════ IDamageable

    public bool IsDead => stateMachine != null && stateMachine.CurrentState == EnemyState.Dead;

    // ══════════════════════════════════════════════════════════ Unity Lifecycle

    protected virtual void Awake()
    {
        rb            = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator      = GetComponent<Animator>();
        audioSource   = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        stateMachine  = new EnemyStateMachine(EnemyState.Patrol);
        // Apply New Game+ HP scaling if active
        float hpMult = Endgame.NewGamePlusManager.Instance != null
            ? Endgame.NewGamePlusManager.Instance.EnemyHpMultiplier
            : 1f;
        currentHealth = Mathf.RoundToInt(data.maxHealth * hpMult);
    }

    protected virtual void Start()
    {
        stateMachine.OnStateChanged += HandleStateChanged;
    }

    protected virtual void Update()
    {
        if (isDying) return;

        // ── Timers
        if (attackCooldownTimer   > 0f) attackCooldownTimer   -= Time.deltaTime;
        if (contactDamageCooldown > 0f) contactDamageCooldown -= Time.deltaTime;

        // ── Stagger ticks
        if (stateMachine.CurrentState == EnemyState.Stagger)
        {
            staggerTimer -= Time.deltaTime;
            if (staggerTimer <= 0f) RecoverFromStagger();
            return;
        }

        // ── Player awareness update
        Collider2D playerCol = FindPlayer();
        if (playerCol != null)
        {
            playerTransform = playerCol.transform;
        }
        else if (playerTransform != null)
        {
            float lostRange = data.detectionRange * 1.6f;
            if (Vector2.Distance(transform.position, playerTransform.position) > lostRange)
                playerTransform = null;
        }

        // ── State dispatch
        ExecuteCurrentState();
    }

    // ══════════════════════════════════════════════════════════ State Execution

    private void ExecuteCurrentState()
    {
        switch (stateMachine.CurrentState)
        {
            case EnemyState.Patrol:
            case EnemyState.Idle:
                OnPatrol();
                TryDetectPlayer();
                break;

            case EnemyState.Alert:
                OnAlert(playerTransform);
                break;

            case EnemyState.Chase:
                if (playerTransform == null)
                {
                    stateMachine.ChangeState(EnemyState.Patrol);
                    break;
                }
                OnChase(playerTransform);
                float dist = Vector2.Distance(transform.position, playerTransform.position);
                if (dist <= data.attackRange && attackCooldownTimer <= 0f)
                    stateMachine.ChangeState(EnemyState.Attack);
                break;

            case EnemyState.Attack:
                if (playerTransform != null)
                    OnAttack(playerTransform);
                break;

            case EnemyState.Dead:
                break;
        }
    }

    private void TryDetectPlayer()
    {
        if (playerTransform != null && CanSeePlayer(playerTransform))
        {
            if (!isBestiarized)
            {
                isBestiarized = true;
                BestiaryManager.Instance?.RegisterSighting(data.enemyID);
            }
            PlayClip(data.alertSound);
            stateMachine.ChangeState(EnemyState.Alert);
        }
    }

    // ══════════════════════════════════════════════════════════ IDamageable Implementation

    public virtual void TakeDamage(DamageInfo info)
    {
        if (IsDead || isDying) return;

        currentHealth    -= info.damage;
        staggerAccumulator += info.damage;

        // Knockback
        if (info.knockbackForce > 0.01f)
        {
            rb.velocity = Vector2.zero;
            rb.AddForce(info.knockbackDirection.normalized * info.knockbackForce, ForceMode2D.Impulse);
        }

        // Hit flash
        if (flashCoroutine != null) StopCoroutine(flashCoroutine);
        flashCoroutine = StartCoroutine(FlashRed());

        // Hit particles
        if (hitParticlesPrefab != null)
            Instantiate(hitParticlesPrefab, transform.position, Quaternion.identity);

        // Stagger check
        if (staggerAccumulator >= data.staggerThreshold && stateMachine.CurrentState != EnemyState.Stagger)
        {
            staggerAccumulator = 0f;
            Stagger();
            return;
        }

        if (currentHealth <= 0) Die();
    }

    public virtual void Die()
    {
        if (isDying) return;
        isDying = true;

        StopAllCoroutines();
        stateMachine.ChangeState(EnemyState.Dead);

        if (rb != null) rb.velocity = Vector2.zero;

        DropGeo();
        DropSoul();

        // Death particles
        if (deathParticlesPrefab != null)
            Instantiate(deathParticlesPrefab, transform.position, Quaternion.identity);

        // Disable all colliders
        foreach (Collider2D col in GetComponentsInChildren<Collider2D>())
            col.enabled = false;

        // Audio
        if (data.deathSound != null)
            AudioSource.PlayClipAtPoint(data.deathSound, transform.position);

        // Animation
        if (animator != null) animator.SetTrigger("Death");

        // Global systems
        WorldStateManager.Instance?.RegisterKill(data.enemyID);
        BestiaryManager.Instance?.RegisterKill(data.enemyID);
        GameEvents.RaiseEnemyDied(data.enemyID, transform.position);

        StartCoroutine(DestroyAfterDeath());
    }

    // ══════════════════════════════════════════════════════════ Stagger

    protected void Stagger()
    {
        isPerformingAction = false;
        staggerTimer = data.staggerDuration;
        stateMachine.ChangeState(EnemyState.Stagger);
        rb.velocity = Vector2.zero;
        OnStagger();
    }

    protected virtual void RecoverFromStagger()
    {
        if (animator != null) animator.SetTrigger("Recover");
        EnemyState returnState = playerTransform != null ? EnemyState.Chase : EnemyState.Patrol;
        stateMachine.ChangeState(returnState);
    }

    // ══════════════════════════════════════════════════════════ Ground / Edge Detection

    /// <summary>True when the enemy has solid ground directly beneath it.</summary>
    protected bool GroundCheck()
    {
        Vector2 pos = groundCheckPoint != null
            ? (Vector2)groundCheckPoint.position
            : (Vector2)transform.position + Vector2.down * 0.55f;
        return Physics2D.OverlapBox(pos, groundCheckSize, 0f, groundLayer);
    }

    /// <summary>
    /// True when there is ground ahead (at foot level + one step forward).
    /// Returns false when the enemy would walk off an edge — trigger patrol reversal.
    /// </summary>
    protected bool EdgeCheck()
    {
        Vector2 pos = edgeCheckPoint != null
            ? (Vector2)edgeCheckPoint.position
            : (Vector2)transform.position + Vector2.right * facingDirection * 0.5f + Vector2.down * 0.1f;
        RaycastHit2D hit = Physics2D.Raycast(pos, Vector2.down, edgeCheckDistance, groundLayer);
        return hit.collider != null;
    }

    /// <summary>True when a wall exists immediately ahead in the facing direction.</summary>
    protected bool WallCheck()
    {
        Vector2 pos = (Vector2)transform.position + Vector2.right * facingDirection * 0.3f;
        RaycastHit2D hit = Physics2D.Raycast(pos, Vector2.right * facingDirection, 0.2f, groundLayer);
        return hit.collider != null;
    }

    // ══════════════════════════════════════════════════════════ Facing

    /// <summary>Flips the sprite by changing transform.localScale.x.</summary>
    protected void FaceDirection(float dirX)
    {
        if (Mathf.Abs(dirX) < 0.01f) return;
        facingDirection = dirX > 0f ? 1 : -1;
        transform.localScale = new Vector3(facingDirection, 1f, 1f);
    }

    // ══════════════════════════════════════════════════════════ Player Detection

    /// <summary>Returns the player collider if within detectionRange, otherwise null.</summary>
    protected Collider2D FindPlayer()
    {
        return Physics2D.OverlapCircle(transform.position, data.detectionRange, playerLayer);
    }

    /// <summary>True when there is unobstructed line of sight to <paramref name="player"/>.</summary>
    protected bool CanSeePlayer(Transform player)
    {
        if (player == null) return false;
        Vector2 origin = transform.position;
        Vector2 dir    = (Vector2)player.position - origin;
        float   dist   = dir.magnitude;
        RaycastHit2D hit = Physics2D.Raycast(origin, dir.normalized, dist, groundLayer);
        return hit.collider == null;
    }

    // ══════════════════════════════════════════════════════════ Contact Damage

    protected virtual void OnCollisionStay2D(Collision2D col)
    {
        if (isDying || contactDamageCooldown > 0f) return;
        if (!col.gameObject.CompareTag("Player")) return;

        IDamageable target = col.gameObject.GetComponent<IDamageable>();
        if (target == null || target.IsDead) return;

        Vector2 knockDir = ((Vector2)col.transform.position - (Vector2)transform.position).normalized;
        target.TakeDamage(new DamageInfo(data.contactDamage, knockDir * 8f, knockDir, gameObject));
        contactDamageCooldown = 0.5f;
    }

    // ══════════════════════════════════════════════════════════ Drops

    private void DropGeo()
    {
        if (geoPickupPrefab == null) return;
        int total  = Random.Range(data.geoDropMin, data.geoDropMax + 1);
        int pieces = Mathf.Clamp(total, 1, 5);

        for (int i = 0; i < pieces; i++)
        {
            int pieceValue = (i == pieces - 1) ? (total - i * (total / pieces)) : (total / pieces);
            if (pieceValue <= 0) pieceValue = 1;

            GameObject geo    = Instantiate(geoPickupPrefab, transform.position, Quaternion.identity);
            GeoPickup  pickup = geo.GetComponent<GeoPickup>();
            if (pickup != null) pickup.Initialize(pieceValue);

            Rigidbody2D geoRb = geo.GetComponent<Rigidbody2D>();
            if (geoRb != null)
            {
                Vector2 scatter = new Vector2(Random.Range(-1f, 1f), Random.Range(0.5f, 1f)).normalized;
                geoRb.AddForce(scatter * Random.Range(3f, 6f), ForceMode2D.Impulse);
            }
        }
    }

    private void DropSoul()
    {
        if (soulOrbPrefab == null || data.soulDrop <= 0) return;
        Instantiate(soulOrbPrefab, transform.position, Quaternion.identity);
    }

    // ══════════════════════════════════════════════════════════ Helpers

    protected void PlayClip(AudioClip clip)
    {
        if (clip != null && audioSource != null)
            audioSource.PlayOneShot(clip);
    }

    /// <summary>
    /// Deals damage to every IDamageable on the Player layer within an OBB.
    /// Call this inside an attack coroutine to create a frame-instant hitbox.
    /// </summary>
    protected void EvaluateAttackBox(Vector2 center, Vector2 size, int damage, float knockbackMagnitude = 8f)
    {
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, playerLayer);
        foreach (Collider2D col in hits)
        {
            IDamageable target = col.GetComponent<IDamageable>();
            if (target == null || target.IsDead) continue;
            Vector2 knockDir = ((Vector2)col.transform.position - (Vector2)transform.position).normalized;
            target.TakeDamage(new DamageInfo(damage, knockDir * knockbackMagnitude, knockDir, gameObject));
        }
    }

    // ══════════════════════════════════════════════════════════ Coroutines

    private IEnumerator FlashRed()
    {
        spriteRenderer.color = FlashColor;
        yield return new WaitForSeconds(0.08f);
        spriteRenderer.color = Color.white;
        flashCoroutine = null;
    }

    private IEnumerator DestroyAfterDeath()
    {
        yield return new WaitForSeconds(1.8f);
        Destroy(gameObject);
    }

    // ══════════════════════════════════════════════════════════ State Change Hook

    protected virtual void HandleStateChanged(EnemyState previous, EnemyState next)
    {
        if (animator != null) animator.SetInteger("State", (int)next);
    }

    // ══════════════════════════════════════════════════════════ Abstract / Virtual State Handlers

    /// <summary>Called every frame while in Patrol or Idle state.</summary>
    protected abstract void OnPatrol();

    /// <summary>Called every frame while in Alert state. Start a coroutine guarded by isPerformingAction.</summary>
    protected abstract void OnAlert(Transform player);

    /// <summary>Called every frame while in Chase state.</summary>
    protected abstract void OnChase(Transform player);

    /// <summary>Called every frame while in Attack state. Start a coroutine guarded by isPerformingAction.</summary>
    protected abstract void OnAttack(Transform player);

    /// <summary>Called at the moment the enemy enters the Stagger state.</summary>
    protected virtual void OnStagger() { }

    // ══════════════════════════════════════════════════════════ Gizmos

    protected virtual void OnDrawGizmosSelected()
    {
        if (data == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, data.detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, data.attackRange);
    }
}
