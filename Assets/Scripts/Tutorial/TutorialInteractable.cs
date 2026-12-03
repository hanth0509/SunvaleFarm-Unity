using System.Collections;
using System.Collections.Generic;
using Interactable;
using Inventory;
using UnityEngine;
using Utilities;
using QuickOutline;

public class TutorialInteractable : MonoBehaviour, IInteractable
{
    [Header("UI")]
    [SerializeField] private GameObject tutorialPopUpUI;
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
        if (tutorialPopUpUI == null)
        {
            tutorialPopUpUI = GameObject.Find("Scene Transition Manager/Canvas Master/Tutorial");
        }
    }

    public void Interact()
    {
        if (tutorialPopUpUI != null)
        {
            tutorialPopUpUI.SetActive(true);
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
