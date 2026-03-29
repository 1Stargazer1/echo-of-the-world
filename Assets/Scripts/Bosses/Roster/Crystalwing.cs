using System.Collections;
using UnityEngine;

namespace Bosses
{
    /// <summary>
    /// Crystal Caverns boss. Airborne enemy that unlocks the Dash ability.
    /// Uses spread crystal shots, dive bombs, wing blasts, and a phase-2 laser sweep.
    /// </summary>
    public class Crystalwing : BossBase
    {
        private enum CrystalAttack { CrystalShot, WingBlast, DiveBomb, LaserBurst }
        private CrystalAttack _nextAttack;
        private int _attackIndex;

        [SerializeField] private GameObject crystalProjectilePrefab;
        [SerializeField] private GameObject laserPrefab;
        [SerializeField] private float hoverHeight = 5f;
        [SerializeField] private float floatSpeed  = 4f;

        private Vector3 _arenaCenter;

        protected override void Awake()
        {
            base.Awake();
            Rb.gravityScale = 0f;
            _arenaCenter = transform.position;
        }

        protected override void SelectNextAttack()
        {
            bool phase2 = (float)CurrentHealth / data.maxHealth < 0.5f;
            CrystalAttack[] pool = phase2
                ? new[] { CrystalAttack.CrystalShot, CrystalAttack.DiveBomb, CrystalAttack.WingBlast, CrystalAttack.LaserBurst }
                : new[] { CrystalAttack.CrystalShot, CrystalAttack.DiveBomb, CrystalAttack.WingBlast };
            _nextAttack = pool[_attackIndex % pool.Length];
            _attackIndex++;
        }

        protected override IEnumerator PerformAttack()
        {
            switch (_nextAttack)
            {
                case CrystalAttack.CrystalShot:  yield return CrystalShot();   break;
                case CrystalAttack.WingBlast:    yield return WingBlast();      break;
                case CrystalAttack.DiveBomb:     yield return DiveBomb();       break;
                case CrystalAttack.LaserBurst:   yield return LaserBurst();     break;
            }
        }

        protected override IEnumerator IntroSequence()
        {
            // Fly in from above
            Vector3 start = transform.position + Vector3.up * 8f;
            Vector3 end   = _arenaCenter + Vector3.up * hoverHeight;
            transform.position = start;
            Rb.velocity = Vector2.zero;

            float elapsed = 0f;
            while (elapsed < 1.5f)
            {
                elapsed += Time.deltaTime;
                transform.position = Vector3.Lerp(start, end, elapsed / 1.5f);
                yield return null;
            }
            Anim?.SetTrigger("Roar");
            yield return new WaitForSeconds(1f);
            State = BossState.Idle;
            ResetAttackCooldown();
        }

        // ── Attack routines ───────────────────────────────────────────────────────

        private IEnumerator CrystalShot()
        {
            yield return FloatTowardPlayer(0.5f);
            Anim?.SetTrigger("Attack");

            if (crystalProjectilePrefab != null)
            {
                Vector2 baseDir = DirectionToPlayer();
                for (int i = -1; i <= 1; i++)
                {
                    float angle = i * 20f;
                    Vector2 dir = Quaternion.Euler(0, 0, angle) * baseDir;
                    SpawnProjectile(crystalProjectilePrefab, transform.position, dir, 8f, data.maxHealth / 12);
                }
            }
            yield return new WaitForSeconds(0.8f);
        }

        private IEnumerator WingBlast()
        {
            Anim?.SetTrigger("WingBlast");
            yield return new WaitForSeconds(0.5f);

            // AOE around self
            var hits = Physics2D.OverlapCircleAll(transform.position, 4f, Core.LayerMasks.PlayerMask);
            foreach (var hit in hits)
            {
                var health = hit.GetComponent<Player.PlayerHealth>();
                if (health != null)
                {
                    Vector2 knock = (hit.transform.position - transform.position).normalized;
                    health.TakeDamage(new DamageInfo(data.maxHealth / 10, knock, 8f));
                }
            }
            yield return new WaitForSeconds(0.8f);
        }

        private IEnumerator DiveBomb()
        {
            // Fly high
            Vector3 highPos = _arenaCenter + Vector3.up * (hoverHeight + 4f);
            yield return MoveToward(highPos, floatSpeed * 2f, 0.5f);

            Anim?.SetTrigger("DiveBomb");
            yield return new WaitForSeconds(0.3f);

            // Dive straight down
            Vector3 target = _arenaCenter;
            Rb.gravityScale = 0f;
            while (transform.position.y > _arenaCenter.y + 0.5f)
            {
                Rb.velocity = Vector2.down * 20f;
                yield return null;
            }
            Rb.velocity = Vector2.zero;

            // Shockwave
            if (crystalProjectilePrefab != null)
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * 45f;
                    Vector2 dir = Quaternion.Euler(0, 0, angle) * Vector2.right;
                    SpawnProjectile(crystalProjectilePrefab, transform.position, dir, 6f, data.maxHealth / 15);
                }

            yield return new WaitForSeconds(0.6f);
            yield return MoveToward(_arenaCenter + Vector3.up * hoverHeight, floatSpeed, 0.5f);
        }

        private IEnumerator LaserBurst()
        {
            Anim?.SetTrigger("Laser");
            yield return new WaitForSeconds(0.6f);

            if (laserPrefab != null)
            {
                var laser = Instantiate(laserPrefab,
                    _arenaCenter + Vector3.left * 6f + Vector3.down * 1f,
                    Quaternion.identity);

                // Sweep right over 2 seconds
                float elapsed = 0f;
                while (elapsed < 2f)
                {
                    elapsed += Time.deltaTime;
                    float x = Mathf.Lerp(-6f, 6f, elapsed / 2f);
                    laser.transform.position = _arenaCenter + Vector3.right * x + Vector3.down * 1f;
                    yield return null;
                }
                Destroy(laser);
            }
            yield return new WaitForSeconds(0.5f);
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        private IEnumerator FloatTowardPlayer(float duration)
        {
            var p = FindPlayer();
            if (p == null) yield break;
            Vector3 target = new Vector3(p.position.x, p.position.y + hoverHeight, 0f);
            yield return MoveToward(target, floatSpeed, 1f);
        }
    }
}
