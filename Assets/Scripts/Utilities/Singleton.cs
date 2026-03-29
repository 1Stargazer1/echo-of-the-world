using UnityEngine;

namespace Utilities
{
    /// <summary>
    /// Generic, persistent MonoBehaviour singleton base class.
    /// Subclass this to create a scene-persistent singleton without boilerplate.
    /// </summary>
    /// <typeparam name="T">The concrete MonoBehaviour type.</typeparam>
    /// <example>
    /// public class AudioManager : Singleton&lt;AudioManager&gt;
    /// {
    ///     // AudioManager.Instance is now available globally.
    /// }
    /// </example>
    /// <remarks>
    /// Override <see cref="PersistAcrossScenes"/> and return <c>false</c> to create a
    /// scene-local singleton that is destroyed on scene load.
    /// Always call <c>base.Awake()</c> when overriding <see cref="Awake"/>.
    /// </remarks>
    public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
    {
        public static T Instance { get; private set; }

        /// <summary>
        /// When <c>true</c> (the default), the GameObject is marked with
        /// <see cref="Object.DontDestroyOnLoad"/> so it persists between scenes.
        /// Override and return <c>false</c> for scene-specific singletons.
        /// </summary>
        protected virtual bool PersistAcrossScenes => true;

        protected virtual void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // A duplicate has been created (e.g. by additive scene loading).
                // Destroy the newcomer so the original persists.
                Debug.LogWarning(
                    $"[Singleton] Duplicate instance of {typeof(T).Name} detected on " +
                    $"'{gameObject.name}'. Destroying the duplicate.");
                Destroy(gameObject);
                return;
            }

            Instance = this as T;

            if (PersistAcrossScenes)
                DontDestroyOnLoad(gameObject);
        }

        protected virtual void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
