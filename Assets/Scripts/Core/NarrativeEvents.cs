using System;

namespace Core
{
    /// <summary>
    /// Static event bus for narrative-specific game events such as bestiary entries,
    /// essence collection, lore discovery, NPC migration, story endings, and grub rescues.
    /// Subscribe to events here to react to narrative milestones without direct coupling
    /// between systems.
    /// </summary>
    /// <remarks>
    /// Follows the same null-safe Raise* pattern as <see cref="GameEvents"/>.
    /// Never invoke the delegates directly — always use the provided Raise* methods.
    /// </remarks>
    public static class NarrativeEvents
    {
        /// <summary>
        /// Raised the first time the player encounters an enemy type, unlocking its bestiary entry.
        /// The parameter is the stable enemy ID string (e.g. <c>"Crawlid"</c>, <c>"Hornet"</c>).
        /// </summary>
        public static event Action<string> OnBestiaryEntryUnlocked;

        /// <summary>
        /// Raised when the player collects essence from any source (warrior dreams, whispering roots, etc.).
        /// Parameters are the stable source ID and the amount of essence collected in this instance.
        /// </summary>
        public static event Action<string, int> OnEssenceCollected;

        /// <summary>
        /// Raised when the player reads a lore tablet, dream inscription, or other lore object.
        /// The parameter is the stable lore object ID (e.g. <c>"LoreTablet_Crossroads_01"</c>).
        /// </summary>
        public static event Action<string> OnLoreRead;

        /// <summary>
        /// Raised when an NPC migrates to a new location (typically to the hub town)
        /// as a result of the player fulfilling a quest condition.
        /// The parameter is the NPC's stable ID (e.g. <c>"Sly"</c>, <c>"Iselda"</c>).
        /// </summary>
        public static event Action<string> OnNPCMigrated;

        /// <summary>
        /// Raised when a game ending cutscene is triggered.
        /// The parameter is the <see cref="EndingType"/> that was activated.
        /// </summary>
        public static event Action<EndingType> OnEndingTriggered;

        /// <summary>
        /// Raised immediately when the player frees a grub from its glass jar.
        /// The parameter is the grub's stable scene-unique ID (e.g. <c>"Grub_Crossroads_01"</c>).
        /// </summary>
        public static event Action<string> OnGrubRescued;

        /// <summary>
        /// Raised when the player claims a reward from the Grubfather based on their rescue count.
        /// The parameter is the total number of grubs rescued at the moment the reward is claimed.
        /// </summary>
        public static event Action<int> OnGrubRewardClaimed;

        // ── Raise helpers ─────────────────────────────────────────────────────────

        /// <summary>
        /// Invokes <see cref="OnBestiaryEntryUnlocked"/> for the specified enemy.
        /// Safe to call with no subscribers.
        /// </summary>
        /// <param name="enemyID">The stable identifier of the enemy whose entry was unlocked.</param>
        public static void RaiseBestiaryEntryUnlocked(string enemyID) =>
            OnBestiaryEntryUnlocked?.Invoke(enemyID);

        /// <summary>
        /// Invokes <see cref="OnEssenceCollected"/> with the source and amount.
        /// Safe to call with no subscribers.
        /// </summary>
        /// <param name="sourceID">The stable identifier of the essence source.</param>
        /// <param name="amount">The amount of essence collected.</param>
        public static void RaiseEssenceCollected(string sourceID, int amount) =>
            OnEssenceCollected?.Invoke(sourceID, amount);

        /// <summary>
        /// Invokes <see cref="OnLoreRead"/> for the specified lore object.
        /// Safe to call with no subscribers.
        /// </summary>
        /// <param name="loreID">The stable identifier of the lore object that was read.</param>
        public static void RaiseLoreRead(string loreID) =>
            OnLoreRead?.Invoke(loreID);

        /// <summary>
        /// Invokes <see cref="OnNPCMigrated"/> for the specified NPC.
        /// Safe to call with no subscribers.
        /// </summary>
        /// <param name="npcID">The stable identifier of the NPC that migrated.</param>
        public static void RaiseNPCMigrated(string npcID) =>
            OnNPCMigrated?.Invoke(npcID);

        /// <summary>
        /// Invokes <see cref="OnEndingTriggered"/> with the specified ending type.
        /// Safe to call with no subscribers.
        /// </summary>
        /// <param name="type">The <see cref="EndingType"/> of the triggered ending.</param>
        public static void RaiseEndingTriggered(EndingType type) =>
            OnEndingTriggered?.Invoke(type);

        /// <summary>
        /// Invokes <see cref="OnGrubRescued"/> for the specified grub.
        /// Safe to call with no subscribers.
        /// </summary>
        /// <param name="grubID">The stable scene-unique identifier of the rescued grub.</param>
        public static void RaiseGrubRescued(string grubID) =>
            OnGrubRescued?.Invoke(grubID);

        /// <summary>
        /// Invokes <see cref="OnGrubRewardClaimed"/> with the current rescue total.
        /// Safe to call with no subscribers.
        /// </summary>
        /// <param name="totalGrubs">The total number of grubs rescued at the time of the reward claim.</param>
        public static void RaiseGrubRewardClaimed(int totalGrubs) =>
            OnGrubRewardClaimed?.Invoke(totalGrubs);
    }
}
