using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum AttackDirection { Forward = 0, Up = 1, Down = 2 }

/// <summary>
/// Pooled trigger hitbox activated per attack swing.
/// One AttackHitbox child per attack direction on the player.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class AttackHitbox : MonoBehaviour
{
    [SerializeField] private AttackDirection direction;
    [SerializeField] private int damage = 5;

    /// <summary>Raised when a pogo-eligible target is hit while player is airborne.</summary>
    public static event Action OnPogoHit;

    private readonly HashSet<Collider2D> _hitThisSwing = new HashSet<Collider2D>();
    private Collider2D _col;
    private bool _isActive;

    private void Awake()
    {
        _col = GetComponent<Collider2D>();
        _col.isTrigger = true;
        gameObject.SetActive(false);
    }

    /// <summary>Activate the hitbox for one swing. Call from PlayerCombat.</summary>
    public void Activate(int dmg)
    {
        damage = dmg;
        _hitThisSwing.Clear();
        gameObject.SetActive(true);
        _isActive = true;
    }

    /// <summary>Deactivate the hitbox after the swing window closes.</summary>
    public void Deactivate()
    {
        _isActive = false;
        gameObject.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!_isActive) return;
        if (_hitThisSwing.Contains(other)) return;

        var damageable = other.GetComponent<IDamageable>();
        if (damageable == null) return;

        _hitThisSwing.Add(other);

        Vector2 knockDir = (other.transform.position - transform.position).normalized;
        var info = new DamageInfo(damage, knockDir, 3f, DamageType.Physical, false, "Player");
        damageable.TakeDamage(info);

        HitStop.Instance?.Trigger(0.04f);

        if (direction == AttackDirection.Down)
            OnPogoHit?.Invoke();
    }
}
