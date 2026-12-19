using System.Collections.Generic;
using UnityEngine;

namespace NewHorizon.Inventory
{
    [CreateAssetMenu(menuName = "New Horizon/Items/Item Database", fileName = "ItemDatabase")]
    public class ItemDatabase : ScriptableObject
    {
        [SerializeField] private List<ItemDefinition> items = new List<ItemDefinition>();

        private Dictionary<string, ItemDefinition> _lookup;
        private static ItemDatabase _runtimeFallback;

        public IReadOnlyList<ItemDefinition> AllItems => items;

        public static ItemDatabase Instance
        {
            get
            {
                if (_runtimeFallback == null)
                {
                    _runtimeFallback = Resources.Load<ItemDatabase>("ItemDatabase");
                    if (_runtimeFallback == null)
                    {
                        _runtimeFallback = CreateDefaultDatabase();
                    }
                    _runtimeFallback.BuildLookup();
                }
                return _runtimeFallback;
            }
        }

        public void SetItems(List<ItemDefinition> newItems)
        {
            items = newItems ?? new List<ItemDefinition>();
            BuildLookup();
        }

        public void BuildLookup()
        {
            _lookup = new Dictionary<string, ItemDefinition>();
            foreach (var item in items)
            {
                if (item != null && !string.IsNullOrEmpty(item.itemId))
                {
                    _lookup[item.itemId] = item;
                }
            }
        }

        public ItemDefinition GetItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            if (_lookup == null) BuildLookup();
            _lookup.TryGetValue(itemId, out var def);
            return def;
        }

        public static ItemDatabase CreateDefaultDatabase()
        {
            var db = CreateInstance<ItemDatabase>();
            db.items = new List<ItemDefinition>
            {
                // Resources
                MakeItem("wood_plank", "Driftwood Plank", "Weathered timber salvaged from the flooded world.", ItemCategory.Resource, 30, new Color(0.58f, 0.39f, 0.22f)),
                MakeItem("plastic_scrap", "Plastic Scrap", "Buoyant polymer debris used for tools and purifiers.", ItemCategory.Resource, 30, new Color(0.28f, 0.65f, 0.85f)),
                MakeItem("palm_leaf", "Palm Frond", "Fibrous leaves used for rope, roofs, and sails.", ItemCategory.Resource, 30, new Color(0.32f, 0.66f, 0.30f)),
                MakeItem("rope", "Twisted Rope", "Strong braided fiber essential for raft construction.", ItemCategory.Resource, 20, new Color(0.76f, 0.67f, 0.48f)),
                MakeItem("metal_scrap", "Metal Scrap", "Corroded steel salvaged from wrecks and islands.", ItemCategory.Resource, 25, new Color(0.56f, 0.60f, 0.65f)),
                MakeItem("stone", "Basalt Stone", "Dense island stone for sturdy tool heads.", ItemCategory.Resource, 25, new Color(0.45f, 0.45f, 0.48f)),
                MakeItem("circuit_board", "Relay Circuit", "Intact electronics recovered from research ruins.", ItemCategory.Resource, 10, new Color(0.20f, 0.72f, 0.50f)),

                // Tools
                MakeTool("scrap_hook", "Grappling Hook", "Cast into the ocean to reel in drifting debris.", ToolType.Hook, 12f, 8f, new Color(0.70f, 0.74f, 0.78f)),
                MakeTool("stone_axe", "Stone Hatchet", "Fells island palms and harvests timber.", ToolType.Axe, 25f, 18f, new Color(0.62f, 0.48f, 0.35f)),
                MakeTool("stone_pickaxe", "Salvage Pickaxe", "Breaks stone deposits and rusted metal piles.", ToolType.Pickaxe, 25f, 16f, new Color(0.52f, 0.56f, 0.62f)),
                MakeTool("repair_hammer", "Builder Hammer", "Expands, repairs, or removes raft structures.", ToolType.Hammer, 20f, 12f, new Color(0.72f, 0.52f, 0.28f)),
                MakeTool("wooden_spear", "Fishing Spear", "Used for defense and catching ocean fish.", ToolType.Spear, 18f, 26f, new Color(0.66f, 0.46f, 0.24f)),
                MakeTool("plastic_cup", "Salvage Cup", "Scoops seawater for purification and holds fresh water.", ToolType.Cup, 5f, 2f, new Color(0.45f, 0.78f, 0.92f)),

                // Consumables & Water
                MakeConsumable("fresh_water", "Purified Water", "Clean drinking water from a purifier.", 5, new Color(0.25f, 0.75f, 0.98f), 4f, 0f, 45f, 10f, false),
                MakeConsumable("salt_water", "Seawater Cup", "Unpurified ocean water. Boil in a purifier first!", 5, new Color(0.14f, 0.38f, 0.58f), -5f, 0f, 8f, 0f, false),
                MakeConsumable("coconut", "Fresh Coconut", "Hydrating island fruit.", 10, new Color(0.46f, 0.32f, 0.18f), 3f, 18f, 22f, 5f, false),
                MakeConsumable("raw_potato", "Raw Island Potato", "Can be planted in a crop plot or baked on a grill.", 15, new Color(0.72f, 0.58f, 0.34f), 0f, 12f, 0f, 0f, true),
                MakeConsumable("baked_potato", "Baked Potato", "Warm, filling roasted potato.", 15, new Color(0.86f, 0.66f, 0.32f), 8f, 36f, 0f, 10f, false),
                MakeConsumable("raw_fish", "Raw Reef Fish", "Cook on a grill before eating.", 10, new Color(0.52f, 0.68f, 0.80f), 0f, 14f, 0f, 0f, true),
                MakeConsumable("cooked_fish", "Grilled Fish", "Rich protein meal restoring hunger and health.", 10, new Color(0.90f, 0.62f, 0.38f), 16f, 48f, 0f, 12f, false),
                MakeConsumable("medkit", "Expedition Medkit", "Emergency bandages and antiseptic.", 5, new Color(0.90f, 0.25f, 0.28f), 55f, 0f, 0f, 15f, false),

                // Seeds
                MakeSeed("potato_seed", "Potato Sprout", "Plant in a watered Crop Plot.", "potato", new Color(0.52f, 0.74f, 0.30f)),
                MakeSeed("palm_seed", "Coconut Sapling", "Grows a small deck palm yielding coconuts and fronds.", "palm", new Color(0.38f, 0.66f, 0.24f)),

                // Equipment
                MakeEquipment("explorer_backpack", "Expedition Backpack", "Expands carrying capacity by +6 bonus slots and reduces sprint fatigue.", EquipmentSlotType.Backpack, 6, 0f, 0.15f, new Color(0.35f, 0.48f, 0.32f)),
                MakeEquipment("diving_mask", "Salvager Goggles", "Improves underwater visibility and protects eyes in storms.", EquipmentSlotType.Head, 0, 0.08f, 0.05f, new Color(0.24f, 0.62f, 0.78f)),
                MakeEquipment("weather_coat", "Stormproof Coat", "Reinforced oilskin reducing environmental damage.", EquipmentSlotType.Body, 0, 0.22f, 0.05f, new Color(0.82f, 0.56f, 0.18f)),

                // Story
                MakeItem("beacon_core", "Helios Beacon Core", "Recovered sanctuary transponder key from Aegis-9.", ItemCategory.StoryItem, 1, new Color(0.95f, 0.82f, 0.26f))
            };
            db.BuildLookup();
            return db;
        }

