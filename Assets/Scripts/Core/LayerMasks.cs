using UnityEngine;

namespace Core
{
    /// <summary>
    /// Centralised repository of all Unity physics layer indices and pre-built
    /// <see cref="LayerMask"/> values. Eliminates magic numbers throughout the codebase
    /// and ensures a single place to update if the layer layout changes.
    /// </summary>
    /// <remarks>
    /// Layer assignments must match <c>ProjectSettings/TagsAndLayers.asset</c>:
    /// <list type="bullet">
    ///   <item><description>6  – Player</description></item>
    ///   <item><description>7  – Enemy</description></item>
    ///   <item><description>8  – Ground</description></item>
    ///   <item><description>9  – Hazard</description></item>
    ///   <item><description>10 – Interactable</description></item>
    ///   <item><description>11 – Projectile</description></item>
    /// </list>
    /// </remarks>
    public static class LayerMasks
    {
        // ── Layer indices (use with gameObject.layer comparisons) ────────────────

        public static readonly int Player       = LayerMask.NameToLayer("Player");
        public static readonly int Enemy        = LayerMask.NameToLayer("Enemy");
        public static readonly int Ground       = LayerMask.NameToLayer("Ground");
        public static readonly int Hazard       = LayerMask.NameToLayer("Hazard");
        public static readonly int Interactable = LayerMask.NameToLayer("Interactable");
        public static readonly int Projectile   = LayerMask.NameToLayer("Projectile");

        // ── Pre-built masks (use with Physics2D.Raycast / OverlapCircle etc.) ────

        /// <summary>Collide with solid geometry only.</summary>
        public static readonly LayerMask GroundMask =
            LayerMask.GetMask("Ground");

        /// <summary>Collide with enemy bodies.</summary>
        public static readonly LayerMask EnemyMask =
            LayerMask.GetMask("Enemy");

        /// <summary>Collide with anything that can receive damage (enemies and the player).</summary>
        public static readonly LayerMask DamageableMask =
            LayerMask.GetMask("Enemy", "Player");

        /// <summary>Collide with the player only.</summary>
        public static readonly LayerMask PlayerMask =
            LayerMask.GetMask("Player");

        /// <summary>Collide with instant-kill hazards (spikes, pits).</summary>
        public static readonly LayerMask HazardMask =
            LayerMask.GetMask("Hazard");

        /// <summary>Collide with interactable objects (NPCs, doors, levers).</summary>
        public static readonly LayerMask InteractableMask =
            LayerMask.GetMask("Interactable");

        /// <summary>Collide with player and enemy projectiles.</summary>
        public static readonly LayerMask ProjectileMask =
            LayerMask.GetMask("Projectile");

        /// <summary>
        /// Composite mask for ground movement checks: solid geometry plus hazard tiles.
        /// </summary>
        public static readonly LayerMask GroundOrHazardMask =
            LayerMask.GetMask("Ground", "Hazard");

        /// <summary>
        /// Composite mask for enemy AI targeting: player body and their projectiles.
        /// </summary>
        public static readonly LayerMask EnemyTargetMask =
            LayerMask.GetMask("Player", "Projectile");

        // ── Helper ───────────────────────────────────────────────────────────────

        /// <summary>
        /// Returns <c>true</c> if <paramref name="layer"/> is included in <paramref name="mask"/>.
        /// </summary>
        public static bool IsInMask(int layer, LayerMask mask) =>
            (mask.value & (1 << layer)) != 0;
    }
}
