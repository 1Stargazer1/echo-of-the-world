using UnityEngine;

namespace Player
{
    /// <summary>
    /// ScriptableObject holding every tuning constant for the player.
    /// Assign one instance per save-slot or globally via the ServiceLocator.
    /// All movement, jump, dash, wall, knockback, and vitals values live here
    /// so designers can iterate without touching code.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerData", menuName = "Game/Player Data")]
    public class PlayerData : ScriptableObject
    {
        // ── Movement ─────────────────────────────────────────────────────────────

        [Header("Movement")]
        [Tooltip("Top horizontal speed on the ground and in the air (units/s).")]
        [SerializeField] public float moveSpeed = 8.5f;

        [Tooltip("Time (s) to reach full speed from rest while grounded.")]
        [SerializeField] public float groundAccelTime = 0.1f;

        [Tooltip("Time (s) to reach full speed from rest while airborne.")]
        [SerializeField] public float airAccelTime = 0.15f;

        [Tooltip("Time (s) to reach zero speed while grounded and no input.")]
        [SerializeField] public float groundDecelTime = 0.08f;

        [Tooltip("Time (s) to reach zero speed while airborne and no input.")]
        [SerializeField] public float airDecelTime = 0.2f;

        // ── Jump ─────────────────────────────────────────────────────────────────

        [Header("Jump")]
        [Tooltip("Maximum height (units) of a full jump.")]
        [SerializeField] public float jumpHeight = 3.8f;

        [Tooltip("Time (s) from jump takeoff to apex.")]
        [SerializeField] public float jumpRiseDuration = 0.4f;

        [Tooltip("Multiplier applied to gravityScale when the player is falling (velocity.y < 0).")]
        [SerializeField] public float fallGravityMultiplier = 2.5f;

        [Tooltip("Multiplier applied to gravityScale when jump button is released early.")]
        [SerializeField] public float jumpCutGravityMultiplier = 5f;

        [Tooltip("Window (s) after leaving ground where a jump is still allowed.")]
        [SerializeField] public float coyoteTime = 0.08f;

        [Tooltip("Window (s) before landing where a queued jump will fire on touch.")]
        [SerializeField] public float jumpBufferWindow = 0.12f;

        // ── Dash ─────────────────────────────────────────────────────────────────

        [Header("Dash")]
        [Tooltip("Speed (units/s) during a dash.")]
        [SerializeField] public float dashSpeed = 20f;

        [Tooltip("Duration (s) of the dash movement.")]
        [SerializeField] public float dashDuration = 0.16f;

        [Tooltip("Cooldown (s) before the player may dash again.")]
        [SerializeField] public float dashCooldown = 0.6f;

        [Tooltip("Duration (s) of invincibility granted at the start of a dash.")]
        [SerializeField] public float dashInvincibilityDuration = 0.25f;

        // ── Wall ─────────────────────────────────────────────────────────────────

        [Header("Wall")]
        [Tooltip("Multiplier on gravityScale while wall-sliding.")]
        [SerializeField] public float wallSlideGravityMultiplier = 0.3f;

        [Tooltip("X = horizontal push away from wall, Y = vertical push, applied on wall jump.")]
        [SerializeField] public Vector2 wallJumpForce = new Vector2(8.5f, 14f);

        [Tooltip("Seconds the player cannot override horizontal velocity after a wall jump.")]
        [SerializeField] public float wallJumpControlLockout = 0.2f;

        // ── Knockback ─────────────────────────────────────────────────────────────

        [Header("Knockback")]
        [Tooltip("Speed (units/s) of the knockback impulse applied when hit.")]
        [SerializeField] public float knockbackForce = 5f;

        [Tooltip("Duration (s) for which movement control is suppressed after knockback.")]
        [SerializeField] public float knockbackDuration = 0.15f;

        // ── Combat ───────────────────────────────────────────────────────────────

        [Header("Combat")]
        [Tooltip("Base damage dealt by a standard nail swing.")]
        [SerializeField] public int baseNailDamage = 10;

        [Tooltip("Duration (s) an attack hitbox stays active.")]
        [SerializeField] public float attackDuration = 0.35f;

        [Tooltip("Cooldown (s) between nail swings.")]
        [SerializeField] public float attackCooldown = 0.25f;

        [Tooltip("Soul granted to the player for each hit on an enemy.")]
        [SerializeField] public int soulGainPerHit = 11;

        // ── Heal ─────────────────────────────────────────────────────────────────

        [Header("Heal")]
        [Tooltip("Soul cost to trigger one heal (restores 1 mask).")]
        [SerializeField] public int healSoulCost = 33;

        [Tooltip("Time (s) the player must hold the heal button before healing fires.")]
        [SerializeField] public float healChannelTime = 0.8f;

        // ── Vitals ────────────────────────────────────────────────────────────────

        [Header("Vitals")]
        [Tooltip("Starting and maximum number of health masks.")]
        [SerializeField] public int maxMasks = 5;

        [Tooltip("Maximum soul that can be stored.")]
        [SerializeField] public int maxSoul = 99;

        [Tooltip("Soul gained each time the player lands a hit on an enemy (legacy alias → soulGainPerHit).")]
        [SerializeField] public int soulPerHit = 11;

        [Tooltip("Duration (s) of damage invincibility frames after being hit.")]
        [SerializeField] public float iFrameDuration = 1.0f;

        // ── Abilities ─────────────────────────────────────────────────────────────

        [Header("Abilities")]
        [Tooltip("Player can dash.")]
        public bool hasDash;

        [Tooltip("Player can wall-slide and wall-jump.")]
        public bool hasWallJump;

        [Tooltip("Player has one extra jump while airborne.")]
        public bool hasDoubleJump;

        [Tooltip("Player can bounce off enemies with a downward strike.")]
        public bool hasPogo;

        [Tooltip("Player can enter and swim through water zones.")]
        public bool hasSwim;

        [Tooltip("Player has access to nail arts (charged attacks).")]
        public bool hasNailArts;

        [Tooltip("Player possesses the Dream Nail.")]
        public bool hasDreamNail;

        // ── Convenience aliases ───────────────────────────────────────────────────
        // PlayerCombat and RoomTransition use these names; they delegate to the
        // serialised bool flags above so both naming conventions stay in sync.

        public bool canDash       => hasDash;
        public bool canWallJump   => hasWallJump;
        public bool canDoubleJump => hasDoubleJump;
        public bool canSwim       => hasSwim;
        public bool canNailArts   => hasNailArts;
        public bool canDreamNail  => hasDreamNail;

        // ── New-game helper ───────────────────────────────────────────────────────

        /// <summary>
        /// Resets all unlockable ability flags to false.
        /// Call when starting a fresh save file.
        /// </summary>
        public void ResetAbilities()
        {
            hasDash       = false;
            hasWallJump   = false;
            hasDoubleJump = false;
            hasPogo       = false;
            hasSwim       = false;
            hasNailArts   = false;
            hasDreamNail  = false;
        }
    }
}
