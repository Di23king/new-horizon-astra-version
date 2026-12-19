using System;
using System.Collections.Generic;
using UnityEngine;
using NewHorizon.Crafting;

namespace NewHorizon.Raft
{
    public enum BuildableCategory
    {
        Foundation,
        Structure,
        Station,
        Navigation
    }

    public enum PlacementRule
    {
        AdjacentToFoundation,
        OnFoundationDeck
    }

    public enum BuildableKind
    {
        FoundationTile,
        WoodenWall,
        WoodenRailing,
        CropPlot,
        WaterPurifier,
        CookingGrill,
        StorageChest,
        RaftAnchor,
        RaftSail,
        RadioReceiver
    }

    [CreateAssetMenu(menuName = "New Horizon/Raft/Buildable Definition", fileName = "Build_New")]
    public class BuildableDefinition : ScriptableObject
    {
        public string buildableId;
        public string displayName;
        public BuildableCategory category;
        public PlacementRule placementRule;
        public BuildableKind kind;
        public float maxDurability = 100f;
        public List<RecipeIngredient> cost = new List<RecipeIngredient>();

        private static List<BuildableDefinition> _defaultCatalog;

        public static IReadOnlyList<BuildableDefinition> DefaultCatalog
        {
            get
            {
                if (_defaultCatalog == null) BuildDefaultCatalog();
                return _defaultCatalog;
            }
        }

        private static void BuildDefaultCatalog()
        {
            _defaultCatalog = new List<BuildableDefinition>
            {
                Make("foundation", "Wooden Foundation", BuildableCategory.Foundation, PlacementRule.AdjacentToFoundation, BuildableKind.FoundationTile, ("wood_plank", 2), ("plastic_scrap", 1)),
                Make("railing", "Deck Railing", BuildableCategory.Structure, PlacementRule.OnFoundationDeck, BuildableKind.WoodenRailing, ("wood_plank", 2), ("rope", 1)),
                Make("wall", "Cabin Wall", BuildableCategory.Structure, PlacementRule.OnFoundationDeck, BuildableKind.WoodenWall, ("wood_plank", 4), ("rope", 1)),
                Make("crop_plot", "Crop Plot", BuildableCategory.Station, PlacementRule.OnFoundationDeck, BuildableKind.CropPlot, ("wood_plank", 4), ("rope", 2)),
                Make("water_purifier", "Water Purifier", BuildableCategory.Station, PlacementRule.OnFoundationDeck, BuildableKind.WaterPurifier, ("wood_plank", 4), ("plastic_scrap", 4), ("metal_scrap", 1)),
                Make("cooking_grill", "Cooking Grill", BuildableCategory.Station, PlacementRule.OnFoundationDeck, BuildableKind.CookingGrill, ("wood_plank", 3), ("stone", 3), ("metal_scrap", 2)),
                Make("storage_chest", "Storage Crate", BuildableCategory.Station, PlacementRule.OnFoundationDeck, BuildableKind.StorageChest, ("wood_plank", 5), ("rope", 2), ("metal_scrap", 1)),
                Make("raft_anchor", "Drop Anchor", BuildableCategory.Navigation, PlacementRule.OnFoundationDeck, BuildableKind.RaftAnchor, ("rope", 3), ("stone", 4), ("metal_scrap", 2)),
                Make("raft_sail", "Wind Sail", BuildableCategory.Navigation, PlacementRule.OnFoundationDeck, BuildableKind.RaftSail, ("wood_plank", 5), ("palm_leaf", 8), ("rope", 3)),
                Make("radio_receiver", "Radio Transceiver", BuildableCategory.Navigation, PlacementRule.OnFoundationDeck, BuildableKind.RadioReceiver, ("wood_plank", 3), ("metal_scrap", 4), ("circuit_board", 1))
            };
        }

        private static BuildableDefinition Make(string id, string name, BuildableCategory cat, PlacementRule rule, BuildableKind kind, params (string id, int count)[] reqs)
        {
            var d = CreateInstance<BuildableDefinition>();
            d.name = "Build_" + id;
            d.buildableId = id;
            d.displayName = name;
            d.category = cat;
            d.placementRule = rule;
            d.kind = kind;
            d.cost = new List<RecipeIngredient>();
            foreach (var r in reqs)
            {
                d.cost.Add(new RecipeIngredient { itemId = r.id, count = r.count });
            }
            return d;
        }
    }
}
