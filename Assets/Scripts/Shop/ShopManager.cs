using Inventory;
using Inventory.UI;
using Shop.UI;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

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
    [SerializeField] private Image lockedAnimalsTab;
    [SerializeField] private Sprite lockedTabIcon;
    [SerializeField] private RectTransform lockedNoticeParent;
    [SerializeField] private Image lockedNoticePanelStyle;
    [SerializeField] private Button lockedNoticeCloseStyle;
    private GameObject _lockedNoticeView;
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
        if (lockedAnimalsTab != null)
            SetUpLockedAnimalsTab();
    }

    private void SetUpLockedAnimalsTab()
    {
        var button = lockedAnimalsTab.gameObject.AddComponent<Button>();
        button.targetGraphic = lockedAnimalsTab;
        lockedAnimalsTab.raycastTarget = true;
        button.onClick.AddListener(ShowLockedAnimalsNotice);

        var lockImage = new GameObject("Animals Lock", typeof(Image)).GetComponent<Image>();
        lockImage.rectTransform.SetParent(lockedAnimalsTab.rectTransform, false);
        lockImage.rectTransform.anchoredPosition = new Vector2(57f, 0f);
        lockImage.rectTransform.sizeDelta = new Vector2(44f, 44f);
        lockImage.sprite = lockedTabIcon;
        lockImage.preserveAspect = true;
        lockImage.raycastTarget = false;

        if (lockedNoticeParent == null || lockedNoticePanelStyle == null || lockedNoticeCloseStyle == null)
            return;

        var overlay = new GameObject("Animals Locked Notice", typeof(Image)).GetComponent<Image>();
        _lockedNoticeView = overlay.gameObject;
        _lockedNoticeView.SetActive(false);
        overlay.rectTransform.SetParent(lockedNoticeParent, false);
        overlay.rectTransform.anchorMin = Vector2.zero;
        overlay.rectTransform.anchorMax = Vector2.one;
        overlay.rectTransform.offsetMin = overlay.rectTransform.offsetMax = Vector2.zero;
        overlay.color = new Color(0f, 0f, 0f, 0.34f);

        var panel = Instantiate(lockedNoticePanelStyle, overlay.rectTransform, false);
        panel.name = "Panel";
        panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        panel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        panel.rectTransform.anchoredPosition3D = Vector3.zero;
        panel.rectTransform.sizeDelta = new Vector2(620f, 240f);

        var label = new GameObject("Message", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(panel.rectTransform, false);
        label.rectTransform.sizeDelta = new Vector2(500f, 120f);
        label.rectTransform.anchoredPosition = new Vector2(0f, -12f);
        label.text = "Your level is too low\nto unlock animals.";
        label.fontSize = 35f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color32(47, 68, 35, 255);
        label.raycastTarget = false;

        var close = Instantiate(lockedNoticeCloseStyle, panel.rectTransform, false);
        close.name = "Close";
        ((RectTransform)close.transform).sizeDelta = new Vector2(68f, 68f);
        ((RectTransform)close.transform).anchoredPosition = new Vector2(-70f, -59f);
        close.onClick = new Button.ButtonClickedEvent();
        close.onClick.AddListener(() => _lockedNoticeView.SetActive(false));
    }

    private void ShowLockedAnimalsNotice()
    {
        if (_lockedNoticeView == null)
            return;
        _lockedNoticeView.transform.SetAsLastSibling();
        _lockedNoticeView.SetActive(true);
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
