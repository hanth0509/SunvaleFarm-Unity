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
        [SerializeField] private Sprite shopPreview;

        public Sprite ShopPreview => shopPreview != null ? shopPreview : crop != null ? crop.thumnail : thumnail;
        public int GrowHours => grows != null && grows.Length > 0 ? grows[grows.Length - 1].hour : 0;

        [Header("Regrowable")]
        public bool regrowable = false;
        public int dayToRegrow = 12;
    }
}
