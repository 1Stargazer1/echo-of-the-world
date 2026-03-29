using System.Collections;
using UnityEngine;

/// <summary>
/// Upward column of void energy that lingers briefly, hitting multiple times.
/// </summary>
public class HowlingWraiths : SpellBase
{
    [SerializeField] private float lingerDuration = 0.5f;
    [SerializeField] private float hitInterval    = 0.15f;

    private float _hitTimer;

    protected override void Awake()
    {
        base.Awake();
        // Wraiths stay in place
        Rb.gravityScale = 0f;
    }

    public override void Launch(Vector2 direction)
    {
        // Stays attached to cast position — do not move
        Rb.velocity = Vector2.zero;
        StartCoroutine(LingerRoutine());
    }

    private IEnumerator LingerRoutine()
    {
        float elapsed = 0f;
        while (elapsed < lingerDuration)
        {
            elapsed  += Time.deltaTime;
            _hitTimer += Time.deltaTime;
            if (_hitTimer >= hitInterval)
            {
                _hitTimer = 0f;
                HitAll();
            }
            yield return null;
        }
        Destroy(gameObject);
    }

    private void HitAll()
    {
        var hits = Physics2D.OverlapBoxAll(transform.position, new Vector2(1.5f, 3f), 0f);
        foreach (var hit in hits)
        {
            if (hit.CompareTag("Player")) continue;
            hit.GetComponent<IDamageable>()?.TakeDamage(new DamageInfo(damage / 2, Vector2.up, 1f, DamageType.Void));
        }
    }

    protected override void OnTriggerEnter2D(Collider2D other) { } // handled by LingerRoutine
}
