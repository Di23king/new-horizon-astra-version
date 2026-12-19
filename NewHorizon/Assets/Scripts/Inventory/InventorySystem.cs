using System;
using System.Collections.Generic;
using UnityEngine;
using NewHorizon.Core;
using NewHorizon.Survival;

namespace NewHorizon.Inventory
{
    [Serializable]
    public struct InventorySlot
    {
        public string itemId;
        public int quantity;
        public float durability;

        public bool IsEmpty => string.IsNullOrEmpty(itemId) || quantity <= 0;

        public void Clear()
        {
            itemId = string.Empty;
            quantity = 0;
            durability = 0f;
        }
    }

    public class InventorySystem : MonoBehaviour
    {
        public const int BaseInventorySlots = 30;
        public const int MaxBonusSlots = 6;
        public const int HotbarSlotCount = 9;

        [Header("Container Data")]
        [SerializeField] private InventorySlot[] mainSlots = new InventorySlot[BaseInventorySlots + MaxBonusSlots];
        [SerializeField] private InventorySlot[] hotbarSlots = new InventorySlot[HotbarSlotCount];

        [Header("Equipment Slots")]
        [SerializeField] private InventorySlot backpackSlot;
        [SerializeField] private InventorySlot headSlot;
        [SerializeField] private InventorySlot bodySlot;

        public int ActiveMainSlotCount
        {
            get
            {
                int bonus = 0;
                if (!backpackSlot.IsEmpty)
                {
                    var def = ItemDatabase.Instance.GetItem(backpackSlot.itemId);
                    if (def != null) bonus = Mathf.Clamp(def.bonusInventorySlots, 0, MaxBonusSlots);
                }
                return BaseInventorySlots + bonus;
            }
        }

        public float TotalDamageReduction
        {
            get
            {
                float red = 0f;
                AddEquipStats(backpackSlot, ref red, out _);
                AddEquipStats(headSlot, ref red, out _);
                AddEquipStats(bodySlot, ref red, out _);
                return Mathf.Clamp(red, 0f, 0.75f);
            }
        }

        public event Action OnInventoryChanged;

        private SurvivalStats _stats;

        private void Awake()
        {
            _stats = GetComponent<SurvivalStats>();
            EnsureArraysInitialized();
            GiveStarterLoadout();
        }

        private void EnsureArraysInitialized()
        {
            if (mainSlots == null || mainSlots.Length != BaseInventorySlots + MaxBonusSlots)
            {
                mainSlots = new InventorySlot[BaseInventorySlots + MaxBonusSlots];
            }
            if (hotbarSlots == null || hotbarSlots.Length != HotbarSlotCount)
            {
                hotbarSlots = new InventorySlot[HotbarSlotCount];
            }
        }

        public void GiveStarterLoadout()
        {
            // Give player basic survival starter items on the raft
            AddItem("scrap_hook", 1);
            AddItem("plastic_cup", 1);
            AddItem("wood_plank", 6);
            AddItem("plastic_scrap", 4);
            AddItem("palm_leaf", 4);
            AddItem("coconut", 2);
            AddItem("fresh_water", 1);

            if (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameModeType.Creative)
            {
                AddItem("repair_hammer", 1);
                AddItem("stone_axe", 1);
                AddItem("stone_pickaxe", 1);
                AddItem("wooden_spear", 1);
                AddItem("explorer_backpack", 1);
                AddItem("wood_plank", 30);
                AddItem("rope", 20);
                AddItem("metal_scrap", 20);
                AddItem("circuit_board", 5);
            }
        }

        public InventorySlot GetMainSlot(int index) =>
            (index >= 0 && index < mainSlots.Length) ? mainSlots[index] : default;

        public InventorySlot GetHotbarSlot(int index) =>
            (index >= 0 && index < hotbarSlots.Length) ? hotbarSlots[index] : default;

        public InventorySlot GetEquipmentSlot(EquipmentSlotType slotType)
        {
            switch (slotType)
            {
                case EquipmentSlotType.Backpack: return backpackSlot;
                case EquipmentSlotType.Head: return headSlot;
                case EquipmentSlotType.Body: return bodySlot;
                default: return default;
            }
        }

