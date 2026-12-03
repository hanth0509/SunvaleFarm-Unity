using Farming;
using UnityEngine;

namespace Inventory
{
    [System.Serializable]
    public struct GrowData
    {
        public int hour;
        public GameObject displayPrefab;
    }

    [CreateAssetMenu(fileName = "New Seed", menuName = "Inventory/New Seed Data")]
    public class SeedData : ItemData
    {
        [Header("Crop Grow")]
        public GrowData[] grows;
        public Crop cropPrefab;

        [Header("Yield")]
        public ItemData crop;

        [Header("Regrowable")]
        public bool regrowable = false;
        public int dayToRegrow = 12;
    }
}