using UnityEngine;

namespace Audio
{
    /// <summary>
    /// Central SFX registry ScriptableObject. Assign clips in the Inspector.
    /// Reference via ServiceLocator or a direct [SerializeField] on consumers.
    /// </summary>
    [CreateAssetMenu(fileName = "SFXLibrary", menuName = "Hollow/SFX Library")]
    public class SFXLibrary : ScriptableObject
    {
        [Header("Player — Footsteps")]
        public AudioClip[] footstepGrass;
        public AudioClip[] footstepStone;
        public AudioClip[] footstepMetal;
        public AudioClip[] footstepWood;
        public AudioClip[] footstepWater;

        [Header("Player — Movement")]
        public AudioClip jump;
        public AudioClip doubleJump;
        public AudioClip land;
        public AudioClip dashActivate;
        public AudioClip dashEnd;
        public AudioClip wallSlide;

        [Header("Player — Combat")]
        public AudioClip attack1;
        public AudioClip attack2;
        public AudioClip attack3;
        public AudioClip heal;
        public AudioClip healComplete;
        public AudioClip takeDamage;
        public AudioClip death;
        public AudioClip spellCast;
        public AudioClip nailArtCharge;
        public AudioClip nailArtRelease;

        [Header("UI")]
        public AudioClip menuSelect;
        public AudioClip menuConfirm;
        public AudioClip menuBack;
        public AudioClip charmEquip;
        public AudioClip mapOpen;

        [Header("World")]
        public AudioClip benchRest;
        public AudioClip itemPickup;
        public AudioClip geoPickup;
        public AudioClip chestOpen;
        public AudioClip doorOpen;
        public AudioClip breakableWallBreak;
        public AudioClip transitionWhoosh;

        [Header("Enemy")]
        public AudioClip enemyAlert;
        public AudioClip enemyAttack;
        public AudioClip enemyHit;
        public AudioClip enemyDeath;

        [Header("Boss")]
        public AudioClip bossIntroRoar;
        public AudioClip bossPhaseTransition;
        public AudioClip bossHit;
        public AudioClip bossDeath;
    }
}
