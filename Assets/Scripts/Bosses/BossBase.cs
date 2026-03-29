using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Core;
using World;
using EchoOfTheWorld.Progression;
using EchoOfTheWorld.Progression;

namespace Bosses
{
    /// <summary>
    /// Abstract base for all bosses. Handles health, i-frames, stagger, phase transitions,
    /// and death. Subclasses implement <see cref="SelectNextAttack"/> and <see cref="PerformAttack"/>.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public abstract class BossBase : MonoBehaviour, IDamageable
    {
        // ── Inspector ────────────────────────────────────────────────────────────
        [SerializeField] protected BossData data;
        [SerializeField] protected BossHealthBar healthBar;
        [SerializeField] protected BossArena arena;

        public BossData Data => data;

        // ── State ────────────────────────────────────────────────────────────────
        protected enum BossState { Inactive, Intro, Idle, Attacking, PhaseTransition, Stagger, Dead }

        protected BossState State = BossState.Inactive;
        protected int CurrentHealth;
        protected int CurrentPhaseIndex;
        protected bool IsInvincible;
        protected float StaggerAccumulator;

        protected Rigidbody2D Rb;
        protected SpriteRenderer Sprite;
        protected Animator Anim;

        private float _attackCooldown;
        private const float BaseAttackCooldown = 1.2f;
        private Transform _playerCache;

        // ── IDamageable ──────────────────────────────────────────────────────────
        public bool IsDead => State == BossState.Dead;

        public virtual void TakeDamage(DamageInfo info)
        {
            if (IsInvincible || IsDead) return;

            CurrentHealth -= info.damage;
            CurrentHealth  = Mathf.Max(0, CurrentHealth);

            StartCoroutine(FlashSprite());
            HitStop.Instance?.Trigger(0.04f);
            healthBar?.UpdateHealth(CurrentHealth, data.maxHealth);

            StaggerAccumulator += info.damage;
            if (StaggerAccumulator >= data.staggerThreshold)
                StartCoroutine(StaggerRoutine());

            CheckPhaseTransition();

            if (CurrentHealth <= 0)
                StartCoroutine(DieRoutine());
        }

        // ── Unity lifecycle ──────────────────────────────────────────────────────
        protected virtual void Awake()
        {
            Rb     = GetComponent<Rigidbody2D>();
            Sprite = GetComponent<SpriteRenderer>();
            Anim   = GetComponent<Animator>();
        }

        protected virtual void Update()
        {
            if (State != BossState.Idle) return;
            _attackCooldown -= Time.deltaTime;
            if (_attackCooldown <= 0f)
            {
                State = BossState.Attacking;
                SelectNextAttack();
                StartCoroutine(AttackWrapper());
            }
        }

        // ── Public ───────────────────────────────────────────────────────────────

        /// <summary>Called by BossArena when the player steps inside.</summary>
        public void EnterBossRoom()
        {
            if (WorldStateManager.Instance != null &&
                WorldStateManager.Instance.GetGlobalFlag(data.bossID + "_defeated"))
            {
                gameObject.SetActive(false);
                return;
            }

            CurrentHealth = data.maxHealth;
            State = BossState.Intro;
            healthBar?.Show(data.bossName, data.maxHealth);

            ServiceLocator.Get<Audio.MusicManager>()?.PlayBossMusic(data.fightMusic);
            StartCoroutine(IntroSequence());
        }

        // ── Abstract / virtual ────────────────────────────────────────────────────
        protected abstract void SelectNextAttack();
        protected abstract IEnumerator PerformAttack();

        protected virtual IEnumerator IntroSequence()
        {
            yield return new WaitForSeconds(1f);
            State = BossState.Idle;
            ResetAttackCooldown();
        }

        // ── Phase / Stagger / Death ───────────────────────────────────────────────

        protected void CheckPhaseTransition()
        {
            if (data.phases == null || CurrentPhaseIndex >= data.phases.Count) return;
            float pct = (float)CurrentHealth / data.maxHealth;
            if (pct <= data.phases[CurrentPhaseIndex].healthThresholdPercent)
            {
                StartCoroutine(PhaseTransitionRoutine(data.phases[CurrentPhaseIndex]));
                CurrentPhaseIndex++;
            }
        }

        private IEnumerator PhaseTransitionRoutine(BossPhaseData phase)
        {
            IsInvincible = true;
            State = BossState.PhaseTransition;
            Anim?.SetTrigger("PhaseTransition");
            healthBar?.PhaseFlash();

            if (phase.phaseMusic != null)
                ServiceLocator.Get<Audio.MusicManager>()?.PlayBossMusic(phase.phaseMusic);

            yield return new WaitForSeconds(1.5f);

            IsInvincible = false;
            State = BossState.Idle;
            ResetAttackCooldown();
        }

        private IEnumerator StaggerRoutine()
        {
            IsInvincible = true;
            StaggerAccumulator = 0f;
            State = BossState.Stagger;
            Anim?.SetTrigger("Stagger");
            yield return new WaitForSeconds(2f);
            IsInvincible = false;
            State = BossState.Idle;
            ResetAttackCooldown();
        }

        protected virtual IEnumerator DieRoutine()
        {
            State = BossState.Dead;
            IsInvincible = true;
            Anim?.SetTrigger("Death");

            ServiceLocator.Get<Audio.MusicManager>()?.StopBossMusic(data.deathMusic);
            yield return new WaitForSeconds(2f);

            // Drop geo
            GeoManager.Instance?.AddGeo(data.geoDrop);

            // Unlock ability
            ServiceLocator.Get<AbilityManager>()?.UnlockAbility(data.abilityUnlockID);

            // Mark defeated
            WorldStateManager.Instance?.SetGlobalFlag(data.bossID + "_defeated", true);

            GameEvents.RaiseBossDeath(data.bossID);
            healthBar?.Hide();

            yield return new WaitForSeconds(1f);
            Destroy(gameObject);
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        protected Transform FindPlayer()
        {
            if (_playerCache == null)
            {
                var go = GameObject.FindWithTag("Player");
                if (go != null) _playerCache = go.transform;
            }
            return _playerCache;
        }

        protected Vector2 DirectionToPlayer()
        {
            var p = FindPlayer();
            if (p == null) return Vector2.right;
            return ((Vector2)(p.position - transform.position)).normalized;
        }

        protected float DistanceToPlayer()
        {
            var p = FindPlayer();
            return p != null ? Vector2.Distance(transform.position, p.position) : float.MaxValue;
        }

        protected void FacePlayer()
        {
            var p = FindPlayer();
            if (p == null) return;
            Sprite.flipX = p.position.x < transform.position.x;
        }

        protected void ResetAttackCooldown()
        {
            float mult = (CurrentPhaseIndex > 0 && CurrentPhaseIndex <= data.phases.Count)
                ? data.phases[CurrentPhaseIndex - 1].attackCooldownMultiplier : 1f;
            _attackCooldown = BaseAttackCooldown * mult;
        }

        protected virtual GameObject SpawnProjectile(GameObject prefab, Vector3 pos, Vector2 dir, float speed, int dmg)
        {
            if (prefab == null) return null;
            var go = Instantiate(prefab, pos, Quaternion.identity);
            go.GetComponent<Projectile>()?.Init(dir, speed, dmg);
            return go;
        }

        protected IEnumerator MoveToward(Vector2 target, float speed, float stopDistance)
        {
            while (Vector2.Distance(transform.position, target) > stopDistance)
            {
                Vector2 dir = ((Vector3)target - transform.position).normalized;
                Rb.velocity = dir * speed;
                yield return null;
            }
            Rb.velocity = Vector2.zero;
        }

        private IEnumerator FlashSprite()
        {
            Sprite.color = Color.red;
            yield return new WaitForSeconds(0.07f);
            Sprite.color = Color.white;
        }

        private IEnumerator AttackWrapper()
        {
            yield return StartCoroutine(PerformAttack());
            if (State != BossState.Dead && State != BossState.Stagger && State != BossState.PhaseTransition)
            {
                State = BossState.Idle;
                ResetAttackCooldown();
            }
        }
    }
}
