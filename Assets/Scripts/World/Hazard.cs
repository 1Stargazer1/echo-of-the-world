using UnityEngine;
using Utilities;

namespace World
{
    /// <summary>
    /// Trigger collider that deals damage to the player on contact (spikes, acid, fire).
    /// Continuous-damage zones re-apply every <see cref="continuousDamageInterval"/> seconds.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Hazard : MonoBehaviour
    {
        [SerializeField] private int damage = 1;
        [SerializeField] private bool killsInstantly;
        [SerializeField] private float continuousDamageInterval = 0.5f;
        [SerializeField] private DamageType damageType = DamageType.Physical;

        private Timer _cooldown;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void Update()
        {
            _cooldown.Tick(Time.deltaTime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            ApplyDamage(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (_cooldown.IsRunning) return;
            ApplyDamage(other);
        }

        private void ApplyDamage(Collider2D other)
        {
            var health = GetPlayerHealth(other);
            if (health == null) return;

            _cooldown = new Timer(continuousDamageInterval);
            _cooldown.Start(continuousDamageInterval);

            int dmg = killsInstantly ? 999 : damage;
            Vector2 knockback = (other.transform.position - transform.position).normalized;
            var info = new DamageInfo(dmg, knockback, killsInstantly ? 0f : 4f, damageType, killsInstantly);
            health.TakeDamage(info);
        }

        private Player.PlayerHealth GetPlayerHealth(Collider2D col)
        {
            if (!col.CompareTag("Player")) return null;
            return col.GetComponentInParent<Player.PlayerHealth>();
        }
    }
}
