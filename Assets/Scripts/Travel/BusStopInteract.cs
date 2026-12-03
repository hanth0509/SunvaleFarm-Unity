using System.Collections;
using System.Collections.Generic;   
using UnityEngine;
using Interactable;
using Inventory;
using QuickOutline;
using Utilities;

public class BusStopInteract : MonoBehaviour, IInteractable
{
    [Header("UI")]
    [SerializeField] private GameObject mapPopUpUI;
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

    public void Interact()
    {
        if (mapPopUpUI != null)
        {
            mapPopUpUI.SetActive(true);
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
