using System;
using System.Collections.Generic;
using UnityEngine;
using Core;

namespace World
{
    /// <summary>
    /// Singleton <see cref="MonoBehaviour"/> that maintains a dictionary of named boolean
    /// world-state flags across scene loads (e.g. <c>"boss_defeated_hornet"</c>,
    /// <c>"grub_rescued_crossroads_1"</c>, <c>"npc_migrated_sly"</c>).
    /// State is persisted through the save system via <see cref="Core.ISaveable"/>.
    /// </summary>
    /// <remarks>
    /// Register/unregister is handled automatically in <c>Awake</c>/<c>OnDestroy</c>.
    /// Retrieve this manager from anywhere via
    /// <c>ServiceLocator.Get&lt;WorldStateManager&gt;()</c> or <see cref="Instance"/>.
    /// </remarks>
    [DefaultExecutionOrder(-50)]
    public class WorldStateManager : MonoBehaviour, ISaveable
    {
        // ── Singleton ─────────────────────────────────────────────────────────────

        /// <summary>The singleton instance of <see cref="WorldStateManager"/>.</summary>
        public static WorldStateManager Instance { get; private set; }

        // ── ISaveable ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Stable, globally-unique identifier used by the save system to locate
        /// this component's serialised data.
        /// </summary>
        public string SaveID => "WorldStateManager";

        // ── State ─────────────────────────────────────────────────────────────────

        private Dictionary<string, bool> globalFlags;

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
            globalFlags = new Dictionary<string, bool>(StringComparer.Ordinal);
            ServiceLocator.Register<WorldStateManager>(this);
        }

        private void OnDestroy()
        {
            ServiceLocator.Unregister<WorldStateManager>();
            if (Instance == this)
                Instance = null;
        }

        // ── Public API ────────────────────────────────────────────────────────────

        /// <summary>
        /// Returns the value of the specified flag.
        /// Returns <c>false</c> if <paramref name="key"/> is null, empty, or not yet set.
        /// </summary>
        /// <param name="key">The flag identifier.</param>
        /// <returns>The stored value, or <c>false</c> if absent.</returns>
        public bool GetGlobalFlag(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            return globalFlags.TryGetValue(key, out bool value) && value;
        }

        /// <summary>
        /// Sets the value of the specified flag.
        /// Null or empty <paramref name="key"/> values are silently ignored.
        /// </summary>
        /// <param name="key">The flag identifier.</param>
        /// <param name="value">The boolean value to store.</param>
        public void SetGlobalFlag(string key, bool value)
        {
            if (string.IsNullOrEmpty(key)) return;
            globalFlags[key] = value;
        }

        /// <summary>
        /// Returns <c>true</c> only if <paramref name="key"/> is present in the flag
        /// dictionary, regardless of its value. Use this to distinguish an explicitly
        /// set <c>false</c> from a key that has never been written.
        /// </summary>
        /// <param name="key">The flag identifier.</param>
        /// <returns><c>true</c> if the key exists in the dictionary; otherwise <c>false</c>.</returns>
        public bool HasFlag(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            return globalFlags.ContainsKey(key);
        }

        /// <summary>
        /// Removes the specified flag from the dictionary.
        /// Safe to call if the key does not exist.
        /// </summary>
        /// <param name="key">The flag identifier to remove.</param>
        public void ClearFlag(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            globalFlags.Remove(key);
        }

        // ── ISaveable ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Serialises all flag keys and values into a <see cref="SaveData"/> DTO.
        /// The returned object is safe to pass to Newtonsoft.Json.
        /// </summary>
        /// <returns>A <see cref="SaveData"/> snapshot of the current flag state.</returns>
        public object CaptureState()
        {
            return new SaveData
            {
                keys   = new List<string>(globalFlags.Keys),
                values = new List<bool>(globalFlags.Values)
            };
        }

        /// <summary>
        /// Restores flag state from a snapshot previously returned by <see cref="CaptureState"/>.
        /// Handles both a direct <see cref="SaveData"/> instance and a
        /// <c>Newtonsoft.Json.Linq.JObject</c> produced during JSON deserialisation without
        /// <c>TypeNameHandling</c>.
        /// </summary>
        /// <param name="state">The state object to restore from.</param>
        public void RestoreState(object state)
        {
            globalFlags = new Dictionary<string, bool>(StringComparer.Ordinal);

            if (state is SaveData directData)
            {
                PopulateFromSaveData(directData);
            }
            else if (state is Newtonsoft.Json.Linq.JObject jObj)
            {
                SaveData deserialized = jObj.ToObject<SaveData>();
                if (deserialized != null)
                    PopulateFromSaveData(deserialized);
            }
        }

        // ── Private helpers ───────────────────────────────────────────────────────

        private void PopulateFromSaveData(SaveData data)
        {
            if (data.keys == null || data.values == null) return;

            int count = Mathf.Min(data.keys.Count, data.values.Count);
            for (int i = 0; i < count; i++)
            {
                if (!string.IsNullOrEmpty(data.keys[i]))
                    globalFlags[data.keys[i]] = data.values[i];
            }
        }

        // ── DTO ───────────────────────────────────────────────────────────────────

        [Serializable]
        private class SaveData
        {
            /// <summary>Ordered list of flag keys, parallel to <see cref="values"/>.</summary>
            public List<string> keys;

            /// <summary>Ordered list of flag values, parallel to <see cref="keys"/>.</summary>
            public List<bool> values;
        }

        // ── Room state ────────────────────────────────────────────────────────────

        private Dictionary<string, RoomState> _roomStates = new Dictionary<string, RoomState>();

        public RoomState GetRoomState(string roomID)
        {
            if (!_roomStates.TryGetValue(roomID, out var rs))
            {
                rs = new RoomState(roomID);
                _roomStates[roomID] = rs;
            }
            return rs;
        }

        public void SetRoomObjectState(string roomID, string objectID, bool state) =>
            GetRoomState(roomID).SetObjectState(objectID, state);

        public bool GetRoomObjectState(string roomID, string objectID) =>
            GetRoomState(roomID).GetObjectState(objectID);

        // ── Convenience helpers ───────────────────────────────────────────────────

        /// <summary>Permanently mark an enemy as killed (survives respawn).</summary>
        public void RegisterKill(string enemyID, string roomID = "")
        {
            SetGlobalFlag("kill_" + enemyID, true);
            if (!string.IsNullOrEmpty(roomID))
                GetRoomState(roomID).SetObjectState("kill_" + enemyID, true);
        }

        public bool IsKilled(string enemyID) => GetGlobalFlag("kill_" + enemyID);

        /// <summary>Mark a collectible item as permanently collected.</summary>
        public void MarkCollected(string itemID) => SetGlobalFlag("collected_" + itemID, true);

        public bool IsCollected(string itemID) => GetGlobalFlag("collected_" + itemID);

        /// <summary>
        /// Resets boss/collectible flags for a New Game+ cycle.
        /// Preserves ability flags so the player keeps their kit.
        /// </summary>
        public void ResetWorldForNewGamePlus()
        {
            var keysToRemove = new System.Collections.Generic.List<string>();
            foreach (var key in _globalFlags.Keys)
            {
                // Keep ability flags; reset everything else
                if (!key.StartsWith("ability_"))
                    keysToRemove.Add(key);
            }
            foreach (var key in keysToRemove)
                _globalFlags.Remove(key);

            _roomStates.Clear();
            Debug.Log("[WorldState] World reset for New Game+.");
        }
    }
}
