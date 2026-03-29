using System.Collections;
using UnityEngine;
using Player;

/// <summary>
/// Applies physics-based knockback and briefly locks player movement input.
/// Attach to the Player GameObject alongside PlayerController.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class KnockbackHandler : MonoBehaviour
{
    private Rigidbody2D _rb;
    private PlayerController _controller;
    private Coroutine _lockRoutine;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _controller = GetComponent<PlayerController>();
    }

    /// <summary>Knock the player back and temporarily lock movement input.</summary>
    public void ApplyKnockback(Vector2 direction, float force, float lockDuration)
    {
        _rb.velocity = direction.normalized * force;
        if (_lockRoutine != null) StopCoroutine(_lockRoutine);
        _lockRoutine = StartCoroutine(LockInputRoutine(lockDuration));
    }

    private IEnumerator LockInputRoutine(float duration)
    {
        _controller?.LockInput(true);
        yield return new WaitForSeconds(duration);
        _controller?.LockInput(false);
        _lockRoutine = null;
    }
}
