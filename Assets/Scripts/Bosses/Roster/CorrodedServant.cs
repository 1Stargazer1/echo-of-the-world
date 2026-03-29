using System.Collections;
using UnityEngine;

namespace Bosses
{
    /// <summary>
    /// Rusted Factory boss. Unlocks wall jump. Gear throws, toxic gas, laser grids.
    /// Stub: SelectNextAttack and PerformAttack ready for full implementation.
    /// </summary>
    public class CorrodedServant : BossBase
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
