using System.Collections;
using UnityEngine;

public class ProjectileShooterEnemy : EnemyBase
{
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform  firePoint;
    [SerializeField] private float      projectileSpeed   = 8f;
    [SerializeField] private float      aimPredictionTime = 0.15f;
    [SerializeField] private bool       doesPatrol        = false;
    [SerializeField] private int        shotsPerBurst     = 1;
    [SerializeField] private float      burstInterval     = 0.2f;
    [SerializeField] private AudioClip  attackSound;
    [SerializeField] private AudioClip  alertSound;

    private int patrolDirection = 1;

    protected override void OnPatrol()
    {
        if (!doesPatrol)
        {
            rb.velocity = Vector2.zero;
            // Face a visible player even while idle
            if (playerTransform != null && CanSeePlayer(playerTransform))
                FaceDirection(playerTransform.position.x - transform.position.x);
            return;
        }

        // Reverse at walls or ledge edges
        if (WallCheck() || !EdgeCheck())
            patrolDirection = -patrolDirection;

        rb.velocity = new Vector2(patrolDirection * data.moveSpeed * 0.5f, rb.velocity.y);
        FaceDirection(patrolDirection);
    }

    protected override void OnAlert(Transform player)
    {
        if (isPerformingAction) return;
        StartCoroutine(AlertRoutine(player));
    }

    private IEnumerator AlertRoutine(Transform player)
    {
        isPerformingAction = true;
        rb.velocity = Vector2.zero;
        FaceDirection(player.position.x - transform.position.x);
        animator.SetTrigger("Alert");
        PlayClip(alertSound);
        yield return new WaitForSeconds(0.5f);
        isPerformingAction = false;
        // Shooter goes straight to Attack — it never chases
        stateMachine.ChangeState(EnemyState.Attack);
    }

    protected override void OnChase(Transform player)
    {
        // This enemy doesn't truly chase; keep patrolling instead
        OnPatrol();
    }

    protected override void OnAttack(Transform player)
    {
        if (isPerformingAction) return;
        StartCoroutine(BurstRoutine(player));
    }

    private IEnumerator BurstRoutine(Transform player)
    {
        isPerformingAction = true;
        rb.velocity = Vector2.zero;
        FaceDirection(player.position.x - transform.position.x);

        for (int i = 0; i < shotsPerBurst; i++)
        {
            if (isDying) break;

            // Inter-shot delay; skip before the first shot
            if (i > 0)
                yield return new WaitForSeconds(burstInterval);

            if (projectilePrefab != null && firePoint != null)
            {
                Vector2 targetPos = player.position;

                // Lead the target by aimPredictionTime seconds of player movement
                Rigidbody2D playerRb = player.GetComponent<Rigidbody2D>();
                if (playerRb != null)
                    targetPos += playerRb.velocity * aimPredictionTime;

                Vector2 aimDir = ((Vector2)targetPos - (Vector2)firePoint.position).normalized;
                GameObject proj = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
                proj.GetComponent<Projectile>().Initialize(aimDir, projectileSpeed, data.contactDamage, gameObject);

                animator.SetTrigger("Attack");
                PlayClip(attackSound);
            }
        }

        attackCooldownTimer = data.attackCooldown;

        // Keep shooting if the player is still in range and in sight; otherwise resume patrol
        bool playerStillVisible = playerTransform != null
            && Vector2.Distance(transform.position, playerTransform.position) <= data.detectionRange
            && CanSeePlayer(playerTransform);

        isPerformingAction = false;
        stateMachine.ChangeState(playerStillVisible ? EnemyState.Attack : EnemyState.Patrol);
    }

    // Safety redirect: if something external tries to push this enemy into Chase after Alert,
    // send it to Attack instead (e.g. base-class detection logic).
    protected override void HandleStateChanged(EnemyState previous, EnemyState next)
    {
        base.HandleStateChanged(previous, next);
        if (previous == EnemyState.Alert && next == EnemyState.Chase)
            stateMachine.ChangeState(EnemyState.Attack);
    }

    protected override void OnStagger()
    {
        rb.velocity = Vector2.zero;
    }
}
