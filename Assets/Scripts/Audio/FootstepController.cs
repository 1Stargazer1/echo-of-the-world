using UnityEngine;
using Core;

namespace Audio
{
    /// <summary>
    /// Surface-aware footstep audio. Raycasts downward to detect surface material,
    /// then picks a random clip from the matching array in SFXLibrary.
    /// Called by PlayerAnimator animation events.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class FootstepController : MonoBehaviour
    {
        public enum SurfaceType { Grass, Stone, Metal, Wood, Water, Default }

        [SerializeField] private SFXLibrary sfxLibrary;
        [SerializeField] private float raycastDistance = 0.7f;
        [SerializeField] private LayerMask groundLayer;
        [SerializeField] private float volumeScale = 0.6f;

        private AudioSource _src;

        private void Awake() => _src = GetComponent<AudioSource>();

        public void PlayFootstep()
        {
            var surface = DetectSurface();
            var clips = GetClipsForSurface(surface);
            if (clips == null || clips.Length == 0) return;
            var clip = clips[Random.Range(0, clips.Length)];
            _src.PlayOneShot(clip, volumeScale);
        }

        private SurfaceType DetectSurface()
        {
            var hit = Physics2D.Raycast(transform.position, Vector2.down, raycastDistance, groundLayer);
            if (!hit) return SurfaceType.Default;

            string tag = hit.collider.tag;
            return tag switch
            {
                "Grass"  => SurfaceType.Grass,
                "Stone"  => SurfaceType.Stone,
                "Metal"  => SurfaceType.Metal,
                "Wood"   => SurfaceType.Wood,
                "Water"  => SurfaceType.Water,
                _        => SurfaceType.Stone, // default
            };
        }

        private AudioClip[] GetClipsForSurface(SurfaceType surface) => surface switch
        {
            SurfaceType.Grass  => sfxLibrary?.footstepGrass,
            SurfaceType.Stone  => sfxLibrary?.footstepStone,
            SurfaceType.Metal  => sfxLibrary?.footstepMetal,
            SurfaceType.Wood   => sfxLibrary?.footstepWood,
            SurfaceType.Water  => sfxLibrary?.footstepWater,
            _                  => sfxLibrary?.footstepStone,
        };
    }
}
