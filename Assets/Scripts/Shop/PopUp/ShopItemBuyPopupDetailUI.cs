using Inventory;
using System.Collections;
using System.Collections.Generic;
using Inventory.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopItemBuyPopupDetailUI : MonoBehaviour
{
    [SerializeField] private Image productImage;
    [SerializeField] private TMP_Text productName;
    [SerializeField] private TMP_Text productDescription;
    [SerializeField] private TMP_Text productPrice;
    [SerializeField] private TMP_Text productQuantity;
    [SerializeField] private int quantity = 1;

    private ItemData _productData;

    public void ShowDetail(ItemData productData)
    {
        _productData = productData;
        productImage.sprite = productData.thumnail;
        productName.text = productData.itemName;
        productDescription.text = productData.description;
        productPrice.text = productData.price.ToString();

        productQuantity.text = quantity.ToString();
        gameObject.SetActive(true); 
    }

    public void OnBuyButtonPressed()
    {
        var inventory = InventoryManager.Instance;
        var wallet = CurrencyManager.Instance;
        var slots = inventory?.ItemSlots;
        if (_productData == null || slots == null || wallet == null ||
            !wallet.CanAfford(_productData.price * quantity))
            return;

        var unit = new ItemSlot(_productData);
        int space = 0;
        foreach (var slot in slots)
        {
            if (slot == null || slot.EmptyItem())
                space += _productData.stacktable ? ItemSlot.MAX_QUANTITY : 1;
            else if (slot.Stackable(unit))
                space += ItemSlot.MAX_QUANTITY - slot.Quantity;
        }
        if (space < quantity)
            return;

        for (int i = 0; i < quantity; i++)
            inventory.PutBackItem(new ItemSlot(_productData));

        wallet.SpendCurrency(_productData.price * quantity);
        InventoryUIManager.Instance?.UpdateInventoryUI();
        FarmStarterTutorial.OnShopPurchase(_productData);
        quantity = 1;
    }

    public void OnSellButtonPressed()
    {

    }

    public void IncreaseProductQuantity()
    {
        if (quantity >= 60) return;
        quantity++;
        UpdateUI();
    }

    public void DecreaseProductQuantity()
    {
        if (quantity <= 1) return;
        quantity--;
        UpdateUI();
    }

    public void UpdateUI()
    {
        productQuantity.text = quantity.ToString();
        productPrice.text = (_productData.price * quantity).ToString();
        GameUIManager.Instance.UpdateCurrencyUI();
    }
}
