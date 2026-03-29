using System.Collections;
using UnityEngine;

/// <summary>
/// Upgraded downward-aimed void orb that expands and deals AOE damage on impact.
/// </summary>
public class DesolateEcho : SpellBase
{
    [SerializeField] private float aoeRadius = 2.5f;

    protected override void OnHit(Collider2D other)
    {
        // AOE burst
        var hits = Physics2D.OverlapCircleAll(transform.position, aoeRadius);
        foreach (var hit in hits)
        {
            if (hit.CompareTag("Player")) continue;
            var dmg = hit.GetComponent<IDamageable>();
            dmg?.TakeDamage(new DamageInfo(damage, Vector2.zero, 4f, DamageType.Void));
        }
        Destroy(gameObject);
    }
}
