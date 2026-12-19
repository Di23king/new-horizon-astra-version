using UnityEngine;
using NewHorizon.Gathering;
using NewHorizon.Inventory;

namespace NewHorizon.Survival
{
    public class WaterPurifier : MonoBehaviour, IInteractable
    {
        [SerializeField] private float purifyDuration = 18f;

        private bool _hasSaltWater;
        private bool _hasFuel;
        private bool _hasFreshWater;
        private float _progress;

        public string InteractionPrompt
        {
            get
            {
                if (_hasFreshWater) return "[E] Collect Purified Water";
                if (_hasSaltWater && _hasFuel) return $"Purifying Water... ({Mathf.RoundToInt(_progress * 100f)}%)";
                if (!_hasSaltWater) return "[E] Pour Seawater (Needs Seawater Cup or Plastic Cup)";
                return "[E] Add Driftwood Fuel to Boil";
            }
        }

        public bool CanInteract(GameObject interactor) => true;

        public void CollectRainwater()
        {
            if (!_hasFreshWater && !_hasSaltWater)
            {
                _hasFreshWater = true;
            }
        }

        public void Interact(GameObject interactor)
        {
            if (interactor == null) return;
            var inv = interactor.GetComponent<InventorySystem>();
            if (inv == null) return;

            if (_hasFreshWater)
            {
                if (inv.AddItem("fresh_water", 1))
                {
                    _hasFreshWater = false;
                    _hasSaltWater = false;
                    _hasFuel = false;
                    _progress = 0f;
                }
                return;
            }

            if (!_hasSaltWater)
            {
                if (inv.HasItem("salt_water", 1))
                {
                    inv.RemoveItem("salt_water", 1);
                    inv.AddItem("plastic_cup", 1);
                    _hasSaltWater = true;
                }
                else if (inv.HasItem("plastic_cup", 1))
                {
                    // Scoop directly since we're surrounded by the ocean
                    _hasSaltWater = true;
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
            if (_hasFreshWater) return;

            if (WeatherSystem.Instance != null && WeatherSystem.Instance.IsRaining && !_hasSaltWater)
            {
                _progress += Time.deltaTime / (purifyDuration * 1.4f);
                if (_progress >= 1f)
                {
                    _hasFreshWater = true;
                    _progress = 1f;
                }
                return;
            }

            if (_hasSaltWater && _hasFuel)
            {
                _progress += Time.deltaTime / Mathf.Max(4f, purifyDuration);
                if (_progress >= 1f)
                {
                    _hasFreshWater = true;
                    _progress = 1f;
                }
            }
        }
    }
}
