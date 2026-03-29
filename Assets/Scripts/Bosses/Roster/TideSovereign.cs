using System.Collections;
using UnityEngine;

namespace Bosses
{
    /// <summary>
    /// Drowned Depths boss. Flooded arena fight that unlocks the Swim ability.
    /// Uses tentacle slams, current bursts, whirlpools, and homing bubble bombs.
    /// </summary>
    public class TideSovereign : BossBase
    {
        private enum TideAttack { TentacleSlam, CurrentBurst, Whirlpool, BubbleBombs, SpeedSurge }
        private TideAttack _nextAttack;
        private int _attackIndex;

        [SerializeField] private GameObject tentaclePrefab;
        [SerializeField] private GameObject bubblePrefab;
        [SerializeField] private float pullStrength = 10f;

        private Rigidbody2D _playerRb;

        protected override void Awake()
        {
            base.Awake();
            Rb.gravityScale = 0f; // underwater
        }

        protected override void SelectNextAttack()
        {
            bool phase2 = (float)CurrentHealth / data.maxHealth < 0.4f;
            TideAttack[] pool = phase2
                ? new[] { TideAttack.TentacleSlam, TideAttack.CurrentBurst, TideAttack.Whirlpool, TideAttack.BubbleBombs, TideAttack.SpeedSurge }
                : new[] { TideAttack.TentacleSlam, TideAttack.CurrentBurst, TideAttack.Whirlpool, TideAttack.BubbleBombs };
            _nextAttack = pool[_attackIndex % pool.Length];
            _attackIndex++;
        }

        protected override IEnumerator PerformAttack()
        {
            CachePlayerRb();
            switch (_nextAttack)
            {
                case TideAttack.TentacleSlam:  yield return TentacleSlam();  break;
                case TideAttack.CurrentBurst:  yield return CurrentBurst();   break;
                case TideAttack.Whirlpool:     yield return WhirlpoolAttack();break;
                case TideAttack.BubbleBombs:   yield return BubbleBombs();    break;
                case TideAttack.SpeedSurge:    yield return SpeedSurge();     break;
            }
        }

        protected override IEnumerator IntroSequence()
        {
            Anim?.SetTrigger("Rise");
            yield return new WaitForSeconds(1.5f);
            Anim?.SetTrigger("Roar");
            yield return new WaitForSeconds(1f);
            State = BossState.Idle;
            ResetAttackCooldown();
        }

        // ── Attacks ───────────────────────────────────────────────────────────────

        private IEnumerator TentacleSlam()
        {
            var p = FindPlayer();
            if (p == null) yield break;

            float[] offsets = { -1.5f, 0f, 1.5f };
            Anim?.SetTrigger("TentacleWindup");
            yield return new WaitForSeconds(0.4f);

            foreach (float offset in offsets)
            {
                yield return new WaitForSeconds(0.3f);
                // Spawn warning indicator then tentacle
                Vector3 pos = new Vector3(p.position.x + offset, p.position.y, 0f);
                if (tentaclePrefab != null)
                {
                    var t = Instantiate(tentaclePrefab, pos, Quaternion.identity);
                    Destroy(t, 0.6f);
                    // Damage player if in range
                    var health = FindPlayerHealth();
                    if (health != null && Vector2.Distance(pos, p.position) < 0.8f)
                        health.TakeDamage(new DamageInfo(data.maxHealth / 10, Vector2.up, 6f));
                }
            }
            yield return new WaitForSeconds(0.5f);
        }

        private IEnumerator CurrentBurst()
        {
            Anim?.SetTrigger("CurrentBurst");
            yield return new WaitForSeconds(0.3f);

            if (_playerRb != null)
            {
                Vector2 dir = DirectionToPlayer();
                _playerRb.AddForce(dir * pullStrength * 1.5f, ForceMode2D.Impulse);
            }
            yield return new WaitForSeconds(0.8f);
        }

        private IEnumerator WhirlpoolAttack()
        {
            Anim?.SetTrigger("Whirlpool");
            float elapsed = 0f;
            float duration = 3f;
            yield return new WaitForSeconds(0.5f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                // Gradually pull player toward boss center
                if (_playerRb != null)
                {
                    Vector2 toCenter = ((Vector2)transform.position - (Vector2)FindPlayer().position);
                    _playerRb.AddForce(toCenter.normalized * pullStrength * Time.deltaTime, ForceMode2D.Force);
                }
                yield return null;
            }
            yield return new WaitForSeconds(0.3f);
        }

        private IEnumerator BubbleBombs()
        {
            Anim?.SetTrigger("BubbleBomb");
            yield return new WaitForSeconds(0.4f);

            for (int i = 0; i < 3; i++)
            {
                if (bubblePrefab != null)
                {
                    Vector2 offset = new Vector2(Random.Range(-1f, 1f), Random.Range(0f, 1f));
                    var bubble = Instantiate(bubblePrefab, transform.position + (Vector3)offset, Quaternion.identity);
                    // Bubbles are slow homing projectiles
                    var proj = bubble.GetComponent<Projectile>();
                    proj?.Init(DirectionToPlayer(), 2.5f, data.maxHealth / 15);
                }
                yield return new WaitForSeconds(0.25f);
            }
            yield return new WaitForSeconds(0.6f);
        }

        private IEnumerator SpeedSurge()
        {
            // Phase 2 only: rapid sequence of current bursts
            for (int i = 0; i < 3; i++)
            {
                yield return CurrentBurst();
                yield return new WaitForSeconds(0.2f);
            }
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        private void CachePlayerRb()
        {
            if (_playerRb != null) return;
            var p = FindPlayer();
            if (p != null) _playerRb = p.GetComponent<Rigidbody2D>();
        }

        private Player.PlayerHealth FindPlayerHealth()
        {
            var p = FindPlayer();
            return p != null ? p.GetComponent<Player.PlayerHealth>() : null;
        }
    }
}
