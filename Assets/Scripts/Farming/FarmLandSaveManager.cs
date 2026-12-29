using GameDateTime;
using GameSave;
using System.Collections.Generic;
using UnityEngine;
using Utilities;

namespace Farming
{
    public class FarmLandSaveManager : Singleton<FarmLandSaveManager>
    {
        private static List<FarmSaveData> SaveData = null;
        public static List<FarmSaveData> CurrentSaveData
        {
            get
            {
                return SaveData;
            }
        }
        public static void Load(FarmSaveData[] farmSaveDatas)
        {
            if(SaveData != null) SaveData.Clear();
            SaveData = new List<FarmSaveData>(farmSaveDatas);

            if(Instance != null)
            {
                Instance.LoadSaveData(SaveData);
                for(int i = 0; i < Instance._farmLands.Count; i++)
                {
                    Instance._farmLands[i].DoNotSave = true;
                }
            }
        }

        public static void Reset()
        {
            SaveData = null;
        }

        [Header("Farm Lands")]
        [SerializeField] private GameObject farm;
        [SerializeField] private List<FarmLand> _farmLands = new();

        public IReadOnlyList<FarmLand> FarmLands => _farmLands;

        [Header("Save Data")]
        [SerializeField] private List<FarmSaveData> _farmSaves = new();
        //[SerializeField] private List<CropSaveData> cropSaves = new();

        protected override void AwakeSingleton()
        {
            // Initialize farm and farm save data
            if(farm != null)
            {
                FarmLand[] farms = farm.GetComponentsInChildren<FarmLand>();
                foreach(FarmLand land in farms)
                {
                    _farmLands.Add(land);
                    land.ID = _farmLands.Count - 1;

                    // Create save data
                    _farmSaves.Add(new FarmSaveData(land.SaveData));
                }
            }
            else
            {
                Debug.LogWarning("[Farm Land Save Manager] Unable to initialize farm land as farm object is not found");
            }
        }

        private void Start()
        {
            if(SaveData != null)
            {
                LoadSaveData(SaveData);
            }
        }

        public static void UpdateFarmLandState(GameTime gameTime)
        {
            if(SaveData != null)
            {
                for (int i = 0; i < SaveData.Count; i++)
                {
                    FarmSaveData saveData = SaveData[i]; // Get the save data struct (This step is essential to change the structure data)
                    saveData.NewDay(gameTime);
                    SaveData[i] = saveData; // Put back the updated data
                }
            }
        }

        private void LoadSaveData(List<FarmSaveData> saves)
        {
            for(int i = 0; i < saves.Count; i++)
            {
                _farmLands[i].Load(saves[i]);
                _farmSaves[i] = saves[i];
            }
        }

        public void Save(FarmSaveData saveData)
        {
            if(saveData.id < 0 || saveData.id > _farmLands.Count)
            {
                return;
            }

            _farmSaves[saveData.id] = saveData;

            if(SaveData == null)
            {
                SaveData = new List<FarmSaveData>(_farmSaves);
            }
            else
            {
                SaveData[saveData.id] = saveData;
            }
        }
    }
}
