using Inventory;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopItemUI : MonoBehaviour
{
    private ShopItemBuyPopupDetailUI popupBuyDetailUI;

    [SerializeField] private Image productImage;
    [SerializeField] private TMP_Text productName;
    [SerializeField] private TMP_Text productPrice;

    private ItemData _productData;

    private void Start()
    {
        popupBuyDetailUI = FindFirstObjectByType<ShopItemBuyPopupDetailUI>(FindObjectsInactive.Include);
    }

    public void SetProduct(ItemData productData)
    {
        _productData = productData;
        productImage.sprite = productData.thumnail;
        productName.text = productData.itemName;
        productPrice.text = productData.price.ToString();
    }

    public void OnBuyButtonPressed()
    {
        popupBuyDetailUI.gameObject.SetActive(true);
        popupBuyDetailUI.ShowDetail(_productData);
    }
}
