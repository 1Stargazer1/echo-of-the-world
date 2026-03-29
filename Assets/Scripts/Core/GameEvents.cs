using System;
using UnityEngine;

namespace Core
{
    /// <summary>
    /// Centralised static event bus for decoupled game-wide communication.
    /// Subscribe to the static C# events to receive notifications.
    /// Call the matching <c>Raise*</c> method to dispatch an event — never invoke the delegate directly.
    /// </summary>
    /// <remarks>
    /// Deliberately uses C# events rather than UnityEvent so that cross-assembly subscriptions
    /// require no serialized references and benefit from full compile-time type safety.
    /// All Raise* methods are null-safe; no need to check for subscribers before calling.
    /// </remarks>
    public static class GameEvents
    {
        // ── Player ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Raised when the player's health reaches zero.
        /// <c>deathPosition</c> is the world-space location of death (used by geo ghost system, etc.).
        /// </summary>
        public static event Action<Vector3> OnPlayerDeath;

        /// <summary>
        /// Raised when the player has been repositioned to a respawn point after a death.
        /// <c>position</c> is the world-space spawn location.
        /// </summary>
        public static event Action<Vector2> OnPlayerRespawn;

        // ── Bosses ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Raised when a boss enemy is fully defeated.
        /// <c>bossID</c> is the stable, scene-unique identifier (e.g. "FalseKnight").
        /// </summary>
        public static event Action<string> OnBossDeath;

        // ── Abilities ───────────────────────────────────────────────────────────

        /// <summary>
        /// Raised when the player permanently gains a new movement or combat ability.
        /// <c>abilityID</c> matches the key stored in AbilityManager (e.g. "Dash", "WallJump").
        /// </summary>
        public static event Action<string> OnAbilityUnlocked;

        // ── Currency ────────────────────────────────────────────────────────────

        /// <summary>
        /// Raised whenever the player's geo balance changes.
        /// <c>amount</c> is the signed delta; <c>total</c> is the new running total.
        /// Subscribe to this for full change information.
        /// </summary>
        public static event Action<int, int> OnGeoChanged;

        /// <summary>Raised when the geo ghost is permanently destroyed on a second death.</summary>
        public static event Action OnGeoGhostLost;

        /// <summary>
        /// Raised when the player recovers their geo ghost.
        /// <c>amount</c> is the geo returned to the player.
        /// </summary>
        public static event Action<int> OnGeoGhostRecovered;

        // ── Vitals ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Raised when the player's filled mask (health) count changes.
        /// <c>current</c> is filled masks; <c>max</c> is total capacity.
        /// </summary>
        public static event Action<int, int> OnMaskChanged;

        /// <summary>
        /// Raised when the player's current mask count changes.
        /// <c>currentMasks</c> is the new filled count. Used by stat modifiers (e.g. FuryOfTheFallen).
        /// </summary>
        public static event Action<int> OnMaskCountChanged;

        /// <summary>
        /// Raised when a mask shard is collected.
        /// <c>totalShardsCollected</c> is the cumulative shard count.
        /// </summary>
        public static event Action<int> OnMaskShardCollected;

        /// <summary>
        /// Raised when enough mask shards have been collected to form a new full mask.
        /// <c>newMaxMasks</c> is the updated maximum mask count, or –1 on error.
        /// </summary>
        public static event Action<int> OnMaskUpgraded;

        /// <summary>
        /// Raised when the player's soul (spell resource) changes.
        /// <c>current</c> is current soul; <c>max</c> is maximum soul capacity.
        /// </summary>
        public static event Action<int, int> OnSoulChanged;

        /// <summary>
        /// Raised when a vessel fragment is collected.
        /// <c>totalFragments</c> is the cumulative fragment count.
        /// </summary>
        public static event Action<int> OnVesselFragmentCollected;

        /// <summary>
        /// Raised when enough vessel fragments have been collected to form a new vessel.
        /// <c>newMaxSoul</c> is the updated maximum soul capacity, or –1 on error.
        /// </summary>
        public static event Action<int> OnVesselUpgraded;

        // ── Rooms / Scenes ──────────────────────────────────────────────────────

        /// <summary>
        /// Raised after a new room scene has fully loaded and the player has been placed at the entry point.
        /// <c>roomID</c> is the scene name.
        /// </summary>
        public static event Action<string> OnRoomLoaded;

        /// <summary>
        /// Raised to request a scene transition. Handled by <see cref="GameManager"/>.
        /// <c>targetScene</c> is the scene name; <c>entryPoint</c> is the entry point ID within that scene.
        /// </summary>
        public static event Action<string, string> OnSceneTransition;

        // ── Dialogue ────────────────────────────────────────────────────────────

