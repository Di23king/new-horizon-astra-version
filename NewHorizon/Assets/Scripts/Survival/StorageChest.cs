using System.Collections.Generic;
using UnityEngine;
using NewHorizon.Gathering;
using NewHorizon.Inventory;

namespace NewHorizon.Survival
{
    public class StorageChest : MonoBehaviour, IInteractable
    {
        [SerializeField] private int capacity = 12;
        [SerializeField] private List<InventorySlot> storedSlots = new List<InventorySlot>();

        public string InteractionPrompt => $"[E] Open/Store Surplus Resources ({OccupiedCount}/{capacity})";

        private int OccupiedCount
        {
            get
            {
                int count = 0;
                foreach (var s in storedSlots) if (!s.IsEmpty) count++;
                return count;
            }
        }

        private void Awake()
        {
            while (storedSlots.Count < capacity) storedSlots.Add(default);
        }

        public bool CanInteract(GameObject interactor) => true;

        public void Interact(GameObject interactor)
        {
            if (interactor == null) return;
            var inv = interactor.GetComponent<InventorySystem>();
            if (inv == null) return;

            // Quick-deposit or withdraw surplus: if chest has items and player holds Shift or chest is full, withdraw; else deposit stack of planks/scrap
            bool withdrew = false;
            for (int i = 0; i < storedSlots.Count; i++)
            {
                if (!storedSlots[i].IsEmpty)
                {
                    if (inv.AddItem(storedSlots[i].itemId, storedSlots[i].quantity))
                    {
                        storedSlots[i] = default;
                        withdrew = true;
                        break;
                    }
                }
            }

            if (!withdrew)
            {
                string[] depositOrder = { "wood_plank", "plastic_scrap", "palm_leaf", "metal_scrap", "stone" };
                foreach (string id in depositOrder)
                {
                    if (inv.GetItemCount(id) > 5)
                    {
                        int idx = storedSlots.FindIndex(s => s.IsEmpty);
                        if (idx >= 0 && inv.RemoveItem(id, 5))
                        {
                            storedSlots[idx] = new InventorySlot { itemId = id, quantity = 5 };
                            break;
                        }
                    }
                }
            }
        }
    }
}
