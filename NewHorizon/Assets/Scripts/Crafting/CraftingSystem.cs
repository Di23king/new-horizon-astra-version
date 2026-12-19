using System;
using System.Collections.Generic;
using UnityEngine;
using NewHorizon.Core;
using NewHorizon.Inventory;

namespace NewHorizon.Crafting
{
    public class CraftingSystem : MonoBehaviour
    {
        private InventorySystem _inventory;

        public event Action<CraftingRecipe> OnItemCrafted;

        private void Awake()
        {
            _inventory = GetComponent<InventorySystem>();
        }

        public IReadOnlyList<CraftingRecipe> GetAllRecipes() => CraftingDatabase.Instance.AllRecipes;

        public bool CanCraft(CraftingRecipe recipe, int currentStoryChapter = 1)
        {
            if (recipe == null || _inventory == null) return false;

            bool ignoreLocks = GameManager.Instance != null && !GameManager.Instance.ModeSettings.requiresStoryProgression;
            if (!ignoreLocks && currentStoryChapter < recipe.requiredStoryChapter)
            {
                return false;
            }

            if (GameManager.Instance != null && GameManager.Instance.ModeSettings.unlimitedResources)
            {
                return true;
            }

            foreach (var ing in recipe.ingredients)
            {
                if (!_inventory.HasItem(ing.itemId, ing.count))
                {
                    return false;
                }
            }
            return true;
        }

        public bool Craft(CraftingRecipe recipe, int currentStoryChapter = 1)
        {
            if (!CanCraft(recipe, currentStoryChapter)) return false;

            bool unlimited = GameManager.Instance != null && GameManager.Instance.ModeSettings.unlimitedResources;
            if (!unlimited)
            {
                foreach (var ing in recipe.ingredients)
                {
                    if (!_inventory.RemoveItem(ing.itemId, ing.count))
                    {
                        return false;
                    }
                }
            }

            _inventory.AddItem(recipe.outputItemId, recipe.outputCount);
            OnItemCrafted?.Invoke(recipe);
            return true;
        }
    }
}
