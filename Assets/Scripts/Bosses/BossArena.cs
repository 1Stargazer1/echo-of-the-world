using UnityEngine;
using Core;
using Camera;

namespace Bosses
{
    /// <summary>
    /// Seals the boss room on player entry, unlocks it on boss death.
    /// </summary>
    public class BossArena : MonoBehaviour
    {
        [SerializeField] private Collider2D[] arenaExits;
        [SerializeField] private Collider2D arenaBounds;
        [SerializeField] private BossBase boss;

        private bool _isActive;

        private void Awake()
        {
            SetExitsEnabled(false);
            GameEvents.OnBossDeath += OnBossDefeated;
        }

        private void OnDestroy()
        {
            GameEvents.OnBossDeath -= OnBossDefeated;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isActive) return;
            if (!other.CompareTag("Player")) return;
            if (boss == null || boss.IsDead) return;
            ActivateArena();
        }

        private void ActivateArena()
        {
            _isActive = true;
            SetExitsEnabled(true);

            Vector2 center = arenaBounds != null
                ? (Vector2)arenaBounds.bounds.center
                : (Vector2)transform.position;

            ServiceLocator.Get<CameraController>()?.LockToPosition(center, 0.5f);
            boss?.EnterBossRoom();
        }

        private void DeactivateArena()
        {
            SetExitsEnabled(false);
            ServiceLocator.Get<CameraController>()?.UnlockCamera();
            _isActive = false;
        }

        private void SetExitsEnabled(bool enabled)
        {
            if (arenaExits == null) return;
            foreach (var exit in arenaExits)
                if (exit != null) exit.enabled = enabled;
        }

        private void OnBossDefeated(string bossID)
        {
            if (boss != null && boss.Data?.bossID == bossID)
                DeactivateArena();
        }
    }
}
