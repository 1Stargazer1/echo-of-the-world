using System.Collections;
using UnityEngine;

/// <summary>
/// Abstract base for player spells. Provides lifecycle management and shared
/// soul-cost / damage configuration. Concrete spells extend this.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public abstract class SpellBase : MonoBehaviour
{
    [SerializeField] protected int damage = 15;
    [SerializeField] protected float speed = 10f;
    [SerializeField] protected float lifetime = 3f;
    [SerializeField] protected ParticleSystem hitParticles;

    protected Rigidbody2D Rb;
    protected Vector2 Direction;

    protected virtual void Awake()
    {
        Rb = GetComponent<Rigidbody2D>();
        Rb.gravityScale = 0f;
        Destroy(gameObject, lifetime);
    }

    public virtual void Launch(Vector2 direction)
    {
        Direction = direction.normalized;
        Rb.velocity = Direction * speed;
        float angle = Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    protected virtual void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) return;
        var dmg = other.GetComponent<IDamageable>();
        if (dmg != null)
        {
            dmg.TakeDamage(new DamageInfo(damage, Direction, 2f, DamageType.Void, false, "PlayerSpell"));
            hitParticles?.transform.SetParent(null);
            hitParticles?.Play();
            OnHit(other);
        }
        else if (!other.isTrigger)
        {
            OnHit(other);
        }
    }

    protected virtual void OnHit(Collider2D other) => Destroy(gameObject);
}
