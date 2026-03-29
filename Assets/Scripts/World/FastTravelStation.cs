using System.Collections.Generic;
using UnityEngine;
using Core;

namespace World
{
    /// <summary>
    /// Fast-travel station (Stag equivalent). Discovered once, then accessible from any
    /// other discovered station. Opens a UI to choose destination.
    /// </summary>
    public class FastTravelStation : MonoBehaviour, IRoomSaveable
    {
        [SerializeField] private string stationID;
        [SerializeField] private string stationDisplayName;
        [SerializeField] private List<string> destinationScenes;
        [SerializeField] private AudioClip arrivalSound;

        private bool _isDiscovered;
        private bool _playerNearby;
        private string _roomID;

        public string ObjectID => stationID;
        public string DisplayName => stationDisplayName;

        private static readonly List<FastTravelStation> _allStations = new List<FastTravelStation>();
        public static IReadOnlyList<FastTravelStation> AllStations => _allStations;

        public void RestoreFromRoomState(RoomState state)
        {
            if (state.GetObjectState(stationID)) Discover(false);
        }

        private void Awake()
        {
            _allStations.Add(this);
            var rc = GetComponentInParent<RoomController>();
            _roomID = rc != null ? rc.RoomID : "";
        }

        private void OnDestroy() => _allStations.Remove(this);

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            _playerNearby = true;
            if (!_isDiscovered) Discover(true);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player")) _playerNearby = false;
        }

        private void Update()
        {
            if (_playerNearby && _isDiscovered && UnityEngine.Input.GetKeyDown(KeyCode.E))
                OpenMenu();
        }

        private void Discover(bool playEffect)
        {
            _isDiscovered = true;
            WorldStateManager.Instance?.SetRoomObjectState(_roomID, stationID, true);
            if (playEffect && arrivalSound != null)
                ServiceLocator.Get<AudioManager>()?.PlaySFX(arrivalSound, transform.position);
            GetComponent<Animator>()?.SetBool("IsActive", true);
        }

        private void OpenMenu()
        {
            // Open the FastTravel UI — it reads AllStations to populate destinations
            ServiceLocator.Get<UI.FastTravelUI>()?.Open(this);
        }

        public void TravelTo(string sceneName)
        {
            ServiceLocator.Get<SceneLoader>()?.LoadRoom(sceneName, "FastTravel");
        }
    }
}
