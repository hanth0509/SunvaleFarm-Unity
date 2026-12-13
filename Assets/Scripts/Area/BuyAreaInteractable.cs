using Interactable;
using Inventory;
using SceneTransition;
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

        if (outline != null)
        {
            outline.enabled = false;
            StartCoroutine(OutlineHelper.InitializeOutline(outline));
        }
    }

    public void Interact()
    {
        if (areaBuyPopUpUI == null)
        {
            var transitionManager = SceneTransitionManager.Instance;
            if (transitionManager != null)
            {
                Transform popup = transitionManager.transform.Find("Canvas Master/BuyArea");
                if (popup != null)
                    areaBuyPopUpUI = popup.gameObject;
            }
        }

        if (areaBuyPopUpUI == null || !areaBuyPopUpUI.TryGetComponent(out AreaManager areaManager))
            return;

        // The claim sign is a child of the fence group it opens.
        Transform fenceGroup = transform.parent;
        if (fenceGroup == null)
            return;

        areaManager.SetFenceGroup(fenceGroup.gameObject);
        areaBuyPopUpUI.SetActive(true);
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
