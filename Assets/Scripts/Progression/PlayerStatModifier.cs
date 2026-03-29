using UnityEngine;
using Core;

namespace EchoOfTheWorld.Progression
{
    /// <summary>
    /// Composites all stat modifiers that come from equipped charms, abilities, and
    /// any other runtime sources.  Lives on the Player GameObject and registers itself
    /// with <see cref="ServiceLocator"/> so managers can call
    /// <see cref="RecalculateAll"/> whenever the equipped charm set changes.
    ///
    /// Nail damage uses a two-pass model:
    ///   FinalMultiplier = (1 + Σ additive bonuses) × Π multiplicative bonuses
    /// All other stats are kept as simple multipliers or booleans.
    /// </summary>
    public class PlayerStatModifier : MonoBehaviour
    {
        // ── Base values (designer-facing) ─────────────────────────────────────────

        [Header("Base Multipliers")]
        [SerializeField] private float _baseNailDamage    = 1.0f;
        [SerializeField] private float _baseMoveSpeed     = 1.0f;
        [SerializeField] private float _baseHealSpeed     = 1.0f;
        [SerializeField] private float _baseHitboxSize    = 1.0f;
        [SerializeField] private float _baseSoulGain      = 1.0f;

        [Header("Base Soul-on-Hit")]
        [SerializeField] private int   _baseSoulOnHitAmt  = 3;

        [Header("Base Thorn Damage")]
        [SerializeField] private int   _baseThornDamage   = 1;

        // ── Computed properties (read by other systems) ───────────────────────────

        /// <summary>Final nail damage multiplier (additive then multiplicative).</summary>
        public float NailDamageMultiplier   { get; private set; }
        /// <summary>Multiplier applied to base movement speed.</summary>
        public float MoveSpeedMultiplier    { get; private set; }
        /// <summary>Multiplier applied to heal / Focus speed (lower = faster).</summary>
        public float HealSpeedMultiplier    { get; private set; }
        /// <summary>Multiplier applied to the nail hitbox width/height.</summary>
        public float HitboxSizeMultiplier   { get; private set; }
        /// <summary>Multiplier applied to raw soul gain per nail hit.</summary>
        public float SoulGainMultiplier     { get; private set; }

        /// <summary>True when Grubsong (or equivalent) is equipped.</summary>
        public bool HasSoulOnHit            { get; private set; }
        /// <summary>Soul gained when the player is hit (Grubsong).</summary>
        public int  SoulOnHitAmount         { get; private set; }

        /// <summary>Extra mask HP from charms such as Fragile/Unbreakable Heart.</summary>
        public int  ExtraMaskCount          { get; private set; }

        /// <summary>True when ThornOfAgony is equipped.</summary>
        public bool HasThornAura            { get; private set; }
        /// <summary>Damage the thorn aura deals to attackers.</summary>
        public int  ThornDamage             { get; private set; }

        /// <summary>True when DeepFocus is equipped (heal 2 masks per Focus).</summary>
        public bool HasDeepFocus            { get; private set; }

        /// <summary>True when JonisBlessing is equipped (blue HP, no direct heal).</summary>
        public bool HasJonisBlessing        { get; private set; }

        /// <summary>True when GrubberflysElegy is equipped.</summary>
        public bool IsGrubberflysElegyActive { get; private set; }

        /// <summary>True when FuryOfTheFallen is equipped and active (1 mask remaining).</summary>
        public bool IsFuryActive            { get; private set; }

        /// <summary>True when QuickSlash is equipped.</summary>
        public bool HasQuickSlash           { get; private set; }

        /// <summary>True when NailmastersGlory is equipped.</summary>
        public bool HasNailmastersGlory     { get; private set; }

        /// <summary>True when SharpShadow is equipped (dash deals damage).</summary>
        public bool HasSharpShadow          { get; private set; }

        /// <summary>True when GatheringSwarm is equipped.</summary>
        public bool HasGatheringSwarm       { get; private set; }

        /// <summary>True when Dashmaster is equipped.</summary>
        public bool HasDashmaster           { get; private set; }

        // ── Unity lifecycle ───────────────────────────────────────────────────────

        private void Awake()
        {
            ServiceLocator.Register<PlayerStatModifier>(this);
            ResetToBase();
        }

        private void OnEnable()
        {
            // Re-calculate whenever the player's health changes (for FuryOfTheFallen).
            GameEvents.OnMaskCountChanged += OnMaskCountChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnMaskCountChanged -= OnMaskCountChanged;
        }

        // ── Recalculation ─────────────────────────────────────────────────────────

