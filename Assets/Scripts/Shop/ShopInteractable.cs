using Interactable;
using Inventory;
using UnityEngine;
using QuickOutline;
using Utilities;
using GameDateTime;
using UnityEngine.XR;

public class ShopInteractable : MonoBehaviour, IInteractable
{
    [Header("UI")]
    [SerializeField] private GameObject shopPopUpUI;
    [SerializeField] private Outline outline;
    [SerializeField] private ShopManager shopManager;

    private void Awake()
    {
        if (outline == null)
        {
            outline = GetComponent<Outline>();
        }

        outline.enabled = false;
        StartCoroutine(OutlineHelper.InitializeOutline(outline));
    }

    private void Update()
    {
        if (shopPopUpUI == null)
        {
            shopPopUpUI = GameObject.Find("Scene Transition Manager/Canvas Master/ShopCanvas/ShopPopUp");
        }
        if (shopManager == null)
        {
            GameObject shopCanvas = GameObject.Find("Scene Transition Manager/Canvas Master/ShopCanvas");
            shopManager = shopCanvas.GetComponent<ShopManager>();
        }
    }

    public void Interact()
    {
        if (shopPopUpUI != null)
        {
            shopPopUpUI.SetActive(true);
            shopManager.OpenSellShop();
        }
    }

    public void OnSelect(bool v)
    {
        if (outline != null)
            outline.enabled = v;
    }

    public InteractableType GetInteractableType()
    {
        return InteractableType.NPC; 
    }

    public ItemData GetItemData()
    {
        return null;
    }
}
