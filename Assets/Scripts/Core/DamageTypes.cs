using System;
using UnityEngine;

namespace Core
{
    /// <summary>Broad category of damage for resistances and VFX routing.</summary>
    public enum DamageType
    {
        Physical,
        Fire,
        Ice,
        Acid,
        Void,
        Explosion,
        Fall
    }

    /// <summary>
    /// Value-type snapshot of a single hit or hazard tick.
    /// Pass by value into <see cref="IDamageable.TakeDamage"/>.
    /// </summary>
    [Serializable]
    public struct DamageInfo
    {
        public int       Damage;
        public Vector2   Knockback;
        public DamageType Type;
        public bool      KillsInstantly;

        public DamageInfo(int damage, Vector2 knockback,
                          DamageType type        = DamageType.Physical,
                          bool       killsInstantly = false)
        {
            Damage         = damage;
            Knockback      = knockback;
            Type           = type;
            KillsInstantly = killsInstantly;
        }

        /// <summary>Pre-built instant-kill hit (bottomless pits, void spikes).</summary>
        public static readonly DamageInfo InstantKill =
            new DamageInfo(9999, Vector2.zero, DamageType.Void, true);
    }

    /// <summary>
    /// Implement on any object that can receive damage.
    /// The player's nail / spells call this on everything they overlap.
    /// </summary>
    public interface IDamageable
    {
        /// <summary>Apply a hit described by <paramref name="info"/>.</summary>
        void TakeDamage(DamageInfo info);

        /// <summary>When true the object ignores incoming damage (i-frames, cutscene, etc.).</summary>
        bool IsInvulnerable { get; }
    }
}
