using GameDateTime;
using Interactable;
using Inventory;
using UnityEngine;
using Utilities;
using QuickOutline;
using GameSave;

namespace Farming
{
    public enum FarmLandState 
    {
        Soil,
        Farmland,
        Watered
    }
    
    public class FarmLand : MonoBehaviour, ITimeChecker, IInteractable
    {
        [Header("Data")]
        [SerializeField] private int id = -1;
        [SerializeField] private bool doNotSave = false;
        public bool DoNotSave { get { return doNotSave; } set { doNotSave = value; } }

        [Header("Configuration")]
        [SerializeField] FarmLandConfig config;
        [SerializeField] private FarmLandState currentState;
        [SerializeField] private GameObject dirt;
        [SerializeField] private GameObject hoeDirt;
        [SerializeField] private GameObject selectObject;
        [SerializeField] private Outline outline;
        [SerializeField] private Renderer _dirtRenderer;

        [Header("Yield")]
        [SerializeField] private Crop crop;
        [SerializeField] private Transform cropTransform;

        public SeedData PlantedSeed => crop != null ? crop.Seed : null;
        internal Crop CurrentCrop => crop;
        internal Sprite HarvestIcon => config != null ? config.harvestIcon : null;
        internal Transform CropPoint => cropTransform != null ? cropTransform : transform;
        public FarmLandState CurrentState { get { return currentState; } }
        public int ID { get { return id; } set { id = value; } }
        public FarmSaveData SaveData
        {
            get
            {
                FarmSaveData data;
                if(crop == null)
                {
                    data = new FarmSaveData(ID, currentState);
                }
                else
                {
                    CropSaveData cropData = new CropSaveData(crop.Seed, (int)crop.GrowHour, crop.State);
                    data = new FarmSaveData(ID, currentState, cropData);
                }

                return data;
            }
        }

        private void OnDestroy()
        {
            if (gameObject.scene.name == "SunvaleFarmPreview")
                return;

            // Save the data before destroy
            if(!doNotSave)
                FarmLandSaveManager.Instance.Save(SaveData);

            GameTimeManager.Instance.RemoveListener(this); // Make sure remove the ITimeChecker listener to prevent any null reference exception
        }

        private void Awake()
        {
            if(dirt == null)
            {
                dirt = transform.GetChild(0).gameObject;
            }

            if(hoeDirt == null)
            {
                hoeDirt = transform.GetChild(1).gameObject;
            }

            if(selectObject == null)
            {
                selectObject = transform.GetChild(2).gameObject;
            }

            if(cropTransform == null)
            {
                cropTransform = transform.GetChild(3);
            }

            if (outline == null) outline = GetComponent<Outline>();
        }

        private void Start()
        {
            if(_dirtRenderer == null) _dirtRenderer = hoeDirt.GetComponent<Renderer>();
            SwitchState(currentState);

            if (gameObject.scene.name == "SunvaleFarmPreview")
                return;

            StartCoroutine(OutlineHelper.InitializeOutline(outline));

            // Add listener to the game time manager to get call when game time is update
            GameTimeManager.Instance.AddListener(this);
        }

        public void SwitchState(FarmLandState state)
        {
            currentState = state;

            switch (currentState)
            {
                case FarmLandState.Soil:
                    dirt.SetActive(true);
                    hoeDirt.SetActive(false);
                    break;
                case FarmLandState.Farmland:
                    dirt.SetActive(false);
                    hoeDirt.SetActive(true);
                    _dirtRenderer.material = config.soil;
                    break;
                case FarmLandState.Watered:
                    dirt.SetActive(false);
                    hoeDirt.SetActive(true);
                    _dirtRenderer.material = config.water;
                    break;
            }

            //FarmLandSaveManager.Instance.Save(SaveData);
        }

        public void Water()
        {
            if (!FarmStarterTutorial.AllowsWatering(this))
                return;

            if(currentState == FarmLandState.Farmland)
            {
                SwitchState(FarmLandState.Watered);
                AudioManager.Instance.PlaySFX(AudioManager.Instance.wateringAudio);
            }
        }

        public void Hoe()
        {
            if(currentState == FarmLandState.Soil)
            {
                SwitchState(FarmLandState.Farmland);
                AudioManager.Instance.PlaySFX(AudioManager.Instance.hoeAudio);
            }
        }

        public void RemoveCrop()
        {
            if(crop != null)
            {
                AudioManager.Instance.PlaySFX(AudioManager.Instance.plantRemoveAudio);
                Destroy(crop.gameObject);
            }
        }

        public bool Plant(SeedData seedData)
        {
            if (currentState != FarmLandState.Soil && crop == null && FarmStarterTutorial.AllowsPlanting(this, seedData))
            {
                AudioManager.Instance.PlaySFX(AudioManager.Instance.plantAudio);
                crop = Instantiate(seedData.cropPrefab, cropTransform);
                crop.Initialize(seedData, cropTransform);
                crop.UpdateCropPrefab();

                return true;
            }
            else
            {
                return false;
            }
        }

        public void Load(FarmSaveData saveData)
        {
            if(id != saveData.id)
            {
                return;
            }
            currentState = saveData.state;
            if (saveData.HasCrop())
            {
                CropSaveData cropData = saveData.crop;
                crop = Instantiate(cropData.seedData.cropPrefab, cropTransform);
                crop.Load(cropData, cropTransform);
            }
            SwitchState(currentState);
        }

        public bool CanPlant()
        {
            return currentState != FarmLandState.Soil;
        }

        public bool CheckTool(ToolData.ToolType toolType)
        {
            if (currentState == FarmLandState.Farmland && toolType == ToolData.ToolType.WateringCan)
            {
                return true;
            }
            else if (currentState == FarmLandState.Soil && toolType == ToolData.ToolType.Hoe)
            {
                return true;
            }

            return false;
        }

        #region ITimeChecker
        public void ClockUpdate(GameTime gameTime)
        {
            if (currentState == FarmLandState.Watered)
            {
                if (crop != null)
                {
                    crop.Grow();
                }

                //SwitchState(FarmLandState.Farmland);
            }
        }

        /// <summary>
        /// Update the farm land status when new day is start (Water dry out, fruit grow up)
        /// </summary>
        /// <param name="gameTime"></param>
        public void NewDay(GameTime gameTime)
        {
            //// Make the water dry out in the next day
            //if (currentState == FarmLandState.Watered)
            //{
            //    // If crop is available, do something with it
            //    // Only want to grow the crop if player remember to water it
            //    if (crop != null)
            //    {
            //        crop.Grow();
            //        //FarmLandSaveManager.Instance.Save(SaveData);
            //    }

            //    SwitchState(FarmLandState.Farmland); // Back to farm land for the player to water again
            //}
            //else if(currentState != FarmLandState.Watered)
            //{
            //    if (crop != null)
            //    {
            //        crop.Wilt();
            //        //FarmLandSaveManager.Instance.Save(SaveData);
            //    }
            //}
        }
        #endregion

        #region IInteractable
        public void OnSelect(bool v)
        {
            if(selectObject != null)
                selectObject.SetActive(v);

            if(outline != null)
                outline.enabled = v;
        }
        public void Interact()
        {
            if (crop != null && crop.State == CropState.Harvest)
                crop.Interact();
        }

        public InteractableType GetInteractableType()
        {
            return InteractableType.Farm;
        }

        public ItemData GetItemData()
        {
            return null;
        }
        #endregion
    }
}
