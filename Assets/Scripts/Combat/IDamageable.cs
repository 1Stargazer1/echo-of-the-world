using UnityEngine;

/// <summary>
/// Implemented by any entity that can receive damage (enemies, bosses, player, destructibles).
/// </summary>
public interface IDamageable
{
    bool IsDead { get; }

    /// <summary>Apply damage to this entity.</summary>
    void TakeDamage(DamageInfo info);
}
