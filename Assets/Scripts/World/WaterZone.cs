using UnityEngine;

namespace World
{
    /// <summary>
    /// Trigger zone that enables swim mode on the player.
    /// If the player lacks the Swim ability, they take hazard damage instead.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class WaterZone : MonoBehaviour
    {
        [SerializeField] private int drowningDamagePerSecond = 2;

        private void Awake() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            var ctrl = other.GetComponentInParent<Player.PlayerController>();
            var data = other.GetComponentInParent<Player.PlayerData>();

            if (ctrl == null) return;

            if (data != null && data.canSwim)
            {
                ctrl.SetSwimMode(true);
            }
            else
            {
                // No swim ability: start dealing hazard damage
                var health = other.GetComponentInParent<Player.PlayerHealth>();
                var info = new DamageInfo(999, Vector2.up, 8f, DamageType.Fall, true);
                health?.TakeDamage(info);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            other.GetComponentInParent<Player.PlayerController>()?.SetSwimMode(false);
        }
    }
}
