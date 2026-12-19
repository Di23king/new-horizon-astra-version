using System.Collections.Generic;
using UnityEngine;
using NewHorizon.Crafting;
using NewHorizon.Inventory;

namespace NewHorizon.Raft
{
    public class RaftStructure : MonoBehaviour
    {
        [SerializeField] private string buildableId;
        [SerializeField] private string displayName;
        [SerializeField] private float maxDurability = 100f;
        [SerializeField] private float currentDurability = 100f;

        private List<RecipeIngredient> _buildCost = new List<RecipeIngredient>();

        public string BuildableId => buildableId;
        public string DisplayName => displayName;
        public float CurrentDurability => currentDurability;
        public float MaxDurability => maxDurability;

        public void Initialize(BuildableDefinition def)
        {
            if (def == null) return;
            buildableId = def.buildableId;
            displayName = def.displayName;
            maxDurability = def.maxDurability;
            currentDurability = def.maxDurability;
            _buildCost = new List<RecipeIngredient>(def.cost);
        }

        public void ApplyDamage(float amount)
        {
            currentDurability = Mathf.Max(0f, currentDurability - Mathf.Max(0f, amount));
        }

        public bool Repair(float amount)
        {
            if (currentDurability >= maxDurability) return false;
            currentDurability = Mathf.Min(maxDurability, currentDurability + amount);
            return true;
        }

        public void Salvage(InventorySystem targetInventory)
        {
            if (targetInventory != null)
            {
                foreach (var c in _buildCost)
                {
                    int refund = Mathf.Max(1, Mathf.FloorToInt(c.count * 0.5f));
                    targetInventory.AddItem(c.itemId, refund);
                }
            }
            Destroy(gameObject);
        }
    }
}
