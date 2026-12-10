using System.Collections.Generic;
using SceneTransition;
using System.IO;
using System.Linq;
using Player;
using UnityEditor;
using UnityEngine;
using System;
using GameSave;

namespace Layer_lab._3D_Casual_Character
{
    public enum PartsType
    {
        Earrings,
        Eyes,
        Brows,
        HairAcc,
        RightHand,
        Mouth,
        Mask,
        Bracelet,
        LeftHand,
        Hair,
        Face,
        Headgear,
        Top,
        Bottom,
        Bag,
        Shoes,
        Glove,
        EyeWear,
        Body
    }
    

    public class CharacterSkinController : MonoBehaviour
    {
        public GameObject Character;
        public static CharacterSkinController Instance { get; set; }
        public Parts[] GetOutfitParts() => PartsList.ToArray();

        private List<Parts> PartsList { get; set; } = new();
        private Animator Animator { get; set; }
        private CharacterCustomizationData customizationData;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            Init();
        }

        public void Init()
        {
            PartsList.Clear();
            PartsList = Character.GetComponentsInChildren<Parts>().ToList();
            Animator = Character.GetComponentInChildren<Animator>();
            var transition = SceneTransitionManager.Instance;
            if (transition != null && transition.IsEditingOutfit)
                transition.SetOutfitPreview(GetOutfitParts());

            UIControl.Instance.Init();
        }
        
        public void SaveActivePartsIndexes()
{
    customizationData = new CharacterCustomizationData();

    foreach (var part in PartsList)
    {
        bool hasActiveItem = false;  // Biến kiểm tra xem có phần tử nào active không

        for (int i = 0; i < part.parts.Count; i++)
        {
            if (part.parts[i].gameObject.activeSelf)  // Kiểm tra GameObject đang active
            {
                hasActiveItem = true;  // Có ít nhất một phần tử active
                switch (part.PartsType)
                {
                    case PartsType.Earrings:
                        customizationData.EarringsIndex = i;
                        break;
                    case PartsType.Eyes:
                        customizationData.EyesIndex = i;
                        break;
                    case PartsType.Brows:
                        customizationData.BrowsIndex = i;
                        break;
                    case PartsType.Mouth:
                        customizationData.MouthIndex = i;
                        break;
                    case PartsType.Mask:
                        customizationData.MaskIndex = i;
                        break;
                    case PartsType.Hair:
                        customizationData.HairIndex = i;
                        break;
                    case PartsType.Headgear:
                        customizationData.HeadgearIndex = i;
                        break;
                    case PartsType.Top:
                        customizationData.TopIndex = i;
                        break;
                    case PartsType.Bottom:
                        customizationData.BottomIndex = i;
                        break;
                    case PartsType.Bag:
                        customizationData.BagIndex = i;
                        break;
                    case PartsType.Shoes:
                        customizationData.ShoesIndex = i;
                        break;
                    case PartsType.Glove:
                        customizationData.GloveIndex = i;
                        break;
                    case PartsType.EyeWear:
                        customizationData.EyeWearIndex = i;
                        break;

                }
            }
        }

        if (!hasActiveItem)
        {
            switch (part.PartsType)
            {
                case PartsType.Earrings:
                    customizationData.EarringsIndex = -1;
                    break;
                case PartsType.Eyes:
                    customizationData.EyesIndex = -1;
                    break;
                case PartsType.Brows:
                    customizationData.BrowsIndex = -1;
                    break;
                case PartsType.Mouth:
                    customizationData.MouthIndex = -1;
                    break;
                case PartsType.Mask:
                    customizationData.MaskIndex = -1;
                    break;
                case PartsType.Hair:
                    customizationData.HairIndex = -1;
                    break;
                case PartsType.Headgear:
                    customizationData.HeadgearIndex = -1;
                    break;
                case PartsType.Top:
                    customizationData.TopIndex = -1;
                    break;
                case PartsType.Bottom:
                    customizationData.BottomIndex = -1;
                    break;
                case PartsType.Bag:
                    customizationData.BagIndex = -1;
                    break;
                case PartsType.Shoes:
                    customizationData.ShoesIndex = -1;
                    break;
                case PartsType.Glove:
                    customizationData.GloveIndex = -1;
                    break;
                case PartsType.EyeWear:
                    customizationData.EyeWearIndex = -1;
                    break;
            }
        }
    }

    SaveToJson();
}

        void SaveToJson()
        {
            string json = JsonUtility.ToJson(customizationData, true); // Chuyển đối tượng thành JSON
            string filePath = Path.Combine(Application.persistentDataPath, "characterCustomization.json");

            File.WriteAllText(filePath, json); // Lưu vào file
        }
        
        public void PlayAnimation(AnimationClip clip)
        {
            Animator.CrossFadeInFixedTime(clip.name, 0.25f);
        }
        
        public void SetItem(PartsType partsType, int idx)
        {
            for (int i = 0; i < PartsList.Count; i++)
            {
                if(PartsList[i].PartsType != partsType) continue;
                PartsList[i].SetParts(idx);
            }
        }
   
        public void UnEquipPartsByType(PartsType type)
        {
            for (int i = 0; i < PartsList.Count; i++)
            {
                if (PartsList[i].PartsType == type)
                {
                    PartsList[i].AllUnEquipItem();
                }
            }
        }

    }
}
        

