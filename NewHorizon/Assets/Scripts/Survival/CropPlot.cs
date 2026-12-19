using UnityEngine;
using NewHorizon.Gathering;
using NewHorizon.Inventory;

namespace NewHorizon.Survival
{
    public class CropPlot : MonoBehaviour, IInteractable
    {
        [SerializeField] private float growDurationSeconds = 45f;

        private string _plantedCropId;
        private float _growthProgress;
        private bool _isWatered;
        private GameObject _plantVisual;

        public bool HasCrop => !string.IsNullOrEmpty(_plantedCropId);
        public bool IsRipe => HasCrop && _growthProgress >= 1f;
        public bool IsWatered => _isWatered;

        public string InteractionPrompt
        {
            get
            {
                if (!HasCrop) return "[E] Plant Seed (Potato Sprout / Coconut Sapling)";
                if (IsRipe) return $"[E] Harvest {_plantedCropId}";
                if (!_isWatered) return "[E] Water Crop (Requires Purified Water)";
                return $"Growing {_plantedCropId} ({Mathf.RoundToInt(_growthProgress * 100f)}%)";
            }
        }

        public bool CanInteract(GameObject interactor) => true;

        public void WaterFromRain()
        {
            if (HasCrop && !IsRipe) _isWatered = true;
        }

        public void Interact(GameObject interactor)
        {
            if (interactor == null) return;
            var inv = interactor.GetComponent<InventorySystem>();
            if (inv == null) return;

            if (!HasCrop)
            {
                if (inv.HasItem("potato_seed", 1))
                {
                    inv.RemoveItem("potato_seed", 1);
                    Plant("potato");
                }
                else if (inv.HasItem("raw_potato", 1))
                {
                    inv.RemoveItem("raw_potato", 1);
                    Plant("potato");
                }
                else if (inv.HasItem("palm_seed", 1))
                {
                    inv.RemoveItem("palm_seed", 1);
                    Plant("palm");
                }
                else if (inv.HasItem("coconut", 1))
                {
                    inv.RemoveItem("coconut", 1);
                    Plant("palm");
                }
                return;
            }

            if (IsRipe)
            {
                if (_plantedCropId == "potato")
                {
                    inv.AddItem("raw_potato", 2);
                    inv.AddItem("potato_seed", 1);
                }
                else
                {
                    inv.AddItem("coconut", 2);
                    inv.AddItem("palm_leaf", 2);
                    inv.AddItem("palm_seed", 1);
                }
                ClearPlot();
                return;
            }

            if (!_isWatered && inv.HasItem("fresh_water", 1))
            {
                inv.RemoveItem("fresh_water", 1);
                inv.AddItem("plastic_cup", 1);
                _isWatered = true;
            }
        }

        private void Plant(string cropId)
        {
            _plantedCropId = cropId;
            _growthProgress = 0f;
            _isWatered = WeatherSystem.Instance != null && WeatherSystem.Instance.IsRaining;
            UpdatePlantVisual();
        }

        private void ClearPlot()
        {
            _plantedCropId = string.Empty;
            _growthProgress = 0f;
            _isWatered = false;
            if (_plantVisual != null)
            {
                Destroy(_plantVisual);
                _plantVisual = null;
            }
        }

        private void Update()
        {
            if (!HasCrop || IsRipe) return;

            if (!_isWatered && WeatherSystem.Instance != null && WeatherSystem.Instance.IsRaining)
            {
                _isWatered = true;
            }

            if (_isWatered)
            {
                float rainBonus = (WeatherSystem.Instance != null && WeatherSystem.Instance.IsRaining) ? 1.5f : 1.0f;
                _growthProgress = Mathf.Min(1f, _growthProgress + (Time.deltaTime / Mathf.Max(5f, growDurationSeconds)) * rainBonus);
                UpdatePlantVisual();
            }
        }

        private void UpdatePlantVisual()
        {
            if (_plantVisual == null)
            {
                _plantVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(_plantVisual.GetComponent<Collider>());
                _plantVisual.transform.SetParent(transform, false);
                Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (lit != null)
                {
                    _plantVisual.GetComponent<Renderer>().sharedMaterial = new Material(lit)
                    {
                        color = _plantedCropId == "palm" ? new Color(0.24f, 0.58f, 0.22f) : new Color(0.45f, 0.72f, 0.26f)
                    };
                }
            }

            float h = Mathf.Lerp(0.15f, _plantedCropId == "palm" ? 1.1f : 0.55f, _growthProgress);
            _plantVisual.transform.localScale = new Vector3(0.45f, h, 0.45f);
            _plantVisual.transform.localPosition = new Vector3(0f, 0.18f + h * 0.5f, 0f);
        }
    }
}
