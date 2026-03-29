using System.Collections;
using UnityEngine;

/// <summary>
/// Underground ambush enemy. Tracks the player underground, surfaces to attack,
/// then burrows again. Only takes damage while surfaced.
/// </summary>
public class BurrowerEnemy : EnemyBase
{
    [SerializeField] private ParticleSystem warningParticles;
    [SerializeField] private float surfacedDuration = 2f;
    [SerializeField] private float burrowSpeed = 3f;

    private bool _isSurfaced;
    private Collider2D _surfaceCollider;

    protected override void Awake()
    {
        base.Awake();
        _surfaceCollider = GetComponent<Collider2D>();
        // Start underground
        spriteRenderer.enabled = false;
        if (_surfaceCollider != null) _surfaceCollider.enabled = false;
    }

    public override void TakeDamage(DamageInfo info)
    {
        if (!_isSurfaced) return; // immune while underground
        base.TakeDamage(info);
    }

    protected override void OnPatrol()
    {
        if (isPerformingAction) return;
        // Slowly track player underground
        var player = FindPlayer();
        if (player == null) return;
        Vector2 dir = (player.position - transform.position).normalized;
        rb.velocity = new Vector2(dir.x * burrowSpeed, 0f);

        if (CanSeePlayer(player)) StartCoroutine(AlertCoroutine(player));
    }

    protected override void OnAlert(Transform player) { /* handled by AlertCoroutine */ }

    protected override void OnChase(Transform player)
    {
        if (!isPerformingAction) StartCoroutine(SurfaceAttack(player));
    }

    protected override void OnAttack(Transform player)
    {
        // Handled inside SurfaceAttack coroutine
    }

    private IEnumerator AlertCoroutine(Transform player)
    {
        isPerformingAction = true;
        stateMachine.ChangeState(EnemyState.Alert);

        // Warning particles under player
        if (warningParticles != null)
        {
            warningParticles.transform.position = new Vector3(player.position.x, transform.position.y, 0f);
            warningParticles.Play();
        }
        yield return new WaitForSeconds(0.6f);
        stateMachine.ChangeState(EnemyState.Chase);
        isPerformingAction = false;
    }

    private IEnumerator SurfaceAttack(Transform player)
    {
        isPerformingAction = true;

        // Surface under player
        transform.position = new Vector3(player.position.x, transform.position.y, 0f);
        _isSurfaced = true;
        spriteRenderer.enabled = true;
        if (_surfaceCollider != null) _surfaceCollider.enabled = true;

        // Bite animation
        animator?.SetTrigger("Attack");
        DealBiteHitbox();

        yield return new WaitForSeconds(surfacedDuration);

        // Burrow
        _isSurfaced = false;
        spriteRenderer.enabled = false;
        if (_surfaceCollider != null) _surfaceCollider.enabled = false;
        stateMachine.ChangeState(EnemyState.Patrol);
        isPerformingAction = false;
    }

    private void DealBiteHitbox()
    {
        var hits = Physics2D.OverlapBoxAll(
            (Vector2)transform.position + Vector2.up * 0.8f,
            new Vector2(1f, 0.8f), 0f);
        foreach (var hit in hits)
        {
            if (!hit.CompareTag("Player")) continue;
            var health = hit.GetComponent<Player.PlayerHealth>();
            if (health != null)
                health.TakeDamage(new DamageInfo(data.contactDamage, Vector2.up, 5f));
        }
    }
}
