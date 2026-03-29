using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Core
{
    // ── File-level save data ──────────────────────────────────────────────────────

    /// <summary>
    /// Lightweight metadata written to each save slot — used to populate the save-select screen
    /// without deserializing the full save.
    /// </summary>
    [Serializable]
    public struct SaveSlot
    {
        /// <summary>ISO-8601 timestamp of when this slot was written.</summary>
        public string timestamp;

        /// <summary>Human-readable zone name at time of save (e.g. "Forgotten Crossroads").</summary>
        public string zoneName;

        /// <summary>Accumulated play-time in seconds at time of save.</summary>
        public float playtime;

        /// <summary>Player's current filled mask count at time of save.</summary>
        public int currentMasks;

        /// <summary>Player's total mask capacity at time of save.</summary>
        public int maxMasks;

        /// <summary>Player's geo balance at time of save.</summary>
        public int geo;

        /// <summary>Stable ID of the last bench the player rested at.</summary>
        public string lastBenchID;

        /// <summary>World-space position the player will respawn at.</summary>
        public SerializableVector2 respawnPosition;
    }

    /// <summary>JSON-serializable substitute for <see cref="Vector2"/> (which is not serializable by Newtonsoft).</summary>
    [Serializable]
    public struct SerializableVector2
    {
        public float x;
        public float y;

        public SerializableVector2(Vector2 v) { x = v.x; y = v.y; }
        public SerializableVector2(float x, float y) { this.x = x; this.y = y; }

        public Vector2 ToVector2() => new Vector2(x, y);

        public static implicit operator Vector2(SerializableVector2 sv) => sv.ToVector2();
        public static implicit operator SerializableVector2(Vector2 v) => new SerializableVector2(v);
    }

    /// <summary>
    /// Complete serialized state of a save slot — one file per slot on disk.
    /// <see cref="moduleData"/> is keyed by <see cref="ISaveable.SaveID"/>.
    /// </summary>
    [Serializable]
    public class GameSaveFile
    {
        public SaveSlot slotInfo;

        /// <summary>
        /// Per-system <see cref="SaveData"/> blobs. Each entry is the snapshot returned by
        /// <see cref="ISaveable.CaptureState"/> for the system with the matching SaveID.
        /// </summary>
        public Dictionary<string, SaveData> moduleData = new Dictionary<string, SaveData>();
    }

    // ── SaveSystem ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Manages serialization of all registered <see cref="ISaveable"/> systems to JSON files
    /// at <c>Application.persistentDataPath/save_slot_{n}.json</c>.
    /// Persists across scene loads (DontDestroyOnLoad).
    /// </summary>
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }

        private readonly List<ISaveable> _saveables = new List<ISaveable>();
        private float _accumulatedPlayTime;
        private int _currentSlot;
        private Vector2 _respawnPosition;
        private string _lastBenchID = string.Empty;

        private static readonly JsonSerializerSettings _jsonSettings = new JsonSerializerSettings
        {
            TypeNameHandling = TypeNameHandling.None,
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Include
        };

        // ── Lifecycle ────────────────────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            ServiceLocator.Register(this);
        }

        private void OnEnable()
        {
            GameEvents.OnCheckpointActivated += HandleCheckpointActivated;
            GameEvents.OnPlayerRespawn += HandlePlayerRespawn;
        }

        private void OnDisable()
        {
            GameEvents.OnCheckpointActivated -= HandleCheckpointActivated;
            GameEvents.OnPlayerRespawn -= HandlePlayerRespawn;
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
                _accumulatedPlayTime += Time.deltaTime;
        }

        // ── ISaveable registration ───────────────────────────────────────────────

        /// <summary>
        /// Register an <see cref="ISaveable"/> so it is included in future save/load operations.
        /// Call from the saveable's <c>Awake</c> or <c>OnEnable</c>.
        /// </summary>
        public void RegisterSaveable(ISaveable saveable)
        {
            if (saveable == null) return;
            if (!_saveables.Contains(saveable))
                _saveables.Add(saveable);
        }

        /// <summary>
        /// Unregister an <see cref="ISaveable"/>. Call from <c>OnDestroy</c> or <c>OnDisable</c>.
        /// </summary>
        public void UnregisterSaveable(ISaveable saveable)
        {
            _saveables.Remove(saveable);
        }

        // ── Save / Load / Delete ─────────────────────────────────────────────────

        /// <summary>
        /// Capture state from all registered <see cref="ISaveable"/> instances and write to
        /// slot <paramref name="slot"/>. Safe to call from the main thread only.
        /// </summary>
        public void SaveGame(int slot)
        {
            var file = new GameSaveFile
            {
                slotInfo = new SaveSlot
                {
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    zoneName = SceneManager.GetActiveScene().name,
                    playtime = _accumulatedPlayTime,
                    currentMasks = 0,   // Overridden by PlayerStats.CaptureState if registered.
                    maxMasks = 0,
                    geo = 0,
                    lastBenchID = _lastBenchID,
                    respawnPosition = new SerializableVector2(_respawnPosition)
                }
            };

            foreach (ISaveable saveable in _saveables)
            {
                try
                {
                    file.moduleData[saveable.SaveID] = saveable.CaptureState();
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[SaveSystem] CaptureState failed for '{saveable.SaveID}': {ex}");
                }
            }

            try
            {
                string json = JsonConvert.SerializeObject(file, _jsonSettings);
                File.WriteAllText(GetSavePath(slot), json);
                _currentSlot = slot;
                Debug.Log($"[SaveSystem] Slot {slot} saved → {GetSavePath(slot)}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Failed to write save file for slot {slot}: {ex}");
            }
        }

        /// <summary>
        /// Deserialize slot <paramref name="slot"/> and distribute state to all registered
        /// <see cref="ISaveable"/> instances.
        /// </summary>
        /// <returns><c>true</c> if the load succeeded.</returns>
        public bool LoadGame(int slot)
        {
            string path = GetSavePath(slot);
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[SaveSystem] No save file found for slot {slot}.");
                return false;
            }

            try
            {
                string json = File.ReadAllText(path);
                GameSaveFile file = JsonConvert.DeserializeObject<GameSaveFile>(json, _jsonSettings);

                if (file == null)
                {
                    Debug.LogError($"[SaveSystem] Deserialization returned null for slot {slot}.");
                    return false;
                }

                _accumulatedPlayTime = file.slotInfo.playtime;
                _lastBenchID = file.slotInfo.lastBenchID ?? string.Empty;
                _respawnPosition = file.slotInfo.respawnPosition.ToVector2();
                _currentSlot = slot;

                foreach (ISaveable saveable in _saveables)
                {
                    if (file.moduleData.TryGetValue(saveable.SaveID, out SaveData data) && data != null)
                    {
                        try
                        {
                            saveable.RestoreState(data);
                        }
                        catch (Exception ex)
                        {
                            Debug.LogError($"[SaveSystem] RestoreState failed for '{saveable.SaveID}': {ex}");
                        }
                    }
                }

                Debug.Log($"[SaveSystem] Slot {slot} loaded successfully.");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Failed to load slot {slot}: {ex}");
                return false;
            }
        }

        /// <summary>Delete the save file for <paramref name="slot"/> if it exists.</summary>
        public void DeleteSave(int slot)
        {
            string path = GetSavePath(slot);
            if (File.Exists(path))
            {
                File.Delete(path);
                Debug.Log($"[SaveSystem] Slot {slot} deleted.");
            }
        }

        /// <summary>Returns <c>true</c> if a save file exists for <paramref name="slot"/>.</summary>
        public bool HasSave(int slot) => File.Exists(GetSavePath(slot));

        /// <summary>
        /// Read only the slot metadata without deserializing module data.
        /// Suitable for populating the save-select UI.
        /// </summary>
        /// <returns>The <see cref="SaveSlot"/> metadata, or <c>null</c> if no save exists.</returns>
        public SaveSlot? GetSaveSlotInfo(int slot)
        {
            string path = GetSavePath(slot);
            if (!File.Exists(path)) return null;

            try
            {
                string json = File.ReadAllText(path);
                GameSaveFile file = JsonConvert.DeserializeObject<GameSaveFile>(json, _jsonSettings);
                return file?.slotInfo;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Failed to read slot info for slot {slot}: {ex.Message}");
                return null;
            }
        }

        // ── Respawn position ─────────────────────────────────────────────────────

        /// <summary>World-space position the player will be placed at after death.</summary>
        public Vector2 GetRespawnPosition() => _respawnPosition;

        /// <summary>Update the cached respawn position (call when the player rests at a bench).</summary>
        public void SetRespawnPosition(Vector2 position) => _respawnPosition = position;

        // ── Properties ───────────────────────────────────────────────────────────

        /// <summary>The slot index that was last saved or loaded.</summary>
        public int CurrentSlot => _currentSlot;

        /// <summary>Stable ID of the last bench the player rested at.</summary>
        public string LastBenchID => _lastBenchID;

        /// <summary>Total accumulated play-time in seconds.</summary>
        public float AccumulatedPlayTime => _accumulatedPlayTime;

        // ── Event handlers ───────────────────────────────────────────────────────

        private void HandleCheckpointActivated(string benchID)
        {
            _lastBenchID = benchID;
            SaveGame(_currentSlot);
        }

        private void HandlePlayerRespawn(Vector2 position)
        {
            _respawnPosition = position;
        }

        // ── Helpers ──────────────────────────────────────────────────────────────

        private static string GetSavePath(int slot) =>
            Path.Combine(Application.persistentDataPath, $"save_slot_{slot}.json");
    }
}
