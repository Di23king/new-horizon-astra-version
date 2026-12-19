using UnityEngine;
using UnityEngine.InputSystem;
using NewHorizon.Core;
using NewHorizon.Gathering;
using NewHorizon.Inventory;
using NewHorizon.Raft;

namespace NewHorizon.Player
{
    public class PlayerInteractionController : MonoBehaviour
    {
        [Header("Ranges")]
        [SerializeField] private float interactRange = 4.5f;
        [SerializeField] private float gatherRange = 3.6f;

        private Transform _cam;
        private InventorySystem _inventory;
        private HotbarController _hotbar;
        private GrapplingHookController _hook;
        private RaftBuildingSystem _building;
        private PlayerHandsController _hands;

        public string CurrentPrompt { get; private set; }

        private void Awake()
        {
            _cam = Camera.main != null ? Camera.main.transform : transform;
            _inventory = GetComponent<InventorySystem>();
            _hotbar = GetComponent<HotbarController>();
            _hook = GetComponent<GrapplingHookController>();
            _building = GetComponent<RaftBuildingSystem>();
            _hands = GetComponentInChildren<PlayerHandsController>();
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                CurrentPrompt = string.Empty;
                return;
            }
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                CurrentPrompt = string.Empty;
                return;
            }

            if (_cam == null && Camera.main != null) _cam = Camera.main.transform;

            UpdateInteractRaycast();

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                HandlePrimaryAction();
            }
            if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            {
                HandleSecondaryAction();
            }
        }

        private void UpdateInteractRaycast()
        {
            CurrentPrompt = string.Empty;
            if (_cam == null) return;

            if (Physics.Raycast(_cam.position, _cam.forward, out RaycastHit hit, interactRange))
            {
                var interactable = hit.collider.GetComponentInParent<IInteractable>();
                if (interactable != null && interactable.CanInteract(gameObject))
                {
                    CurrentPrompt = interactable.InteractionPrompt;

                    if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                    {
                        interactable.Interact(gameObject);
                    }
                    else if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                    {
                        var sail = hit.collider.GetComponentInParent<RaftSail>();
                        if (sail != null) sail.RotateHeading();
                    }
                    return;
                }

                var node = hit.collider.GetComponentInParent<ResourceNode>();
                if (node != null && !node.IsDepleted)
                {
                    CurrentPrompt = $"[LMB] Harvest {node.NodeName} ({node.PreferredTool})";
                    return;
                }
            }

            if (_building != null && _building.IsBuildModeActive && _building.SelectedBuildable != null)
            {
                CurrentPrompt = $"Building: {_building.SelectedBuildable.displayName} · [LMB] Place · [R] Rotate · [X] Salvage · [B] Exit";
            }
        }

        private void HandlePrimaryAction()
        {
            _hands?.TriggerSwing();

            if (_building != null && _building.IsBuildModeActive)
            {
                _building.TryPrimaryBuildOrRepair();
                return;
            }

            ItemDefinition held = _hotbar != null ? _hotbar.SelectedItem : null;

            if (held != null && held.toolType == ToolType.Hook && _hook != null)
            {
                _hook.CastHook(_cam);
                return;
            }

            if (held != null && held.toolType == ToolType.Hammer && _building != null)
            {
                if (_building.TryRepairTarget()) return;
            }

            if (held != null && held.category == ItemCategory.Consumable && _inventory != null && _hotbar != null)
            {
                _inventory.UseOrEquipSlot(true, _hotbar.SelectedIndex);
                return;
            }

            // Harvest ResourceNode in front of camera
            if (_cam != null && Physics.Raycast(_cam.position, _cam.forward, out RaycastHit hit, gatherRange))
            {
                var node = hit.collider.GetComponentInParent<ResourceNode>();
                if (node != null && !node.IsDepleted)
                {
                    node.Harvest(held, _inventory);
                    return;
                }

                // Also allow quick-collecting floating debris directly in melee range
                var fr = hit.collider.GetComponentInParent<FloatingResource>();
                if (fr != null && fr.CanInteract(gameObject))
                {
                    fr.Interact(gameObject);
                }
            }
        }

        private void HandleSecondaryAction()
        {
            if (_building != null && _building.IsBuildModeActive)
            {
                _building.TryRepairTarget();
                return;
            }

            ItemDefinition held = _hotbar != null ? _hotbar.SelectedItem : null;
            if (held != null && held.category == ItemCategory.Consumable && _inventory != null && _hotbar != null)
            {
                _inventory.UseOrEquipSlot(true, _hotbar.SelectedIndex);
            }
        }
    }
}
