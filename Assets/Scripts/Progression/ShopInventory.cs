using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoOfTheWorld.Progression
{
    /// <summary>Discriminates what kind of object a shop is selling.</summary>
    public enum ShopItemType
    {
        Charm,
        MaskShard,
        VesselFragment,
        Map,
        NotchUpgrade,
        KeyItem,
        Consumable,
    }

    /// <summary>
    /// Describes one entry in a shop's stock.  The struct is deliberately kept small
    /// and serialisation-friendly so it can live in a ScriptableObject list.
    ///
    /// Runtime "sold-out" state is stored in <see cref="ShopNPC"/> save data (not here)
    /// so that different NPCs can independently track their own stocks, and so we never
    /// mutate the ScriptableObject at runtime (which would be a persistent side-effect
    /// in the editor and incorrect in builds).
    /// </summary>
    [Serializable]
    public struct ShopItem
    {
        [Tooltip("Stable unique identifier for this entry (used in save data).")]
        public string itemID;

        [Tooltip("Displayed in the shop UI.")]
        public string displayName;

        [TextArea(2, 4)]
        public string description;

        public ShopItemType itemType;

        [Min(0)]
        public int geoCost;

        [Tooltip("Reference to CharmData if itemType == Charm.")]
        public CharmData charmData;

        [Tooltip("Icon shown in the shop UI.")]
        public Sprite icon;

        [Tooltip("If non-empty, this item only appears once a flag with this ID is " +
                 "set on WorldStateManager (e.g. after defeating a boss).")]
        public string unlockFlag;
    }

    /// <summary>
    /// ScriptableObject that defines all items a particular shop NPC sells.
    /// Does NOT track sold-out state at runtime — that is the responsibility
    /// of <see cref="ShopNPC"/>.
    /// </summary>
    [CreateAssetMenu(
        fileName = "New Shop Inventory",
        menuName  = "EchoOfTheWorld/Progression/Shop Inventory",
        order     = 20)]
    public class ShopInventory : ScriptableObject
    {
        [SerializeField] private List<ShopItem> _items = new List<ShopItem>();

        /// <summary>All items defined in this inventory (read-only).</summary>
        public IReadOnlyList<ShopItem> Items => _items;

        /// <summary>
        /// Returns the item with the given ID, or null if not found.
        /// </summary>
        public ShopItem? FindItem(string itemID)
        {
            foreach (var item in _items)
            {
                if (string.Equals(item.itemID, itemID, StringComparison.Ordinal))
                    return item;
            }
            return null;
        }

        /// <summary>
        /// Returns true if the item's unlock condition is satisfied.
        /// An empty <see cref="ShopItem.unlockFlag"/> means always unlocked.
        /// </summary>
        public bool IsUnlocked(in ShopItem item)
        {
            if (string.IsNullOrEmpty(item.unlockFlag)) return true;
            return WorldStateManager.Instance != null &&
                   WorldStateManager.Instance.IsCollected(item.unlockFlag);
        }

        // ── Validation ────────────────────────────────────────────────────────────

        private void OnValidate()
        {
            // Warn about duplicate IDs in the editor to catch designer mistakes early.
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var item in _items)
            {
                if (string.IsNullOrEmpty(item.itemID)) continue;
                if (!seen.Add(item.itemID))
                    Debug.LogWarning($"[ShopInventory] Duplicate itemID '{item.itemID}' in '{name}'.", this);
            }
        }
    }
}
