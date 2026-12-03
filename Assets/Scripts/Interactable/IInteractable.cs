using Inventory;

namespace Interactable
{
    public enum InteractableType
    {
        Tool,
        Item,
        HarvestItem,
        Crop,
        Farm,
        Environmental,
        NPC
    }

    public interface IInteractable
    {
        public void OnSelect(bool v);

        public void Interact();

        public InteractableType GetInteractableType();
        public ItemData GetItemData();
    }
}
