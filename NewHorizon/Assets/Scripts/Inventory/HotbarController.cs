using System;
using UnityEngine;
using UnityEngine.InputSystem;
using NewHorizon.Core;
using NewHorizon.Player;

namespace NewHorizon.Inventory
{
    [RequireComponent(typeof(InventorySystem))]
    public class HotbarController : MonoBehaviour
    {
        [SerializeField] private int selectedIndex;

        private InventorySystem _inventory;
        private PlayerHandsController _hands;
        private InputAction _scrollAction;

        public int SelectedIndex => selectedIndex;
        public event Action<int> OnSelectionChanged;

        public InventorySlot SelectedSlot => _inventory != null ? _inventory.GetHotbarSlot(selectedIndex) : default;

        public ItemDefinition SelectedItem
        {
            get
            {
                InventorySlot slot = SelectedSlot;
                if (slot.IsEmpty) return null;
                return ItemDatabase.Instance.GetItem(slot.itemId);
            }
        }

        private void Awake()
        {
            _inventory = GetComponent<InventorySystem>();
            _hands = GetComponentInChildren<PlayerHandsController>();
            _scrollAction = new InputAction("HotbarScroll", InputActionType.Value, "<Mouse>/scroll");
        }

        private void OnEnable()
        {
            _scrollAction?.Enable();
            if (_inventory != null) _inventory.OnInventoryChanged += HandleInventoryChanged;
        }

        private void OnDisable()
        {
            _scrollAction?.Disable();
            if (_inventory != null) _inventory.OnInventoryChanged -= HandleInventoryChanged;
        }

        private void Start()
        {
            SelectSlot(selectedIndex);
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
            if (Keyboard.current == null) return;

            for (int i = 0; i < 9; i++)
            {
                Key key = Key.Digit1 + i;
                if (Keyboard.current[key].wasPressedThisFrame)
                {
                    SelectSlot(i);
                    return;
                }
            }

            if (_scrollAction != null)
            {
                float scrollY = _scrollAction.ReadValue<Vector2>().y;
                if (Mathf.Abs(scrollY) > 0.1f)
                {
                    int dir = scrollY > 0f ? -1 : 1;
                    int next = (selectedIndex + dir + InventorySystem.HotbarSlotCount) % InventorySystem.HotbarSlotCount;
                    SelectSlot(next);
                }
            }
        }

        public void SelectSlot(int index)
        {
            selectedIndex = Mathf.Clamp(index, 0, InventorySystem.HotbarSlotCount - 1);
            SyncHandsVisual();
            OnSelectionChanged?.Invoke(selectedIndex);
        }

        private void HandleInventoryChanged()
        {
            SyncHandsVisual();
            OnSelectionChanged?.Invoke(selectedIndex);
        }

        private void SyncHandsVisual()
        {
            if (_hands == null) return;
            ItemDefinition item = SelectedItem;
            _hands.SetEquippedItem(item);
        }
    }
}
