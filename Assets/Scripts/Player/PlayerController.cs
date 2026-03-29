using System.Collections;
using UnityEngine;
using Core;
using Utilities;

namespace Player
{
    /// <summary>
    /// Primary player MonoBehaviour. Owns all physics-driven movement:
    /// horizontal acceleration/deceleration, variable-height jumping with coyote time
    /// and input buffering, double jump, wall slide/jump, dash with i-frames, pogo bounce,
    /// water-zone swimming, gravity scaling, and knockback.
    ///
    /// Drives <see cref="PlayerStateMachine"/> each FixedUpdate based on detected
    /// collision state, velocity, and active timers.
    ///
    /// Requires: Rigidbody2D (Interpolate), CompositeCollider2D or PolygonCollider2D,
    /// <see cref="PlayerStateMachine"/>, <see cref="PlayerHealth"/>, <see cref="PlayerSoul"/>.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(PlayerStateMachine))]
    [RequireComponent(typeof(PlayerHealth))]
    [RequireComponent(typeof(PlayerSoul))]
    public class PlayerController : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────────

        [Header("Data")]
        [SerializeField] private PlayerData _data;
        [SerializeField] private InputReader _inputReader;

        [Header("Ground / Wall Detection")]
        [Tooltip("Transform placed at the player's feet centre.")]
        [SerializeField] private Transform _groundCheckPoint;
        [Tooltip("Half-extents of the ground-overlap box (width ≈ collider width, height ~0.05).")]
        [SerializeField] private Vector2 _groundCheckSize = new Vector2(0.9f, 0.05f);

        [Tooltip("Transform placed at the player's head centre.")]
        [SerializeField] private Transform _ceilingCheckPoint;
        [Tooltip("Half-extents of the ceiling-overlap box.")]
        [SerializeField] private Vector2 _ceilingCheckSize = new Vector2(0.9f, 0.05f);

        [Tooltip("Transform placed at the left side of the player.")]
        [SerializeField] private Transform _wallCheckLeft;
        [Tooltip("Transform placed at the right side of the player.")]
        [SerializeField] private Transform _wallCheckRight;
        [Tooltip("Half-extents of the wall-overlap boxes.")]
        [SerializeField] private Vector2 _wallCheckSize = new Vector2(0.05f, 0.8f);

        [Tooltip("Layer(s) considered solid ground / wall for all overlap checks.")]
        [SerializeField] private LayerMask _groundLayer;

        [Header("VFX")]
        [SerializeField] private TrailRenderer _ghostTrail;
        [SerializeField] private ParticleSystem _jumpDustFx;
        [SerializeField] private ParticleSystem _doubleJumpFx;
        [SerializeField] private ParticleSystem _landDustFx;
        [SerializeField] private ParticleSystem _wallSlideDustFx;

        // ── Components ────────────────────────────────────────────────────────────

        private Rigidbody2D       _rb;
        private PlayerStateMachine _fsm;
        private PlayerHealth      _health;
        private PlayerSoul        _soul;

        // ── Computed physics values ───────────────────────────────────────────────

        /// <summary>gravityScale that produces the jump arc defined in PlayerData.</summary>
        private float _baseGravityScale;

        /// <summary>Initial vertical velocity needed to reach jumpHeight in jumpRiseDuration.</summary>
        private float _jumpForce;

        // ── Collision state ───────────────────────────────────────────────────────

        private bool _isGrounded;
        private bool _wasGrounded;
        private bool _isTouchingCeiling;
        private bool _isTouchingLeftWall;
        private bool _isTouchingRightWall;

        // ── Movement / jump state ─────────────────────────────────────────────────

        private bool _facingRight    = true;
        private bool _isJumping;          // a jump is currently in flight
        private bool _hasDoubleJump;      // double-jump charge available this airborne stint
        private bool _jumpCut;            // jump button was released early → use higher gravity
        private bool _isWallSliding;
        private int  _lastWallDir = 1;    // +1 = right wall, -1 = left wall

        // ── Dash state ────────────────────────────────────────────────────────────

