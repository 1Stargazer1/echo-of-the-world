using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Core;
using World;
using EchoOfTheWorld.Progression;
using Bosses;

namespace Endgame
{
    /// <summary>
    /// Dream Boss variant: a harder remixed version of an existing boss.
    /// Requires the player to have the Dream Nail, consumed a Dream Essence token
    /// at a DreamNailInteract in the boss's home room, and enters the dream arena.
    ///
    /// Key differences from the base boss:
    ///   - More aggressive phase transitions (thresholds shifted down)
    ///   - Additional attack patterns injected into each phase
    ///   - 1.5× damage output, 1.3× projectile speed
    ///   - Custom death reward: Dream Essence instead of geo
    /// </summary>
    public class DreamBossBase : BossBase
    {
        [Header("Dream Boss Settings")]
        [Tooltip("Multiplier applied to all attack damage values.")]
        [SerializeField] protected float dreamDamageMultiplier  = 1.5f;
        [Tooltip("Multiplier applied to all projectile speeds.")]
        [SerializeField] protected float dreamSpeedMultiplier   = 1.3f;
        [Tooltip("Amount of Dream Essence awarded on defeat.")]
        [SerializeField] protected int   dreamEssenceReward     = 300;
        [Tooltip("World flag set on dream boss defeat.")]
        [SerializeField] protected string dreamDefeatFlag;

        // ── Override entry ────────────────────────────────────────────────────────

        public override void EnterBossRoom()
        {
            // Check dream-version defeat flag (separate from base boss flag)
            if (!string.IsNullOrEmpty(dreamDefeatFlag) &&
                WorldStateManager.Instance != null &&
                WorldStateManager.Instance.GetGlobalFlag(dreamDefeatFlag))
            {
                return; // already cleared
            }

            base.EnterBossRoom();
        }

        // ── Override death ────────────────────────────────────────────────────────

        protected override IEnumerator DieRoutine()
        {
            // Set dream-specific defeat flag before base runs
            if (!string.IsNullOrEmpty(dreamDefeatFlag))
                WorldStateManager.Instance?.SetGlobalFlag(dreamDefeatFlag, true);

            // Award Dream Essence
            AwardDreamEssence();

            GameEvents.RaiseBossDeath(Data.bossID + "_dream");

            yield return StartCoroutine(base.DieRoutine());
        }

        // ── Helper ────────────────────────────────────────────────────────────────

        private void AwardDreamEssence()
        {
            DreamEssenceManager.Instance?.AddEssence(dreamEssenceReward);
        }

        /// <summary>
        /// Override to inject faster, harder projectiles for dream bosses.
        /// </summary>
        protected override GameObject SpawnProjectile(
            GameObject prefab, Vector3 position, Vector2 direction,
            float speed, int damage)
        {
            return base.SpawnProjectile(
                prefab, position, direction,
                speed  * dreamSpeedMultiplier,
                Mathf.RoundToInt(damage * dreamDamageMultiplier));
        }
    }
}
