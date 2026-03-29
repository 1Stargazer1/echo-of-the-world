using System;
using UnityEngine;
using Core;

namespace Player
{
    // ── State enum ───────────────────────────────────────────────────────────────

    /// <summary>All discrete states the player character can occupy.</summary>
    public enum PlayerState
    {
        Idle,
        Run,
        Jump,
        Fall,
        WallSlide,
        WallJump,
        Dash,
        AirDash,
        Attack,
        AirAttack,
        Heal,
        Stagger,
        Dead,
        Swim,
        SwimIdle
    }

    // ── State machine ────────────────────────────────────────────────────────────

    /// <summary>
    /// Enum-based FSM for the player. Validates all state transitions and fires
    /// <see cref="OnStateChanged"/> on every successful change.
    /// Subscribes to <see cref="GameEvents.OnPlayerDeath"/> to force the Dead state.
    /// Attach this MonoBehaviour alongside <see cref="PlayerController"/>.
    /// </summary>
    public class PlayerStateMachine : MonoBehaviour
    {
        // ── Public state ──────────────────────────────────────────────────────────

        /// <summary>The state the machine is currently in.</summary>
        public PlayerState CurrentState  { get; private set; } = PlayerState.Idle;

        /// <summary>The state the machine was in before the most recent transition.</summary>
        public PlayerState PreviousState { get; private set; } = PlayerState.Idle;

        // ── Events ────────────────────────────────────────────────────────────────

        /// <summary>
        /// Fired after every successful state transition.
        /// Arguments: (previousState, newState).
        /// </summary>
        public event Action<PlayerState, PlayerState> OnStateChanged;

        // ── Convenience queries ───────────────────────────────────────────────────

        /// <summary>True while standing on ground (Idle, Run, Attack, Heal).</summary>
        public bool IsGrounded =>
            CurrentState == PlayerState.Idle    ||
            CurrentState == PlayerState.Run     ||
            CurrentState == PlayerState.Attack  ||
            CurrentState == PlayerState.Heal;

        /// <summary>True while the player is not touching the ground.</summary>
        public bool IsInAir =>
            CurrentState == PlayerState.Jump      ||
            CurrentState == PlayerState.Fall      ||
            CurrentState == PlayerState.Dash      ||
            CurrentState == PlayerState.AirDash   ||
            CurrentState == PlayerState.AirAttack ||
            CurrentState == PlayerState.WallSlide ||
            CurrentState == PlayerState.WallJump;

        /// <summary>True during Attack or AirAttack.</summary>
        public bool IsAttacking =>
            CurrentState == PlayerState.Attack ||
            CurrentState == PlayerState.AirAttack;

        /// <summary>False only when in Dead state.</summary>
        public bool IsAlive => CurrentState != PlayerState.Dead;

        /// <summary>True while the player is inside a water zone.</summary>
        public bool IsSwimming =>
            CurrentState == PlayerState.Swim ||
            CurrentState == PlayerState.SwimIdle;

        /// <summary>True when input-driven actions (movement, attack, heal) are permitted.</summary>
        public bool CanAct =>
            IsAlive &&
            CurrentState != PlayerState.Stagger &&
            CurrentState != PlayerState.Heal;

        // ── Lifecycle ─────────────────────────────────────────────────────────────

        private void Awake()
        {
            GameEvents.OnPlayerDeath += HandlePlayerDeath;
        }

        private void OnDestroy()
        {
            GameEvents.OnPlayerDeath -= HandlePlayerDeath;
        }

        // ── Transition API ────────────────────────────────────────────────────────

        /// <summary>
        /// Attempts a validated transition to <paramref name="newState"/>.
        /// No-ops if already in that state or if <see cref="CanTransitionTo"/> rejects it.
        /// </summary>
        public void ChangeState(PlayerState newState)
        {
            if (newState == CurrentState) return;
            if (!CanTransitionTo(CurrentState, newState)) return;

            ApplyTransition(newState);
        }

        /// <summary>
        /// Returns whether transitioning from <paramref name="from"/> to <paramref name="to"/>
        /// is currently legal. Useful for external pre-flight checks.
        /// </summary>
        public bool CanTransitionTo(PlayerState from, PlayerState to)
        {
            // Dead is terminal — only ForceState (via GameEvents death) can escape it
            if (from == PlayerState.Dead) return false;

            // Stagger may only exit to recovery states
            if (from == PlayerState.Stagger)
            {
                return to == PlayerState.Idle  ||
                       to == PlayerState.Fall  ||
                       to == PlayerState.Jump  ||
                       to == PlayerState.Dead;
            }

            switch (to)
            {
                case PlayerState.Dead:
                    // Always reachable from any living state (handled by ForceState internally,
                    // but also legal via ChangeState for deterministic test scenarios)
                    return true;

                case PlayerState.Dash:
                case PlayerState.AirDash:
                    return from != PlayerState.Stagger;

                case PlayerState.Heal:
                    // Healing only while calmly grounded
                    return from == PlayerState.Idle || from == PlayerState.Run;

                case PlayerState.WallSlide:
                    // Reached from airborne or fresh-off-dash states
                    return from == PlayerState.Jump    ||
                           from == PlayerState.Fall    ||
                           from == PlayerState.AirDash ||
                           from == PlayerState.WallJump;

                case PlayerState.WallJump:
                    // Strictly: must be clinging to a wall already
                    return from == PlayerState.WallSlide;

                case PlayerState.Stagger:
                    return true; // Any living state may be staggered

                case PlayerState.Swim:
                case PlayerState.SwimIdle:
                    return from != PlayerState.Stagger;

                default:
                    return true;
            }
        }

        /// <summary>
        /// Forces a state transition, bypassing <see cref="CanTransitionTo"/> validation.
        /// Use for respawns, cutscenes, and game-event-driven transitions.
        /// </summary>
        public void ForceState(PlayerState state)
        {
            ApplyTransition(state);
        }

        // ── Private helpers ───────────────────────────────────────────────────────

        private void ApplyTransition(PlayerState newState)
        {
            PreviousState = CurrentState;
            CurrentState  = newState;
            OnStateChanged?.Invoke(PreviousState, CurrentState);
        }

        private void HandlePlayerDeath()
        {
            ForceState(PlayerState.Dead);
        }
    }
}
