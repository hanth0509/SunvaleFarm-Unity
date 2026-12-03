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
        ItemSlot itemSlot = new ItemSlot(_productData);
        InventoryManager.Instance.PutBackItem(itemSlot, quantity);
        InventoryUIManager.Instance.UpdateInventoryUI();
        CurrencyManager.Instance.SpendCurrency(_productData.price * quantity);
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