        private bool _isDashing;

        // ── Water state ───────────────────────────────────────────────────────────

        private bool _isInWaterZone;

        // ── Knockback / stagger state ─────────────────────────────────────────────

        private bool _isKnockedBack;

        // ── Input state ───────────────────────────────────────────────────────────

        private Vector2 _moveInput;
        private bool    _jumpHeld;        // jump button currently held (used for swim ascent)
        private bool    _jumpCutPending;  // jump released this frame, waiting for FixedUpdate
        private bool    _dashPending;     // dash requested this frame, waiting for FixedUpdate

        // ── Timers ────────────────────────────────────────────────────────────────

        private Timer _coyoteTimer;
        private Timer _jumpBufferTimer;
        private Timer _dashTimer;
        private Timer _dashCooldownTimer;
        private Timer _wallJumpLockTimer;
        private Timer _knockbackTimer;

        // ── Public accessors ──────────────────────────────────────────────────────

        public PlayerStateMachine StateMachine => _fsm;
        public PlayerData         Data         => _data;
        public bool               IsFacingRight => _facingRight;
        public bool               IsGrounded    => _isGrounded;
        public bool               IsDashing     => _isDashing;
        public Vector2            Velocity      => _rb.velocity;

        // ── Lifecycle ─────────────────────────────────────────────────────────────

        private void Awake()
        {
            _rb     = GetComponent<Rigidbody2D>();
            _fsm    = GetComponent<PlayerStateMachine>();
            _health = GetComponent<PlayerHealth>();
            _soul   = GetComponent<PlayerSoul>();

            // Derive jump physics from PlayerData.
            // Using kinematic equations for constant acceleration:
            //   h = ½·g_eff·t²  →  g_eff = 2h / t²
            //   v₀ = g_eff · t  →  v₀ = 2h / t
            float gMag          = Mathf.Abs(Physics2D.gravity.y);
            float gEff          = (gMag > 0f)
                                ? (2f * _data.jumpHeight) / (_data.jumpRiseDuration * _data.jumpRiseDuration)
                                : 50f;
            _baseGravityScale   = (gMag > 0f) ? gEff / gMag : 5f;
            _jumpForce          = 2f * _data.jumpHeight / _data.jumpRiseDuration;

            _rb.gravityScale    = _baseGravityScale;

            _coyoteTimer        = new Timer(0f);
            _jumpBufferTimer    = new Timer(0f);
            _dashTimer          = new Timer(0f);
            _dashCooldownTimer  = new Timer(0f);
            _wallJumpLockTimer  = new Timer(0f);
            _knockbackTimer     = new Timer(0f);
        }

        private void OnEnable()
        {
            _inputReader.OnJumpPressed  += HandleJumpPressed;
            _inputReader.OnJumpReleased += HandleJumpReleased;
            _inputReader.OnDashPressed  += HandleDashPressed;
        }

        private void OnDisable()
        {
            _inputReader.OnJumpPressed  -= HandleJumpPressed;
            _inputReader.OnJumpReleased -= HandleJumpReleased;
            _inputReader.OnDashPressed  -= HandleDashPressed;
        }

        // ── Input callbacks (fired from Update via InputReader) ───────────────────

        private void HandleJumpPressed()
        {
            _jumpHeld = true;
            _jumpBufferTimer.Start(_data.jumpBufferWindow);
        }

        private void HandleJumpReleased()
        {
            _jumpHeld       = false;
            _jumpCutPending = true;
        }

        private void HandleDashPressed()
        {
            _dashPending = true;
        }

        // ── Unity loop ────────────────────────────────────────────────────────────

