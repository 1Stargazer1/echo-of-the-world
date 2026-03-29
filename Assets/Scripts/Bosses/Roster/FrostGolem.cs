using System.Collections;
using UnityEngine;

namespace Bosses
{
    /// <summary>
    /// Glacial Wastes boss. Ice spike fields, freeze zones, ice wall summon.
    /// Stub: SelectNextAttack and PerformAttack ready for full implementation.
    /// </summary>
    public class FrostGolem : BossBase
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
