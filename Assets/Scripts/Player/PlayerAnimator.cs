using UnityEngine;
using Audio;

namespace Player
{
    /// <summary>
    /// Drives the Animator component from the player state machine and velocity.
    /// Animation events (footsteps, attack windows) are received here.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlayerAnimator : MonoBehaviour
    {
        // Animator parameter hashes — set once, reused every frame
        private static readonly int HashGrounded    = Animator.StringToHash("IsGrounded");
        private static readonly int HashRunning     = Animator.StringToHash("IsRunning");
        private static readonly int HashFalling     = Animator.StringToHash("IsFalling");
        private static readonly int HashDashing     = Animator.StringToHash("IsDashing");
        private static readonly int HashWallSliding = Animator.StringToHash("IsWallSliding");
        private static readonly int HashAttacking   = Animator.StringToHash("IsAttacking");
        private static readonly int HashHealing     = Animator.StringToHash("IsHealing");
        private static readonly int HashDead        = Animator.StringToHash("IsDead");
        private static readonly int HashSpeedX      = Animator.StringToHash("SpeedX");
        private static readonly int HashSpeedY      = Animator.StringToHash("SpeedY");
        private static readonly int HashAtkDir      = Animator.StringToHash("AttackDirection");
        private static readonly int HashJump        = Animator.StringToHash("Jump");
        private static readonly int HashWallJump    = Animator.StringToHash("WallJump");
        private static readonly int HashDash        = Animator.StringToHash("Dash");
        private static readonly int HashAttack      = Animator.StringToHash("Attack");
        private static readonly int HashHit         = Animator.StringToHash("Hit");
        private static readonly int HashDeath       = Animator.StringToHash("Death");
        private static readonly int HashHeal        = Animator.StringToHash("Heal");

        private Animator _animator;
        private SpriteRenderer _sprite;
        private PlayerStateMachine _fsm;
        private Rigidbody2D _rb;
        [SerializeField] private TrailRenderer dashTrail;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _sprite   = GetComponent<SpriteRenderer>();
            _fsm      = GetComponent<PlayerStateMachine>();
            _rb       = GetComponent<Rigidbody2D>();

            _fsm.OnStateChanged += HandleStateChanged;
        }

        private void OnDestroy()
        {
            if (_fsm != null) _fsm.OnStateChanged -= HandleStateChanged;
        }

        private void Update()
        {
            // Drive blend-tree parameters
            float vx = Mathf.Abs(_rb.velocity.x);
            float vy = _rb.velocity.y;
            _animator.SetFloat(HashSpeedX, vx);
            _animator.SetFloat(HashSpeedY, vy);

            // Drive bool parameters
            bool grounded = _fsm.IsGrounded;
            _animator.SetBool(HashGrounded,    grounded);
            _animator.SetBool(HashRunning,     grounded && vx > 0.1f);
            _animator.SetBool(HashFalling,     _fsm.CurrentState == PlayerState.Fall);
            _animator.SetBool(HashDashing,     _fsm.CurrentState == PlayerState.Dash || _fsm.CurrentState == PlayerState.AirDash);
            _animator.SetBool(HashWallSliding, _fsm.CurrentState == PlayerState.WallSlide);
            _animator.SetBool(HashAttacking,   _fsm.IsAttacking);
            _animator.SetBool(HashHealing,     _fsm.CurrentState == PlayerState.Heal);
            _animator.SetBool(HashDead,        !_fsm.IsAlive);

            // Sprite flip from velocity (avoids an extra flag)
            if (Mathf.Abs(_rb.velocity.x) > 0.05f)
                _sprite.flipX = _rb.velocity.x < 0f;

            // Dash trail
            if (dashTrail != null)
                dashTrail.emitting = _fsm.CurrentState == PlayerState.Dash || _fsm.CurrentState == PlayerState.AirDash;
        }

        private void HandleStateChanged(PlayerState previous, PlayerState current)
        {
            switch (current)
            {
                case PlayerState.Jump:      _animator.SetTrigger(HashJump);     break;
                case PlayerState.WallJump:  _animator.SetTrigger(HashWallJump); break;
                case PlayerState.Dash:
                case PlayerState.AirDash:   _animator.SetTrigger(HashDash);     break;
                case PlayerState.Attack:
                case PlayerState.AirAttack: _animator.SetTrigger(HashAttack);   break;
                case PlayerState.Stagger:   _animator.SetTrigger(HashHit);      break;
                case PlayerState.Dead:      _animator.SetTrigger(HashDeath);    break;
                case PlayerState.Heal:      _animator.SetTrigger(HashHeal);     break;
            }
        }

        /// <summary>Called by PlayerCombat to set the attack direction blend.</summary>
        public void SetAttackDirection(int dir) => _animator.SetInteger(HashAtkDir, dir);

        // ── Animation Events (called from animation clips) ─────────────────────────

        /// <summary>Called from footstep animation events.</summary>
        private void OnFootstep()
        {
            GetComponent<FootstepController>()?.PlayFootstep();
        }
    }
}