        /// <summary>Raised immediately before a dialogue sequence begins (disables gameplay input).</summary>
        public static event Action OnDialogueStart;

        /// <summary>Raised immediately after a dialogue sequence ends (re-enables gameplay input).</summary>
        public static event Action OnDialogueEnd;

        // ── Checkpoints ─────────────────────────────────────────────────────────

        /// <summary>
        /// Raised when the player rests at a bench/checkpoint, triggering an auto-save.
        /// <c>benchID</c> is the stable identifier of the bench (e.g. "Bench_Crossroads_01").
        /// </summary>
        public static event Action<string> OnCheckpointActivated;

        // ── Charms ──────────────────────────────────────────────────────────────

        /// <summary>Raised when the player permanently acquires ownership of a charm.</summary>
        public static event Action<string> OnCharmAdded;

        /// <summary>Raised when a charm is placed into an equipped slot.</summary>
        public static event Action<string> OnCharmEquipped;

        /// <summary>Raised when a charm is removed from an equipped slot.</summary>
        public static event Action<string> OnCharmUnequipped;

        /// <summary>Raised when a fragile charm breaks (e.g. on death while overcharmed).</summary>
        public static event Action<string> OnCharmBroken;

        /// <summary>
        /// Raised when the overcharmed state changes.
        /// <c>isOvercharmed</c> is true when equipped notch cost exceeds available notches.
        /// </summary>
        public static event Action<bool> OnOvercharmedChanged;

        /// <summary>
        /// Raised when the player's notch count or availability changes.
        /// <c>maxNotches</c> is the total capacity; <c>availableNotches</c> is the unspent count.
        /// </summary>
        public static event Action<int, int> OnNotchesChanged;

        /// <summary>
        /// Raised when a notch upgrade container is consumed.
        /// <c>upgradeID</c> is the stable ID of the upgrade object.
        /// </summary>
        public static event Action<string> OnNotchUpgradeCollected;

        // ── Enemies ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Raised when any enemy dies.
        /// <c>enemyID</c> is the enemy's type key; <c>position</c> is the world-space death location.
        /// </summary>
        public static event Action<string, Vector2> OnEnemyDied;

        // ── Items ───────────────────────────────────────────────────────────────

        /// <summary>
        /// Raised when the player picks up a persistent item (mask shard, pale ore, etc.).
        /// <c>itemID</c> is the stable item key stored in the inventory system.
        /// </summary>
        public static event Action<string> OnItemCollected;

        // ── Shop ────────────────────────────────────────────────────────────────

        /// <summary>
        /// Raised when a shop NPC's inventory is opened.
        /// <c>npcID</c> is the NPC's stable ID; <c>shopName</c> is the display name.
        /// </summary>
        public static event Action<string, string> OnShopOpened;

        /// <summary>
        /// Raised when the player completes a purchase.
        /// <c>itemID</c> is the purchased item; <c>geoCost</c> is the price paid.
        /// </summary>
        public static event Action<string, int> OnItemPurchased;

        /// <summary>Raised when a shop grants a key item to the player for free (e.g. quest reward).</summary>
        public static event Action<string> OnKeyItemGranted;

        // ── Raise helpers ─────────────────────────────────────────────────────────

        /// <inheritdoc cref="OnPlayerDeath"/>
        public static void RaisePlayerDeath(Vector3 deathPosition) => OnPlayerDeath?.Invoke(deathPosition);

        /// <inheritdoc cref="OnPlayerRespawn"/>
        public static void RaisePlayerRespawn(Vector2 position) => OnPlayerRespawn?.Invoke(position);

        /// <inheritdoc cref="OnBossDeath"/>
        public static void RaiseBossDeath(string bossID) => OnBossDeath?.Invoke(bossID);

        /// <inheritdoc cref="OnAbilityUnlocked"/>
        public static void RaiseAbilityUnlocked(string abilityID) => OnAbilityUnlocked?.Invoke(abilityID);

        /// <inheritdoc cref="OnGeoChanged"/>
        public static void RaiseGeoChanged(int amount, int total) => OnGeoChanged?.Invoke(amount, total);

        /// <summary>
        /// Convenience overload for callers that only track the running total.
        /// Fires <see cref="OnGeoChanged"/> with <c>amount = 0</c>.
        /// </summary>
        public static void RaiseGeoChanged(int total) => OnGeoChanged?.Invoke(0, total);

        /// <inheritdoc cref="OnGeoGhostLost"/>
        public static void RaiseGeoGhostLost() => OnGeoGhostLost?.Invoke();

        /// <inheritdoc cref="OnGeoGhostRecovered"/>
        public static void RaiseGeoGhostRecovered(int amount) => OnGeoGhostRecovered?.Invoke(amount);

