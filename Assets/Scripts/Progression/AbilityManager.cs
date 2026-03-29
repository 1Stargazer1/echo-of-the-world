using System;
using System.Collections.Generic;
using UnityEngine;
using Core;
using Core;

namespace Progression
{
    /// <summary>
    /// Singleton <see cref="MonoBehaviour"/> that tracks which abilities the player has
    /// permanently unlocked (e.g. <see cref="AbilityType.Dash"/>,
    /// <see cref="AbilityType.DoubleJump"/>). Ability state is serialised through the
    /// save system via <see cref="Core.ISaveable"/>.
    /// </summary>
    /// <remarks>
    /// Abilities are stored case-insensitively by their string key, which mirrors the
    /// <see cref="AbilityType"/> enum name. Systems that only need to check for a specific
    /// ability can use the <see cref="HasAbility(AbilityType)"/> overload for a
    /// strongly-typed query.
    /// <para>
    /// Register/unregister with <see cref="Core.ServiceLocator"/> is handled automatically
    /// in <c>Awake</c>/<c>OnDestroy</c>. Retrieve this manager elsewhere via
    /// <c>ServiceLocator.Get&lt;AbilityManager&gt;()</c> or <see cref="Instance"/>.
    /// </para>
    /// </remarks>
    [DefaultExecutionOrder(-45)]
    public class AbilityManager : MonoBehaviour, ISaveable
    {
        // ── Singleton ─────────────────────────────────────────────────────────────

        /// <summary>The singleton instance of <see cref="AbilityManager"/>.</summary>
        public static AbilityManager Instance { get; private set; }

        // ── ISaveable ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Stable, globally-unique identifier used by the save system to locate
        /// this component's serialised data.
        /// </summary>
        public string SaveID => "AbilityManager";

        // ── State ─────────────────────────────────────────────────────────────────

        // OrdinalIgnoreCase so "dash" and "Dash" both resolve to the same entry.
        private HashSet<string> unlockedAbilities;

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
            unlockedAbilities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ServiceLocator.Register<AbilityManager>(this);
        }

        private void OnDestroy()
        {
            ServiceLocator.Unregister<AbilityManager>();
            if (Instance == this)
                Instance = null;
        }

        // ── Public API ────────────────────────────────────────────────────────────

        /// <summary>
        /// Returns <c>true</c> if the ability identified by <paramref name="abilityID"/>
        /// has been unlocked. The comparison is case-insensitive.
        /// </summary>
        /// <param name="abilityID">
        /// The ability identifier string. Null or empty always returns <c>false</c>.
        /// </param>
        /// <returns><c>true</c> if the ability is currently unlocked; otherwise <c>false</c>.</returns>
        public bool HasAbility(string abilityID)
        {
            if (string.IsNullOrEmpty(abilityID)) return false;
            return unlockedAbilities.Contains(abilityID);
        }

        /// <summary>
        /// Returns <c>true</c> if the specified <see cref="AbilityType"/> has been unlocked.
        /// Uses <c>type.ToString()</c> for the lookup, matching the enum member name exactly.
        /// </summary>
        /// <param name="type">The ability type to check.</param>
        /// <returns><c>true</c> if the ability is currently unlocked; otherwise <c>false</c>.</returns>
        public bool HasAbility(AbilityType type) => HasAbility(type.ToString());

        /// <summary>
        /// Adds <paramref name="abilityID"/> to the unlocked set and raises
        /// <see cref="Core.GameEvents.OnAbilityUnlocked"/>. If the ability is already
        /// unlocked, or the ID is null/empty, this method is a no-op.
        /// </summary>
        /// <param name="abilityID">The ability identifier string to unlock.</param>
        public void UnlockAbility(string abilityID)
        {
            if (string.IsNullOrEmpty(abilityID)) return;

            // HashSet.Add returns false if the element already exists.
            if (unlockedAbilities.Add(abilityID))
                GameEvents.RaiseAbilityUnlocked(abilityID);
        }

        /// <summary>
        /// Unlocks the specified <see cref="AbilityType"/>.
        /// Delegates to <see cref="UnlockAbility(string)"/> using <c>type.ToString()</c>.
        /// </summary>
        /// <param name="type">The ability type to unlock.</param>
        public void UnlockAbility(AbilityType type) => UnlockAbility(type.ToString());

        /// <summary>
        /// Removes <paramref name="abilityID"/> from the unlocked set.
        /// Safe to call when the ability was not previously unlocked.
        /// No event is raised; callers that need notification should handle it externally.
        /// </summary>
        /// <param name="abilityID">The ability identifier string to lock.</param>
        public void LockAbility(string abilityID)
        {
            if (string.IsNullOrEmpty(abilityID)) return;
            unlockedAbilities.Remove(abilityID);
        }

        /// <summary>
        /// Returns a read-only view of all currently unlocked ability identifier strings.
        /// The collection is live; do not store a reference across frames where abilities
        /// may be added or removed.
        /// </summary>
        /// <returns>A read-only collection of ability ID strings.</returns>
        public IReadOnlyCollection<string> GetAllUnlockedAbilities() => unlockedAbilities;

        // ── ISaveable ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Serialises the current set of unlocked abilities into a <see cref="SaveData"/> DTO.
        /// </summary>
        /// <returns>A <see cref="SaveData"/> snapshot containing all unlocked ability IDs.</returns>
        public object CaptureState()
        {
            return new SaveData { abilities = new List<string>(unlockedAbilities) };
        }

        /// <summary>
        /// Restores the unlocked ability set from a snapshot previously returned by
        /// <see cref="CaptureState"/>. Handles both a direct <see cref="SaveData"/> instance
        /// and a <c>Newtonsoft.Json.Linq.JObject</c> produced when JSON was deserialised
        /// without <c>TypeNameHandling</c>.
        /// </summary>
        /// <param name="state">The state object to restore from.</param>
        public void RestoreState(object state)
        {
            unlockedAbilities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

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
            if (data.abilities == null) return;
            foreach (string id in data.abilities)
            {
                if (!string.IsNullOrEmpty(id))
                    unlockedAbilities.Add(id);
            }
        }

        // ── DTO ───────────────────────────────────────────────────────────────────

        [Serializable]
        private class SaveData
        {
            /// <summary>List of unlocked ability identifier strings.</summary>
            public List<string> abilities;
        }
    }
}
