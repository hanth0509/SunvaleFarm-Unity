using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameSave;
using Layer_lab._3D_Casual_Character;
using UnityEngine;

public class PlayerSkinController : MonoBehaviour
{
    private List<Parts> PartsList { get; set; } = new();
    private CharacterCustomizationData customizationData;

    void Start()
    {
        PartsList.Clear();
        PartsList = gameObject.GetComponentsInChildren<Parts>().ToList();
        LoadCustomizationData();
    }

      public void LoadCustomizationData()
        {
            string filePath = Path.Combine(Application.persistentDataPath, "characterCustomization.json");

            if (File.Exists(filePath))
            {
                string json = File.ReadAllText(filePath);
                customizationData = JsonUtility.FromJson<CharacterCustomizationData>(json); // Chuyển JSON thành đối tượng

                ApplyCustomizationData();
            }
        }

        void ApplyCustomizationData()
        {
            PartsList[0].SetParts(customizationData.BagIndex);
            PartsList[1].SetParts(customizationData.BottomIndex);
            PartsList[2].SetParts(customizationData.EarringsIndex);
            PartsList[3].SetParts(customizationData.EyesIndex);
            PartsList[4].SetParts(customizationData.BrowsIndex);
            PartsList[5].SetParts(customizationData.EyeWearIndex);
            PartsList[6].SetParts(customizationData.GloveIndex);
            PartsList[7].SetParts(customizationData.HeadgearIndex);
            PartsList[8].SetParts(customizationData.HairIndex);
            PartsList[9].SetParts(customizationData.MouthIndex);
            PartsList[10].SetParts(customizationData.MaskIndex);
            PartsList[11].SetParts(customizationData.ShoesIndex);
            PartsList[12].SetParts(customizationData.TopIndex);
        }

}
