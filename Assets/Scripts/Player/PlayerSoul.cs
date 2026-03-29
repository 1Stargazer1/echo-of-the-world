using UnityEngine;
using Core;

namespace Player
{
    /// <summary>
    /// Manages the Soul resource used for healing and spells.
    /// </summary>
    public class PlayerSoul : MonoBehaviour, ISaveable
    {
        [SerializeField] private PlayerData data;

        public int CurrentSoul { get; private set; }
        public int MaxSoul { get; private set; }
        public float NormalizedSoul => MaxSoul > 0 ? (float)CurrentSoul / MaxSoul : 0f;

        public string SaveID => "PlayerSoul";

        private void Awake()
        {
            MaxSoul = data.startingMaxSoul;
            CurrentSoul = 0;
        }

        public void GainSoul(int amount)
        {
            CurrentSoul = Mathf.Min(MaxSoul, CurrentSoul + amount);
            GameEvents.RaiseSoulChanged(CurrentSoul, MaxSoul);
        }

        public bool ConsumeSoul(int amount)
        {
            if (CurrentSoul < amount) return false;
            CurrentSoul -= amount;
            GameEvents.RaiseSoulChanged(CurrentSoul, MaxSoul);
            return true;
        }

        public bool HasSoul(int amount) => CurrentSoul >= amount;

        /// <summary>Called by VesselFragmentManager when a new vessel is completed.</summary>
        public void UpgradeMaxSoul(int amount)
        {
            MaxSoul += amount;
            GameEvents.RaiseSoulChanged(CurrentSoul, MaxSoul);
        }

        public object CaptureState() =>
            new SaveState { currentSoul = CurrentSoul, maxSoul = MaxSoul };

        public void RestoreState(object state)
        {
            if (state is SaveState s)
            {
                MaxSoul = s.maxSoul;
                CurrentSoul = Mathf.Clamp(s.currentSoul, 0, MaxSoul);
                GameEvents.RaiseSoulChanged(CurrentSoul, MaxSoul);
            }
        }

        [System.Serializable]
        private struct SaveState { public int currentSoul, maxSoul; }
    }
}
