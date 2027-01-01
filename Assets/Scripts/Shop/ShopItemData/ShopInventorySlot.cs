using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.UI;
using Inventory;
using Inventory.UI;
using static UnityEngine.EventSystems.PointerEventData;
using Utilities;

namespace Shop.UI
{
    public class ShopInventorySlot : MonoBehaviour, IPointerClickHandler
    {
        private ItemData _item;
        internal ItemData DisplayedItem => _item;
        private int _quantity;
        private ItemSlot _itemSlot;
        private ShopItemSellPopupDetailUI popupSellDetailUI;

        [Header("Configuration")]
        [SerializeField] private ItemType itemType;
        [SerializeField] private Image background;
        [SerializeField] private Image image;
        [SerializeField] private TextMeshProUGUI quantityText;
        protected bool _mousePointing = false;

        private void Awake()
        {
            if (background == null)
                background = GetComponent<Image>();
        }

        private void Start()
        {
            popupSellDetailUI = FindFirstObjectByType<ShopItemSellPopupDetailUI>(FindObjectsInactive.Include);
        }

        public void Display(ItemSlot itemSlot)
        {
            if (itemSlot != null && itemSlot.ItemData != null)
            {
                _itemSlot = itemSlot;
                _item = itemSlot.ItemData;
                _quantity = itemSlot.Quantity;
                itemType = itemSlot.ItemData.type;

                if (_item.thumnail != null)
                    image.sprite = _item.thumnail;

                if (quantityText != null && _quantity > 1)
                {
                    quantityText.text = _quantity.ToString();
                    quantityText.gameObject.SetActive(true);
                }
                else
                {
                    quantityText.gameObject.SetActive(false);
                }

                image.gameObject.SetActive(true);
            }
            else
            {
                _itemSlot = null;
                _item = null; // As item is null, put it as null
                image.gameObject.SetActive(false); // Active false for the image not to display anything is the item is empty
                quantityText.gameObject.SetActive(false);
            }
        }

        public virtual void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != InputButton.Left) return;
            if (_item)
            {
                OnSellButtonPressed();
                AudioManager.Instance.PlaySFX(AudioManager.Instance.menuClick);

            }
        }

        public void OnSellButtonPressed()
        {
            popupSellDetailUI.gameObject.SetActive(true);
            popupSellDetailUI.ShowDetail(_itemSlot);
        }
    }
}
