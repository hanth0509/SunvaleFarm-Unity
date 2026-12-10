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

        [Header("Exp")]
        [SerializeField] private int baseExp = 100;
        [Tooltip("How many exp required to level up")]
        [SerializeField] private float expMultiplier = 1.1f;
#pragma warning restore CS0414

        public int Level => level;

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
