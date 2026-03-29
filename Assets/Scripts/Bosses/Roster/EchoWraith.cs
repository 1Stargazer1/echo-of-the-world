using System.Collections;
using UnityEngine;

namespace Bosses
{
    /// <summary>
    /// Dream Realm boss. Mirror clones, phase through walls, dream nail required to reveal true form.
    /// Stub: SelectNextAttack and PerformAttack ready for full implementation.
    /// </summary>
    public class EchoWraith : BossBase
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
