using System.Collections;
using UnityEngine;

/// <summary>
/// Dash Slash — quick forward lunge that deals 2× damage. Best used in the air.
/// Requires Dash ability to unlock.
/// </summary>
public class DashSlash : NailArtBase
{
    [SerializeField] private AttackHitbox slashHitbox;
    [SerializeField] private float lungeDist = 3f;

    public override IEnumerator Execute(int baseDamage)
    {
        if (releaseSound != null)
            ServiceLocator.Get<Audio.AudioManager>()?.PlaySFX(releaseSound);

        var rb = GetComponentInParent<Rigidbody2D>();
        var sprite = GetComponentInParent<SpriteRenderer>();
        float dir = sprite != null && sprite.flipX ? -1f : 1f;

        slashHitbox?.Activate(Mathf.RoundToInt(baseDamage * 2f));

        if (rb != null)
            rb.velocity = new Vector2(dir * (lungeDist / 0.2f), rb.velocity.y * 0.3f);

        yield return new WaitForSeconds(0.2f);
        slashHitbox?.Deactivate();
    }
}
