using System.Collections;
using UnityEngine;

namespace Bosses
{
    /// <summary>
    /// Fungal Caverns boss. Unlocks double jump. Spore clouds, vine traps, summons mushroom minions.
    /// Stub: SelectNextAttack and PerformAttack ready for full implementation.
    /// </summary>
    public class MireWitch : BossBase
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