        private static ItemDefinition MakeItem(string id, string name, string desc, ItemCategory cat, int maxStack, Color color)
        {
            var item = CreateInstance<ItemDefinition>();
            item.name = id;
            item.itemId = id;
            item.displayName = name;
            item.description = desc;
            item.category = cat;
            item.maxStack = maxStack;
            item.iconColor = color;
            return item;
        }

        private static ItemDefinition MakeTool(string id, string name, string desc, ToolType tool, float gather, float dmg, Color color)
        {
            var item = MakeItem(id, name, desc, ItemCategory.Tool, 1, color);
            item.toolType = tool;
            item.gatherPower = gather;
            item.attackDamage = dmg;
            item.maxDurability = 100f;
            return item;
        }

        private static ItemDefinition MakeConsumable(string id, string name, string desc, int maxStack, Color color, float hp, float hunger, float thirst, float stam, bool isRaw)
        {
            var item = MakeItem(id, name, desc, ItemCategory.Consumable, maxStack, color);
            item.healthRestore = hp;
            item.hungerRestore = hunger;
            item.thirstRestore = thirst;
            item.staminaRestore = stam;
            item.isRawFood = isRaw;
            return item;
        }

        private static ItemDefinition MakeSeed(string id, string name, string desc, string cropId, Color color)
        {
            var item = MakeItem(id, name, desc, ItemCategory.Seed, 15, color);
            item.cropId = cropId;
            return item;
        }

        private static ItemDefinition MakeEquipment(string id, string name, string desc, EquipmentSlotType slot, int bonusSlots, float dmgRed, float stamBonus, Color color)
        {
            var item = MakeItem(id, name, desc, ItemCategory.Equipment, 1, color);
            item.equipmentSlot = slot;
            item.bonusInventorySlots = bonusSlots;
            item.damageReduction = dmgRed;
            item.staminaEfficiencyBonus = stamBonus;
            return item;
        }
    }
}
