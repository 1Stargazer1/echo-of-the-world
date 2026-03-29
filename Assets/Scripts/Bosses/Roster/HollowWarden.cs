using System.Collections;
using UnityEngine;

namespace Bosses
{
    /// <summary>
    /// Tutorial boss. Melee-focused with a ground slam and charge.
    /// Phase 2 (below 50% HP) adds DoubleSlash and tightens timings.
    /// </summary>
    public class HollowWarden : BossBase
    {
        private enum WardenAttack { BasicSlash, GroundSlam, ChargeRush, DoubleSlash }
        private WardenAttack _nextAttack;
        private int _attackIndex;

        [SerializeField] private BoxCollider2D slashHitbox;
        [SerializeField] private GameObject shockwavePrefab;

        protected override void SelectNextAttack()
        {
            bool phase2 = (float)CurrentHealth / data.maxHealth < 0.5f;
            WardenAttack[] pool = phase2
                ? new[] { WardenAttack.BasicSlash, WardenAttack.GroundSlam, WardenAttack.ChargeRush, WardenAttack.DoubleSlash }
                : new[] { WardenAttack.BasicSlash, WardenAttack.GroundSlam, WardenAttack.ChargeRush };
            _nextAttack = pool[_attackIndex % pool.Length];
            _attackIndex++;
        }

        protected override IEnumerator PerformAttack()
        {
            FacePlayer();
            switch (_nextAttack)
            {
                case WardenAttack.BasicSlash:   yield return BasicSlash();    break;
                case WardenAttack.GroundSlam:   yield return GroundSlam();    break;
                case WardenAttack.ChargeRush:   yield return ChargeRush();    break;
                case WardenAttack.DoubleSlash:  yield return DoubleSlash();   break;
            }
        }

        protected override IEnumerator IntroSequence()
        {
            // Walk forward a couple of units, then roar
            float elapsed = 0f;
            while (elapsed < 1.5f)
            {
                elapsed += Time.deltaTime;
                float dir = Sprite.flipX ? -1f : 1f;
                Rb.velocity = Vector2.right * dir * 2f;
                yield return null;
            }
            Rb.velocity = Vector2.zero;
            Anim?.SetTrigger("Roar");
            yield return new WaitForSeconds(1.2f);
            State = BossState.Idle;
            ResetAttackCooldown();
        }

        // ── Attack routines ───────────────────────────────────────────────────────

        private IEnumerator BasicSlash()
        {
            Anim?.SetTrigger("SlashWindup");
            yield return new WaitForSeconds(0.5f);
            ActivateHitbox(0.3f, data.maxHealth / 10);
            Anim?.SetTrigger("Slash");
            yield return new WaitForSeconds(0.7f);
        }

        private IEnumerator GroundSlam()
        {
            Anim?.SetTrigger("JumpWindup");
            yield return new WaitForSeconds(0.4f);
            Rb.velocity = Vector2.up * 16f;
            yield return new WaitUntil(() => Rb.velocity.y < 0f);
            yield return new WaitUntil(IsOnGround);

            if (shockwavePrefab != null)
            {
                Instantiate(shockwavePrefab, transform.position + Vector3.left  * 0.5f, Quaternion.identity);
                Instantiate(shockwavePrefab, transform.position + Vector3.right * 0.5f, Quaternion.Euler(0, 180, 0));
            }
            Anim?.SetTrigger("Slam");
            yield return new WaitForSeconds(0.8f);
        }

        private IEnumerator ChargeRush()
        {
            FacePlayer();
            Anim?.SetTrigger("ChargeWindup");
            yield return new WaitForSeconds(0.6f);

            float dir  = Sprite.flipX ? -1f : 1f;
            float timer = 0f;
            Anim?.SetTrigger("Charge");
            while (timer < 0.8f)
            {
                Rb.velocity = Vector2.right * dir * 18f;
                timer += Time.deltaTime;
                if (IsWallAhead(dir)) break;
                yield return null;
            }
            Rb.velocity = Vector2.zero;
            Anim?.SetTrigger("ChargeEnd");
            yield return new WaitForSeconds(0.5f);
        }

        private IEnumerator DoubleSlash()
        {
            yield return BasicSlash();
            yield return new WaitForSeconds(0.15f);
            yield return BasicSlash();
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        private void ActivateHitbox(float duration, int dmg)
        {
            if (slashHitbox == null) return;
            slashHitbox.enabled = true;
            StartCoroutine(DeactivateHitbox(slashHitbox, duration));
        }

        private IEnumerator DeactivateHitbox(BoxCollider2D hitbox, float delay)
        {
            yield return new WaitForSeconds(delay);
            hitbox.enabled = false;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            if (slashHitbox != null && slashHitbox.enabled)
            {
                var health = other.GetComponentInParent<Player.PlayerHealth>();
                if (health != null)
                {
                    var info = new DamageInfo(data.maxHealth / 10, DirectionToPlayer() * -1f, 6f);
                    health.TakeDamage(info);
                }
            }
        }

        private bool IsOnGround()
        {
            return Physics2D.OverlapBox((Vector2)transform.position + Vector2.down * 0.6f,
                new Vector2(0.8f, 0.1f), 0f, Core.LayerMasks.GroundMask);
        }

        private bool IsWallAhead(float dir)
        {
            return Physics2D.OverlapBox((Vector2)transform.position + Vector2.right * dir * 0.6f,
                new Vector2(0.1f, 0.8f), 0f, Core.LayerMasks.GroundMask);
        }
    }
}
