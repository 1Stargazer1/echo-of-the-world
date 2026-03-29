using System.Collections;
using UnityEngine;
using Core;
using Player;

/// <summary>
/// Manages all player offensive actions: nail attacks, spells, nail arts, and heal.
/// Reads input from InputReader and coordinates hitbox activation timing.
/// </summary>
[RequireComponent(typeof(PlayerStateMachine))]
[RequireComponent(typeof(PlayerSoul))]
public class PlayerCombat : MonoBehaviour
{
    [SerializeField] private PlayerData data;
    [SerializeField] private InputReader inputReader;
    [SerializeField] private AttackHitbox hitboxForward;
    [SerializeField] private AttackHitbox hitboxUp;
    [SerializeField] private AttackHitbox hitboxDown;

    [Header("Spells (assign prefabs)")]
    [SerializeField] private GameObject vengefulSpiritPrefab;
    [SerializeField] private GameObject desolateEchoPrefab;
    [SerializeField] private GameObject howlingWraithsPrefab;

    private PlayerStateMachine _fsm;
    private PlayerSoul _soul;
    private PlayerHealth _health;
    private PlayerAnimator _anim;

    private float _attackCooldownTimer;
    private float _spellCooldownTimer;
    private float _nailArtChargeTimer;
    private bool _isChargingNailArt;
    private bool _isHealChanneling;
    private Coroutine _healCoroutine;
    private Coroutine _hitboxOffRoutine;
    private Vector2 _moveInput;

    private const float NailArtChargeTime = 1.2f;
    private const int SpellSoulCost = 33;

    private void Awake()
    {
        _fsm    = GetComponent<PlayerStateMachine>();
        _soul   = GetComponent<PlayerSoul>();
        _health = GetComponent<PlayerHealth>();
        _anim   = GetComponent<PlayerAnimator>();
    }

    private void OnEnable()
    {
        inputReader.OnAttack        += OnAttack;
        inputReader.OnAttackHeld    += OnAttackHeld;
        inputReader.OnAttackReleased += OnAttackReleased;
        inputReader.OnHealStarted   += OnHealStarted;
        inputReader.OnHealCanceled  += OnHealCanceled;
        inputReader.OnSpell         += OnSpell;
        inputReader.OnMove          += OnMoveInput;
        GameEvents.OnPlayerHit      += CancelHealOnDamage;
    }

    private void OnDisable()
    {
        inputReader.OnAttack        -= OnAttack;
        inputReader.OnAttackHeld    -= OnAttackHeld;
        inputReader.OnAttackReleased -= OnAttackReleased;
        inputReader.OnHealStarted   -= OnHealStarted;
        inputReader.OnHealCanceled  -= OnHealCanceled;
        inputReader.OnSpell         -= OnSpell;
        inputReader.OnMove          -= OnMoveInput;
        GameEvents.OnPlayerHit      -= CancelHealOnDamage;
    }

    private void Update()
    {
        _attackCooldownTimer = Mathf.Max(0f, _attackCooldownTimer - Time.deltaTime);
        _spellCooldownTimer  = Mathf.Max(0f, _spellCooldownTimer  - Time.deltaTime);

        // Nail art charge tracking
        if (_isChargingNailArt)
        {
            _nailArtChargeTimer += Time.deltaTime;
        }
    }

    // ── Input Handlers ────────────────────────────────────────────────────────

    private void OnMoveInput(Vector2 input) => _moveInput = input;

    private void OnAttack()
    {
        if (!_fsm.CanAct || _attackCooldownTimer > 0f) return;
        PerformAttack();
    }

    private void OnAttackHeld()
    {
        if (!data.canNailArts) return;
        _isChargingNailArt = true;
    }

    private void OnAttackReleased()
    {
        if (_isChargingNailArt && _nailArtChargeTimer >= NailArtChargeTime && data.canNailArts)
        {
            ReleaseNailArt();
        }
        _isChargingNailArt = false;
        _nailArtChargeTimer = 0f;
    }