        public bool AddItem(string itemId, int amount)
        {
            if (string.IsNullOrEmpty(itemId) || amount <= 0) return false;
            ItemDefinition def = ItemDatabase.Instance.GetItem(itemId);
            if (def == null) return false;

            int remaining = amount;
            int maxStack = Mathf.Max(1, def.maxStack);

            // 1. Stack onto existing hotbar slots, then main slots
            remaining = TryStackIntoArray(hotbarSlots, HotbarSlotCount, itemId, remaining, maxStack);
            if (remaining > 0)
            {
                remaining = TryStackIntoArray(mainSlots, ActiveMainSlotCount, itemId, remaining, maxStack);
            }

            // 2. Fill empty hotbar slots first for convenience, then main slots
            if (remaining > 0)
            {
                remaining = TryFillEmptyArray(hotbarSlots, HotbarSlotCount, def, remaining, maxStack);
            }
            if (remaining > 0)
            {
                remaining = TryFillEmptyArray(mainSlots, ActiveMainSlotCount, def, remaining, maxStack);
            }

            if (remaining != amount)
            {
                OnInventoryChanged?.Invoke();
            }
            return remaining == 0;
        }

        public int GetItemCount(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return 0;
            int total = 0;
            for (int i = 0; i < HotbarSlotCount; i++)
            {
                if (hotbarSlots[i].itemId == itemId) total += hotbarSlots[i].quantity;
            }
            int mainCount = ActiveMainSlotCount;
            for (int i = 0; i < mainCount; i++)
            {
                if (mainSlots[i].itemId == itemId) total += mainSlots[i].quantity;
            }
            return total;
        }

        public bool HasItem(string itemId, int amount)
        {
            if (GameManager.Instance != null && GameManager.Instance.ModeSettings.unlimitedResources)
                return true;
            return GetItemCount(itemId) >= amount;
        }

        public bool RemoveItem(string itemId, int amount)
        {
            if (amount <= 0) return true;
            if (GameManager.Instance != null && GameManager.Instance.ModeSettings.unlimitedResources)
                return true;

            if (GetItemCount(itemId) < amount) return false;

            int remaining = amount;
            // Remove from main slots first so hotbar tools/items stay accessible
            remaining = ConsumeFromArray(mainSlots, ActiveMainSlotCount, itemId, remaining);
            if (remaining > 0)
            {
                remaining = ConsumeFromArray(hotbarSlots, HotbarSlotCount, itemId, remaining);
            }

            OnInventoryChanged?.Invoke();
            return remaining == 0;
        }

        public void SwapSlots(bool firstIsHotbar, int firstIndex, bool secondIsHotbar, int secondIndex)
        {
            InventorySlot[] arrA = firstIsHotbar ? hotbarSlots : mainSlots;
            InventorySlot[] arrB = secondIsHotbar ? hotbarSlots : mainSlots;
            int limitA = firstIsHotbar ? HotbarSlotCount : ActiveMainSlotCount;
            int limitB = secondIsHotbar ? HotbarSlotCount : ActiveMainSlotCount;

            if (firstIndex < 0 || firstIndex >= limitA || secondIndex < 0 || secondIndex >= limitB) return;

            InventorySlot a = arrA[firstIndex];
            InventorySlot b = arrB[secondIndex];

            // Merge stacks if identical itemId
            if (!a.IsEmpty && !b.IsEmpty && a.itemId == b.itemId)
            {
                var def = ItemDatabase.Instance.GetItem(a.itemId);
                int maxStack = def != null ? def.maxStack : 20;
                int space = maxStack - b.quantity;
                if (space > 0)
                {
                    int transfer = Mathf.Min(space, a.quantity);
                    b.quantity += transfer;
                    a.quantity -= transfer;
                    if (a.quantity <= 0) a.Clear();
                    arrA[firstIndex] = a;
                    arrB[secondIndex] = b;
                    OnInventoryChanged?.Invoke();
                    return;
                }
            }

            arrA[firstIndex] = b;
            arrB[secondIndex] = a;
            OnInventoryChanged?.Invoke();
        }

