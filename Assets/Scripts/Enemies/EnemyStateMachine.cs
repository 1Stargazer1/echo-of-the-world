using System;

public enum EnemyState
{
    Patrol,
    Idle,
    Alert,
    Chase,
    Attack,
    Stagger,
    Dead
}

/// <summary>
/// Enum-based finite state machine for enemies.
/// Dead is a terminal state; no transitions are permitted out of it.
/// </summary>
public class EnemyStateMachine
{
    public EnemyState CurrentState { get; private set; }
    public EnemyState PreviousState { get; private set; }

    /// <summary>Fired after a successful state transition with (previous, next) args.</summary>
    public event Action<EnemyState, EnemyState> OnStateChanged;

    public EnemyStateMachine(EnemyState initialState = EnemyState.Patrol)
    {
        CurrentState = initialState;
        PreviousState = initialState;
    }

    /// <summary>
    /// Attempts to transition to <paramref name="newState"/>.
    /// Returns false when the transition is invalid (Dead → anything, same → same).
    /// </summary>
    public bool ChangeState(EnemyState newState)
    {
        if (CurrentState == EnemyState.Dead) return false;
        if (CurrentState == newState) return false;

        PreviousState = CurrentState;
        CurrentState = newState;
        OnStateChanged?.Invoke(PreviousState, CurrentState);
        return true;
    }
}
