using UnityEngine;

namespace EchoOfTheWorld.Progression
{
    /// <summary>
    /// All discrete effects a charm can provide.
    /// New effects should be added here and handled in <see cref="PlayerStatModifier"/>.
    /// </summary>
    public enum CharmEffectType
    {
        None,

        // ── Nail / Combat ─────────────────────────────────────────────────────────
        LongerNail,             // +nail range / +damage additive
        QuickSlash,             // faster attack animation
        HeavyBlow,              // increased stagger / +damage additive
        NailmastersGlory,       // faster nail arts charge
        FragileStrength,        // +50 % nail damage (breaks on death)
        UnbreakableStrength,    // +50 % nail damage (indestructible)
        SteelSoul,              // no respawn on death (Steel Soul mode)
        MarkOfPride,            // wider nail hitbox
        SharpShadow,            // Mothwing Cloak deals damage

        // ── Soul / Spells ─────────────────────────────────────────────────────────
        GrubsongSoulOnHit,      // gain soul on taking damage
        SoulCatcher,            // +soul per hit
        SoulEater,              // more +soul per hit (stacks with SoulCatcher)
        GrubberflysElegy,       // empties soul vessel but doubles spell damage
        AntiqueVial,            // spell damage multiplier

        // ── Healing ───────────────────────────────────────────────────────────────
        QuickFocus,             // faster Focus / heal
        DeepFocus,              // slow Focus but heals 2 masks
        JonisBlessing,          // replaces first mask with blue shield (no direct healing)

        // ── Movement ─────────────────────────────────────────────────────────────
        SprintMaster,           // +move speed
        Dashmaster,             // faster Mothwing Cloak recharge, downward dash
        BluemothWings,          // extra midair jumps

        // ── Exploration / Utility ────────────────────────────────────────────────
        WaywardCompass,         // show position on map
        ShapeOfUnn,             // rolling form while healing (move while Focusing)
        GatheringSwarm,         // geo automatically drifts toward player
        HeartOfLight,           // extra masks (HP)
        FuryOfTheFallen,        // double nail damage at one mask

        // ── Reactive / Passive ───────────────────────────────────────────────────
        ThornOfAgony,           // damage enemies when player is hit
        GlassySoul,             // double soul from Focus; take double damage
        CareersEnd,             // increased boss stagger / boss damage bonus
        FragileMight,           // nail attack speed + damage (breaks on death alias)
        UnbreakableMight,       // nail attack speed + damage (indestructible alias)
        FragileHeart,           // +2 masks (breaks on death)
        UnbreakableHeart,       // +2 masks (indestructible)
        PaleOre,                // nail upgrade discount (handled by shop)
        HivebloodRegen,         // mask regeneration over time
    }

    /// <summary>
    /// ScriptableObject describing a single charm — its identity, costs, icon,
    /// and the effect it provides. Runtime equip state is tracked separately by
    /// <see cref="CharmManager"/> and stored in the <c>isEquipped</c> field
    /// (which is not serialised to disk on this asset).
    /// </summary>
    [CreateAssetMenu(
        fileName = "New Charm",
        menuName  = "EchoOfTheWorld/Progression/Charm Data",
        order     = 10)]
    public class CharmData : ScriptableObject
    {
        // ── Identity ──────────────────────────────────────────────────────────────

        [Header("Identity")]
        [Tooltip("Unique, stable string identifier used for save data and lookups.")]
        [SerializeField] private string _charmID;

        [SerializeField] private string _charmName;

        [TextArea(2, 5)]
        [SerializeField] private string _charmDescription;

        // ── Costs ─────────────────────────────────────────────────────────────────

        [Header("Costs")]
        [Tooltip("Number of notch slots this charm occupies.")]
        [SerializeField] [Range(1, 5)] private int _notchCost = 1;

        [Tooltip("Price in Geo when purchased from a shop (0 = not sold in shops).")]
        [SerializeField] private int _geoCost = 0;

        // ── Visuals ───────────────────────────────────────────────────────────────

        [Header("Visuals")]
        [SerializeField] private Sprite _charmIcon;

        // ── Effect ────────────────────────────────────────────────────────────────

        [Header("Effect")]
        [SerializeField] private CharmEffectType _effectType = CharmEffectType.None;

        [Tooltip("Generic numeric modifier. Interpretation depends on EffectType.")]
        [SerializeField] private float _effectValue = 0f;

        // ── Durability ────────────────────────────────────────────────────────────

        [Header("Durability")]
        [Tooltip("If false, this charm can break (become unusable) on death.")]
        [SerializeField] private bool _isUnbreakable = true;

        // ── Runtime (not serialised to the asset) ─────────────────────────────────

        /// <summary>Whether this charm is currently equipped. Managed by <see cref="CharmManager"/>.</summary>
        [System.NonSerialized] public bool isEquipped;

        /// <summary>Whether this charm has been broken and is currently unusable.</summary>
        [System.NonSerialized] public bool isBroken;

        // ── Properties ────────────────────────────────────────────────────────────

        public string        CharmID          => _charmID;
        public string        CharmName        => _charmName;
        public string        CharmDescription => _charmDescription;
        public int           NotchCost        => _notchCost;
        public int           GeoCost          => _geoCost;
        public Sprite        CharmIcon        => _charmIcon;
        public CharmEffectType EffectType     => _effectType;
        public float         EffectValue      => _effectValue;
        public bool          IsUnbreakable    => _isUnbreakable;

        // ── Validation ────────────────────────────────────────────────────────────

        private void OnValidate()
        {
            // Default the ID to the asset name so designers don't forget to set it.
            if (string.IsNullOrWhiteSpace(_charmID))
                _charmID = name.Replace(" ", "");
        }
    }
}
