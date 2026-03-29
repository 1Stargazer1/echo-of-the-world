using System;
using System.Collections;
using UnityEngine;

namespace Core
{
    /// <summary>
    /// The high-level state the game can be in at any given moment.
    /// State transitions are managed exclusively by <see cref="GameManager"/>.
    /// </summary>
    public enum GameState
    {
        /// <summary>The game is at the main menu; no gameplay systems are active.</summary>
        MainMenu,
        /// <summary>Normal gameplay is running.</summary>
        Playing,
        /// <summary>The game is paused; <c>Time.timeScale</c> is 0.</summary>
        Paused,
        /// <summary>A cutscene is playing; player input is disabled but time runs normally.</summary>
        Cutscene,
        /// <summary>The player has died; death animation / respawn flow is in progress.</summary>
        Dead,
        /// <summary>A scene or room is loading; gameplay is suspended.</summary>
        Loading
    }

    /// <summary>
    /// Singleton MonoBehaviour that owns the authoritative game state machine.
    /// Persists across scene loads (DontDestroyOnLoad).
    /// Coordinates player death → respawn flow and delegates scene transitions to <see cref="SceneLoader"/>.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        /// <summary>
        /// Fired whenever <see cref="CurrentState"/> changes.
        /// Arguments are (previousState, newState).
        /// </summary>
        public static event Action<GameState, GameState> OnGameStateChanged;

        [Header("Respawn")]
        [SerializeField] private float respawnDelay = 1.5f;

        private GameState _currentState = GameState.MainMenu;
        private GameObject _playerInstance;
        private SaveSystem _saveSystem;
        private SceneLoader _sceneLoader;

        /// <summary>The current high-level game state.</summary>
        public GameState CurrentState => _currentState;

        /// <summary>
        /// The active player GameObject. Registered by the player prefab in its own Awake.
        /// May be null in the main menu.
        /// </summary>
        public GameObject Player => _playerInstance;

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
        }

        private void Start()
        {
            ServiceLocator.TryGet<SaveSystem>(out _saveSystem);
            ServiceLocator.TryGet<SceneLoader>(out _sceneLoader);

            GameEvents.OnPlayerDeath += HandlePlayerDeath;
            GameEvents.OnSceneTransition += HandleSceneTransition;
        }

        private void OnDestroy()
        {
            GameEvents.OnPlayerDeath -= HandlePlayerDeath;
            GameEvents.OnSceneTransition -= HandleSceneTransition;

            if (Instance == this)
                Instance = null;
        }

        // ── State machine ────────────────────────────────────────────────────────

        /// <summary>
        /// Transition to <paramref name="newState"/>. No-ops if already in that state.
        /// Automatically adjusts <c>Time.timeScale</c> when entering/leaving Paused.
        /// Fires <see cref="OnGameStateChanged"/>.
        /// </summary>
        public void SetGameState(GameState newState)
        {
            if (_currentState == newState) return;

            GameState previous = _currentState;
            _currentState = newState;

            switch (newState)
            {
                case GameState.Paused:
                    Time.timeScale = 0f;
                    break;
                case GameState.Playing:
                    Time.timeScale = 1f;
                    break;
                // Loading, Dead, Cutscene, MainMenu: caller is responsible for timeScale if needed.
            }

            OnGameStateChanged?.Invoke(previous, newState);
        }

        /// <summary>Pause the game if currently playing. No-op otherwise.</summary>
        public void PauseGame()
        {
            if (_currentState == GameState.Playing)
                SetGameState(GameState.Paused);
        }

        /// <summary>Resume gameplay if currently paused. No-op otherwise.</summary>
        public void UnpauseGame()
        {
            if (_currentState == GameState.Paused)
                SetGameState(GameState.Playing);
        }

        /// <summary>Toggle between Playing and Paused states.</summary>
        public void TogglePause()
        {
            if (_currentState == GameState.Paused)
                UnpauseGame();
            else if (_currentState == GameState.Playing)
                PauseGame();
        }

        // ── Player registration ──────────────────────────────────────────────────

        /// <summary>
        /// Called by the player prefab in its Awake to give the manager a reference.
        /// </summary>
        public void RegisterPlayer(GameObject player)
        {
            _playerInstance = player;
        }

        /// <summary>Called when the player GameObject is destroyed (e.g. when leaving a scene).</summary>
        public void UnregisterPlayer()
        {
            _playerInstance = null;
        }

        // ── Event handlers ───────────────────────────────────────────────────────

        private void HandlePlayerDeath(Vector3 deathPosition)
        {
            if (_currentState == GameState.Dead) return; // Guard against double-firing.

            SetGameState(GameState.Dead);
            StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            // Unscaled so the wait is not affected by a hypothetical timeScale=0 dead state.
            yield return new WaitForSecondsRealtime(respawnDelay);

            Vector2 respawnPos = Vector2.zero;
            if (_saveSystem != null)
                respawnPos = _saveSystem.GetRespawnPosition();

            // Restore vitals via the event (PlayerStats listens and refills masks).
            GameEvents.RaisePlayerRespawn(respawnPos);
            SetGameState(GameState.Playing);
        }

        private void HandleSceneTransition(string targetScene, string entryPoint)
        {
            if (_sceneLoader == null)
                ServiceLocator.TryGet<SceneLoader>(out _sceneLoader);

            _sceneLoader?.LoadRoom(targetScene, entryPoint);
        }
    }
}
