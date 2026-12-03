using System.Collections;
using System.Collections.Generic;
using Interactable;
using Inventory;
using UnityEngine;
using Utilities;
using QuickOutline;

public class BuyAreaInteractable : MonoBehaviour, IInteractable
{
    [Header("UI")]
    [SerializeField] private GameObject areaBuyPopUpUI;
    [SerializeField] private Outline outline;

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
        if (areaBuyPopUpUI == null)
        {
            areaBuyPopUpUI = GameObject.Find("Scene Transition Manager/Canvas Master/BuyArea");
        }
    }

    public void Interact()
    {
        if (areaBuyPopUpUI != null)
        {
            areaBuyPopUpUI.SetActive(true);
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
