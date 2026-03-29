using System.Collections;
using UnityEngine;

/// <summary>
/// A simple left-right patrol enemy that alerts, chases, and lunges at the player.
/// </summary>
public class GroundPatrolEnemy : EnemyBase
{
    [SerializeField] private AudioClip attackSound;

    // -------------------------------------------------------------------------
    // State implementations
    // -------------------------------------------------------------------------

    protected override void OnPatrol()
    {
        // EdgeCheck returns false when there is no ground ahead; WallCheck returns true when a wall is ahead.
        if (!EdgeCheck() || WallCheck())
        {
            facingDirection = -facingDirection;
            FaceDirection(facingDirection);
        }

        rb.velocity = new Vector2(data.moveSpeed * facingDirection, rb.velocity.y);
    }

    protected override void OnAlert(Transform player)
    {
        if (isPerformingAction) return;
        StartCoroutine(AlertCoroutine(player));
    }

    protected override void OnChase(Transform player)
    {
        float dirX = player.position.x - transform.position.x;
        facingDirection = dirX > 0 ? 1 : -1;
        FaceDirection(dirX);

        // Stop at edges and walls rather than flip — avoids chasing in the wrong direction.
        if (!EdgeCheck() || WallCheck())
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
        }
        else
        {
            rb.velocity = new Vector2(data.chaseSpeed * facingDirection, rb.velocity.y);
        }
    }

    protected override void OnAttack(Transform player)
    {
        if (isPerformingAction) return;
        StartCoroutine(AttackCoroutine(player));
    }

    protected override void OnStagger()
    {
        rb.velocity = Vector2.zero;
    }

    // -------------------------------------------------------------------------
    // Coroutines
    // -------------------------------------------------------------------------

    private IEnumerator AlertCoroutine(Transform player)
    {
        isPerformingAction = true;

        rb.velocity = Vector2.zero;
        float dirX = player.position.x - transform.position.x;
        facingDirection = dirX > 0 ? 1 : -1;
        FaceDirection(dirX);

        yield return new WaitForSeconds(0.4f);

        isPerformingAction = false;
        stateMachine.ChangeState(EnemyState.Chase);
    }

    private IEnumerator AttackCoroutine(Transform player)
    {
        isPerformingAction = true;

        rb.velocity = Vector2.zero;
        PlayClip(attackSound);
        animator.SetTrigger("Attack");

        // Windup pause before the lunge.
        yield return new WaitForSeconds(0.15f);

        // Short lunge toward the player.
        rb.velocity = new Vector2(facingDirection * data.chaseSpeed * 1.5f, rb.velocity.y);
        yield return new WaitForSeconds(0.12f);

        // Evaluate hitbox 0.9 units ahead in facing direction.
        Vector2 hitCenter = (Vector2)transform.position + Vector2.right * (facingDirection * 0.9f);
        EvaluateAttackBox(hitCenter, new Vector2(1.2f, 0.8f), data.contactDamage);

        // Hold pose briefly, then recover.
        yield return new WaitForSeconds(0.3f);

        rb.velocity = Vector2.zero;
        attackCooldownTimer = data.attackCooldown;

        isPerformingAction = false;

        if (!isDying)
            stateMachine.ChangeState(CanSeePlayer(player) ? EnemyState.Chase : EnemyState.Patrol);
    }
}
