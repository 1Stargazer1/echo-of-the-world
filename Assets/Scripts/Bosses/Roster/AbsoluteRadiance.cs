using System.Collections;
using UnityEngine;

namespace Bosses
{
    /// <summary>
    /// Secret final boss. Beam arrays, light pillars, requires dream nail. True ending gate.
    /// Stub: SelectNextAttack and PerformAttack ready for full implementation.
    /// </summary>
    public class AbsoluteRadiance : BossBase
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
