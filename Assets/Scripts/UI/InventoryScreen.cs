using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using EchoOfTheWorld.Progression;
using Core;

namespace UI
{
    /// <summary>
    /// Charm equip screen. Shows owned charms in a grid, handles equipping/unequipping,
    /// and displays notch usage.
    /// </summary>
    public class InventoryScreen : MonoBehaviour
    {
        [SerializeField] private Transform     charmGrid;
        [SerializeField] private GameObject    charmSlotPrefab;
        [SerializeField] private TextMeshProUGUI charmNameText;
        [SerializeField] private TextMeshProUGUI charmDescText;
        [SerializeField] private Image         charmPreviewImage;
        [SerializeField] private Transform     notchBar;
        [SerializeField] private TextMeshProUGUI notchCountText;
        [SerializeField] private Button        equipButton;
        [SerializeField] private TextMeshProUGUI equipButtonText;
        [SerializeField] private Color         overcharmedColor = Color.red;

        private CharmData _selectedCharm;
        private List<GameObject> _charmSlotObjects = new List<GameObject>();

        private void OnEnable() => Refresh();

        public void Refresh()
        {
            var mgr = ServiceLocator.Get<CharmManager>();
            if (mgr == null) return;

            // Rebuild charm grid
            foreach (var go in _charmSlotObjects)
                if (go != null) Destroy(go);
            _charmSlotObjects.Clear();

            foreach (var charm in mgr.OwnedCharms)
            {
                var slot = Instantiate(charmSlotPrefab, charmGrid);
                _charmSlotObjects.Add(slot);

                var img = slot.GetComponentInChildren<Image>();
                if (img != null && charm.CharmIcon != null) img.sprite = charm.CharmIcon;

                // Highlight if equipped
                var outline = slot.GetComponent<Outline>();
                if (outline != null) outline.enabled = mgr.IsEquipped(charm);

                var btn = slot.GetComponent<Button>();
                var c   = charm; // capture for closure
                btn?.onClick.AddListener(() => SelectCharm(c));
            }

            UpdateNotchDisplay(mgr);
        }

        private void SelectCharm(CharmData charm)
        {
            _selectedCharm = charm;
            if (charmNameText    != null) charmNameText.text    = charm.CharmName;
            if (charmDescText    != null) charmDescText.text    = charm.CharmDescription;
            if (charmPreviewImage != null && charm.CharmIcon != null) charmPreviewImage.sprite = charm.CharmIcon;

            var mgr = ServiceLocator.Get<CharmManager>();
            if (mgr == null) return;

            bool equipped = mgr.IsEquipped(charm);
            if (equipButton     != null) equipButton.interactable = true;
            if (equipButtonText != null) equipButtonText.text = equipped ? "Unequip" : "Equip";
        }

        public void OnEquipButton()
        {
            if (_selectedCharm == null) return;
            var mgr = ServiceLocator.Get<CharmManager>();
            if (mgr == null) return;

            if (mgr.IsEquipped(_selectedCharm)) mgr.UnequipCharm(_selectedCharm);
            else                                mgr.EquipCharm(_selectedCharm);

            Refresh();
            SelectCharm(_selectedCharm); // re-select to update button text
        }

        private void UpdateNotchDisplay(CharmManager mgr)
        {
            int used  = mgr.NotchesUsed;
            int total = mgr.TotalNotches;
            if (notchCountText != null) notchCountText.text = $"{used} / {total}";

            bool overcharmed = mgr.IsOvercharmed;
            if (notchBar != null)
            {
                var bg = notchBar.GetComponent<Image>();
                if (bg != null) bg.color = overcharmed ? overcharmedColor : Color.white;
            }
        }
    }
}
