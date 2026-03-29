using System.Collections;
using UnityEngine;
using Core;
using Player;

namespace World
{
    /// <summary>
    /// Trigger collider on a doorway. When the player walks through, loads the next room.
    /// Supports ability gating (e.g. requires Dash or DoubleJump to pass).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class RoomTransition : MonoBehaviour
    {
        public enum RequiredAbility { None, Dash, WallJump, DoubleJump, Swim, DreamNail, NailArts }

        [SerializeField] private string targetSceneName;
        [SerializeField] private string targetEntryPointID = "default";
        [SerializeField] private RequiredAbility requiredAbility = RequiredAbility.None;
        [SerializeField] private GameObject lockedIndicator;

        private void Awake()
        {
            var col = GetComponent<Collider2D>();
            col.isTrigger = true;
            if (lockedIndicator != null) lockedIndicator.SetActive(false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            if (!MeetsRequirement(other)) { ShowLocked(); return; }

            ServiceLocator.Get<SceneLoader>()?.LoadRoom(targetSceneName, targetEntryPointID);
        }

        private bool MeetsRequirement(Collider2D playerCol)
        {
            if (requiredAbility == RequiredAbility.None) return true;
            var data = playerCol.GetComponentInParent<PlayerData>();
            if (data == null) return true;
            return requiredAbility switch
            {
                RequiredAbility.Dash       => data.canDash,
                RequiredAbility.WallJump   => data.canWallJump,
                RequiredAbility.DoubleJump => data.canDoubleJump,
                RequiredAbility.Swim       => data.canSwim,
                RequiredAbility.DreamNail  => data.canDreamNail,
                RequiredAbility.NailArts   => data.canNailArts,
                _                          => true,
            };
        }

        private void ShowLocked()
        {
            if (lockedIndicator == null) return;
            StopAllCoroutines();
            StartCoroutine(FlashLocked());
        }

        private IEnumerator FlashLocked()
        {
            lockedIndicator.SetActive(true);
            yield return new WaitForSeconds(1.5f);
            lockedIndicator.SetActive(false);
        }
    }
}
