using System.Collections.Generic;
using UnityEngine;
using Core;
using World;

namespace Endgame
{
    /// <summary>
    /// Tracks total dream essence collected from dream bosses and essence sources.
    /// Persists via ISaveable. Other systems call AddEssence() and read TotalEssence.
    /// </summary>
    public class DreamEssenceManager : Utilities.Singleton<DreamEssenceManager>, ISaveable
    {
        [Header("Essence Gate Thresholds")]
        [Tooltip("Essence required to access the Hidden Realm (secret ending gate)")]
        public int essenceForHiddenRealm = 1800;

        private int _totalEssence;
        public int TotalEssence => _totalEssence;

        // How much each source gives (tunable per source in its own component).
        // DreamBossBase calls AddEssence(data.essenceReward) on dream boss death.

        public static event System.Action<int, int> OnEssenceChanged; // (added, total)

        public void AddEssence(int amount)
        {
            if (amount <= 0) return;
            _totalEssence += amount;
            Debug.Log($"[DreamEssence] +{amount} essence → total {_totalEssence}");
            OnEssenceChanged?.Invoke(amount, _totalEssence);

            if (_totalEssence >= essenceForHiddenRealm)
                WorldStateManager.Instance.SetFlag("hidden_realm_unlocked", true);
        }

        public bool HasEnoughEssence(int required) => _totalEssence >= required;

        // ── ISaveable ─────────────────────────────────────────────────────────
        public string SaveID => "DreamEssenceManager";

        public object CaptureState() => new SaveData { totalEssence = _totalEssence };

        public void RestoreState(object state)
        {
            if (state is SaveData sd)
                _totalEssence = sd.totalEssence;
        }

        [System.Serializable]
        private class SaveData { public int totalEssence; }
    }
}
