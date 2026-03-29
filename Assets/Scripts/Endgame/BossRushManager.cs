using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Core;
using EchoOfTheWorld.Progression;
using World;

namespace Endgame
{
    /// <summary>
    /// Manages the Boss Rush / Pantheon mode: loads boss arenas sequentially,
    /// tracks time and deaths, and awards a rank on completion.
    /// Persisted as a single session — dying sends back to start (no mid-rush saves).
    /// </summary>
    public class BossRushManager : MonoBehaviour
    {
        public static BossRushManager Instance { get; private set; }

        [Header("Boss Rush Sequence")]
        [Tooltip("Ordered list of boss scene names to load during the rush.")]
        [SerializeField] private List<string> bossSceneOrder = new List<string>
        {
            "Boss_HollowWarden",
            "Boss_Crystalwing",
            "Boss_TideSovereign",
            "Boss_MireWitch",
            "Boss_AbyssalColossus",
            "Boss_SpireKnight",
            "Boss_CorrodedServant",
            "Boss_FrostGolem",
            "Boss_CinderEmperor",
            "Boss_EchoWraith",
            "Boss_UnfinishedKing"
        };

        [Header("Rewards")]
        [SerializeField] private string completionFlag    = "boss_rush_completed";
        [SerializeField] private string perfectFlag       = "boss_rush_perfect";
        [SerializeField] private int    geoRewardBase     = 500;
        [SerializeField] private int    geoRewardPerBoss  = 100;

        // ── Runtime state ─────────────────────────────────────────────────────────

        private int   _currentBossIndex;
        private int   _deathCount;
        private float _elapsedTime;
        private bool  _isRunning;
        private bool  _isPaused;

        public int   CurrentBossIndex => _currentBossIndex;
        public int   TotalBosses      => bossSceneOrder.Count;
        public int   DeathCount       => _deathCount;
        public float ElapsedTime      => _elapsedTime;
        public bool  IsRunning        => _isRunning;

        // ── Events ────────────────────────────────────────────────────────────────

        public static event System.Action<int, int>  OnBossIndexChanged;  // (current, total)
        public static event System.Action<RushRank>  OnRushCompleted;
        public static event System.Action            OnRushFailed;

        // ── Unity lifecycle ───────────────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()  => GameEvents.OnBossDeath   += HandleBossDeath;
        private void OnDisable() => GameEvents.OnBossDeath   -= HandleBossDeath;

        private void Update()
        {
            if (_isRunning && !_isPaused)
                _elapsedTime += Time.deltaTime;
        }

        // ── Public API ────────────────────────────────────────────────────────────

        public void StartRush()
        {
            _currentBossIndex = 0;
            _deathCount       = 0;
            _elapsedTime      = 0f;
            _isRunning        = true;
            LoadCurrentBoss();
        }

        public void RegisterPlayerDeath()
        {
            if (!_isRunning) return;
            _deathCount++;
            // Restart from the beginning (Steel Soul style for Pantheon)
            StartRush();
        }

        public void SetPaused(bool paused) => _isPaused = paused;

        // ── Internal ──────────────────────────────────────────────────────────────

        private void HandleBossDeath(string bossID)
        {
            if (!_isRunning) return;
            _currentBossIndex++;
            OnBossIndexChanged?.Invoke(_currentBossIndex, TotalBosses);

            if (_currentBossIndex >= bossSceneOrder.Count)
            {
                CompleteRush();
            }
            else
            {
                StartCoroutine(TransitionToBoss());
            }
        }

        private IEnumerator TransitionToBoss()
        {
            yield return new WaitForSeconds(2f); // brief pause between fights
            LoadCurrentBoss();
        }

        private void LoadCurrentBoss()
        {
            if (_currentBossIndex >= bossSceneOrder.Count) return;
            var loader = ServiceLocator.Get<SceneLoader>(fallbackToFind: false);
            loader?.LoadRoom(bossSceneOrder[_currentBossIndex], "BossRushEntry");
        }

        private void CompleteRush()
        {
            _isRunning = false;
            var rank = CalculateRank();

            var ws = WorldStateManager.Instance;
            ws?.SetGlobalFlag(completionFlag, true);
            if (_deathCount == 0) ws?.SetGlobalFlag(perfectFlag, true);

            int totalGeo = geoRewardBase + geoRewardPerBoss * TotalBosses;
            if (_deathCount == 0) totalGeo *= 2;
            GeoManager.Instance?.AddGeo(totalGeo);

            OnRushCompleted?.Invoke(rank);
        }

        private RushRank CalculateRank()
        {
            if (_deathCount == 0 && _elapsedTime < 900f) return RushRank.S;
            if (_deathCount == 0)                        return RushRank.A;
            if (_deathCount <= 2)                        return RushRank.B;
            if (_deathCount <= 5)                        return RushRank.C;
            return RushRank.D;
        }
    }

    public enum RushRank { S, A, B, C, D }
}
