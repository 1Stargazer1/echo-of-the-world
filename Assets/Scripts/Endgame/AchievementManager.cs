using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Core;
using World;

namespace Endgame
{
    /// <summary>
    /// Tracks local achievement flags (no external SDK dependency).
    /// Achievements are unlocked by listening to GameEvents and WorldStateManager flags.
    /// Call from any system: AchievementManager.Instance.Unlock("ach_id");
    /// </summary>
    public class AchievementManager : Utilities.Singleton<AchievementManager>, ISaveable
    {
        private readonly HashSet<string> _unlocked = new HashSet<string>();

        public static event System.Action<string> OnAchievementUnlocked;

        public bool IsUnlocked(string id) => _unlocked.Contains(id);

        public void Unlock(string id)
        {
            if (_unlocked.Contains(id)) return;
            _unlocked.Add(id);
            Debug.Log($"[Achievement] Unlocked: {id}");
            OnAchievementUnlocked?.Invoke(id);
        }

        // ── Auto-wired achievements (subscribed in OnEnable) ──────────────────

        private void OnEnable()
        {
            GameEvents.OnBossDeath  += HandleBossDeath;
            GameEvents.OnPlayerDeath += HandlePlayerDeath;
            GameEvents.OnGeoChanged  += HandleGeoChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnBossDeath  -= HandleBossDeath;
            GameEvents.OnPlayerDeath -= HandlePlayerDeath;
            GameEvents.OnGeoChanged  -= HandleGeoChanged;
        }

        private void HandleBossDeath(string bossID)
        {
            Unlock($"boss_{bossID}");

            // All 12 main bosses defeated
            if (AllMainBossesDefeated())
                Unlock("ach_all_bosses");
        }

        private void HandlePlayerDeath(Vector3 _)
        {
            Unlock("ach_first_death");
        }

        private void HandleGeoChanged(int delta, int total)
        {
            if (total >= 10000) Unlock("ach_geo_10k");
            if (total >= 50000) Unlock("ach_geo_50k");
        }

        // Full-completion achievements checked externally (e.g. EndingEvaluator)
        public void CheckCompletionAchievements(int maskShards, int vesselFragments, int charms)
        {
            if (maskShards   >= 16)  Unlock("ach_all_mask_shards");
            if (vesselFragments >= 9) Unlock("ach_all_vessels");
            if (charms       >= 40)  Unlock("ach_collector");
        }

        private static readonly string[] MainBossIDs =
        {
            "hollow_warden", "crystalwing", "tide_sovereign", "ashclaw",
            "thornmind", "voidkin_herald", "pale_matriarch", "dusk_revenant",
            "mirrorself", "cathedral_warden", "unfinished_king", "absolute_radiance"
        };

        private bool AllMainBossesDefeated()
        {
            foreach (var id in MainBossIDs)
                if (!WorldStateManager.Instance.GetFlag(id + "_defeated")) return false;
            return true;
        }

        // ── ISaveable ─────────────────────────────────────────────────────────
        public string SaveID => "AchievementManager";

        public object CaptureState()
        {
            return new SaveData { unlocked = new List<string>(_unlocked) };
        }

        public void RestoreState(object state)
        {
            if (state is SaveData sd)
            {
                _unlocked.Clear();
                foreach (var id in sd.unlocked)
                    _unlocked.Add(id);
            }
        }

        [System.Serializable]
        private class SaveData { public List<string> unlocked = new List<string>(); }
    }
}
