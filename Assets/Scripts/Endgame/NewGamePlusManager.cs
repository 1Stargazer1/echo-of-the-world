using UnityEngine;
using Core;
using Bosses;

namespace Endgame
{
    /// <summary>
    /// New Game+ mode manager.
    /// After the base ending, offer NG+ which resets the world but scales enemy
    /// stats and rewards from PlayerData-based multipliers. The player keeps all
    /// acquired abilities and charms (Echo of the World convention).
    /// 
    /// Usage: at the post-credits screen, call NewGamePlusManager.Instance.StartNewGamePlus()
    /// </summary>
    public class NewGamePlusManager : Utilities.Singleton<NewGamePlusManager>, ISaveable
    {
        [Header("Scaling per NG+ cycle")]
        [Tooltip("Enemy max-HP multiplier added per NG+ cycle (e.g. 0.25 = +25% per run)")]
        public float hpScalePerCycle = 0.25f;

        [Tooltip("Enemy damage multiplier added per NG+ cycle")]
        public float dmgScalePerCycle = 0.20f;

        [Tooltip("Geo reward multiplier added per NG+ cycle")]
        public float geoScalePerCycle = 0.50f;

        [Tooltip("Maximum NG+ cycles before scaling stops growing")]
        public int maxScaledCycles = 5;

        public int CurrentCycle { get; private set; } = 0;

        // ── Public accessors (read by EnemyData and BossData at spawn) ─────────
        public float EnemyHpMultiplier  => 1f + hpScalePerCycle  * Mathf.Min(CurrentCycle, maxScaledCycles);
        public float EnemyDmgMultiplier => 1f + dmgScalePerCycle * Mathf.Min(CurrentCycle, maxScaledCycles);
        public float GeoMultiplier      => 1f + geoScalePerCycle * Mathf.Min(CurrentCycle, maxScaledCycles);

        public bool IsActive => CurrentCycle > 0;

        // ── Start a new NG+ cycle ─────────────────────────────────────────────
        public void StartNewGamePlus()
        {
            CurrentCycle++;
            Debug.Log($"[NewGamePlus] Starting cycle {CurrentCycle}. " +
                      $"HP×{EnemyHpMultiplier:F2}  DMG×{EnemyDmgMultiplier:F2}  GEO×{GeoMultiplier:F2}");

            // Reset world state flags (bosses respawn, items reset) but keep abilities & charms
            World.WorldStateManager.Instance.ResetWorldForNewGamePlus();

            // Reset mask shards / geo but NOT abilities
            Player.PlayerHealth ph = ServiceLocator.Get<Player.PlayerHealth>(fallbackToFind: false);
            if (ph != null) ph.ResetToBase();

            EchoOfTheWorld.Progression.GeoManager.Instance?.ResetGeo();

            // Load the starting scene
            Core.SceneLoader.Instance?.LoadRoom("Zone_AashrootHollow", "Entry_Start");
        }

        // ── ISaveable ─────────────────────────────────────────────────────────
        public string SaveID => "NewGamePlusManager";

        public object CaptureState() => new SaveData { currentCycle = CurrentCycle };

        public void RestoreState(object state)
        {
            if (state is SaveData sd) CurrentCycle = sd.currentCycle;
        }

        [System.Serializable]
        private class SaveData { public int currentCycle; }
    }
}
