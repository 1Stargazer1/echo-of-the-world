using System.Collections;
using UnityEngine;

public class FlyerEnemy : EnemyBase
{
    [SerializeField] private Transform patrolPointA;
    [SerializeField] private Transform patrolPointB;
    [SerializeField] private float sineAmplitude = 0.5f;
    [SerializeField] private float sineFrequency = 1.5f;
    [SerializeField] private float divebombSpeed = 10f;
    [SerializeField] private float climbSpeed = 6f;
    [SerializeField] private float hoverHeight = 3f;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float projectileSpeed = 8f;
    [SerializeField] private AudioClip attackSound;
    [SerializeField] private AudioClip alertSound;

    private float sineTimer;
    private bool useDivebomb = true;
    private Vector3 homePosition;

    protected override void Awake()
    {
        base.Awake();
        rb.gravityScale = 0f;
        homePosition = transform.position;
    }

    protected override void OnPatrol()
    {
        if (patrolPointA != null && patrolPointB != null)
        {
            sineTimer += Time.deltaTime * sineFrequency * 0.5f;
            float t = Mathf.PingPong(sineTimer, 1f);
            float yOffset = Mathf.Sin(sineTimer * sineFrequency) * sineAmplitude;
            Vector3 baseTarget = Vector3.Lerp(patrolPointA.position, patrolPointB.position, t);
            Vector3 targetPos = new Vector3(baseTarget.x, baseTarget.y + yOffset, baseTarget.z);
            Vector3 moveDir = (targetPos - transform.position).normalized;
            rb.velocity = moveDir * data.moveSpeed;
            FaceDirection(rb.velocity.x);
        }
        else
        {
            // No waypoints: bob in place
            rb.velocity = new Vector2(0f, Mathf.Sin(Time.time * sineFrequency) * sineAmplitude);
        }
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
        yield return new WaitForSeconds(0.4f);
        isPerformingAction = false;
        stateMachine.ChangeState(EnemyState.Chase);
    }

    protected override void OnChase(Transform player)
    {
        Vector2 dirToPlayer = ((Vector2)player.position - (Vector2)transform.position).normalized;
        float wobble = Mathf.Sin(Time.time * sineFrequency) * sineAmplitude;
        rb.velocity = dirToPlayer * data.chaseSpeed + Vector2.up * wobble;
        FaceDirection(dirToPlayer.x);
    }

    protected override void OnAttack(Transform player)
    {
        if (isPerformingAction) return;
        StartCoroutine(AttackRoutine(player));
    }

    private IEnumerator AttackRoutine(Transform player)
    {
        isPerformingAction = true;

        if (useDivebomb)
            yield return StartCoroutine(DivebombRoutine(player));
        else
            yield return StartCoroutine(ProjectileRoutine(player));

        useDivebomb = !useDivebomb;
        isPerformingAction = false;
    }

    private IEnumerator DivebombRoutine(Transform player)
    {
        float startY = transform.position.y;
        // Use firePoint as attack origin if assigned, otherwise fall back to body center
        Vector2 AttackOrigin() =>
            firePoint != null ? (Vector2)firePoint.position : (Vector2)transform.position;

        animator.SetTrigger("Attack");
        PlayClip(attackSound);

        // Dive straight down until we hit the ground or reach the player's Y level
        while (!isDying)
        {
            if (GroundCheck() || transform.position.y <= player.position.y + 0.8f)
                break;
            rb.velocity = Vector2.down * divebombSpeed;
            yield return null;
        }

        if (!isDying)
        {
            EvaluateAttackBox(AttackOrigin(), new Vector2(1.5f, 1f), data.contactDamage, 10f);
            yield return new WaitForSeconds(0.3f);

            // Fly back up to within 0.5 units of the original height
            while (!isDying && transform.position.y < startY - 0.5f)
            {
                rb.velocity = Vector2.up * climbSpeed;
                yield return null;
            }
        }

        rb.velocity = Vector2.zero;
        attackCooldownTimer = data.attackCooldown;
        stateMachine.ChangeState(EnemyState.Chase);
    }

    private IEnumerator ProjectileRoutine(Transform player)
    {
        FaceDirection(player.position.x - transform.position.x);
        rb.velocity = Vector2.zero;
        animator.SetTrigger("Attack");

        // Brief aim pause before firing
        yield return new WaitForSeconds(0.25f);

        if (!isDying && projectilePrefab != null && firePoint != null)
        {
            Vector2 targetPos = player.position;

            // Lead prediction: offset aim by estimated travel time × player velocity
            Rigidbody2D playerRb = player.GetComponent<Rigidbody2D>();
            if (playerRb != null)
            {
                float dist = Vector2.Distance(firePoint.position, (Vector2)player.position);
                float travelTime = dist / Mathf.Max(projectileSpeed, 0.01f);
                targetPos += playerRb.velocity * travelTime;
            }

            Vector2 aimDir = ((Vector2)targetPos - (Vector2)firePoint.position).normalized;
            GameObject proj = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
            proj.GetComponent<Projectile>().Initialize(aimDir, projectileSpeed, data.contactDamage, gameObject);
        }

        PlayClip(attackSound);
        attackCooldownTimer = data.attackCooldown;
        stateMachine.ChangeState(EnemyState.Chase);
    }
}
