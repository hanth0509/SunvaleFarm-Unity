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
        _itemSlots = itemHolder.GetComponentsInChildren<ShopInventorySlot>();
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
