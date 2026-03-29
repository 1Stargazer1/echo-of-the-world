using System;
using UnityEngine;
using Core;

namespace EchoOfTheWorld.Progression
{
    /// <summary>
    /// Singleton MonoBehaviour that manages the Geo (currency) system.
    /// Handles the geo ghost mechanic: on death, geo is held in a ghost object at
    /// the death position. If the player dies again before recovering it, the ghost
    /// (and the geo inside it) is permanently destroyed.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class GeoManager : MonoBehaviour, ISaveable
    {
        public static GeoManager Instance { get; private set; }

        [Header("Ghost Prefab")]
        [SerializeField] private GeoGhost _geoGhostPrefab;

        [Header("Starting Currency")]
        [SerializeField] private int _startingGeo = 0;

        private int _currentGeo;
        private int _deathGeoAmount;
        private Vector3 _deathPosition;
        private bool _hasGeoGhost;
        private GeoGhost _activeGeoGhost;

        // ── Public API ────────────────────────────────────────────────────────────

        public int CurrentGeo => _currentGeo;
        public bool HasGeoGhost => _hasGeoGhost;

        // ISaveable
        public string SaveID => "GeoManager";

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
            _currentGeo = _startingGeo;
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerDeath += HandlePlayerDeath;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerDeath -= HandlePlayerDeath;
        }

        // ── Geo operations ────────────────────────────────────────────────────────

        /// <summary>Adds geo and broadcasts the change.</summary>
        public void AddGeo(int amount)
        {
            if (amount <= 0) return;
            _currentGeo += amount;
            GameEvents.RaiseGeoChanged(_currentGeo);
        }

        /// <summary>
        /// Attempts to spend geo. Returns false and does nothing if insufficient funds.
        /// </summary>
        public bool SpendGeo(int amount)
        {
            if (!HasGeo(amount)) return false;
            _currentGeo -= amount;
            GameEvents.RaiseGeoChanged(_currentGeo);
            return true;
        }

        /// <summary>Returns true if the player currently holds at least <paramref name="amount"/> geo.</summary>
        public bool HasGeo(int amount) => _currentGeo >= amount;

        // ── Ghost system ──────────────────────────────────────────────────────────

        private void HandlePlayerDeath(Vector3 deathPosition)
        {
            // A second death before recovering the ghost destroys it permanently.
            if (_hasGeoGhost)
            {
                DestroyGhostPermanently();
            }

            _deathGeoAmount = _currentGeo;
            _deathPosition  = deathPosition;

            // Strip the player of their geo (it now lives in the ghost).
            _currentGeo = 0;
            GameEvents.RaiseGeoChanged(_currentGeo);

            if (_deathGeoAmount > 0)
            {
                SpawnGeoGhost(_deathPosition);
            }
        }

        private void SpawnGeoGhost(Vector3 position)
        {
            if (_geoGhostPrefab == null)
            {
                Debug.LogWarning("[GeoManager] GeoGhost prefab not assigned — ghost will not spawn.");
                return;
            }

            _activeGeoGhost = Instantiate(_geoGhostPrefab, position, Quaternion.identity);
            _activeGeoGhost.Initialize(_deathGeoAmount);
            _hasGeoGhost = true;
        }

        private void DestroyGhostPermanently()
        {
            if (_activeGeoGhost != null)
            {
                Destroy(_activeGeoGhost.gameObject);
                _activeGeoGhost = null;
            }
            _hasGeoGhost    = false;
            _deathGeoAmount = 0;
            GameEvents.RaiseGeoGhostLost();
        }

        /// <summary>
        /// Called by <see cref="GeoGhost"/> when the player touches it.
        /// Restores all held geo to the player.
        /// </summary>
        public void RecoverGhostGeo()
        {
            if (!_hasGeoGhost) return;

            int recovered   = _deathGeoAmount;
            _deathGeoAmount = 0;
            _activeGeoGhost = null;
            _hasGeoGhost    = false;

            AddGeo(recovered);
            GameEvents.RaiseGeoGhostRecovered(recovered);
        }

        // ── ISaveable ─────────────────────────────────────────────────────────────

        public SaveData CaptureState()
        {
            var data = new SaveData();
            data.Set("currentGeo",    _currentGeo);
            data.Set("hasGeoGhost",   _hasGeoGhost);
            data.Set("deathGeoAmt",   _deathGeoAmount);
            data.Set("deathPosX",     _deathPosition.x);
            data.Set("deathPosY",     _deathPosition.y);
            return data;
        }

        public void RestoreState(SaveData data)
        {
            _currentGeo     = data.Get("currentGeo",  0);
            _hasGeoGhost    = data.Get("hasGeoGhost", false);
            _deathGeoAmount = data.Get("deathGeoAmt", 0);

            float px = data.Get("deathPosX", 0f);
            float py = data.Get("deathPosY", 0f);
            _deathPosition  = new Vector3(px, py, 0f);

            // Broadcast restored amount to UI etc.
            GameEvents.RaiseGeoChanged(_currentGeo);

            // Re-spawn ghost if one was active when we saved.
            if (_hasGeoGhost && _deathGeoAmount > 0)
            {
                SpawnGeoGhost(_deathPosition);
            }
        }

        /// <summary>Wipe geo for New Game+ start (player keeps zero geo fresh run).</summary>
        public void ResetGeo()
        {
            _currentGeo     = 0;
            _hasGeoGhost    = false;
            _deathGeoAmount = 0;
            GameEvents.RaiseGeoChanged(_currentGeo);
        }
    }
}
