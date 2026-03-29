namespace Core
{
    /// <summary>
    /// Implement this interface on any object that participates in the save/load system.
    /// Objects must register themselves with <see cref="SaveSystem"/> in Awake or OnEnable
    /// and unregister in OnDestroy or OnDisable.
    /// </summary>
    /// <example>
    /// <code>
    /// public class PlayerStats : MonoBehaviour, ISaveable
    /// {
    ///     public string SaveID => "PlayerStats";
    ///
    ///     public SaveData CaptureState()
    ///     {
    ///         var d = new SaveData();
    ///         d.Set("health", _currentHealth);
    ///         d.Set("maxHealth", _maxHealth);
    ///         return d;
    ///     }
    ///
    ///     public void RestoreState(SaveData data)
    ///     {
    ///         _currentHealth = data.Get("health", _maxHealth);
    ///         _maxHealth     = data.Get("maxHealth", 5);
    ///     }
    /// }
    /// </code>
    /// </example>
    public interface ISaveable
    {
        /// <summary>
        /// A globally-unique, stable identifier for this saveable object.
        /// Must remain constant between sessions and builds.
        /// Example: "PlayerStats", "GeoManager", "EnemyRoom01_Crawlid02".
        /// Never use runtime GUIDs or indices that can shift between versions.
        /// </summary>
        string SaveID { get; }

        /// <summary>
        /// Capture the current runtime state into a <see cref="SaveData"/> snapshot.
        /// Use <see cref="SaveData.Set"/> to write each field by a stable string key.
        /// </summary>
        /// <returns>A fully populated <see cref="SaveData"/>. Must not be null.</returns>
        SaveData CaptureState();

        /// <summary>
        /// Restore runtime state from a previously captured <see cref="SaveData"/> snapshot.
        /// Use <see cref="SaveData.Get{T}"/> with a default fallback to read each field.
        /// </summary>
        /// <param name="data">The deserialized snapshot from the save file.</param>
        void RestoreState(SaveData data);
    }
}
