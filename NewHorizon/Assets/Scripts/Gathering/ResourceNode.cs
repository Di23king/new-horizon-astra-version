using System.Collections.Generic;
using UnityEngine;
using NewHorizon.Core;
using NewHorizon.Inventory;

namespace NewHorizon.Gathering
{
    public class ResourceNode : MonoBehaviour
    {
        [Header("Harvest Configuration")]
        [SerializeField] private string nodeName = "Island Palm";
        [SerializeField] private ToolType preferredTool = ToolType.Axe;
        [SerializeField] private float maxHealth = 60f;
        [SerializeField] private List<LootEntry> yields = new List<LootEntry>();
        [SerializeField] private bool respawnable = true;
        [SerializeField] private float respawnSeconds = 180f;

        private float _currentHealth;
        private bool _depleted;
        private float _respawnTimer;
        private Vector3 _baseScale;

        public string NodeName => nodeName;
        public ToolType PreferredTool => preferredTool;
        public bool IsDepleted => _depleted;

        public void Configure(string displayName, ToolType tool, float health, List<LootEntry> drops)
        {
            nodeName = displayName;
            preferredTool = tool;
            maxHealth = health;
            _currentHealth = health;
            yields = drops ?? new List<LootEntry>();
        }

        private void Awake()
        {
            _currentHealth = maxHealth;
            _baseScale = transform.localScale;
        }

        private void Update()
        {
            if (_depleted && respawnable)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    _depleted = false;
                    _currentHealth = maxHealth;
                    SetVisualActive(true);
                }
            }
        }

        public bool Harvest(ItemDefinition toolItem, InventorySystem targetInventory)
        {
            if (_depleted || targetInventory == null) return false;

            float mult = (toolItem != null && toolItem.toolType == preferredTool) ? 1.0f : 0.35f;
            float power = (toolItem != null ? toolItem.gatherPower : 8f) * mult;
            _currentHealth -= power;

            // Subtle hit squash feedback
            transform.localScale = _baseScale * 0.94f;
            Invoke(nameof(RestoreScale), 0.08f);

            if (_currentHealth <= 0f)
            {
                float yieldMult = GameManager.Instance != null ? GameManager.Instance.ModeSettings.resourceYieldMultiplier : 1f;
                foreach (var entry in yields)
                {
                    int qty = Mathf.Max(1, Mathf.RoundToInt(entry.amount * yieldMult));
                    targetInventory.AddItem(entry.itemId, qty);
                }

                _depleted = true;
                _respawnTimer = respawnSeconds;
                SetVisualActive(false);
            }

            return true;
        }

        private void RestoreScale()
        {
            transform.localScale = _baseScale;
        }

        private void SetVisualActive(bool active)
        {
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = active;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = active;
        }
    }
}
