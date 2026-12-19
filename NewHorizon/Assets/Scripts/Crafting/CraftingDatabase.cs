using System.Collections.Generic;
using UnityEngine;

namespace NewHorizon.Crafting
{
    [CreateAssetMenu(menuName = "New Horizon/Crafting/Crafting Database", fileName = "CraftingDatabase")]
    public class CraftingDatabase : ScriptableObject
    {
        [SerializeField] private List<CraftingRecipe> recipes = new List<CraftingRecipe>();

        private static CraftingDatabase _runtimeFallback;
        public IReadOnlyList<CraftingRecipe> AllRecipes => recipes;

        public static CraftingDatabase Instance
        {
            get
            {
                if (_runtimeFallback == null)
                {
                    _runtimeFallback = Resources.Load<CraftingDatabase>("CraftingDatabase");
                    if (_runtimeFallback == null)
                    {
                        _runtimeFallback = CreateDefaultDatabase();
                    }
                }
                return _runtimeFallback;
            }
        }

        public void SetRecipes(List<CraftingRecipe> list)
        {
            recipes = list ?? new List<CraftingRecipe>();
        }

        public static CraftingDatabase CreateDefaultDatabase()
        {
            var db = CreateInstance<CraftingDatabase>();
            db.recipes = new List<CraftingRecipe>
            {
                MakeRecipe("rope", "rope", 1, CraftingCategory.Resources, 1, ("palm_leaf", 3)),
                MakeRecipe("scrap_hook", "scrap_hook", 1, CraftingCategory.Tools, 1, ("wood_plank", 2), ("plastic_scrap", 2), ("rope", 1)),
                MakeRecipe("repair_hammer", "repair_hammer", 1, CraftingCategory.Tools, 1, ("wood_plank", 3), ("rope", 1), ("metal_scrap", 1)),
                MakeRecipe("stone_axe", "stone_axe", 1, CraftingCategory.Tools, 1, ("wood_plank", 2), ("stone", 2), ("rope", 1)),
                MakeRecipe("stone_pickaxe", "stone_pickaxe", 1, CraftingCategory.Tools, 1, ("wood_plank", 2), ("metal_scrap", 2), ("rope", 1)),
                MakeRecipe("wooden_spear", "wooden_spear", 1, CraftingCategory.Tools, 1, ("wood_plank", 3), ("rope", 1), ("plastic_scrap", 1)),
                MakeRecipe("plastic_cup", "plastic_cup", 1, CraftingCategory.Survival, 1, ("plastic_scrap", 2)),
                MakeRecipe("medkit", "medkit", 1, CraftingCategory.Survival, 1, ("palm_leaf", 4), ("fresh_water", 1)),
                MakeRecipe("explorer_backpack", "explorer_backpack", 1, CraftingCategory.Equipment, 1, ("palm_leaf", 6), ("rope", 3), ("plastic_scrap", 3)),
                MakeRecipe("diving_mask", "diving_mask", 1, CraftingCategory.Equipment, 2, ("plastic_scrap", 4), ("metal_scrap", 2)),
                MakeRecipe("weather_coat", "weather_coat", 1, CraftingCategory.Equipment, 2, ("palm_leaf", 6), ("plastic_scrap", 4), ("rope", 2))
            };
            return db;
        }

        private static CraftingRecipe MakeRecipe(string id, string outId, int outCount, CraftingCategory cat, int chapter, params (string id, int count)[] reqs)
        {
            var r = CreateInstance<CraftingRecipe>();
            r.name = "Recipe_" + id;
            r.recipeId = id;
            r.outputItemId = outId;
            r.outputCount = outCount;
            r.category = cat;
            r.requiredStoryChapter = chapter;
            r.ingredients = new List<RecipeIngredient>();
            foreach (var req in reqs)
            {
                r.ingredients.Add(new RecipeIngredient { itemId = req.id, count = req.count });
            }
            return r;
        }
    }
}
