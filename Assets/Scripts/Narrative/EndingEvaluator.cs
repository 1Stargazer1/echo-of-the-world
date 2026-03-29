using UnityEngine;
using Core;
using World;

namespace Narrative
{
    /// <summary>
    /// Evaluates which game ending the player has earned and triggers the ending scene.
    /// </summary>
    public class EndingEvaluator : MonoBehaviour
    {
        public enum EndingType { Base, True, Secret }

        private const string FLAG_FINAL_BOSS  = "boss_UnfinishedKing_defeated";
        private const string FLAG_TRUE_QUEST  = "quest_EldritchOracle_complete";
        private const string FLAG_DREAM_NAIL  = "ability_DreamNail";
        private const string FLAG_DREAM_BOSS  = "boss_AbsoluteRadiance_defeated";
        private const string FLAG_ALL_BOSSES  = "all_bosses_defeated";
        private const string FLAG_ALL_SHARDS  = "all_mask_shards_collected";

        public EndingType EvaluateEnding()
        {
            if (IsSecretEndingMet()) return EndingType.Secret;
            if (IsTrueEndingMet())   return EndingType.True;
            return EndingType.Base;
        }

        public void TriggerEnding()
        {
            var ending = EvaluateEnding();
            ServiceLocator.Get<SceneLoader>()?.LoadScene("Ending_" + ending.ToString());
        }

        private bool IsSecretEndingMet()
        {
            var ws = WorldStateManager.Instance;
            if (ws == null) return false;

            bool hasEssence = Endgame.DreamEssenceManager.Instance != null
                ? Endgame.DreamEssenceManager.Instance.HasEnoughEssence(
                      Endgame.DreamEssenceManager.Instance.essenceForHiddenRealm)
                : ws.GetGlobalFlag("hidden_realm_unlocked");

            return ws.GetGlobalFlag(FLAG_ALL_BOSSES)
                && ws.GetGlobalFlag(FLAG_DREAM_NAIL)
                && ws.GetGlobalFlag(FLAG_ALL_SHARDS)
                && ws.GetGlobalFlag(FLAG_DREAM_BOSS)
                && hasEssence;
        }

        private bool IsTrueEndingMet()
        {
            var ws = WorldStateManager.Instance;
            if (ws == null) return false;
            return ws.GetGlobalFlag(FLAG_FINAL_BOSS)
                && ws.GetGlobalFlag(FLAG_TRUE_QUEST)
                && ws.GetGlobalFlag(FLAG_DREAM_NAIL);
        }
    }
}
