using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Core
{
    /// <summary>
    /// Handles all scene loading and unloading with a black-screen fade transition.
    /// Persists across scene loads (DontDestroyOnLoad).
    /// </summary>
    /// <remarks>
    /// Two loading modes:
    /// <list type="bullet">
    ///   <item><c>LoadRoom</c> — additive load for gameplay rooms; unloads the previous room first.</item>
    ///   <item><c>LoadScene</c> — non-additive for structural scenes (main menu, boot).</item>
    /// </list>
    /// Raises <see cref="GameEvents.OnRoomLoaded"/> after every successful room load.
    /// </remarks>
    public class SceneLoader : MonoBehaviour
    {
        public static SceneLoader Instance { get; private set; }

        /// <summary>The scene name of the currently loaded gameplay room, or null.</summary>
        public static string CurrentRoomScene { get; private set; }

        [Header("Fade")]
        [Tooltip("Duration in seconds for the fade-out and fade-in legs of a transition.")]
        [SerializeField] private float fadeDuration = 0.3f;

        private CanvasGroup _fadeGroup;
        private bool _isTransitioning;

        /// <summary><c>true</c> while a scene transition is in progress.</summary>
        public bool IsTransitioning => _isTransitioning;

        // ── Lifecycle ────────────────────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            BuildFadeCanvas();
            ServiceLocator.Register(this);
        }

        private void BuildFadeCanvas()
        {
            // Root canvas object — kept as a child so DontDestroyOnLoad propagates.
            var canvasGo = new GameObject("SceneLoader_FadeCanvas");
            canvasGo.transform.SetParent(transform, false);
            DontDestroyOnLoad(canvasGo);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32767; // Always on top.

            canvasGo.AddComponent<CanvasScaler>();
            canvasGo.AddComponent<GraphicRaycaster>();

            _fadeGroup = canvasGo.AddComponent<CanvasGroup>();
            _fadeGroup.alpha = 0f;
            _fadeGroup.blocksRaycasts = false;
            _fadeGroup.interactable = false;

            // Full-screen black overlay.
            var overlayGo = new GameObject("Overlay");
            overlayGo.transform.SetParent(canvasGo.transform, false);

            var image = overlayGo.AddComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;

            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        // ── Public API ───────────────────────────────────────────────────────────

        /// <summary>
        /// Additively load <paramref name="sceneName"/>, unloading the previous room if any,
        /// then position the player at the <see cref="EntryPoint"/> with ID <paramref name="entryPointID"/>.
        /// </summary>
        public void LoadRoom(string sceneName, string entryPointID)
        {
            if (_isTransitioning)
            {
                Debug.LogWarning("[SceneLoader] Transition already in progress; ignoring LoadRoom request.");
                return;
            }

            StartCoroutine(LoadRoomRoutine(sceneName, entryPointID));
        }

        /// <summary>
        /// Non-additive scene load for structural scenes (main menu, credits, etc.).
        /// Clears <see cref="CurrentRoomScene"/>.
        /// </summary>
        public void LoadScene(string sceneName)
        {
            if (_isTransitioning)
            {
                Debug.LogWarning("[SceneLoader] Transition already in progress; ignoring LoadScene request.");
                return;
            }

            StartCoroutine(LoadSceneRoutine(sceneName));
        }

        // ── Coroutines ───────────────────────────────────────────────────────────

        private IEnumerator LoadRoomRoutine(string sceneName, string entryPointID)
        {
            _isTransitioning = true;
            GameManager.Instance?.SetGameState(GameState.Loading);

            // Fade to black.
            yield return StartCoroutine(Fade(1f));

            // Unload the previous room.
            if (!string.IsNullOrEmpty(CurrentRoomScene))
            {
                Scene previous = SceneManager.GetSceneByName(CurrentRoomScene);
                if (previous.IsValid() && previous.isLoaded)
                {
                    AsyncOperation unload = SceneManager.UnloadSceneAsync(previous);
                    while (unload != null && !unload.isDone)
                        yield return null;
                }
            }

            // Additive load of the new room.
            AsyncOperation load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            load.allowSceneActivation = true;

            while (!load.isDone)
                yield return null;

            CurrentRoomScene = sceneName;
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(sceneName));

            // Wait one frame so all Awake/Start calls in the new scene have run.
            yield return null;

            PositionPlayerAtEntryPoint(entryPointID);
            GameEvents.RaiseRoomLoaded(sceneName);

            // Fade back in.
            yield return StartCoroutine(Fade(0f));

            GameManager.Instance?.SetGameState(GameState.Playing);
            _isTransitioning = false;
        }

        private IEnumerator LoadSceneRoutine(string sceneName)
        {
            _isTransitioning = true;
            GameManager.Instance?.SetGameState(GameState.Loading);

            yield return StartCoroutine(Fade(1f));

            AsyncOperation load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            load.allowSceneActivation = true;

            while (!load.isDone)
                yield return null;

            CurrentRoomScene = null;

            yield return StartCoroutine(Fade(0f));

            _isTransitioning = false;
        }

        // ── Helpers ──────────────────────────────────────────────────────────────

        private void PositionPlayerAtEntryPoint(string entryPointID)
        {
            if (GameManager.Instance?.Player == null)
                return;

            EntryPoint[] entryPoints = FindObjectsOfType<EntryPoint>();

            foreach (EntryPoint ep in entryPoints)
            {
                if (ep.EntryPointID == entryPointID)
                {
                    GameManager.Instance.Player.transform.position = ep.transform.position;
                    return;
                }
            }

            Debug.LogWarning($"[SceneLoader] No EntryPoint with ID '{entryPointID}' found in scene '{CurrentRoomScene}'. Player not repositioned.");
        }

        private IEnumerator Fade(float targetAlpha)
        {
            if (_fadeGroup == null) yield break;

            float start = _fadeGroup.alpha;
            float elapsed = 0f;

            _fadeGroup.blocksRaycasts = targetAlpha > 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                _fadeGroup.alpha = Mathf.Lerp(start, targetAlpha, elapsed / fadeDuration);
                yield return null;
            }

            _fadeGroup.alpha = targetAlpha;
        }
    }

    // ────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Placed on a GameObject in a room scene to mark a named player spawn point.
    /// Tag the GameObject as "EntryPoint" in the Inspector.
    /// <see cref="SceneLoader"/> searches for these after loading a room.
    /// </summary>
    public class EntryPoint : MonoBehaviour
    {
        [Tooltip("Must match the entryPointID passed to SceneLoader.LoadRoom().")]
        [SerializeField] private string _entryPointID;

        /// <summary>The stable identifier used by <see cref="SceneLoader"/> for lookup.</summary>
        public string EntryPointID => _entryPointID;

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0f, 1f, 0.2f, 0.4f);
            Gizmos.DrawSphere(transform.position, 0.3f);
            UnityEditor.Handles.Label(transform.position + Vector3.up * 0.5f, $"Entry: {_entryPointID}");
        }
#endif
    }
}