        private void Update()
        {
            _moveInput = _inputReader.MoveInput;

            // Input-facing timers ticked in Update for minimal input latency.
            _coyoteTimer.Tick(Time.deltaTime);
            _jumpBufferTimer.Tick(Time.deltaTime);
            _dashCooldownTimer.Tick(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            if (_fsm.CurrentState == PlayerState.Dead) return;

            CheckCollisions();

            // ── Dash owns all physics while active ────────────────────────────────
            if (_isDashing)
            {
                if (_dashTimer.Tick(Time.fixedDeltaTime))
                    EndDash();
                return;
            }

            // ── Physics timers ────────────────────────────────────────────────────
            _wallJumpLockTimer.Tick(Time.fixedDeltaTime);

            if (_isKnockedBack && _knockbackTimer.Tick(Time.fixedDeltaTime))
                _isKnockedBack = false;

            // ── Movement systems ──────────────────────────────────────────────────
            HandleGravity();

            if (_isInWaterZone && _data.hasSwim)
                HandleSwim();
            else
                HandleHorizontalMovement();

            // Wall slide must be evaluated before jump so the buffer can be
            // consumed for a wall jump before falling through to double-jump.
            HandleWallSlide();
            HandleJump();

            TryStartDash();
            UpdateStateMachine();
        }

        // ── Collision detection ───────────────────────────────────────────────────

        private void CheckCollisions()
        {
            _wasGrounded = _isGrounded;

            _isGrounded = Physics2D.OverlapBox(
                _groundCheckPoint.position, _groundCheckSize, 0f, _groundLayer);

            _isTouchingCeiling = Physics2D.OverlapBox(
                _ceilingCheckPoint.position, _ceilingCheckSize, 0f, _groundLayer);

            _isTouchingLeftWall  = Physics2D.OverlapBox(
                _wallCheckLeft.position,  _wallCheckSize, 0f, _groundLayer);

            _isTouchingRightWall = Physics2D.OverlapBox(
                _wallCheckRight.position, _wallCheckSize, 0f, _groundLayer);

            // Remember which wall we last touched for wall-jump direction.
            if (_isTouchingLeftWall)  _lastWallDir = -1;
            if (_isTouchingRightWall) _lastWallDir  =  1;

            // Landing
            if (_isGrounded && !_wasGrounded)
            {
                _isJumping      = false;
                _hasDoubleJump  = _data.hasDoubleJump;
                _jumpCut        = false;
                _isWallSliding  = false;
                _coyoteTimer.Stop();
                PlayFx(_landDustFx);
            }

            // Left the ground without jumping → open the coyote window.
            if (!_isGrounded && _wasGrounded && !_isJumping)
                _coyoteTimer.Start(_data.coyoteTime);

            // Head bump: kill upward velocity and force jump cut gravity.
            if (_isTouchingCeiling && _rb.velocity.y > 0f)
            {
                Vector2 v = _rb.velocity;
                v.y = 0f;
                _rb.velocity = v;
                _jumpCut = true;
            }
        }

        // ── Gravity ───────────────────────────────────────────────────────────────

        private void HandleGravity()
        {
            // Dash: gravity disabled externally in StartDash / restored in EndDash.

            if (_isInWaterZone && _data.hasSwim)
            {
                _rb.gravityScale = _baseGravityScale * 0.2f;
                return;
            }

            if (_isGrounded && _rb.velocity.y <= 0f)
            {
                _rb.gravityScale = _baseGravityScale;
                return;
            }

            if (_isWallSliding)
            {
                _rb.gravityScale = _baseGravityScale * _data.wallSlideGravityMultiplier;
                return;
            }

            if (_rb.velocity.y < 0f)
                _rb.gravityScale = _baseGravityScale * _data.fallGravityMultiplier;
            else if (_jumpCut && _rb.velocity.y > 0f)
                _rb.gravityScale = _baseGravityScale * _data.jumpCutGravityMultiplier;
            else
                _rb.gravityScale = _baseGravityScale;
        }

        // ── Horizontal movement ───────────────────────────────────────────────────

        private void HandleHorizontalMovement()
        {
            if (_isKnockedBack)          return;
            if (_wallJumpLockTimer.IsRunning) return;

            float targetSpeedX  = _moveInput.x * _data.moveSpeed;
            float currentSpeedX = _rb.velocity.x;

            // Choose between accel and decel rates based on whether there is input.
            bool  noInput    = Mathf.Abs(targetSpeedX) < 0.01f;
            float timeConst  = noInput
                               ? (_isGrounded ? _data.groundDecelTime : _data.airDecelTime)
                               : (_isGrounded ? _data.groundAccelTime : _data.airAccelTime);

            // accelRate = maxSpeed / time → [units/s²]
            float maxDelta   = (_data.moveSpeed / timeConst) * Time.fixedDeltaTime;
            float newSpeedX  = Mathf.MoveTowards(currentSpeedX, targetSpeedX, maxDelta);

            Vector2 vel = _rb.velocity;
            vel.x       = newSpeedX;
            _rb.velocity = vel;

            // Sprite flip driven by actual velocity so the character faces movement direction.
            if (_rb.velocity.x > 0.1f  && !_facingRight) Flip();
            else if (_rb.velocity.x < -0.1f &&  _facingRight) Flip();
        }

        private void Flip()
        {
            _facingRight       = !_facingRight;
            Vector3 s          = transform.localScale;
            s.x               *= -1f;
            transform.localScale = s;
        }

        // ── Jump ─────────────────────────────────────────────────────────────────

        private void HandleJump()
        {
            // Consume jump-release flag: upgrade gravity on early release.
            if (_jumpCutPending)
            {
                _jumpCutPending = false;
                if (_isJumping && !_jumpCut && _rb.velocity.y > 0f)
                    _jumpCut = true;
            }

            if (!_jumpBufferTimer.IsRunning) return;

            // Ground jump (includes coyote time).
            bool coyoteOk = _coyoteTimer.IsRunning && !_isJumping;
            if (_isGrounded || coyoteOk)
            {
                PerformGroundJump();
                _jumpBufferTimer.Stop();
                _coyoteTimer.Stop();
                return;
            }

            // Double jump (wall slide handler consumes the buffer first for wall jumps).
            if (!_isGrounded && _hasDoubleJump && _data.hasDoubleJump)
            {
                PerformDoubleJump();
                _jumpBufferTimer.Stop();
            }
        }

        private void PerformGroundJump()
        {
            _isJumping = true;
            _jumpCut   = false;

            Vector2 vel = _rb.velocity;
            vel.y       = _jumpForce;
            _rb.velocity = vel;
            _rb.gravityScale = _baseGravityScale;

            PlayFx(_jumpDustFx);
        }

        private void PerformDoubleJump()
        {
            _hasDoubleJump = false;
            _jumpCut       = false;

            Vector2 vel = _rb.velocity;
            vel.y       = _jumpForce;
            _rb.velocity = vel;
            _rb.gravityScale = _baseGravityScale;

            PlayFx(_doubleJumpFx);
        }

        // ── Wall slide / wall jump ────────────────────────────────────────────────

        private void HandleWallSlide()
        {
            if (!_data.hasWallJump) return;
            if (_isGrounded || _isDashing || _isKnockedBack) return;

            bool pushingLeft  = _isTouchingLeftWall  && _moveInput.x < -0.1f;
            bool pushingRight = _isTouchingRightWall && _moveInput.x >  0.1f;
            bool shouldSlide  = (pushingLeft || pushingRight) && _rb.velocity.y < 0f;

            if (shouldSlide)
            {
                if (!_isWallSliding)
                {
                    _isWallSliding = true;
                    // Refresh double-jump charge whenever the player grabs a wall.
                    _hasDoubleJump = _data.hasDoubleJump;
                    PlayFx(_wallSlideDustFx);
                }

                _fsm.ChangeState(PlayerState.WallSlide);

                // Jump-buffer active while wall-sliding → wall jump.
                if (_jumpBufferTimer.IsRunning)
                {
                    PerformWallJump();
                    _jumpBufferTimer.Stop();
                }
            }
            else if (_isWallSliding)
            {
                _isWallSliding = false;
            }
        }

        private void PerformWallJump()
        {
            float xDir = -_lastWallDir; // Push away from the wall.

            _rb.velocity = new Vector2(_data.wallJumpForce.x * xDir, _data.wallJumpForce.y);
            _rb.gravityScale = _baseGravityScale;

            _isJumping     = true;
            _isWallSliding = false;
            _jumpCut       = false;

            _wallJumpLockTimer.Start(_data.wallJumpControlLockout);

            // Face away from wall immediately.
            if (xDir > 0f && !_facingRight) Flip();
            else if (xDir < 0f && _facingRight) Flip();

            _fsm.ChangeState(PlayerState.WallJump);
        }

        // ── Dash ─────────────────────────────────────────────────────────────────

        private void TryStartDash()
        {
            if (!_dashPending) return;
            _dashPending = false;
            if (!CanDash()) return;
            StartDash();
        }

        private bool CanDash()
        {
            if (!_data.hasDash)                return false;
            if (_isDashing)                     return false;
            if (_dashCooldownTimer.IsRunning)   return false;
            if (_isInWaterZone)                 return false;
            PlayerState s = _fsm.CurrentState;
            return s != PlayerState.Dead && s != PlayerState.Stagger;
        }

        private void StartDash()
        {
            _isDashing = true;
            _dashTimer.Start(_data.dashDuration);
            _dashCooldownTimer.Start(_data.dashCooldown);

            // Direction: raw input when airborne; facing direction when grounded.
            Vector2 dir;
            if (!_isGrounded && _moveInput.sqrMagnitude > 0.01f)
                dir = _moveInput.normalized;
            else
                dir = _facingRight ? Vector2.right : Vector2.left;

            _rb.gravityScale = 0f;
            _rb.velocity     = dir * _data.dashSpeed;

            _health.SetDashInvincible(true);

            if (_ghostTrail != null) _ghostTrail.emitting = true;

            _fsm.ChangeState(_isGrounded ? PlayerState.Dash : PlayerState.AirDash);
        }

        private void EndDash()
        {
            _isDashing           = false;
            _rb.gravityScale     = _baseGravityScale;

            // Bleed off vertical speed to prevent free altitude gain from diagonal dashes.
            Vector2 vel = _rb.velocity;
            vel.x       = Mathf.Clamp(vel.x, -_data.moveSpeed, _data.moveSpeed);
            if (vel.y > 0f) vel.y = 0f;
            _rb.velocity = vel;

            _health.SetDashInvincible(false);

            if (_ghostTrail != null) _ghostTrail.emitting = false;
        }

        // ── Swim ─────────────────────────────────────────────────────────────────

        private void HandleSwim()
        {
            const float swimSpeedFraction = 0.6f;
            const float ascendFraction    = 0.4f;
            const float driftFraction     = 0.2f;

            float swimSpeed = _data.moveSpeed * swimSpeedFraction;
            float targetX   = _moveInput.x * swimSpeed;
            float targetY   = _jumpHeld ? swimSpeed * ascendFraction : -swimSpeed * driftFraction;

            float maxDelta  = (swimSpeed / _data.airAccelTime) * Time.fixedDeltaTime;

            Vector2 vel = _rb.velocity;
            vel.x       = Mathf.MoveTowards(vel.x, targetX, maxDelta);
            vel.y       = Mathf.MoveTowards(vel.y, targetY, maxDelta);
            _rb.velocity = vel;

            // In water, face the input direction rather than velocity.
            if (_moveInput.x > 0.1f  && !_facingRight) Flip();
            else if (_moveInput.x < -0.1f &&  _facingRight) Flip();
        }

        // ── Pogo bounce ───────────────────────────────────────────────────────────

        /// <summary>
        /// Called by the combat system when a downward nail strike hits an
        /// <c>IDamageable</c> while the player is airborne.
        /// Bounces the player upward and refreshes the double-jump charge.
        /// Requires <see cref="PlayerData.hasPogo"/> to be true.
        /// </summary>
        public void OnPogoHit()
        {
            if (!_data.hasPogo) return;

            Vector2 vel = _rb.velocity;
            vel.y       = _jumpForce * 0.8f;
            _rb.velocity = vel;
            _rb.gravityScale = _baseGravityScale;

            _isJumping     = true;
            _jumpCut       = false;
            _hasDoubleJump = _data.hasDoubleJump; // Refresh on pogo.
        }

        // ── Knockback (called by PlayerHealth) ────────────────────────────────────

        /// <summary>
        /// Applies an impulse in <paramref name="direction"/> scaled by <paramref name="force"/>
        /// and briefly suppresses horizontal input.
        /// </summary>
        public void ApplyKnockback(Vector2 direction, float force)
        {
            _isKnockedBack = true;
            _knockbackTimer.Start(_data.knockbackDuration);
            _rb.velocity   = direction.normalized * force;
            _fsm.ChangeState(PlayerState.Stagger);
        }

        // ── Water zone ────────────────────────────────────────────────────────────

        /// <summary>
        /// Notifies the controller that it has entered or exited a water zone.
        /// Typically called by a <c>WaterZone</c> trigger MonoBehaviour.
        /// </summary>
        public void SetInWaterZone(bool inWater)
        {
            _isInWaterZone = inWater;
        }

        /// <summary>
        /// Locks or unlocks player movement input. Used by KnockbackHandler during
        /// knockback recovery. While locked, horizontal movement is suppressed.
        /// </summary>
        public void LockInput(bool locked)
        {
            _isKnockedBack = locked;
        }

        /// <summary>
        /// Alias for <see cref="SetInWaterZone"/>. Called by WaterZone triggers.
        /// Transitions state machine to Swim / back when entering/exiting water.
        /// </summary>
        public void SetSwimMode(bool swimming)
        {
            SetInWaterZone(swimming);
            if (swimming)
                _fsm.ChangeState(PlayerState.Swim);
            else if (_fsm.IsSwimming)
                _fsm.ChangeState(PlayerState.Fall);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("WaterZone"))
                SetInWaterZone(true);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("WaterZone"))
                SetInWaterZone(false);
        }

        // ── State machine update ──────────────────────────────────────────────────

        private void UpdateStateMachine()
        {
            PlayerState cur = _fsm.CurrentState;

            // Terminal / externally-managed states: don't override.
            if (cur == PlayerState.Dead || cur == PlayerState.Stagger) return;
            if (_isDashing) return;

            // Wall states are driven by HandleWallSlide; don't clobber them here.
            if (cur == PlayerState.WallSlide || cur == PlayerState.WallJump) return;

            // Attack and Heal states are set by combat/healing systems; preserve them
            // until movement conditions clearly override.
            if (cur == PlayerState.Attack || cur == PlayerState.AirAttack) return;
            if (cur == PlayerState.Heal)   return;

            if (_isInWaterZone && _data.hasSwim)
            {
                _fsm.ChangeState(_moveInput.sqrMagnitude > 0.01f
                    ? PlayerState.Swim : PlayerState.SwimIdle);
                return;
            }

            if (_isGrounded)
            {
                _fsm.ChangeState(Mathf.Abs(_rb.velocity.x) > 0.1f
                    ? PlayerState.Run : PlayerState.Idle);
            }
            else
            {
                _fsm.ChangeState(_rb.velocity.y >= 0f
                    ? PlayerState.Jump : PlayerState.Fall);
            }
        }

        // ── Utility ───────────────────────────────────────────────────────────────

        private static void PlayFx(ParticleSystem fx)
        {
            if (fx != null) fx.Play();
        }

        // ── Gizmos ───────────────────────────────────────────────────────────────

        private void OnDrawGizmosSelected()
        {
            if (_groundCheckPoint != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireCube(_groundCheckPoint.position, _groundCheckSize);
            }
            if (_ceilingCheckPoint != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireCube(_ceilingCheckPoint.position, _ceilingCheckSize);
            }
            if (_wallCheckLeft != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireCube(_wallCheckLeft.position, _wallCheckSize);
            }
            if (_wallCheckRight != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireCube(_wallCheckRight.position, _wallCheckSize);
            }
        }
    }
}
