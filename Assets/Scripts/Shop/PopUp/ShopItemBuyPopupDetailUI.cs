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
    [SerializeField] private Sprite seedBag;
    [SerializeField] private TMP_Text productName;
    [SerializeField] private TMP_Text productDescription;
    [SerializeField] private TMP_Text productPrice;
    [SerializeField] private TMP_Text productQuantity;
    [SerializeField] private TMP_Text growTime;
    [SerializeField] private Button decreaseButton;
    [SerializeField] private int quantity = 1;

    private ItemData _productData;
    private Image _cropBadge;
    private TMP_Text _purchaseNotice;

    public void ShowDetail(ItemData productData)
    {
        _productData = productData;
        quantity = 1;
        var seed = productData as SeedData;
        ShopItemUI.SetProductIcon(productImage, productData, seedBag, ref _cropBadge);
        if (growTime != null)
            growTime.text = seed != null ? $"{seed.GrowHours} Hours" : "";
        productName.text = productData.itemName;
        productDescription.text = productData.description;
        RefreshQuantity();
        gameObject.SetActive(true); 
    }

    public void OnBuyButtonPressed()
    {
        var wallet = CurrencyManager.Instance;
        if (_productData == null || wallet == null)
            return;
        if (!wallet.CanAfford(_productData.price * quantity))
        {
            ShowInsufficientGold();
            return;
        }

        var inventory = InventoryManager.Instance;
        var slots = inventory?.ItemSlots;
        if (slots == null)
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
        RefreshQuantity();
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
        RefreshQuantity();
        GameUIManager.Instance?.UpdateCurrencyUI();
    }

    private void RefreshQuantity()
    {
        productQuantity.text = quantity.ToString();
        productPrice.text = (_productData.price * quantity).ToString();
        if (decreaseButton != null)
        {
            bool canDecrease = quantity > 1;
            var arrow = decreaseButton.targetGraphic;
            if (arrow != null)
            {
                var color = arrow.color;
                color.a = canDecrease ? 1f : 0f;
                arrow.color = color;
                arrow.raycastTarget = canDecrease;
            }
            decreaseButton.interactable = canDecrease;
        }

        if (_purchaseNotice != null)
            _purchaseNotice.gameObject.SetActive(false);
    }

    private void ShowInsufficientGold()
    {
        if (_purchaseNotice == null)
        {
            _purchaseNotice = new GameObject("Purchase Notice", typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            var rect = _purchaseNotice.rectTransform;
            rect.SetParent(productQuantity.rectTransform.parent.parent, false);
            rect.anchoredPosition = new Vector2(0f, 103f);
            rect.sizeDelta = new Vector2(440f, 54f);
            _purchaseNotice.font = productName.font;
            _purchaseNotice.fontSize = 30f;
            _purchaseNotice.fontStyle = FontStyles.Bold;
            _purchaseNotice.alignment = TextAlignmentOptions.Center;
            _purchaseNotice.color = new Color32(145, 57, 34, 255);
            _purchaseNotice.raycastTarget = false;
            _purchaseNotice.text = "Not enough gold!";
        }
        _purchaseNotice.gameObject.SetActive(true);
    }
}
