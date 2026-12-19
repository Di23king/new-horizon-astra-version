using System;
using System.Collections.Generic;
using UnityEngine;

namespace NewHorizon.Crafting
{
    public enum CraftingCategory
    {
        Tools,
        Resources,
        Equipment,
        Survival
    }

    [Serializable]
    public struct RecipeIngredient
    {
        public string itemId;
        public int count;
    }

    [CreateAssetMenu(menuName = "New Horizon/Crafting/Crafting Recipe", fileName = "Recipe_New")]
    public class CraftingRecipe : ScriptableObject
    {
        public string recipeId;
        public string outputItemId;
        public int outputCount = 1;
        public CraftingCategory category = CraftingCategory.Tools;
        public List<RecipeIngredient> ingredients = new List<RecipeIngredient>();
        public int requiredStoryChapter = 1;
    }
}
