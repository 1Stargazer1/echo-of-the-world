using System.Collections;
using UnityEngine;
using Endgame;

namespace Endgame
{
    /// <summary>Dream version of the Hollow Warden — faster, more aggressive, new slam wave attack.</summary>
    public class DreamHollowWarden : DreamBossBase
    {
        protected override void SelectNextAttack() { }
        protected override IEnumerator PerformAttack() { yield break; }
    }

    /// <summary>Dream version of Crystalwing — adds crystal shard rain and two-phase dive.</summary>
    public class DreamCrystalwing : DreamBossBase
    {
        protected override void SelectNextAttack() { }
        protected override IEnumerator PerformAttack() { yield break; }
    }

    /// <summary>Dream version of Tide Sovereign — adds tidal surge and poison bubble barrage.</summary>
    public class DreamTideSovereign : DreamBossBase
    {
        protected override void SelectNextAttack() { }
        protected override IEnumerator PerformAttack() { yield break; }
    }

    /// <summary>Dream Absolute Radiance — the secret ending's ultimate boss. Full pattern suite.</summary>
    public class AbsoluteRadiance : DreamBossBase
    {
        [Header("Radiance Settings")]
        [SerializeField] private GameObject orbPrefab;
        [SerializeField] private float orbSpeed = 8f;
        [SerializeField] private int   orbCount = 8;

        private enum RadianceAttack { OrbBurst, PlatformSpikes, BeamSweep, FinalForm }
        private RadianceAttack _next;
        private int _attackCycle;

        protected override void SelectNextAttack()
        {
            RadianceAttack[] cycle =
            {
                RadianceAttack.OrbBurst,
                RadianceAttack.PlatformSpikes,
                RadianceAttack.BeamSweep,
                RadianceAttack.OrbBurst,
                RadianceAttack.FinalForm
            };
            _next = cycle[_attackCycle % cycle.Length];
            _attackCycle++;
        }

        protected override IEnumerator PerformAttack()
        {
            switch (_next)
            {
                case RadianceAttack.OrbBurst:     yield return OrbBurst();     break;
                case RadianceAttack.PlatformSpikes: yield return PlatformSpikes(); break;
                case RadianceAttack.BeamSweep:    yield return BeamSweep();    break;
                case RadianceAttack.FinalForm:    yield return FinalForm();    break;
            }
        }

        private IEnumerator OrbBurst()
        {
            if (orbPrefab == null) { yield break; }
            for (int i = 0; i < orbCount; i++)
            {
                float angle = i * (360f / orbCount) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                SpawnProjectile(orbPrefab, transform.position, dir, orbSpeed, 20);
            }
            yield return new WaitForSeconds(2f);
        }

        private IEnumerator PlatformSpikes()
        {
            // Spikes rise from platform edges — implemented via platform child triggers
            Anim?.SetTrigger("PlatformSpike");
            yield return new WaitForSeconds(1.5f);
        }

        private IEnumerator BeamSweep()
        {
            Anim?.SetTrigger("BeamSweep");
            yield return new WaitForSeconds(2f);
        }

        private IEnumerator FinalForm()
        {
            // Transition to full-screen pattern — placeholder for scene-driven sequence
            Anim?.SetTrigger("FinalForm");
            yield return new WaitForSeconds(3f);
        }
    }
}
