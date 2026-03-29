using System.Collections.Generic;
using UnityEngine;

namespace Bosses
{
    /// <summary>
    /// ScriptableObject describing a boss encounter: stats, phases, rewards, and audio.
    /// </summary>
    [CreateAssetMenu(fileName = "NewBossData", menuName = "Hollow/Boss Data")]
    public class BossData : ScriptableObject
    {
        public string bossID;
        public string bossName;
        [TextArea(2, 5)]
        public string bossDescription;

        [Header("Stats")]
        public int maxHealth = 500;
        public int geoDrop = 200;
        public float staggerThreshold = 100f;

        [Header("Reward")]
        [Tooltip("Ability ID granted on death (matched by AbilityManager).")]
        public string abilityUnlockID;

        [Header("Phases")]
        public List<BossPhaseData> phases = new List<BossPhaseData>();

        [Header("Audio")]
        public AudioClip introMusic;
        public AudioClip fightMusic;
        public AudioClip deathMusic;

        [Header("UI")]
        public Sprite bossIcon;
    }
}
