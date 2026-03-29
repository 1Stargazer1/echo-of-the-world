using System.Collections;
using UnityEngine;

/// <summary>
/// Great Slash — wide forward strike dealing 2.5× nail damage.
/// The default nail art; unlocked with the first nail art ability.
/// </summary>
public class GreatSlash : NailArtBase
{
    [SerializeField] private AttackHitbox wideHitbox;

    public override IEnumerator Execute(int baseDamage)
    {
        if (releaseSound != null)
            ServiceLocator.Get<Audio.AudioManager>()?.PlaySFX(releaseSound);
        wideHitbox?.Activate(Mathf.RoundToInt(baseDamage * 2.5f));
        yield return new WaitForSeconds(0.35f);
        wideHitbox?.Deactivate();
    }
}
