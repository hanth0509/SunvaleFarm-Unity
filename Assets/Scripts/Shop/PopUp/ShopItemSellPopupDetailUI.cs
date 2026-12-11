using Inventory;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopItemSellPopupDetailUI : MonoBehaviour
{
    [SerializeField] private Image productImage;
    [SerializeField] private TMP_Text productName;
    [SerializeField] private TMP_Text productDescription;
    [SerializeField] private TMP_Text productPrice;
    [SerializeField] private TMP_Text productQuantity;
    [SerializeField] private int quantity = 1;
    [SerializeField] private ShopManager shopManager;
    private ItemSlot _productData;

    public void ShowDetail(ItemSlot productData)
    {
        _productData = productData;
        productImage.sprite = productData.ItemData.thumnail;
        productName.text = productData.ItemData.itemName;
        productDescription.text = productData.ItemData.description;
        productPrice.text = productData.ItemData.sellPrice.ToString();

        productQuantity.text = quantity.ToString();
        gameObject.SetActive(true);
    }

    public void OnSellButtonPressed()
    {
        int itemPrice = _productData.ItemData.sellPrice * quantity;
        if (InventoryManager.Instance.RemoveItem(_productData.ItemData, quantity))
        {
            CurrencyManager.Instance.AddCurrency(itemPrice);
            if (QuestManager.Instance != null)
                QuestManager.Instance.RecordSale(quantity);
            shopManager.OpenSellShop();
            quantity = 1;
            this.gameObject.SetActive(false);
        }
    }

    public void IncreaseProductQuantity()
    {
        if (quantity == _productData.Quantity) return;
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
        productPrice.text = (_productData.ItemData.sellPrice * quantity).ToString();
        //GameUIManager.Instance.UpdateCurrencyUI();
    }
}
