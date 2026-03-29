using System.Collections;
using UnityEngine;

/// <summary>
/// Erratic hopping enemy. Jumps toward the player unpredictably,
/// deals stomp damage when landing near them.
/// </summary>
public class JumperEnemy : EnemyBase
{
    [SerializeField] private float hopCooldown = 1.2f;
    [SerializeField] private float hopHeightMin = 5f;
    [SerializeField] private float hopHeightMax = 9f;
    [SerializeField] private float hopRangeX = 5f;

    private float _hopTimer;
    private bool _landedRecently;

    protected override void OnPatrol()
    {
        if (isPerformingAction) return;
        _hopTimer -= Time.deltaTime;
        if (_hopTimer <= 0f && IsGrounded())
        {
            _hopTimer = hopCooldown;
            Hop(0f); // idle hop
        }

        var player = FindPlayer();
        if (player != null && CanSeePlayer(player))
            stateMachine.ChangeState(EnemyState.Alert);
    }

    protected override void OnAlert(Transform player) => stateMachine.ChangeState(EnemyState.Chase);

    protected override void OnChase(Transform player)
    {
        if (isPerformingAction) return;
        _hopTimer -= Time.deltaTime;
        if (_hopTimer <= 0f && IsGrounded())
        {
            _hopTimer = hopCooldown * 0.6f;
            float dirX = player.position.x - transform.position.x;
            Hop(dirX);
        }

        if (Vector2.Distance(transform.position, player.position) < data.attackRange)
            stateMachine.ChangeState(EnemyState.Attack);
    }

    protected override void OnAttack(Transform player)
    {
        if (isPerformingAction || !IsGrounded()) return;
        StartCoroutine(StompAttack());
    }

    private void Hop(float dirXHint)
    {
        float xSign = dirXHint == 0f
            ? (Random.value > 0.5f ? 1f : -1f)
            : Mathf.Sign(dirXHint);

        float vx = xSign * Random.Range(hopRangeX * 0.4f, hopRangeX);
        float vy = Random.Range(hopHeightMin, hopHeightMax);
        rb.velocity = new Vector2(vx, vy);
        FaceDirection(xSign);
        animator?.SetTrigger("Jump");
    }

    private IEnumerator StompAttack()
    {
        isPerformingAction = true;
        // Jump straight up, then fall on the player
        rb.velocity = new Vector2(0f, hopHeightMax * 1.2f);
        yield return new WaitUntil(() => rb.velocity.y < 0f);
        yield return new WaitUntil(IsGrounded);

        // Damage on landing
        var hits = Physics2D.OverlapCircleAll(transform.position, 1f, Core.LayerMasks.PlayerMask);
        foreach (var hit in hits)
        {
            var health = hit.GetComponent<Player.PlayerHealth>();
            health?.TakeDamage(new DamageInfo(data.contactDamage, Vector2.up, 6f));
        }
        animator?.SetTrigger("Stomp");
        yield return new WaitForSeconds(0.5f);
        stateMachine.ChangeState(EnemyState.Chase);
        isPerformingAction = false;
    }

    private bool IsGrounded()
    {
        return Physics2D.OverlapBox(
            (Vector2)transform.position + Vector2.down * 0.55f,
            new Vector2(0.7f, 0.08f), 0f, Core.LayerMasks.GroundMask);
    }
}
