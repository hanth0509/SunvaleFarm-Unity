using Interactable;
using Inventory;
using UnityEngine;
using Utilities;
using QuickOutline;
using GameSave;

namespace Item
{
    /// <summary>
    /// Item that can be pick and lift by the player
    /// </summary>
    public class PickableItem : MonoBehaviour, IInteractable
    {
        [Tooltip("Item Data of this pickable item")]
        [SerializeField] private ItemData itemData;
        [Tooltip("Rigidbody of the object")]
        [SerializeField] private Rigidbody rb;
        [Tooltip("Collider to detect the raycast of player interactor, disable when player holding it")]
        [SerializeField] private Collider[] itemColliders;
        [Tooltip("Outline to show the item is selected")]
        [SerializeField] private Outline outline;

        [Tooltip("Collect this starter tool once per save across Home and Farm")]
        [SerializeField] private bool homeStarterTool;

        [Header("Physics")]
        [Tooltip("Distance before hit something on the ground to determine is grounded or not")]
        [SerializeField] private float groundedDistance = 0.1f;

        /// <summary>
        /// Item data of the pickable item object
        /// </summary>
        public ItemData ItemData { get { return itemData; } }
        /// <summary>
        /// Orignal attached transform position (Use to reset the transform)
        /// </summary>
        private Vector3 _attachPos;
        /// <summary>
        /// Original attached transform rotation (Use to reset the transform)
        /// </summary>
        private Quaternion _attachRot;
        private bool _selected;
        private bool _tutorialHighlight;
        public bool TutorialPickupBlocked { get; set; }

        /// <summary>
        /// Is the item attaching is player
        /// </summary>
        public bool Attaching { get; private set; } = false;

        private void Awake()
        {
            if(rb == null)
            {
                rb = GetComponentInChildren<Rigidbody>();
                if (rb == null)
                    rb = GetComponent<Rigidbody>();
                _attachPos = rb.transform.localPosition;
                _attachRot = rb.transform.localRotation;
            }
            else
            {
                _attachPos = rb.transform.localPosition;
                _attachRot = rb.transform.localRotation;
            }

            if(outline == null)
            {
                outline = GetComponent<Outline>();
            }

            outline.enabled = false;
            if (outline != null)
                StartCoroutine(InitializeOutline());
        }

        private System.Collections.IEnumerator InitializeOutline()
        {
            yield return OutlineHelper.InitializeOutline(outline, false);
            RefreshOutline();
        }

        private void Start()
        {
            var saveManager = GameSaveManager.Instance;
            if (homeStarterTool && saveManager != null && saveManager.HasCollectedHomeStarterTool(itemData.id))
                gameObject.SetActive(false);
        }

        private void FixedUpdate()
        {
            if(rb && !rb.isKinematic)
            {
                if(!Physics.Raycast(transform.position, -Vector3.up, groundedDistance))
                {
                    rb.linearDamping = 1;
                    rb.angularDamping = 1;
                }
            }
        }

        /// <summary>
        /// When player request to hold the item
        /// </summary>
        public void OnHold()
        {
            if(rb != null)
            {
                rb.gameObject.transform.localPosition = _attachPos;
                rb.gameObject.transform.localRotation = _attachRot;
                rb.isKinematic = true;
            }
            else
            {
                Debug.Log("[Pickable Item]" + name + " rigidbody is not defined!");
            }

            if(itemColliders != null)
            {
                foreach (Collider collider in itemColliders)
                    collider.enabled = false;
            }
            else
            {
                Debug.Log("[Pickable Item]" + name + " item collider is not defined!");
            }

            Attaching = true;
        }

        public void OnThrow(float drag = float.MaxValue, float angularDrag = float.MaxValue)
        {
            if (rb != null)
            {
                rb.linearDamping = drag;
                rb.angularDamping = angularDrag;
                rb.isKinematic = false;
            }
            else
            {
                Debug.Log("[Pickable Item]" + name + " rigidbody is not defined!");
            }

            if (itemColliders != null)
            {
                foreach(Collider collider in itemColliders)
                    collider.enabled = true;
            }
            else
            {
                Debug.Log("[Pickable Item]" + name + " item collider is not defined!");
            }

            Attaching = false;
        }

        public void Interact()
        {
            if (TutorialPickupBlocked)
                return;

            if (homeStarterTool)
            {
                var saveManager = GameSaveManager.Instance;
                if (saveManager == null || saveManager.HasCollectedHomeStarterTool(itemData.id) ||
                    !InventoryManager.Instance.TryPickupHomeStarterTool(itemData))
                {
                    return;
                }

                saveManager.MarkHomeStarterToolCollected(itemData.id);
            }
            else
            {
                InventoryManager.Instance.Pickup(itemData);
            }

            Destroy(gameObject);
        }

        public InteractableType GetInteractableType()
        {
            switch (itemData.type)
            {
                case ItemType.Tool:
                    return InteractableType.Tool;
                case ItemType.Item:
                    return InteractableType.Item;
                case ItemType.HarvestItem:
                    return InteractableType.HarvestItem;
                default:
                    throw new UnityException("[Pickable Item] Invalid Item Type");
            }
        }
        public void OnSelect(bool v)
        {
            _selected = v;
            RefreshOutline();
        }

        public void SetTutorialHighlight(bool highlighted)
        {
            _tutorialHighlight = highlighted;
            RefreshOutline();
        }

        private void RefreshOutline()
        {
            if (outline != null)
                outline.enabled = _selected || _tutorialHighlight;
        }

        public ItemData GetItemData()
        {
            return itemData;
        }
    }
}
