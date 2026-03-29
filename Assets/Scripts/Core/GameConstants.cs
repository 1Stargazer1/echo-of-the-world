namespace Core
{
    /// <summary>
    /// Single source of truth for all game-feel, balance, and timing constants.
    /// Grouping them here eliminates magic numbers and makes iteration faster —
    /// change a value once and it propagates everywhere without recompiling
    /// individual MonoBehaviours.
    /// </summary>
    /// <remarks>
    /// Use <c>const</c> for compile-time values; use <c>static readonly</c> if
    /// computed from other constants or if you may want to swap them at runtime in tests.
    /// </remarks>
    public static class GameConstants
    {
        // ════════════════════════════════════════════════════════════════════════
        // MOVEMENT
        // ════════════════════════════════════════════════════════════════════════

        /// <summary>Horizontal speed while walking on the ground (units/s).</summary>
        public const float MoveSpeed = 8.0f;

        /// <summary>Horizontal speed while running (not used by default; reserved for sprint mechanic).</summary>
        public const float RunSpeed = 12.0f;

        /// <summary>Initial vertical velocity on jump.</summary>
        public const float JumpForce = 18.0f;

        /// <summary>Initial vertical velocity on double-jump (typically slightly weaker).</summary>
        public const float DoubleJumpForce = 15.0f;

        /// <summary>Horizontal and vertical impulse applied on a wall-jump.</summary>
        public const float WallJumpForce = 14.0f;

        /// <summary>Downward velocity cap when sliding on a wall.</summary>
        public const float WallSlideSpeed = -2.5f;

        /// <summary>
        /// Grace period after walking off a ledge during which a jump is still accepted
        /// (classic "coyote time").
        /// </summary>
        public const float CoyoteTime = 0.12f;

        /// <summary>
        /// Window before landing during which a pressed jump is buffered and fires on touch-down.
        /// </summary>
        public const float JumpBufferWindow = 0.15f;

        /// <summary>Extra gravity multiplier applied while falling (creates a snappier arc).</summary>
        public const float FallMultiplier = 2.5f;

        /// <summary>Extra gravity multiplier when the jump button is released early (for variable jump height).</summary>
        public const float LowJumpMultiplier = 2.0f;

        /// <summary>Terminal (maximum downward) velocity.</summary>
        public const float MaxFallSpeed = -28.0f;

        /// <summary>Horizontal velocity during a dash.</summary>
        public const float DashSpeed = 22.0f;

        /// <summary>Duration of the invincible dash window in seconds.</summary>
        public const float DashDuration = 0.15f;

        /// <summary>Minimum time between consecutive dashes.</summary>
        public const float DashCooldown = 0.60f;

        /// <summary>How close (in world units) the player must be to a wall to begin wall-cling.</summary>
        public const float WallCheckDistance = 0.55f;

        /// <summary>Downward deceleration applied to wall-slide (drag).</summary>
        public const float WallSlideDrag = 3.0f;

        // ════════════════════════════════════════════════════════════════════════
        // COMBAT
        // ════════════════════════════════════════════════════════════════════════

        /// <summary>Full duration of the attack animation in seconds.</summary>
        public const float AttackDuration = 0.30f;

        /// <summary>Minimum time between consecutive attack inputs.</summary>
        public const float AttackCooldown = 0.40f;

        /// <summary>Radius (or half-extent) of the melee hit-box in world units.</summary>
        public const float AttackRange = 1.50f;

        /// <summary>Base damage dealt by a standard nail swing.</summary>
        public const int BaseAttackDamage = 5;

        /// <summary>
        /// Real-time duration of a hit-stop freeze in seconds.
        /// Applied via <see cref="Utilities.HitStopController"/>.
        /// </summary>
        public const float HitStopDuration = 0.05f;

        /// <summary>
        /// Duration of boss-hit hit-stop — longer freeze for more impactful feel.
        /// </summary>
        public const float BossHitStopDuration = 0.08f;

        /// <summary>
        /// Player invincibility (i-frame) window after taking damage.
        /// During this period further hits are ignored.
        /// </summary>
        public const float IFrameDuration = 0.50f;

        /// <summary>Knockback impulse force when the player is hit.</summary>
        public const float KnockbackForce = 9.0f;

        /// <summary>Duration the knockback velocity is applied before control resumes.</summary>
        public const float KnockbackDuration = 0.20f;

        /// <summary>Upward component of the pogo / bounce when hitting an enemy from above.</summary>
        public const float PogoBounceForce = 16.0f;

        /// <summary>Radius used for the spell impact hit-box.</summary>
        public const float SpellHitRadius = 2.5f;

        /// <summary>Base damage dealt by a Vengeful Spirit (fireball) spell.</summary>
        public const int SpellFireDamage = 15;

        /// <summary>Base damage dealt by a Desolate Dive (down-strike) spell.</summary>
        public const int SpellDiveDamage = 20;

        // ════════════════════════════════════════════════════════════════════════
        // SOUL / ECONOMY
        // ════════════════════════════════════════════════════════════════════════

        /// <summary>Soul gained from landing a nail hit.</summary>
        public const int SoulPerHit = 11;

        /// <summary>Soul cost to use Focus and restore one mask of health.</summary>
        public const int SoulCostPerHeal = 33;

        /// <summary>Total soul capacity per vessel (1 full vessel = 1 usable heal charge).</summary>
        public const int SoulPerVessel = 99;

        /// <summary>Maximum soul the player can hold.</summary>
        public const int MaxSoul = 99;

        /// <summary>Number of mask shards required to form one complete mask (health point).</summary>
        public const int ShardsPerMask = 2;

        /// <summary>Number of vessel fragments required to form one complete soul vessel.</summary>
        public const int FragmentsPerVessel = 2;

        /// <summary>Starting number of masks (health points).</summary>
        public const int StartingMasks = 5;

        /// <summary>Maximum possible masks (base ceiling; charms may temporarily exceed this).</summary>
        public const int MaxMasks = 16;

        // ════════════════════════════════════════════════════════════════════════
        // GEO (CURRENCY)
        // ════════════════════════════════════════════════════════════════════════

        /// <summary>Maximum geo the player can carry.</summary>
        public const int MaxGeo = 99_999;

        /// <summary>Radius of the vacuum that pulls dropped geo ghosts toward the player.</summary>
        public const float GeoVacuumRadius = 3.5f;

        /// <summary>Speed at which a geo ghost homes toward the player.</summary>
        public const float GeoGhostSpeed = 12.0f;

        // ════════════════════════════════════════════════════════════════════════
        // UI / FEEDBACK
        // ════════════════════════════════════════════════════════════════════════

        /// <summary>Default scene fade / crossfade duration in seconds.</summary>
        public const float FadeDuration = 0.50f;

        /// <summary>Seconds per character for typewriter dialogue effect.</summary>
        public const float TypewriterSpeed = 0.04f;

        /// <summary>Fast-mode typewriter speed (when the player holds confirm).</summary>
        public const float TypewriterFastSpeed = 0.01f;

        /// <summary>Seconds before the HUD auto-hides while idle in safe areas.</summary>
        public const float HUDFadeDelay = 3.0f;

        /// <summary>Duration of the interact-prompt fade in/out.</summary>
        public const float InteractPromptFadeTime = 0.20f;

        /// <summary>Total lifetime of a floating damage-number label.</summary>
        public const float DamageNumberLifetime = 0.80f;

        /// <summary>Duration of the screen flash on damage received.</summary>
        public const float DamageFlashDuration = 0.08f;

        /// <summary>Duration of the screen flash on healing.</summary>
        public const float HealFlashDuration = 0.15f;

        // ════════════════════════════════════════════════════════════════════════
        // SCENE / ROOM MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════

        /// <summary>Distance from a room boundary at which the next room begins loading.</summary>
        public const float RoomPreloadDistance = 5.0f;

        /// <summary>Additional seconds the black transition panel waits before the new scene becomes visible.</summary>
        public const float RoomTransitionHoldTime = 0.10f;

        // ════════════════════════════════════════════════════════════════════════
        // AUDIO
        // ════════════════════════════════════════════════════════════════════════

        /// <summary>Music pitch reduction factor applied during hit-stop.</summary>
        public const float HitStopPitchFactor = 0.5f;

        /// <summary>Default master volume (0–1) on first launch.</summary>
        public const float DefaultMasterVolume = 1.0f;

        /// <summary>Default music volume (0–1) on first launch.</summary>
        public const float DefaultMusicVolume = 0.75f;

        /// <summary>Default SFX volume (0–1) on first launch.</summary>
        public const float DefaultSFXVolume = 1.0f;
    }
}
