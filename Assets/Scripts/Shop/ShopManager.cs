using Inventory;
using Inventory.UI;
using Shop.UI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShopManager : MonoBehaviour
{
    [Header("Shop Buy")]
    [SerializeField] private GameObject shopItemPrefab;
    [SerializeField] private Transform contentPanel;
    [SerializeField] private GameObject shopPopup;
    [SerializeField] private GameObject sellPanel;
    [SerializeField] private RectTransform buyMenuButton;
    [SerializeField] private RectTransform priceButton;
    [SerializeField] private RectTransform confirmBuyButton;
    [SerializeField] private RectTransform closeBuyButton;
    [SerializeField] private RectTransform sellMenuButton;
    [SerializeField] private RectTransform confirmSellButton;
    [SerializeField] private RectTransform closeSellButton;
    internal RectTransform CloseSellButton => closeSellButton;
    internal RectTransform CloseBuyButton => closeBuyButton;

    private readonly Dictionary<ItemData, RectTransform> _productRows = new();
    internal GameObject ShopPopup => shopPopup;
    internal bool ShopMenuOpen => shopPopup != null && shopPopup.activeInHierarchy;
    internal bool BuyListOpen => contentPanel != null && contentPanel.gameObject.activeInHierarchy;
    internal bool IsOpen => ShopMenuOpen || BuyListOpen || (sellPanel != null && sellPanel.activeInHierarchy);

    internal RectTransform FindBuyGuideTarget(ItemData item)
    {
        if (confirmBuyButton != null && confirmBuyButton.gameObject.activeInHierarchy)
            return confirmBuyButton;
        if (priceButton != null && priceButton.gameObject.activeInHierarchy)
            return priceButton;
        if (ShopMenuOpen)
            return buyMenuButton;
        return BuyListOpen && item != null && _productRows.TryGetValue(item, out var row) ? row : null;
    }

    internal RectTransform FindSellGuideTarget(ItemData item)
    {
        if (confirmSellButton != null && confirmSellButton.gameObject.activeInHierarchy)
            return confirmSellButton;
        if (ShopMenuOpen)
            return sellMenuButton;
        foreach (var slot in _itemSlots)
            if (slot.gameObject.activeInHierarchy && slot.DisplayedItem == item)
                return slot.transform as RectTransform;
        return null;
    }

    [Header("Shop Sell")]
    [SerializeField] private GameObject itemHolder;
    private ShopInventorySlot[] _itemSlots;

    [Header("Items")]
    [SerializeField] private List<ItemData> products;

    internal int? CheapestSeedPrice
    {
        get
        {
            if (products == null)
                return null;
            int? price = null;
            foreach (var product in products)
                if (product is SeedData && (!price.HasValue || product.price < price.Value))
                    price = product.price;
            return price;
        }
    }

    internal static bool IsSellableProduce(ItemSlot slot) =>
        slot != null && slot.Quantity > 0 && slot.ItemData != null && slot.ItemData.type == ItemType.HarvestItem;

    private void Awake()
    {
        _itemSlots = itemHolder.GetComponentsInChildren<ShopInventorySlot>(true);
    }

    private void Start()
    {
        PopulateShop();
        OpenSellShop();
    }

    private void PopulateShop()
    {
        foreach (ItemData product in products)
        {
            GameObject newItem = Instantiate(shopItemPrefab, contentPanel);
            ShopItemUI itemUI = newItem.GetComponent<ShopItemUI>();
            itemUI.SetProduct(product);
            _productRows[product] = newItem.transform as RectTransform;
        }
    }

    public void OpenSellShop()
    {
        List<ItemSlot> plantItems = new List<ItemSlot>();

        foreach (var item in InventoryManager.Instance.ItemSlots)
        {
            if (IsSellableProduce(item))
            {
                plantItems.Add(item);
            }
        }
        DisplayPlants(plantItems);
    }

    public void DisplayPlants(List<ItemSlot> items)
    {
        for (int i = 0; i < _itemSlots.Length; i++)
        {
            if (i < items.Count)
            {
                _itemSlots[i].Display(items[i]);
            }
            else
            {
                _itemSlots[i].Display(null);
            }
        }
    }
}
