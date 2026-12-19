using UnityEngine;
using NewHorizon.Gathering;
using NewHorizon.Inventory;

namespace NewHorizon.Survival
{
    public class CookingGrill : MonoBehaviour, IInteractable
    {
        [SerializeField] private float cookDuration = 12f;

        private string _cookingInputId;
        private string _cookingOutputId;
        private bool _hasFuel;
        private bool _isCooked;
        private float _progress;

        public string InteractionPrompt
        {
            get
            {
                if (_isCooked) return $"[E] Take Cooked Meal";
                if (!string.IsNullOrEmpty(_cookingInputId) && _hasFuel) return $"Cooking... ({Mathf.RoundToInt(_progress * 100f)}%)";
                if (string.IsNullOrEmpty(_cookingInputId)) return "[E] Place Raw Fish or Raw Potato on Grill";
                return "[E] Add Driftwood Plank as Fuel";
            }
        }

        public bool CanInteract(GameObject interactor) => true;

        public void Interact(GameObject interactor)
        {
            if (interactor == null) return;
            var inv = interactor.GetComponent<InventorySystem>();
            if (inv == null) return;

            if (_isCooked)
            {
                if (inv.AddItem(_cookingOutputId, 1))
                {
                    _cookingInputId = string.Empty;
                    _cookingOutputId = string.Empty;
                    _hasFuel = false;
                    _isCooked = false;
                    _progress = 0f;
                }
                return;
            }

            if (string.IsNullOrEmpty(_cookingInputId))
            {
                if (inv.HasItem("raw_fish", 1))
                {
                    inv.RemoveItem("raw_fish", 1);
                    _cookingInputId = "raw_fish";
                    _cookingOutputId = "cooked_fish";
                }
                else if (inv.HasItem("raw_potato", 1))
                {
                    inv.RemoveItem("raw_potato", 1);
                    _cookingInputId = "raw_potato";
                    _cookingOutputId = "baked_potato";
                }
                return;
            }

            if (!_hasFuel && inv.HasItem("wood_plank", 1))
            {
                inv.RemoveItem("wood_plank", 1);
                _hasFuel = true;
            }
        }

        private void Update()
        {
            if (_isCooked || string.IsNullOrEmpty(_cookingInputId) || !_hasFuel) return;

            _progress += Time.deltaTime / Mathf.Max(3f, cookDuration);
            if (_progress >= 1f)
            {
                _isCooked = true;
                _progress = 1f;
            }
        }
    }
}