    private void OnHealStarted()
    {
        if (!_fsm.IsGrounded || !_soul.HasSoul(data.healSoulCost)) return;
        if (_healCoroutine != null) return;
        _healCoroutine = StartCoroutine(HealChannel());
    }

    private void OnHealCanceled()
    {
        if (_healCoroutine == null) return;
        StopCoroutine(_healCoroutine);
        _healCoroutine = null;
        _isHealChanneling = false;
        if (_fsm.CurrentState == PlayerState.Heal)
            _fsm.ChangeState(_fsm.IsGrounded ? PlayerState.Idle : PlayerState.Fall);
    }

    private void OnSpell()
    {
        if (!_soul.HasSoul(SpellSoulCost) || _spellCooldownTimer > 0f) return;
        CastSpell();
    }

    // ── Core Actions ──────────────────────────────────────────────────────────

    private void PerformAttack()
    {
        AttackDirection dir;
        if (_moveInput.y > 0.5f)       dir = AttackDirection.Up;
        else if (_moveInput.y < -0.5f && !_fsm.IsGrounded) dir = AttackDirection.Down;
        else                            dir = AttackDirection.Forward;

        var hitbox = dir switch
        {
            AttackDirection.Up   => hitboxUp,
            AttackDirection.Down => hitboxDown,
            _                    => hitboxForward,
        };

        if (hitbox == null) return;

        _fsm.ChangeState(_fsm.IsGrounded ? PlayerState.Attack : PlayerState.AirAttack);
        _anim?.SetAttackDirection((int)dir);

        hitbox.Activate(data.baseNailDamage);
        _attackCooldownTimer = data.attackCooldown;

        if (_hitboxOffRoutine != null) StopCoroutine(_hitboxOffRoutine);
        _hitboxOffRoutine = StartCoroutine(DeactivateHitboxAfter(hitbox, data.attackDuration));

        // Gain soul on hit (handled in AttackHitbox via event)
        _soul.GainSoul(data.soulGainPerHit);
    }

    private IEnumerator DeactivateHitboxAfter(AttackHitbox hitbox, float delay)
    {
        yield return new WaitForSeconds(delay);
        hitbox.Deactivate();
        _hitboxOffRoutine = null;
    }

    private IEnumerator HealChannel()
    {
        _fsm.ChangeState(PlayerState.Heal);
        _isHealChanneling = true;

        // Count heal time in unscaled seconds (so hit-stop doesn't skip it)
        float elapsed = 0f;
        while (elapsed < data.healChannelTime)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        if (_soul.ConsumeSoul(data.healSoulCost))
            _health.HealMask(1);

        _isHealChanneling = false;
        _healCoroutine = null;
        _fsm.ChangeState(PlayerState.Idle);
    }

    private void CastSpell()
    {
        GameObject prefab;
        Vector2 dir;

        if (_moveInput.y > 0.5f)
        {
            prefab = howlingWraithsPrefab;
            dir    = Vector2.up;
        }
        else if (_moveInput.y < -0.5f)
        {
            prefab = desolateEchoPrefab;
            dir    = Vector2.down;
        }
        else
        {
            prefab = vengefulSpiritPrefab;
            dir    = transform.localScale.x > 0 ? Vector2.right : Vector2.left;
        }

        if (prefab != null)
        {
            var spell = Instantiate(prefab, transform.position, Quaternion.identity);
            spell.GetComponent<Projectile>()?.Init(dir, 10f, data.baseNailDamage * 2, true);
        }

        _soul.ConsumeSoul(SpellSoulCost);
        _spellCooldownTimer = 0.5f;
    }

    private void ReleaseNailArt()
    {
        // Great Slash by default — forward wide swing
        hitboxForward?.Activate(data.baseNailDamage * 3);
        if (_hitboxOffRoutine != null) StopCoroutine(_hitboxOffRoutine);
        _hitboxOffRoutine = StartCoroutine(DeactivateHitboxAfter(hitboxForward, 0.4f));
        _attackCooldownTimer = data.attackCooldown * 1.5f;
    }

    private void CancelHealOnDamage()
    {
        OnHealCanceled();
    }
}
