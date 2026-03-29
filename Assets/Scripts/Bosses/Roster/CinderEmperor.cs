using System.Collections;
using UnityEngine;

namespace Bosses
{
    /// <summary>
    /// Volcanic Depths boss. Lava pool creation, meteor shower, fire aura.
    /// Stub: SelectNextAttack and PerformAttack ready for full implementation.
    /// </summary>
    public class CinderEmperor : BossBase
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
