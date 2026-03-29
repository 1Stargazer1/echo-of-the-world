using System.Collections;
using UnityEngine;

namespace Bosses
{
    /// <summary>
    /// Final boss. Two-phase fight, soul absorption, narrative climax.
    /// Stub: SelectNextAttack and PerformAttack ready for full implementation.
    /// </summary>
    public class UnfinishedKing : BossBase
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