        /// <inheritdoc cref="OnMaskChanged"/>
        public static void RaiseMaskChanged(int current, int max)
        {
            OnMaskChanged?.Invoke(current, max);
            OnMaskCountChanged?.Invoke(current); // Keep both events in sync.
        }

        /// <inheritdoc cref="OnMaskCountChanged"/>
        public static void RaiseMaskCountChanged(int currentMasks) => OnMaskCountChanged?.Invoke(currentMasks);

        /// <inheritdoc cref="OnMaskShardCollected"/>
        public static void RaiseMaskShardCollected(int totalShards) => OnMaskShardCollected?.Invoke(totalShards);

        /// <inheritdoc cref="OnMaskUpgraded"/>
        public static void RaiseMaskUpgraded(int newMaxMasks) => OnMaskUpgraded?.Invoke(newMaxMasks);

        /// <inheritdoc cref="OnSoulChanged"/>
        public static void RaiseSoulChanged(int current, int max) => OnSoulChanged?.Invoke(current, max);

        /// <inheritdoc cref="OnVesselFragmentCollected"/>
        public static void RaiseVesselFragmentCollected(int totalFragments)
            => OnVesselFragmentCollected?.Invoke(totalFragments);

        /// <inheritdoc cref="OnVesselUpgraded"/>
        public static void RaiseVesselUpgraded(int newMaxSoul) => OnVesselUpgraded?.Invoke(newMaxSoul);

        /// <inheritdoc cref="OnRoomLoaded"/>
        public static void RaiseRoomLoaded(string roomID) => OnRoomLoaded?.Invoke(roomID);

        /// <inheritdoc cref="OnSceneTransition"/>
        public static void RaiseSceneTransition(string targetScene, string entryPoint)
            => OnSceneTransition?.Invoke(targetScene, entryPoint);

        /// <inheritdoc cref="OnDialogueStart"/>
        public static void RaiseDialogueStart() => OnDialogueStart?.Invoke();

        /// <inheritdoc cref="OnDialogueEnd"/>
        public static void RaiseDialogueEnd() => OnDialogueEnd?.Invoke();

        /// <inheritdoc cref="OnCheckpointActivated"/>
        public static void RaiseCheckpointActivated(string benchID) => OnCheckpointActivated?.Invoke(benchID);

        /// <inheritdoc cref="OnCharmAdded"/>
        public static void RaiseCharmAdded(string charmID) => OnCharmAdded?.Invoke(charmID);

        /// <inheritdoc cref="OnCharmEquipped"/>
        public static void RaiseCharmEquipped(string charmID) => OnCharmEquipped?.Invoke(charmID);

        /// <inheritdoc cref="OnCharmUnequipped"/>
        public static void RaiseCharmUnequipped(string charmID) => OnCharmUnequipped?.Invoke(charmID);

        /// <inheritdoc cref="OnCharmBroken"/>
        public static void RaiseCharmBroken(string charmID) => OnCharmBroken?.Invoke(charmID);

        /// <inheritdoc cref="OnOvercharmedChanged"/>
        public static void RaiseOvercharmedChanged(bool isOvercharmed) => OnOvercharmedChanged?.Invoke(isOvercharmed);

        /// <inheritdoc cref="OnNotchesChanged"/>
        public static void RaiseNotchesChanged(int maxNotches, int available)
            => OnNotchesChanged?.Invoke(maxNotches, available);

        /// <inheritdoc cref="OnNotchUpgradeCollected"/>
        public static void RaiseNotchUpgradeCollected(string upgradeID)
            => OnNotchUpgradeCollected?.Invoke(upgradeID);

        /// <inheritdoc cref="OnEnemyDied"/>
        public static void RaiseEnemyDied(string enemyID, Vector2 position)
            => OnEnemyDied?.Invoke(enemyID, position);

        /// <inheritdoc cref="OnItemCollected"/>
        public static void RaiseItemCollected(string itemID) => OnItemCollected?.Invoke(itemID);

        /// <summary>Fired when the player takes damage (used to cancel heal channeling).</summary>
        public static event System.Action OnPlayerHit;
        public static void RaisePlayerHit() => OnPlayerHit?.Invoke();

        /// <inheritdoc cref="OnShopOpened"/>
        public static void RaiseShopOpened(string npcID, string shopName)
            => OnShopOpened?.Invoke(npcID, shopName);

        /// <inheritdoc cref="OnItemPurchased"/>
        public static void RaiseItemPurchased(string itemID, int geoCost)
            => OnItemPurchased?.Invoke(itemID, geoCost);

        /// <inheritdoc cref="OnKeyItemGranted"/>
        public static void RaiseKeyItemGranted(string itemID) => OnKeyItemGranted?.Invoke(itemID);
    }
}
