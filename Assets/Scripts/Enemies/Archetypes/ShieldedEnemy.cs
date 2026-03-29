using System.Collections;
using UnityEngine;

/// <summary>
/// Ground patrol enemy with a frontal shield. Blocks damage from the front.
/// Shield drops when staggered, leaving the enemy vulnerable briefly.
/// </summary>
public class ShieldedEnemy : EnemyBase
{
    [SerializeField] private SpriteRenderer shieldSprite;
    [SerializeField] private float shieldRecoveryTime = 3f;

    private bool _shieldUp = true;
    private float _shieldCooldownTimer;

    protected override void Awake()
    {
        base.Awake();
        if (shieldSprite != null) shieldSprite.enabled = true;
    }

    protected override void Update()
    {
        base.Update();
        if (!_shieldUp && _shieldCooldownTimer > 0f)
        {
            _shieldCooldownTimer -= Time.deltaTime;
            if (_shieldCooldownTimer <= 0f) RaiseShield();
        }
    }

    public override void TakeDamage(DamageInfo info)
    {
        if (_shieldUp && IsFrontalHit(info))
        {
            // Block — spawn particle effect and push back slightly
            rb.AddForce(-info.knockbackDirection * 2f, ForceMode2D.Impulse);
            return;
        }
        base.TakeDamage(info);
    }

    protected override void OnStagger()
    {
        DropShield();
    }

    protected override void OnPatrol()
    {
        if (isPerformingAction) return;
        if (!EdgeCheck() || WallCheck()) facingDirection = -facingDirection;
        FaceDirection(facingDirection);
        rb.velocity = new Vector2(data.moveSpeed * facingDirection, rb.velocity.y);

        var player = FindPlayer();
        if (player != null && CanSeePlayer(player))
            stateMachine.ChangeState(EnemyState.Chase);
    }

    protected override void OnAlert(Transform player) => stateMachine.ChangeState(EnemyState.Chase);

    protected override void OnChase(Transform player)
    {
        FaceDirection(player.position.x - transform.position.x);
        rb.velocity = new Vector2(data.chaseSpeed * facingDirection, rb.velocity.y);
        if (Vector2.Distance(transform.position, player.position) < data.attackRange)
            stateMachine.ChangeState(EnemyState.Attack);
    }

    protected override void OnAttack(Transform player)
    {
        if (isPerformingAction) return;
        StartCoroutine(MeleeAttack(player));
    }

    private IEnumerator MeleeAttack(Transform player)
    {
        isPerformingAction = true;
        animator?.SetTrigger("Attack");
        yield return new WaitForSeconds(0.2f);
        DealMeleeDamage();
        yield return new WaitForSeconds(data.attackCooldown);
        stateMachine.ChangeState(EnemyState.Chase);
        isPerformingAction = false;
    }

    private void DealMeleeDamage()
    {
        var hits = Physics2D.OverlapBoxAll(
            (Vector2)transform.position + Vector2.right * facingDirection * 0.6f,
            new Vector2(0.8f, 0.8f), 0f);
        foreach (var hit in hits)
        {
            if (!hit.CompareTag("Player")) continue;
            var health = hit.GetComponent<Player.PlayerHealth>();
            health?.TakeDamage(new DamageInfo(data.contactDamage, Vector2.right * facingDirection, 5f));
        }
    }

    private bool IsFrontalHit(DamageInfo info)
    {
        // Frontal = attack comes from the direction the enemy is facing
        float dot = Vector2.Dot(info.knockbackDirection, Vector2.right * -facingDirection);
        return dot > 0.5f;
    }

    private void DropShield()
    {
        _shieldUp = false;
        _shieldCooldownTimer = shieldRecoveryTime;
        if (shieldSprite != null) shieldSprite.enabled = false;
        animator?.SetBool("ShieldUp", false);
    }

    private void RaiseShield()
    {
        _shieldUp = true;
        if (shieldSprite != null) shieldSprite.enabled = true;
        animator?.SetBool("ShieldUp", true);
    }
}
