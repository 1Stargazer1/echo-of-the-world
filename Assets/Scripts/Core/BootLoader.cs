using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Core
{
    /// <summary>
    /// Placed in the Bootstrap scene (the first scene Unity loads).
    /// Instantiates and registers all persistent singleton systems in the correct dependency order,
    /// then hands off to the main menu.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Boot order: ServiceLocator (static) → SaveSystem → SceneLoader → GameManager → AudioManager (optional).
    /// </para>
    /// <para>
    /// Protected against double-initialization via a static flag that survives domain reloads in
    /// the editor through <see cref="RuntimeInitializeOnLoadMethod"/>.
    /// </para>
    /// </remarks>
    [DefaultExecutionOrder(-1000)]
    public class BootLoader : MonoBehaviour
    {
        private static bool _hasInitialized;

        [Header("Scenes")]
        [Tooltip("The scene to load after bootstrapping is complete.")]
        [SerializeField] private string mainMenuScene = "MainMenu";

        [Tooltip("Minimum time to display the boot screen before transitioning to the main menu.")]
        [SerializeField] private float minimumBootTime = 0.5f;

        [Header("Prefabs (optional — components created dynamically if null)")]
        [Tooltip("Prefab containing the SaveSystem component. Leave null to auto-create.")]
        [SerializeField] private GameObject saveSystemPrefab;

        [Tooltip("Prefab containing the SceneLoader component. Leave null to auto-create.")]
        [SerializeField] private GameObject sceneLoaderPrefab;

        [Tooltip("Prefab containing the GameManager component. Leave null to auto-create.")]
        [SerializeField] private GameObject gameManagerPrefab;

        [Tooltip("Prefab for AudioManager (or any additional system). Instantiated as-is; the component is responsible for self-registration.")]
        [SerializeField] private GameObject audioManagerPrefab;

        // ── Lifecycle ────────────────────────────────────────────────────────────

        private void Awake()
        {
            if (_hasInitialized)
            {
                // A duplicate BootLoader somehow ended up in the scene — discard it.
                Destroy(gameObject);
                return;
            }

            _hasInitialized = true;
            DontDestroyOnLoad(gameObject);

            StartCoroutine(BootSequence());
        }

        // ── Boot sequence ────────────────────────────────────────────────────────

        private IEnumerator BootSequence()
        {
            float bootStart = Time.realtimeSinceStartup;

            Debug.Log("[BootLoader] Starting boot sequence…");

            // Step 1: ServiceLocator — static class, no instantiation required.
            ServiceLocator.Clear(); // Ensure clean state in case of hot-reload.
            Debug.Log("[BootLoader] ✓ ServiceLocator");
            yield return null;

            // Step 2: SaveSystem
            SaveSystem saveSystem = InitializeSystem<SaveSystem>(saveSystemPrefab, "SaveSystem");
            if (saveSystem == null)
            {
                Debug.LogError("[BootLoader] Failed to initialize SaveSystem. Aborting boot.");
                yield break;
            }
            yield return null;

            // Step 3: SceneLoader
            SceneLoader sceneLoader = InitializeSystem<SceneLoader>(sceneLoaderPrefab, "SceneLoader");
            if (sceneLoader == null)
            {
                Debug.LogError("[BootLoader] Failed to initialize SceneLoader. Aborting boot.");
                yield break;
            }
            yield return null;

            // Step 4: GameManager
            GameManager gameManager = InitializeSystem<GameManager>(gameManagerPrefab, "GameManager");
            if (gameManager == null)
            {
                Debug.LogError("[BootLoader] Failed to initialize GameManager. Aborting boot.");
                yield break;
            }
            yield return null;

            // Step 5: AudioManager — instantiated from prefab only; the component registers itself.
            // No compile-time type dependency so this compiles even before AudioManager is implemented.
            if (audioManagerPrefab != null)
            {
                GameObject audioGo = Instantiate(audioManagerPrefab);
                audioGo.name = "AudioManager";
                DontDestroyOnLoad(audioGo);
                Debug.Log("[BootLoader] ✓ AudioManager (from prefab)");
            }
            else
            {
                Debug.Log("[BootLoader] AudioManager prefab not assigned — skipping.");
            }
            yield return null;

            // Respect the minimum boot display time (for splash screens, etc.).
            float elapsed = Time.realtimeSinceStartup - bootStart;
            if (elapsed < minimumBootTime)
                yield return new WaitForSecondsRealtime(minimumBootTime - elapsed);

            Debug.Log("[BootLoader] Boot sequence complete. Loading main menu…");
            sceneLoader.LoadScene(mainMenuScene);
        }

        // ── Helpers ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Find, or create, a singleton of type <typeparamref name="T"/>.
        /// Priority: (1) already in scene, (2) instantiate from <paramref name="prefab"/>,
        /// (3) create a new GameObject with the component.
        /// Registers the result with <see cref="ServiceLocator"/>.
        /// </summary>
        private T InitializeSystem<T>(GameObject prefab, string label) where T : MonoBehaviour
        {
            // Reuse an already-existing instance (e.g. from a previous hot-reload).
            T existing = FindObjectOfType<T>();
            if (existing != null)
            {
                ServiceLocator.Register(existing);
                Debug.Log($"[BootLoader] ✓ {label} (found existing)");
                return existing;
            }

            T instance;

            if (prefab != null)
            {
                GameObject go = Instantiate(prefab);
                go.name = label;
                instance = go.GetComponent<T>();

                if (instance == null)
                {
                    Debug.LogError($"[BootLoader] Prefab '{prefab.name}' does not contain a {typeof(T).Name} component.");
                    Destroy(go);
                    return null;
                }
            }
            else
            {
                // Auto-create a minimal host GameObject.
                var go = new GameObject(label);
                instance = go.AddComponent<T>();
            }

            DontDestroyOnLoad(instance.gameObject);
            ServiceLocator.Register(instance);
            Debug.Log($"[BootLoader] ✓ {label}");
            return instance;
        }

        // ── Domain reload safety ─────────────────────────────────────────────────

        /// <summary>
        /// Reset the static initialization flag when scripts are recompiled in the editor,
        /// so the boot sequence can run again after a domain reload.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnDomainReload()
        {
            _hasInitialized = false;
        }
    }
}
