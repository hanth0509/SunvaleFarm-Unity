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
        private GameObject _currentDisplayPrefab;
        private Outline _outline;
        private FarmLand _plot;
        private SpriteRenderer _harvestMarker;
        private float _markerHeight;

        public SeedData Seed
        {
            get { return seed; }
        }
        public float GrowHour { get { return hour; } }
        public CropState State { get { return currentState; } }
        internal FarmLand Plot => _plot;

        private void Awake()
        {
            if(detectCollider == null)
            {
                detectCollider = GetComponent<BoxCollider>();
            }
            _plot = GetComponentInParent<FarmLand>();
            if (detectCollider != null)
                detectCollider.enabled = _plot == null && currentState == CropState.Harvest;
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
            UpdateCropPrefab();
            UpdateHarvestInteraction();
        }
        
        public void UpdateCropPrefab()
        {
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

            if (_currentDisplayObject != null && _currentDisplayPrefab == go)
                return;
            if(_currentDisplayObject != null)
            {
                Destroy(_currentDisplayObject);
            }
            _currentDisplayObject = Instantiate(go, this.transform);
            _currentDisplayPrefab = go;
            if (_plot != null && _currentDisplayObject.TryGetComponent(out Outline displayOutline))
                displayOutline.enabled = false;
        }

        public void Grow()
        {
            if (currentState == CropState.Wilted || currentState == CropState.Harvest) return;
            hour++;
            UpdateCropPrefab();
            if (hour / 60 >= _growData[_growData.Length - 1].hour)
            {
                currentState = CropState.Harvest;
                UpdateHarvestInteraction();
            }
        }

        private void UpdateHarvestInteraction()
        {
            bool ready = currentState == CropState.Harvest;
            if (detectCollider != null)
                detectCollider.enabled = ready && _plot == null;
            if (_harvestMarker != null)
                _harvestMarker.gameObject.SetActive(ready);
            if (!ready)
                return;

            if (_plot == null)
            {
                _outline = _currentDisplayObject != null ? _currentDisplayObject.GetComponent<Outline>() : null;
                if (_outline != null)
                    StartCoroutine(OutlineHelper.InitializeOutline(_outline));
                return;
            }

            var sprite = _plot.HarvestIcon;
            if (sprite == null)
                return;
            if (_harvestMarker == null)
            {
                _harvestMarker = new GameObject("Harvest Ready Icon", typeof(SpriteRenderer))
                    .GetComponent<SpriteRenderer>();
                _harvestMarker.transform.SetParent(transform, false);
                _harvestMarker.sprite = sprite;
                _harvestMarker.transform.localScale = Vector3.one * (0.38f / sprite.bounds.size.y);
            }
            _markerHeight = 1.2f;
            if (_currentDisplayObject != null)
                foreach (var renderer in _currentDisplayObject.GetComponentsInChildren<Renderer>())
                    _markerHeight = Mathf.Max(_markerHeight, renderer.bounds.max.y - transform.position.y + 0.32f);
        }

        private void LateUpdate()
        {
            if (_harvestMarker == null || currentState != CropState.Harvest || Camera.main is not Camera camera)
                return;
            float bounce = Mathf.Sin(Time.time * 5f) * 0.07f;
            _harvestMarker.transform.SetPositionAndRotation(
                transform.position + Vector3.up * (_markerHeight + bounce), camera.transform.rotation);
        }

        public void Wilt()
        {
            currentState = CropState.Wilted;
            UpdateHarvestInteraction();
            UpdateCropPrefab();
        }
        
        private void Harvest()
        {
            QuestManager.Instance.UpdateQuestProgress(yieldItem.name, 1);
            if (seed.regrowable)
            {
                hour -= seed.dayToRegrow;
                currentState = CropState.Grow; // Back to grow state
                UpdateHarvestInteraction();
                UpdateCropPrefab(); // Update the display game object
            }
            else
            {
                currentState = CropState.Grow;
                UpdateHarvestInteraction();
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
