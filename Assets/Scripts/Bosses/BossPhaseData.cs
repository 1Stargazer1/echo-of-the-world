using System.Collections.Generic;
using UnityEngine;

namespace Bosses
{
    /// <summary>
    /// Defines a discrete boss phase — activated when health drops below a threshold.
    /// </summary>
    [CreateAssetMenu(fileName = "NewBossPhase", menuName = "Hollow/Boss Phase Data")]
    public class BossPhaseData : ScriptableObject
    {
        [Range(0f, 1f)]
        [Tooltip("Phase activates when HP drops below this fraction.")]
        public float healthThresholdPercent = 0.5f;

        public float moveSpeedMultiplier = 1f;
        public float attackCooldownMultiplier = 1f;

        public List<string> availableAttackIDs = new List<string>();

        [Tooltip("If set, music crossfades to this clip on phase entry.")]
        public AudioClip phaseMusic;

        public bool enrageOnEntry;
    }
}
