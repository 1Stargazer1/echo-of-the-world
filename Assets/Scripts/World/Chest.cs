using UnityEngine;
using Core;
using EchoOfTheWorld.Progression;

namespace World
{
    /// <summary>
    /// Openable loot chest. Grants one of: charm, mask shard, vessel fragment, or geo.
    /// State persists so the chest stays open after scene reload.
    /// </summary>
    public class Chest : MonoBehaviour, IRoomSaveable
    {
        public enum ItemType { Charm, MaskShard, VesselFragment, Geo }

        [SerializeField] private string chestID;
        [SerializeField] private ItemType itemType = ItemType.Geo;
        [SerializeField] private string charmID;
        [SerializeField] private int geoAmount = 50;
        [SerializeField] private Animator animator;
        [SerializeField] private AudioClip openSound;

        private bool _isOpened;
        private bool _playerNearby;
        private string _roomID;

        public string ObjectID => chestID;

        public void RestoreFromRoomState(RoomState state)
        {
            if (state.GetObjectState(chestID)) OpenSilent();
        }

        private void Awake()
        {
            var rc = GetComponentInParent<RoomController>();
            _roomID = rc != null ? rc.RoomID : "";
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player")) _playerNearby = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player")) _playerNearby = false;
        }

        private void Update()
        {
            if (_playerNearby && !_isOpened && UnityEngine.Input.GetKeyDown(KeyCode.E))
                Interact();
        }

        public void Interact()
        {
            if (_isOpened) return;
            OpenSilent();
            GrantItem();
            if (openSound != null)
                ServiceLocator.Get<AudioManager>()?.PlaySFX(openSound, transform.position);
            WorldStateManager.Instance?.SetRoomObjectState(_roomID, chestID, true);
        }

        private void OpenSilent()
        {
            _isOpened = true;
            animator?.SetBool("IsOpen", true);
        }

        private void GrantItem()
        {
            switch (itemType)
            {
                case ItemType.MaskShard:
                    ServiceLocator.Get<MaskShardManager>()?.CollectShard();
                    break;
                case ItemType.VesselFragment:
                    ServiceLocator.Get<VesselFragmentManager>()?.CollectFragment();
                    break;
                case ItemType.Geo:
                    GeoManager.Instance?.AddGeo(geoAmount);
                    break;
                case ItemType.Charm:
                    ServiceLocator.Get<CharmManager>()?.UnlockCharm(charmID);
                    break;
            }
            GameEvents.RaiseItemCollected(chestID);
        }
    }
}
