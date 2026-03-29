using UnityEngine;

/// <summary>
/// Simple physics-less projectile. Moves in a straight line, deals damage on contact,
/// and destroys itself after a set lifetime or on collision.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Projectile : MonoBehaviour
{
    [SerializeField] private float lifetime = 4f;
    [SerializeField] private bool destroyOnHit = true;

    private int _damage;
    private Vector2 _direction;
    private float _speed;
    private bool _fromPlayer;

    private Rigidbody2D _rb;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _rb.gravityScale = 0f;
        var col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    /// <summary>Initialise direction, speed, and damage. Call after Instantiate.</summary>
    public void Init(Vector2 dir, float speed, int damage, bool fromPlayer = false)
    {
        _direction  = dir.normalized;
        _speed      = speed;
        _damage     = damage;
        _fromPlayer = fromPlayer;
        _rb.velocity = _direction * _speed;

        Destroy(gameObject, lifetime);

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Ignore same-team hits
        if (_fromPlayer && other.CompareTag("Player")) return;
        if (!_fromPlayer && other.CompareTag("Enemy"))  return;

        var damageable = other.GetComponent<IDamageable>();
        if (damageable != null)
        {
            var info = new DamageInfo(_damage, _direction, 3f, DamageType.Physical, false,
                _fromPlayer ? "PlayerProjectile" : "EnemyProjectile");
            damageable.TakeDamage(info);
            if (destroyOnHit) Destroy(gameObject);
        }
        else if (!other.isTrigger)
        {
            // Hit solid geometry
            if (destroyOnHit) Destroy(gameObject);
        }
    }
}
