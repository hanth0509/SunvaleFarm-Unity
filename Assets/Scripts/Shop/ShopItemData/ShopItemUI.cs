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
    [SerializeField] private Sprite seedBag;
    [SerializeField] private TMP_Text productName;
    [SerializeField] private TMP_Text productPrice;
    [SerializeField] private TMP_Text growTime;

    private ItemData _productData;
    private Image _cropBadge;

    private void Start()
    {
        popupBuyDetailUI = FindFirstObjectByType<ShopItemBuyPopupDetailUI>(FindObjectsInactive.Include);
    }

    public void SetProduct(ItemData productData)
    {
        _productData = productData;
        var seed = productData as SeedData;
        SetProductIcon(productImage, productData, seedBag, ref _cropBadge);
        if (growTime != null)
            growTime.text = seed != null ? $"{seed.GrowHours}h" : "";
        productName.text = productData.itemName;
        productPrice.text = productData.price.ToString();
    }

    internal static void SetProductIcon(Image productImage, ItemData product, Sprite seedBag, ref Image cropBadge)
    {
        productImage.sprite = product.thumnail;
        productImage.preserveAspect = true;
        var seed = product as SeedData;
        var cropSprite = seed != null ? seed.ShopPreview : null;
        if (seedBag == null || cropSprite == null || cropSprite == product.thumnail)
        {
            if (cropBadge != null)
                cropBadge.gameObject.SetActive(false);
            return;
        }

        productImage.sprite = seedBag;
        if (cropBadge == null)
        {
            var label = new GameObject("Seed Bag Icon Area", typeof(RectTransform), typeof(AspectRatioFitter));
            label.transform.SetParent(productImage.rectTransform, false);
            var fit = label.GetComponent<AspectRatioFitter>();
            fit.aspectRatio = seedBag.rect.width / seedBag.rect.height;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

            cropBadge = new GameObject("Crop Icon", typeof(Image)).GetComponent<Image>();
            cropBadge.rectTransform.SetParent(label.transform, false);
            cropBadge.rectTransform.anchorMin = new Vector2(0.28f, 0.25f);
            cropBadge.rectTransform.anchorMax = new Vector2(0.58f, 0.52f);
            cropBadge.rectTransform.offsetMin = cropBadge.rectTransform.offsetMax = Vector2.zero;
            cropBadge.preserveAspect = true;
            cropBadge.raycastTarget = false;
        }
        cropBadge.sprite = cropSprite;
        cropBadge.gameObject.SetActive(true);
    }

    public void OnBuyButtonPressed()
    {
        popupBuyDetailUI.gameObject.SetActive(true);
        popupBuyDetailUI.ShowDetail(_productData);
    }
}
