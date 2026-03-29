using System.Collections;
using UnityEngine;

namespace Bosses
{
    /// <summary>
    /// The Abyss boss. Unlocks void dash. Massive shockwaves, pillar slams, darkness zones.
    /// Stub: SelectNextAttack and PerformAttack ready for full implementation.
    /// </summary>
    public class AbyssalColossus : BossBase
    {
        private int _attackIndex;

        protected override void SelectNextAttack()
        {
            // TODO: populate attack rotation
            _attackIndex++;
        }

        protected override IEnumerator PerformAttack()
        {
            // TODO: implement attack patterns
            yield return new WaitForSeconds(1f);
        }
    }
}