        /// <summary>
        /// Recomputes every stat from scratch by iterating over all currently equipped
        /// charms. Call this whenever the charm loadout changes.
        /// </summary>
        public void RecalculateAll()
        {
            ResetToBase();

            var manager = CharmManager.Instance;
            if (manager == null) return;

            // Two-pass nail damage accumulators.
            float nailAdditive       = 0f;
            float nailMultiplicative = 1f;

            foreach (var charm in manager.EquippedCharms)
            {
                if (charm == null || charm.isBroken) continue;
                AccumulateCharm(charm, ref nailAdditive, ref nailMultiplicative);
            }

            // Combine the two passes into the final multiplier.
            NailDamageMultiplier = (_baseNailDamage + nailAdditive) * nailMultiplicative;

            // Check fury condition after recalculating.
            RefreshFury();
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        private void ResetToBase()
        {
            NailDamageMultiplier     = _baseNailDamage;
            MoveSpeedMultiplier      = _baseMoveSpeed;
            HealSpeedMultiplier      = _baseHealSpeed;
            HitboxSizeMultiplier     = _baseHitboxSize;
            SoulGainMultiplier       = _baseSoulGain;

            HasSoulOnHit             = false;
            SoulOnHitAmount          = _baseSoulOnHitAmt;
            ExtraMaskCount           = 0;
            HasThornAura             = false;
            ThornDamage              = _baseThornDamage;
            HasDeepFocus             = false;
            HasJonisBlessing         = false;
            IsGrubberflysElegyActive = false;
            IsFuryActive             = false;
            HasQuickSlash            = false;
            HasNailmastersGlory      = false;
            HasSharpShadow           = false;
            HasGatheringSwarm        = false;
            HasDashmaster            = false;
        }

        private void AccumulateCharm(CharmData charm,
            ref float nailAdd, ref float nailMul)
        {
            float v = charm.EffectValue; // shorthand

            switch (charm.EffectType)
            {
                // Nail additive bonuses
                case CharmEffectType.LongerNail:
                    nailAdd  += v > 0 ? v : 0.25f;
                    break;
                case CharmEffectType.HeavyBlow:
                    nailAdd  += v > 0 ? v : 0.20f;
                    break;
                case CharmEffectType.FuryOfTheFallen:
                    // Fury is conditionally applied in RefreshFury().
                    break;

                // Nail multiplicative bonuses
                case CharmEffectType.FragileStrength:
                case CharmEffectType.UnbreakableStrength:
                case CharmEffectType.FragileMight:
                case CharmEffectType.UnbreakableMight:
                    nailMul  *= v > 0 ? v : 1.50f;
                    break;

                // Attack speed flags
                case CharmEffectType.QuickSlash:
                    HasQuickSlash        = true;
                    break;
                case CharmEffectType.NailmastersGlory:
                    HasNailmastersGlory  = true;
                    break;

                // Hitbox
                case CharmEffectType.MarkOfPride:
                    HitboxSizeMultiplier += v > 0 ? v : 0.25f;
                    break;

                // Movement
                case CharmEffectType.SprintMaster:
                    MoveSpeedMultiplier  += v > 0 ? v : 0.30f;
                    break;
                case CharmEffectType.Dashmaster:
                    HasDashmaster        = true;
                    MoveSpeedMultiplier  += v > 0 ? v : 0.10f;
                    break;
                case CharmEffectType.SharpShadow:
                    HasSharpShadow       = true;
                    break;

                // Healing
                case CharmEffectType.QuickFocus:
                    HealSpeedMultiplier  *= v > 0 ? v : 0.55f;
                    break;
                case CharmEffectType.DeepFocus:
                    HasDeepFocus         = true;
                    HealSpeedMultiplier  *= v > 0 ? v : 1.80f; // slower but heals 2 masks
                    break;
                case CharmEffectType.JonisBlessing:
                    HasJonisBlessing     = true;
                    break;

                // Extra HP
                case CharmEffectType.FragileHeart:
                case CharmEffectType.UnbreakableHeart:
                    ExtraMaskCount       += v > 0 ? Mathf.RoundToInt(v) : 2;
                    break;

                // Soul
                case CharmEffectType.GrubsongSoulOnHit:
                    HasSoulOnHit         = true;
                    SoulOnHitAmount      += v > 0 ? Mathf.RoundToInt(v) : 0;
                    break;
                case CharmEffectType.SoulCatcher:
                    SoulGainMultiplier   += v > 0 ? v : 0.10f;
                    break;
                case CharmEffectType.SoulEater:
                    SoulGainMultiplier   += v > 0 ? v : 0.30f;
                    break;
                case CharmEffectType.GrubberflysElegy:
                    IsGrubberflysElegyActive = true;
                    break;

                // Reactive
                case CharmEffectType.ThornOfAgony:
                    HasThornAura         = true;
                    ThornDamage          = Mathf.Max(ThornDamage, v > 0 ? Mathf.RoundToInt(v) : 1);
                    break;
                case CharmEffectType.GatheringSwarm:
                    HasGatheringSwarm    = true;
                    break;
            }
        }

        /// <summary>
        /// FuryOfTheFallen doubles nail damage when at exactly 1 mask.
        /// This method checks the current health and toggles the bonus.
        /// </summary>
        private void RefreshFury()
        {
            var ph = ServiceLocator.Get<PlayerHealth>();
            if (ph == null) return;

            bool furyCharmEquipped = CharmManager.Instance != null &&
                CharmManager.Instance.HasCharm("FuryOfTheFallen");

            IsFuryActive = furyCharmEquipped && ph.CurrentMasks == 1;

            if (IsFuryActive)
                NailDamageMultiplier *= 2f;
        }

        private void OnMaskCountChanged(int currentMasks)
        {
            // Only need to refresh if FuryOfTheFallen charm is owned.
            if (CharmManager.Instance != null && CharmManager.Instance.HasCharm("FuryOfTheFallen"))
                RefreshFury();
        }
    }
}
