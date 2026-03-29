using System.Collections;
using UnityEngine;

namespace Bosses
{
    /// <summary>
    /// Crystal Spire mini-boss. Fast melee combos, shield phases, vertical slam.
    /// Stub: SelectNextAttack and PerformAttack ready for full implementation.
    /// </summary>
    public class SpireKnight : BossBase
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
