using System;
using System.Collections.Generic;
using UnityEngine;
using NewHorizon.Inventory;
using NewHorizon.Ocean;

namespace NewHorizon.Gathering
{
    [Serializable]
    public struct LootEntry
    {
        public string itemId;
        public int amount;
    }

    public class FloatingResource : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayLabel = "Driftwood Plank";
        [SerializeField] private List<LootEntry> loot = new List<LootEntry>();
        [SerializeField] private float floatOffset = 0.04f;
        [SerializeField] private float driftMultiplier = 1.0f;
        [SerializeField] private float maxDistanceFromPlayer = 110f;

        private bool _isHooked;
        private Transform _hookPullTarget;
        private float _pullSpeed = 16f;
        private float _spinPhase;

        public string InteractionPrompt => $"[E] Collect {displayLabel}";

        public void Configure(string label, List<LootEntry> entries)
        {
            displayLabel = label;
            loot = entries ?? new List<LootEntry>();
        }

        private void Awake()
        {
            _spinPhase = UnityEngine.Random.Range(0f, 360f);
            gameObject.tag = "FloatingResource";
        }

        public bool CanInteract(GameObject interactor) => !_isHooked;

        public void Interact(GameObject interactor)
        {
            if (interactor == null) return;
            var inv = interactor.GetComponent<InventorySystem>();
            if (inv == null) return;

            bool addedAny = false;
            foreach (var entry in loot)
            {
                if (inv.AddItem(entry.itemId, entry.amount))
                {
                    addedAny = true;
                }
            }

            if (addedAny)
            {
                Destroy(gameObject);
            }
        }

        public void StartHookPull(Transform target, float speed = 16f)
        {
            _isHooked = true;
            _hookPullTarget = target;
            _pullSpeed = speed;
        }

        private void Update()
        {
            if (_isHooked && _hookPullTarget != null)
            {
                Vector3 next = Vector3.MoveTowards(transform.position, _hookPullTarget.position + Vector3.up * 0.9f, _pullSpeed * Time.deltaTime);
                transform.position = next;
                if (Vector3.Distance(next, _hookPullTarget.position + Vector3.up * 0.9f) < 1.35f)
                {
                    Interact(_hookPullTarget.gameObject);
                }
                return;
            }

            // Drift gently across ocean surface
            transform.position += new Vector3(0.95f * driftMultiplier, 0f, 0.25f * driftMultiplier) * Time.deltaTime;

            OceanSurface ocean = OceanSurface.Instance;
            if (ocean != null)
            {
                float h = ocean.GetWaveHeight(transform.position);
                Vector3 n = ocean.GetWaveNormal(transform.position);
                transform.position = new Vector3(transform.position.x, h + floatOffset, transform.position.z);
                Quaternion targetRot = Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0f, _spinPhase, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 4f * Time.deltaTime);
            }

            if (Camera.main != null)
            {
                float dist = Vector3.Distance(transform.position, Camera.main.transform.position);
                if (dist > maxDistanceFromPlayer)
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}
