using System.Collections;
using UnityEngine;

/// <summary>
/// A patrol enemy that winds up and charges at the player in a straight line.
/// Hitting a wall triggers a stun; stopping short of a wall leads to a shorter recovery.
/// </summary>
public class ChargerEnemy : EnemyBase
{
    [SerializeField] private float chargeSpeedMultiplier = 3f;
    [SerializeField] private float chargeWindupDuration = 1.0f;
    [SerializeField] private float chargeRecoverDuration = 0.8f;
    [SerializeField] private float wallStunDuration = 0.6f;
    [SerializeField] private AudioClip alertSound;

    private bool isCharging;

    // -------------------------------------------------------------------------
    // State implementations
    // -------------------------------------------------------------------------

    protected override void OnPatrol()
    {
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

    // ChargerEnemy goes Alert → Attack; Chase is a safety fallback if that state is reached directly.
    protected override void OnChase(Transform player)
    {
        float dirX = player.position.x - transform.position.x;
        facingDirection = dirX > 0 ? 1 : -1;
        FaceDirection(dirX);
        rb.velocity = new Vector2(data.chaseSpeed * facingDirection, rb.velocity.y);
    }

    protected override void OnAttack(Transform player)
    {
        if (isPerformingAction) return;
        StartCoroutine(ChargeCoroutine(player));
    }

    protected override void OnStagger()
    {
        isCharging = false;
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

        PlayClip(alertSound);
        animator.SetTrigger("Windup");

        yield return new WaitForSeconds(chargeWindupDuration);

        isPerformingAction = false;
        stateMachine.ChangeState(EnemyState.Attack);
    }

    private IEnumerator ChargeCoroutine(Transform player)
    {
        isPerformingAction = true;
        isCharging = true;

        Vector3 chargeOrigin = transform.position;
        float elapsed = 0f;
        const float maxDuration = 2f;
        const float maxDistance = 20f;

        rb.velocity = new Vector2(facingDirection * data.moveSpeed * chargeSpeedMultiplier, 0f);

        while (elapsed < maxDuration)
        {
            if (isDying)
            {
                isCharging = false;
                rb.velocity = Vector2.zero;
                isPerformingAction = false;
                yield break;
            }

            if (WallCheck())
            {
                rb.velocity = Vector2.zero;
                isCharging = false;
                // isPerformingAction remains true; WallStunCoroutine takes ownership and clears it.
                StartCoroutine(WallStunCoroutine());
                yield break;
            }

            if (Vector3.Distance(transform.position, chargeOrigin) > maxDistance)
                break;

            // Stop the charge if the player has crossed behind the charger.
            if (playerTransform != null)
            {
                Vector2 toPlayer = (playerTransform.position - transform.position).normalized;
                if (Vector2.Dot(Vector2.right * facingDirection, toPlayer) < 0f)
                    break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        // Natural end of charge (time, distance, or player passed behind).
        isCharging = false;
        rb.velocity = Vector2.zero;

        yield return new WaitForSeconds(chargeRecoverDuration);

        isPerformingAction = false;

        if (!isDying)
            stateMachine.ChangeState(EnemyState.Patrol);
    }

    /// <summary>
    /// Handles the stun and recovery when the charger runs into a wall.
    /// Owns isPerformingAction for its entire duration (ChargeCoroutine leaves it true on handoff).
    /// </summary>
    private IEnumerator WallStunCoroutine()
    {
        rb.velocity = Vector2.zero;
        animator.SetTrigger("Stagger");

        float elapsed = 0f;
        while (elapsed < wallStunDuration)
        {
            if (isDying) { isPerformingAction = false; yield break; }
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (!isDying)
        {
            animator.SetTrigger("Recover");
            yield return new WaitForSeconds(chargeRecoverDuration);
        }

        isPerformingAction = false;

        if (!isDying)
            stateMachine.ChangeState(EnemyState.Patrol);
    }
}
