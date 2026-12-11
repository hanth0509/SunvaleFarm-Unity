using System;
using UnityEngine;

namespace Entity
{
    public class CharacterStatusBase : MonoBehaviour
    {
        [Header("Status")]
        [Header("Level")]
        [SerializeField] private int level = 1;
        // Retain serialized progression settings for existing prefabs.
#pragma warning disable CS0414
        [Tooltip("How the level affect the values of the character such as hp, attack and speed. Value = level * levelMultiplier")]
        [SerializeField] private float levelMultiplier = 1.1f;

#pragma warning restore CS0414

        [Header("Exp")]
        [SerializeField] private int baseExp = 100;
        [Tooltip("How many exp required to level up")]
        [SerializeField] private float expMultiplier = 1.1f;

        protected virtual long TotalExperience => 0;

        public int Level => GetExperienceProgress().Level;

        public (int Level, long CurrentXp, int RequiredXp) GetExperienceProgress()
        {
            int currentLevel = Mathf.Max(1, level);
            long remainingXp = TotalExperience;

            while (true)
            {
                double scaledXp = Math.Max(1, baseExp) * Math.Pow(Mathf.Max(1f, expMultiplier), currentLevel - 1);
                int requiredXp = (int)Math.Min(int.MaxValue, Math.Round(scaledXp, MidpointRounding.AwayFromZero));
                if (remainingXp < requiredXp || currentLevel == int.MaxValue)
                    return (currentLevel, remainingXp, requiredXp);

                remainingXp -= requiredXp;
                currentLevel++;
            }
        }

        public Action OnDie { get; set; }

        private void Awake()
        {
            CharacterStatusAwake();
        }

        protected virtual void CharacterStatusAwake()
        {

        }

        public virtual void Load(CharacterStatusBase source)
        {
        }

    }
}
