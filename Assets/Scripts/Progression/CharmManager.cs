using System;
using System.Collections.Generic;
using UnityEngine;
using Core;

namespace EchoOfTheWorld.Progression
{
    /// <summary>
    /// Singleton that manages charm ownership, equipping/unequipping, and overcharming.
    /// Notch count can be upgraded via <see cref="UpgradeMaxNotches"/>.
    ///
    /// Overcharming: the player may equip beyond the notch limit, but <see cref="IsOvercharmed"/>
    /// becomes true, which other systems (PlayerHealth) check to apply the double-damage penalty.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public class CharmManager : MonoBehaviour, ISaveable
    {
        public static CharmManager Instance { get; private set; }

        // ── Inspector ─────────────────────────────────────────────────────────────

        [Header("Charm Database")]
        [Tooltip("Every CharmData asset in the game must be listed here.")]
        [SerializeField] private List<CharmData> _charmDatabase = new List<CharmData>();

        [Header("Starting Notches")]
        [SerializeField] [Range(1, 11)] private int _maxNotches = 3;

        // ── Runtime state ─────────────────────────────────────────────────────────

        private readonly List<CharmData> _ownedCharms     = new List<CharmData>();
        private readonly List<CharmData> _equippedCharms  = new List<CharmData>();
        private int  _usedNotches;
        private bool _isOvercharmed;

        // ── Public API ────────────────────────────────────────────────────────────

        public int  MaxNotches        => _maxNotches;
        public int  UsedNotches       => _usedNotches;
        public int  NotchesAvailable  => _maxNotches - _usedNotches;
        public bool IsOvercharmed     => _isOvercharmed;

        // Aliases used by InventoryScreen
        public int  TotalNotches      => _maxNotches;
        public int  NotchesUsed       => _usedNotches;

        public IReadOnlyList<CharmData> OwnedCharms    => _ownedCharms;
        public IReadOnlyList<CharmData> EquippedCharms => _equippedCharms;

        /// <summary>Returns true if <paramref name="charm"/> is currently equipped.</summary>
        public bool IsEquipped(CharmData charm) => charm != null && charm.isEquipped;

        /// <summary>Equips a charm by its <see cref="CharmData"/> reference.</summary>
        public bool EquipCharm(CharmData charm)   => charm != null && EquipCharm(charm.CharmID);

        /// <summary>Unequips a charm by its <see cref="CharmData"/> reference.</summary>
        public void UnequipCharm(CharmData charm) { if (charm != null) UnequipCharm(charm.CharmID); }

        // ISaveable
        public string SaveID => "CharmManager";

        // ── Unity lifecycle ───────────────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // ── Ownership ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Adds a charm to the owned list (obtained via pickup or purchase).
        /// Silently ignores unknown or already-owned charms.
        /// </summary>
        public void AddCharm(string charmID)
        {
            var charm = FindByID(charmID);
            if (charm == null)
            {
                Debug.LogWarning($"[CharmManager] AddCharm: unknown ID '{charmID}'.");
                return;
            }
            if (_ownedCharms.Contains(charm)) return;

            _ownedCharms.Add(charm);
            GameEvents.RaiseCharmAdded(charmID);
        }

        /// <summary>Returns true if the player owns the charm with the given ID.</summary>
        public bool HasCharm(string charmID)
        {
            return _ownedCharms.Exists(c => string.Equals(c.CharmID, charmID, StringComparison.Ordinal));
        }

        // ── Equipping ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Equips a charm. The player must own it. If notch space is insufficient the
        /// charm is still equipped (overcharming), which sets <see cref="IsOvercharmed"/>.
        /// Returns false if the charm is not owned, already equipped, or is broken.
        /// </summary>
        public bool EquipCharm(string charmID)
        {
            var charm = FindByID(charmID);
            if (charm == null)
            {
                Debug.LogWarning($"[CharmManager] EquipCharm: unknown ID '{charmID}'.");
                return false;
            }
            if (!_ownedCharms.Contains(charm))
            {
                Debug.LogWarning($"[CharmManager] EquipCharm: charm '{charmID}' is not owned.");
                return false;
            }
            if (_equippedCharms.Contains(charm)) return true; // already equipped
            if (charm.isBroken)
            {
                Debug.LogWarning($"[CharmManager] EquipCharm: charm '{charmID}' is broken.");
                return false;
            }

            charm.isEquipped = true;
            _equippedCharms.Add(charm);
            _usedNotches   += charm.NotchCost;
            _isOvercharmed  = _usedNotches > _maxNotches;

            RefreshStatModifier();
            GameEvents.RaiseCharmEquipped(charmID);
            GameEvents.RaiseOvercharmedChanged(_isOvercharmed);
            GameEvents.RaiseNotchesChanged(_maxNotches, NotchesAvailable);
            return true;
        }

        /// <summary>
        /// Unequips a charm. Does nothing if the charm is not currently equipped.
        /// </summary>
        public void UnequipCharm(string charmID)
        {
            var charm = _equippedCharms.Find(c => string.Equals(c.CharmID, charmID, StringComparison.Ordinal));
            if (charm == null) return;

            charm.isEquipped = false;
            _equippedCharms.Remove(charm);
            _usedNotches    = Mathf.Max(0, _usedNotches - charm.NotchCost);
            _isOvercharmed  = _usedNotches > _maxNotches;

            RefreshStatModifier();
            GameEvents.RaiseCharmUnequipped(charmID);
            GameEvents.RaiseOvercharmedChanged(_isOvercharmed);
            GameEvents.RaiseNotchesChanged(_maxNotches, NotchesAvailable);
        }

        // ── Notch upgrades ────────────────────────────────────────────────────────

        /// <summary>Increases the notch limit by <paramref name="amount"/> (default 1).</summary>
        public void UpgradeMaxNotches(int amount = 1)
        {
            _maxNotches    += Mathf.Max(0, amount);
            _isOvercharmed  = _usedNotches > _maxNotches;
            GameEvents.RaiseNotchesChanged(_maxNotches, NotchesAvailable);
            GameEvents.RaiseOvercharmedChanged(_isOvercharmed);
        }

        // ── Charm breakage (Fragile charms) ───────────────────────────────────────

        /// <summary>
        /// Called on player death (by whoever subscribes to OnPlayerDeath).
        /// Breaks all equipped non-unbreakable charms.
        /// </summary>
        public void BreakFragileCharms()
        {
            bool anyBroken = false;
            foreach (var charm in _equippedCharms)
            {
                if (!charm.IsUnbreakable && !charm.isBroken)
                {
                    charm.isBroken = true;
                    anyBroken      = true;
                    GameEvents.RaiseCharmBroken(charm.CharmID);
                }
            }
            if (anyBroken) RefreshStatModifier();
        }

        // ── Effect application ────────────────────────────────────────────────────

        /// <summary>
        /// Applies all equipped charm effects to <paramref name="modifier"/> by
        /// triggering a full recalculation.
        /// </summary>
        public void ApplyCharmEffects(PlayerStatModifier modifier)
        {
            modifier?.RecalculateAll();
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        private CharmData FindByID(string charmID)
        {
            if (string.IsNullOrEmpty(charmID)) return null;
            return _charmDatabase?.Find(c => c != null &&
                string.Equals(c.CharmID, charmID, StringComparison.Ordinal));
        }

        private void RefreshStatModifier()
        {
            var mod = ServiceLocator.Get<PlayerStatModifier>();
            mod?.RecalculateAll();
        }

        // ── ISaveable ─────────────────────────────────────────────────────────────

        public SaveData CaptureState()
        {
            var data = new SaveData();
            data.Set("maxNotches", _maxNotches);
            data.Set("owned",    BuildIDList(_ownedCharms));
            data.Set("equipped", BuildIDList(_equippedCharms));

            // Broken state for fragile charms
            var broken = new System.Text.StringBuilder();
            foreach (var c in _ownedCharms)
            {
                if (c.isBroken)
                {
                    if (broken.Length > 0) broken.Append(',');
                    broken.Append(c.CharmID);
                }
            }
            data.Set("broken", broken.ToString());

            return data;
        }

        public void RestoreState(SaveData data)
        {
            // Clear all runtime state cleanly.
            foreach (var c in _equippedCharms) c.isEquipped = false;
            foreach (var c in _ownedCharms)    c.isBroken   = false;
            _ownedCharms.Clear();
            _equippedCharms.Clear();
            _usedNotches   = 0;
            _isOvercharmed = false;

            _maxNotches = data.Get("maxNotches", 3);

            foreach (var id in SplitIDs(data.Get("owned", "")))
            {
                var charm = FindByID(id);
                if (charm != null && !_ownedCharms.Contains(charm))
                    _ownedCharms.Add(charm);
            }

            // Restore broken flags before re-equipping.
            foreach (var id in SplitIDs(data.Get("broken", "")))
            {
                var charm = FindByID(id);
                if (charm != null) charm.isBroken = true;
            }

            foreach (var id in SplitIDs(data.Get("equipped", "")))
                EquipCharm(id);

            GameEvents.RaiseNotchesChanged(_maxNotches, NotchesAvailable);
        }

        // ── Utility ───────────────────────────────────────────────────────────────

        private static string BuildIDList(List<CharmData> list)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var c in list)
            {
                if (sb.Length > 0) sb.Append(',');
                sb.Append(c.CharmID);
            }
            return sb.ToString();
        }

        private static string[] SplitIDs(string csv)
        {
            if (string.IsNullOrWhiteSpace(csv)) return Array.Empty<string>();
            return csv.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
        }
    }
}