        public bool UseOrEquipSlot(bool isHotbar, int index)
        {
            InventorySlot[] arr = isHotbar ? hotbarSlots : mainSlots;
            int limit = isHotbar ? HotbarSlotCount : ActiveMainSlotCount;
            if (index < 0 || index >= limit) return false;

            InventorySlot slot = arr[index];
            if (slot.IsEmpty) return false;

            ItemDefinition def = ItemDatabase.Instance.GetItem(slot.itemId);
            if (def == null) return false;

            if (def.category == ItemCategory.Consumable)
            {
                if (_stats != null)
                {
                    if (def.healthRestore < 0f) _stats.ApplyDamage(-def.healthRestore);
                    _stats.RestoreVitals(Mathf.Max(0f, def.healthRestore), def.hungerRestore, def.thirstRestore);
                }

                // Return empty cup if drinking from a cup
                bool returnCup = def.itemId == "fresh_water" || def.itemId == "salt_water";
                slot.quantity--;
                if (slot.quantity <= 0) slot.Clear();
                arr[index] = slot;

                if (returnCup) AddItem("plastic_cup", 1);

                OnInventoryChanged?.Invoke();
                return true;
            }

            if (def.category == ItemCategory.Equipment && def.equipmentSlot != EquipmentSlotType.None)
            {
                InventorySlot currentlyEquipped = GetEquipmentSlot(def.equipmentSlot);
                SetEquipmentSlot(def.equipmentSlot, slot);
                arr[index] = currentlyEquipped;
                OnInventoryChanged?.Invoke();
                return true;
            }

            return false;
        }

        public bool UnequipToInventory(EquipmentSlotType slotType)
        {
            InventorySlot eq = GetEquipmentSlot(slotType);
            if (eq.IsEmpty) return false;

            if (AddItem(eq.itemId, eq.quantity))
            {
                SetEquipmentSlot(slotType, default);
                OnInventoryChanged?.Invoke();
                return true;
            }
            return false;
        }

        public void SetRawState(InventorySlot[] newMain, InventorySlot[] newHotbar, InventorySlot bp, InventorySlot hd, InventorySlot bd)
        {
            EnsureArraysInitialized();
            if (newMain != null)
            {
                for (int i = 0; i < Mathf.Min(mainSlots.Length, newMain.Length); i++) mainSlots[i] = newMain[i];
            }
            if (newHotbar != null)
            {
                for (int i = 0; i < Mathf.Min(hotbarSlots.Length, newHotbar.Length); i++) hotbarSlots[i] = newHotbar[i];
            }
            backpackSlot = bp;
            headSlot = hd;
            bodySlot = bd;
            OnInventoryChanged?.Invoke();
        }

        public InventorySlot[] SnapshotMainSlots() => (InventorySlot[])mainSlots.Clone();
        public InventorySlot[] SnapshotHotbarSlots() => (InventorySlot[])hotbarSlots.Clone();

        private void SetEquipmentSlot(EquipmentSlotType slotType, InventorySlot slot)
        {
            switch (slotType)
            {
                case EquipmentSlotType.Backpack: backpackSlot = slot; break;
                case EquipmentSlotType.Head: headSlot = slot; break;
                case EquipmentSlotType.Body: bodySlot = slot; break;
            }
        }

        private static int TryStackIntoArray(InventorySlot[] arr, int count, string itemId, int remaining, int maxStack)
        {
            for (int i = 0; i < count && remaining > 0; i++)
            {
                if (arr[i].IsEmpty || arr[i].itemId != itemId || arr[i].quantity >= maxStack) continue;
                int add = Mathf.Min(maxStack - arr[i].quantity, remaining);
                arr[i].quantity += add;
                remaining -= add;
            }
            return remaining;
        }

        private static int TryFillEmptyArray(InventorySlot[] arr, int count, ItemDefinition def, int remaining, int maxStack)
        {
            for (int i = 0; i < count && remaining > 0; i++)
            {
                if (!arr[i].IsEmpty) continue;
                int add = Mathf.Min(maxStack, remaining);
                arr[i] = new InventorySlot
                {
                    itemId = def.itemId,
                    quantity = add,
                    durability = def.maxDurability
                };
                remaining -= add;
            }
            return remaining;
        }

        private static int ConsumeFromArray(InventorySlot[] arr, int count, string itemId, int remaining)
        {
            for (int i = 0; i < count && remaining > 0; i++)
            {
                if (arr[i].IsEmpty || arr[i].itemId != itemId) continue;
                int take = Mathf.Min(arr[i].quantity, remaining);
                arr[i].quantity -= take;
                remaining -= take;
                if (arr[i].quantity <= 0) arr[i].Clear();
            }
            return remaining;
        }

        private static void AddEquipStats(InventorySlot slot, ref float dmgRed, out float stamBonus)
        {
            stamBonus = 0f;
            if (slot.IsEmpty) return;
            var def = ItemDatabase.Instance.GetItem(slot.itemId);
            if (def == null) return;
            dmgRed += def.damageReduction;
            stamBonus = def.staminaEfficiencyBonus;
        }
    }
}
