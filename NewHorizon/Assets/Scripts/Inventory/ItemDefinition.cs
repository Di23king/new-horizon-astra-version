using UnityEngine;

namespace NewHorizon.Inventory
{
    public enum ItemCategory
    {
        Resource,
        Tool,
        Consumable,
        Equipment,
        Seed,
        StoryItem
    }

    public enum ToolType
    {
        None,
        Hook,
        Axe,
        Pickaxe,
        Hammer,
        Spear,
        Cup
    }

    public enum EquipmentSlotType
    {
        None,
        Backpack,
        Head,
        Body
    }

    [CreateAssetMenu(menuName = "New Horizon/Items/Item Definition", fileName = "Item_New")]
    public class ItemDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string itemId;
        public string displayName;
        [TextArea(2, 4)] public string description;
        public ItemCategory category;
        public int maxStack = 20;
        public Color iconColor = Color.white;

        [Header("Tool Properties")]
        public ToolType toolType = ToolType.None;
        public float gatherPower = 10f;
        public float attackDamage = 10f;
        public float maxDurability = 100f;

        [Header("Consumable Properties")]
        public float healthRestore;
        public float hungerRestore;
        public float thirstRestore;
        public float staminaRestore;
        public bool isRawFood;

        [Header("Equipment Properties")]
        public EquipmentSlotType equipmentSlot = EquipmentSlotType.None;
        public int bonusInventorySlots;
        public float damageReduction;
        public float staminaEfficiencyBonus;

        [Header("Farming")]
        public string cropId;
    }
}
