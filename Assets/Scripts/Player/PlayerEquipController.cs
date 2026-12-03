using Inventory;
using Item;
using StateMachine.Player;
using Unity.VisualScripting;
using UnityEngine;

namespace Player
{
    public class PlayerEquipController : MonoBehaviour
    {
        [Header("State Machine")]
        [SerializeField] private PlayerStateMachine player;

        [Header("Transform Points")]
        [SerializeField] private Transform attachPoint;
        [SerializeField] private Transform itemAttachPoint;

        private GameObject _currentItem;
        private string _currentItemName;

        private void Start(){
            player = GetComponentInParent<PlayerStateMachine>();
        }
        private void Update()
        {
            var data = InventoryManager.Instance.GetHoldingItem();

            if (data == null)
            {
                HandleNoItem();
                return;
            }

            if (ItemNeedsUpdate(data))
            {
                DeleteTool();
                EquipItem(data);
            }
        }

        private bool ItemNeedsUpdate(ItemData data)
        {
            return _currentItem == null || !_currentItemName.Equals(data.name);
        }

        private void EquipItem(ItemData data)
        {
            Transform targetAttachPoint = data.type == ItemType.Tool ? attachPoint : itemAttachPoint;

            if (data.itemPrefab != null)
            {
                _currentItem = Instantiate(data.itemPrefab, targetAttachPoint);
                _currentItem.GetComponent<PickableItem>().OnHold();
                _currentItem.transform.parent = _currentItem.transform;
                _currentItemName = data.name;
            }
        }

        private void HandleNoItem()
        {
            CheckPlayerPicking();
            DeleteTool();
        }

        private void CheckPlayerPicking()
        {
            if (player.DroppingItem && player.CurrentState != player.StateFactory.DroppingItem())
            {
                player.SwitchState(player.StateFactory.Grounded());
                player.DroppingItem = false;
            }
        }

        private void DeleteTool()
        {
            if (_currentItem == null) return;
            Destroy(_currentItem.gameObject);
            _currentItem = null;
            _currentItemName = string.Empty;
        }

        public void DetachItem(bool fall = false)
        {
            if (_currentItem == null)
            {
                return;
            }

            _currentItem.GetComponent<PickableItem>().OnThrow(fall ? 1 : float.MaxValue, fall ? 1 : float.MaxValue);
            _currentItem.transform.parent = null;

            HandleItemDuplication();
            _currentItem = null;
            InventoryManager.Instance.Unload();
        }

        private void HandleItemDuplication()
        {
            int quantity = InventoryManager.Instance.HoldingItemSlot?.Quantity ?? 1;
            if (quantity <= 1) return;

            for (int i = 1; i < quantity; i++)
            {
                Instantiate(_currentItem, itemAttachPoint.position, itemAttachPoint.rotation);
            }
        }
    }
}
