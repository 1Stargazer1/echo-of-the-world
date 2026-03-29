using System.Collections.Generic;
using UnityEngine;
using Core;
using World;

namespace Endgame
{
    /// <summary>
    /// Steel Soul Mode — permadeath variant.
    /// When active: dying destroys the save file, geo is never recoverable,
    /// and a Steel Soul flag is set. A separate leaderboard entry is used.
    /// </summary>
    public class SteelSoulManager : MonoBehaviour
    {
        public static SteelSoulManager Instance { get; private set; }

        private const string STEEL_SOUL_FLAG = "mode_steel_soul";
        private const string STEEL_SOUL_DEAD = "mode_steel_soul_dead";

        public bool IsActive  => WorldStateManager.Instance?.GetGlobalFlag(STEEL_SOUL_FLAG) ?? false;
        public bool IsFailed  => WorldStateManager.Instance?.GetGlobalFlag(STEEL_SOUL_DEAD) ?? false;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()  => GameEvents.OnPlayerDeath += OnPlayerDeath;
        private void OnDisable() => GameEvents.OnPlayerDeath -= OnPlayerDeath;

        /// <summary>Enable Steel Soul mode for this save slot.</summary>
        public void Activate()
        {
            WorldStateManager.Instance?.SetGlobalFlag(STEEL_SOUL_FLAG, true);
            Debug.Log("[SteelSoul] Mode activated. One life only.");
        }

        private void OnPlayerDeath(UnityEngine.Vector3 _)
        {
            if (!IsActive) return;
            // Mark run as failed
            WorldStateManager.Instance?.SetGlobalFlag(STEEL_SOUL_DEAD, true);
            // Immediately delete the save slot so it can't be loaded again
            var save = ServiceLocator.Get<SaveSystem>(fallbackToFind: false);
            if (save != null)
            {
                int slot = save.CurrentSlot;
                save.DeleteSave(slot);
                Debug.Log($"[SteelSoul] Run ended. Save slot {slot} deleted.");
            }
            // Load game over screen
            ServiceLocator.Get<SceneLoader>(fallbackToFind: false)?.LoadScene("Scene_SteelSoulDead");
        }
    }
}
