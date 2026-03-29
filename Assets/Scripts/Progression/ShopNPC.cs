using System;
using System.Collections.Generic;
using UnityEngine;
using Core;

namespace EchoOfTheWorld.Progression
{
    /// <summary>
    /// Base MonoBehaviour for all shop NPCs.  Concrete NPCs can inherit and override
    /// the virtual methods to add dialogue, animations, or specialised item granting.
    ///
    /// Sold-out state is persisted via <see cref="ISaveable"/> so a purchased item
    /// stays sold out across scene loads and save/load cycles.
    /// </summary>
    public class ShopNPC : MonoBehaviour, ISaveable
    {
        // ── Inspector ─────────────────────────────────────────────────────────────

        [Header("Shop Identity")]
        [Tooltip("Unique ID for this NPC instance — used in save data.")]
        [SerializeField] protected string _npcID;
        [SerializeField] protected string _shopName = "Shop";

        [Header("Inventory")]
        [SerializeField] protected ShopInventory _inventory;

        [Header("Audio")]
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip   _openShopSound;
        [SerializeField] private AudioClip   _purchaseSound;
        [SerializeField] private AudioClip   _cantAffordSound;
        [SerializeField] private AudioClip   _alreadySoldSound;

        // ── Runtime state ─────────────────────────────────────────────────────────

        // IDs of items permanently sold out at this shop (persisted in save data).
        private readonly HashSet<string> _soldOutIDs = new HashSet<string>(StringComparer.Ordinal);

        // ISaveable
        public virtual string SaveID => $"ShopNPC_{_npcID}";
        public string ShopName => _shopName;

        // ── Unity lifecycle ───────────────────────────────────────────────────────

        protected virtual void Start()
        {
            if (string.IsNullOrEmpty(_npcID))
            {
                _npcID = name;
                Debug.LogWarning($"[ShopNPC] '{name}' has no NPC ID set — using GameObject name.", this);
            }
        }

        // ── Interaction entry point ───────────────────────────────────────────────

        /// <summary>
        /// Called by the interaction system when the player interacts with this NPC.
        /// Override to add dialogue / animation before opening the shop UI.
        /// </summary>
        public virtual void Interact()
        {
            PlaySound(_openShopSound);
            GameEvents.RaiseShopOpened(_npcID, _shopName);
        }

        // ── Stock queries ─────────────────────────────────────────────────────────

        /// <summary>
        /// Returns all items currently visible (unlocked, not sold out) to the player.
        /// </summary>
        public List<ShopItem> GetAvailableItems()
        {
            if (_inventory == null) return new List<ShopItem>();

            var result = new List<ShopItem>(_inventory.Items.Count);
            foreach (var item in _inventory.Items)
            {
                if (!_soldOutIDs.Contains(item.itemID) && _inventory.IsUnlocked(item))
                    result.Add(item);
            }
            return result;
        }

        /// <summary>
        /// Returns true if the player can currently purchase <paramref name="item"/>:
        /// it is in stock, unlocked, and the player has sufficient geo.
        /// </summary>
        public virtual bool CanPurchase(in ShopItem item)
        {
            if (_soldOutIDs.Contains(item.itemID))     return false;
            if (!_inventory.IsUnlocked(item))           return false;
            return GeoManager.Instance != null &&
                   GeoManager.Instance.HasGeo(item.geoCost);
        }

        // ── Purchasing ────────────────────────────────────────────────────────────

        /// <summary>
        /// Attempts to purchase <paramref name="item"/>. Returns true on success.
        /// Handles geo deduction, item granting, and sold-out tracking.
        /// </summary>
        public virtual bool OnItemPurchased(ShopItem item)
        {
            if (_soldOutIDs.Contains(item.itemID))
            {
                PlaySound(_alreadySoldSound);
                return false;
            }

            if (!_inventory.IsUnlocked(item))
                return false;

            if (GeoManager.Instance == null || !GeoManager.Instance.HasGeo(item.geoCost))
            {
                PlaySound(_cantAffordSound);
                return false;
            }

            // Deduct cost first; SpendGeo is atomic (returns false if insufficient).
            if (!GeoManager.Instance.SpendGeo(item.geoCost))
            {
                PlaySound(_cantAffordSound);
                return false;
            }

            // Grant the item to the player.
            GrantItem(item);

            // Mark as sold out for one-off items.
            if (IsOneTimePurchase(item))
                _soldOutIDs.Add(item.itemID);

            PlaySound(_purchaseSound);
            GameEvents.RaiseItemPurchased(item.itemID, item.geoCost);
            return true;
        }

        // ── Item granting ─────────────────────────────────────────────────────────

        /// <summary>
        /// Grants the purchased item to the player. Override to handle custom item types.
        /// </summary>
        protected virtual void GrantItem(ShopItem item)
        {
            switch (item.itemType)
            {
                case ShopItemType.Charm:
                    if (item.charmData != null)
                        CharmManager.Instance?.AddCharm(item.charmData.CharmID);
                    break;

                case ShopItemType.MaskShard:
                    MaskShardManager.Instance?.CollectShard(item.itemID);
                    break;

                case ShopItemType.VesselFragment:
                    VesselFragmentManager.Instance?.CollectFragment(item.itemID);
                    break;

                case ShopItemType.NotchUpgrade:
                    CharmManager.Instance?.UpgradeMaxNotches(1);
                    break;

                case ShopItemType.Map:
                case ShopItemType.KeyItem:
                case ShopItemType.Consumable:
                    // Dispatch a generic event; inventory / map systems subscribe.
                    GameEvents.RaiseKeyItemGranted(item.itemID);
                    break;
            }
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        /// <summary>
        /// Returns true for item types that should be removed from stock after purchase.
        /// Consumables may be re-purchased and are therefore excluded.
        /// </summary>
        protected virtual bool IsOneTimePurchase(in ShopItem item)
        {
            switch (item.itemType)
            {
                case ShopItemType.Consumable:
                    return false;
                default:
                    return true;
            }
        }

        private void PlaySound(AudioClip clip)
        {
            if (_audioSource != null && clip != null)
                _audioSource.PlayOneShot(clip);
        }

        // ── ISaveable ─────────────────────────────────────────────────────────────

        public virtual SaveData CaptureState()
        {
            var data = new SaveData();
            data.Set("soldOut", string.Join(",", _soldOutIDs));
            return data;
        }

        public virtual void RestoreState(SaveData data)
        {
            _soldOutIDs.Clear();
            string csv = data.Get("soldOut", "");
            if (!string.IsNullOrEmpty(csv))
            {
                foreach (var id in csv.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string trimmed = id.Trim();
                    if (!string.IsNullOrEmpty(trimmed))
                        _soldOutIDs.Add(trimmed);
                }
            }
        }
    }
}
