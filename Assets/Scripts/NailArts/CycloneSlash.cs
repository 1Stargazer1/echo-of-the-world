using System.Collections;
using UnityEngine;

/// <summary>
/// Cyclone Slash — spinning attack that hits all directions for 1.5× damage
/// and moves the player slowly forward. Unlocked mid-game.
/// </summary>
public class CycloneSlash : NailArtBase
{
    [SerializeField] private AttackHitbox spinHitbox;
    [SerializeField] private float spinDuration = 0.8f;

    public override IEnumerator Execute(int baseDamage)
    {
        if (releaseSound != null)
            ServiceLocator.Get<Audio.AudioManager>()?.PlaySFX(releaseSound);

        spinHitbox?.Activate(Mathf.RoundToInt(baseDamage * 1.5f));
        float elapsed = 0f;
        var rb = GetComponentInParent<Rigidbody2D>();
        while (elapsed < spinDuration)
        {
            elapsed += Time.deltaTime;
            // Slight forward drift
            if (rb != null)
                rb.velocity = new Vector2(rb.velocity.x * 0.5f, rb.velocity.y);
            yield return null;
        }
        spinHitbox?.Deactivate();
    }
}
