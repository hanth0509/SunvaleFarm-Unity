using GameSave;
using Interactable;
using Inventory;
using QuickOutline;
using UnityEngine;
using Utilities;

namespace Farming
{
    public enum CropState
    {
        Grow,
        Harvest,
        Wilted
    }
    
    public class Crop : MonoBehaviour, IInteractable
    {
        [SerializeField] private SeedData seed;
        [SerializeField] private GameObject[] cropStateObjects;
        [SerializeField] private GameObject wiltedCrop;
        [SerializeField] private ItemData yieldItem;
        public ItemData YieldItem { get { return yieldItem; } }
        [SerializeField] private float hour = 0;
        [SerializeField] private Collider detectCollider;

        [SerializeField] private CropState currentState = CropState.Grow;
        private GrowData[] _growData;
        private GameObject _currentDisplayObject;
        private Outline _outline;

        public SeedData Seed
        {
            get { return seed; }
        }
        public float GrowHour { get { return hour; } }
        public CropState State { get { return currentState; } }

        private void Awake()
        {
            if(detectCollider == null)
            {
                detectCollider = GetComponent<BoxCollider>();
            }
            if (currentState != CropState.Harvest) detectCollider.enabled = false; // Prevent player detect the unharvestable crop
        }

        public void Initialize(SeedData seed, Transform transform)
        {
            this.seed = seed;
            yieldItem = seed.crop;
            cropStateObjects = new GameObject[seed.grows.Length];
            for (int i = 0; i < seed.grows.Length; i++)
            {
                cropStateObjects[i] = seed.grows[i].displayPrefab;
            }

            this.transform.position = transform.position;
            _growData = seed.grows;
        }

        public void Load(CropSaveData saveData, Transform transform)
        {
            Initialize(saveData.seedData, transform);
            currentState = saveData.state;
            hour = saveData.growDay;
            UpdateCropPrefab(false); // Update currentDisplayObjects, false set to force instantiate a currentDisplayObject

            if (currentState == CropState.Harvest)
            {
                detectCollider.enabled = true; // Allow player to detect the crop to harvest it
                _outline = _currentDisplayObject.GetComponent<Outline>(); // Get the outline for the current display object
                StartCoroutine(OutlineHelper.InitializeOutline(_outline));
            }
        }
        
        public void UpdateCropPrefab(bool ignoreDay = true)
        {
            if (hour / 60 > _growData.Length && ignoreDay) return; // No need to instantiate / destroy the display prefab as plant is fullly grown
            if (currentState == CropState.Wilted)
            {
                InstantiatePlant(wiltedCrop);
                return;
            }

            GameObject go = null;
            for (int i = 0; i < _growData.Length; i++)
            {
                if (hour / 60 >= _growData[i].hour)
                {
                    go = _growData[i].displayPrefab;
                }
                else
                {
                    break;
                }
            }

            InstantiatePlant(go);
        }
        
        private void InstantiatePlant(GameObject go)
        {
            if(go == null)
            {
                Debug.LogWarning("[Crop] Unable to instantiate null game object. GameObject name: " + name);
                return;
            }

            if(_currentDisplayObject != null)
            {
                Destroy(_currentDisplayObject);
            }
            _currentDisplayObject = Instantiate(go, this.transform);
        }

        public void Grow()
        {
            if (currentState == CropState.Wilted || currentState == CropState.Harvest) return;
            hour++;
            UpdateCropPrefab();
            if (hour / 60 >= _growData[_growData.Length - 1].hour)
            {
                currentState = CropState.Harvest;
                detectCollider.enabled = true;
                _outline = _currentDisplayObject.GetComponent<Outline>();
                StartCoroutine(OutlineHelper.InitializeOutline(_outline));
            }
        }

        public void Wilt()
        {
            currentState = CropState.Wilted;
            detectCollider.enabled = false;
            UpdateCropPrefab();
        }
        
        private void Harvest()
        {
            QuestManager.Instance.UpdateQuestProgress(yieldItem.name, 1);
            if (seed.regrowable)
            {
                hour -= seed.dayToRegrow;
                currentState = CropState.Grow; // Back to grow state
                detectCollider.enabled = false; // Disable not allow player to detect the crop to harvest it
                UpdateCropPrefab(); // Update the display game object
            }
            else
            {
                // Destroy the object if its not regrowable
                Destroy(gameObject);
            }
        }

        public void Interact()
        {
            if (currentState != CropState.Harvest)
                return;
            if (FarmStarterTutorial.IsTutorialHarvest(this))
            {
                if (!InventoryManager.Instance.PutBackItem(new ItemSlot(YieldItem)))
                {
                    FarmStarterTutorial.ShowHarvestBagFull();
                    return;
                }
                Harvest();
                FarmStarterTutorial.OnTutorialHarvest();
                Inventory.UI.InventoryUIManager.Instance?.UpdateInventoryUI();
                return;
            }
            InventoryManager.Instance.Pickup(YieldItem); // Get the yield item
            Harvest(); // Then harvest the crop
        }

        public InteractableType GetInteractableType()
        {
            return InteractableType.Crop;
        }
        public void OnSelect(bool v)
        {
            if (currentState == CropState.Harvest && _outline != null)
                _outline.enabled = v;
        }

        public ItemData GetItemData()
        {
            //return seed;
            return yieldItem;
        }
    }
}
