using System.Collections;
using UnityEngine;
using Core;

namespace World
{
    /// <summary>
    /// The rest bench / checkpoint. Heals the player to full, saves the game, and
    /// becomes the active respawn point.
    /// </summary>
    public class BenchSavePoint : MonoBehaviour, IRoomSaveable
    {
        [SerializeField] private string benchID;
        [SerializeField] private Animator benchAnimator;
        [SerializeField] private float interactRadius = 1.5f;
        [SerializeField] private AudioClip restSound;

        private bool _isActivated;
        private bool _playerNearby;
        private string _roomID;

        public string ObjectID => benchID;

        public void RestoreFromRoomState(RoomState state)
        {
            if (state.GetObjectState(benchID)) SetActivated(false);
        }

        private void Awake()
        {
            var rc = GetComponentInParent<RoomController>();
            _roomID = rc != null ? rc.RoomID : "";

            GameEvents.OnCheckpointActivated += OnOtherCheckpointActivated;
        }

        private void OnDestroy()
        {
            GameEvents.OnCheckpointActivated -= OnOtherCheckpointActivated;
        }

        private void Update()
        {
            if (_playerNearby && UnityEngine.Input.GetKeyDown(KeyCode.E))
                Interact();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player")) _playerNearby = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player")) _playerNearby = false;
        }

        public void Interact()
        {
            SetActivated(true);

            // Heal player to full
            var player = GameObject.FindWithTag("Player");
            if (player != null) player.GetComponent<Player.PlayerHealth>()?.FullHeal();

            // Persist respawn point
            WorldStateManager.Instance?.SetGlobalFlag("lastBench", true);
            WorldStateManager.Instance?.SetGlobalFlag("lastBenchID", false); // flag existence
            WorldStateManager.Instance?.SetRoomObjectState(_roomID, benchID, true);

            // Save
            ServiceLocator.Get<SaveSystem>()?.SaveGame(0);

            if (restSound != null)
                ServiceLocator.Get<AudioManager>()?.PlaySFX(restSound);

            benchAnimator?.SetBool("IsResting", true);

            GameEvents.RaiseCheckpointActivated(benchID);
        }

        private void SetActivated(bool playEffect)
        {
            _isActivated = true;
            benchAnimator?.SetBool("IsActivated", true);
        }

        private void OnOtherCheckpointActivated(string id)
        {
            // Visual-only reset for other benches
            if (id != benchID)
                benchAnimator?.SetBool("IsResting", false);
        }
    }
}
