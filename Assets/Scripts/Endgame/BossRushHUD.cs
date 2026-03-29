using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Core;
using World;
using EchoOfTheWorld.Progression;

namespace Endgame
{
    /// <summary>
    /// Boss Rush HUD overlay: shows current boss count, elapsed time, death counter,
    /// and the transition panel between fights.
    /// </summary>
    public class BossRushHUD : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TMPro.TextMeshProUGUI bossCountText;
        [SerializeField] private TMPro.TextMeshProUGUI timerText;
        [SerializeField] private TMPro.TextMeshProUGUI deathCountText;
        [SerializeField] private GameObject            transitionPanel;
        [SerializeField] private TMPro.TextMeshProUGUI transitionLabel;
        [SerializeField] private GameObject            completionPanel;
        [SerializeField] private TMPro.TextMeshProUGUI rankText;

        private float _elapsed;

        private void OnEnable()
        {
            BossRushManager.OnBossIndexChanged += OnBossIndexChanged;
            BossRushManager.OnRushCompleted    += OnRushCompleted;
            BossRushManager.OnRushFailed       += OnRushFailed;
        }

        private void OnDisable()
        {
            BossRushManager.OnBossIndexChanged -= OnBossIndexChanged;
            BossRushManager.OnRushCompleted    -= OnRushCompleted;
            BossRushManager.OnRushFailed       -= OnRushFailed;
        }

        private void Update()
        {
            var mgr = BossRushManager.Instance;
            if (mgr == null || !mgr.IsRunning) return;

            if (timerText != null)
            {
                var t = System.TimeSpan.FromSeconds(mgr.ElapsedTime);
                timerText.text = $"{t.Minutes:00}:{t.Seconds:00}";
            }
            if (deathCountText != null)
                deathCountText.text = $"Deaths: {mgr.DeathCount}";
        }

        private void OnBossIndexChanged(int current, int total)
        {
            if (bossCountText != null)
                bossCountText.text = $"{current} / {total}";

            if (transitionPanel != null)
                StartCoroutine(ShowTransition($"Boss {current + 1} / {total}"));
        }

        private IEnumerator ShowTransition(string label)
        {
            if (transitionLabel != null) transitionLabel.text = label;
            if (transitionPanel != null) transitionPanel.SetActive(true);
            yield return new WaitForSeconds(2f);
            if (transitionPanel != null) transitionPanel.SetActive(false);
        }

        private void OnRushCompleted(RushRank rank)
        {
            if (completionPanel != null) completionPanel.SetActive(true);
            if (rankText != null) rankText.text = $"RANK: {rank}";
        }

        private void OnRushFailed()
        {
            if (completionPanel != null) completionPanel.SetActive(false);
        }
    }
}
