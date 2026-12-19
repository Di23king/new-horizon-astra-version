using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using NewHorizon.Core;
using NewHorizon.Inventory;
using NewHorizon.Story;
using NewHorizon.Survival;

namespace NewHorizon.Raft
{
    public class RaftBuildingSystem : MonoBehaviour
    {
        [Header("Placement Settings")]
        [SerializeField] private float maxBuildRange = 9f;

        private RaftController _raft;
        private InventorySystem _inventory;
        private HotbarController _hotbar;
        private Transform _camTransform;

        private BuildableDefinition _selectedBuildable;
        private bool _isBuildModeActive;
        private int _rotationSteps;

        private GameObject _previewObject;
        private Material _validPreviewMat;
        private Material _invalidPreviewMat;
        private bool _currentPlacementValid;
        private Vector3 _previewLocalPos;
        private Vector2Int _previewGridCoord;

        public bool IsBuildModeActive => _isBuildModeActive;
        public BuildableDefinition SelectedBuildable => _selectedBuildable;

        private void Awake()
        {
            _inventory = GetComponent<InventorySystem>();
            _hotbar = GetComponent<HotbarController>();
            _camTransform = Camera.main != null ? Camera.main.transform : transform;
            CreatePreviewMaterials();
        }

        private void Start()
        {
            _raft = FindFirstObjectByType<RaftController>();
            if (BuildableDefinition.DefaultCatalog.Count > 0)
            {
                _selectedBuildable = BuildableDefinition.DefaultCatalog[0];
            }
        }

        private void CreatePreviewMaterials()
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
            if (unlit != null)
            {
                _validPreviewMat = new Material(unlit) { color = new Color(0.15f, 0.88f, 0.40f, 0.45f) };
                _invalidPreviewMat = new Material(unlit) { color = new Color(0.92f, 0.20f, 0.20f, 0.45f) };
            }
        }

        public void SelectBuildable(BuildableDefinition def)
        {
            _selectedBuildable = def;
            _isBuildModeActive = def != null;
            RebuildPreviewMesh();
        }

        public void ToggleBuildMode(bool active)
        {
            _isBuildModeActive = active;
            if (!active && _previewObject != null)
            {
                _previewObject.SetActive(false);
            }
            else if (active)
            {
                if (_selectedBuildable == null && BuildableDefinition.DefaultCatalog.Count > 0)
                    _selectedBuildable = BuildableDefinition.DefaultCatalog[0];
                RebuildPreviewMesh();
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

            if (Keyboard.current != null)
            {
                if (Keyboard.current.bKey.wasPressedThisFrame)
                {
                    ToggleBuildMode(!_isBuildModeActive);
                }
                if (_isBuildModeActive && Keyboard.current.rKey.wasPressedThisFrame)
                {
                    _rotationSteps = (_rotationSteps + 1) % 4;
                }
                if (_isBuildModeActive && Keyboard.current.xKey.wasPressedThisFrame)
                {
                    TrySalvageTarget();
                }
            }

            // Auto-show build preview if Hammer is equipped and build mode toggled
            bool hasHammer = _hotbar != null && _hotbar.SelectedItem != null && _hotbar.SelectedItem.toolType == ToolType.Hammer;
            if (!hasHammer && !_isBuildModeActive)
            {
                if (_previewObject != null && _previewObject.activeSelf) _previewObject.SetActive(false);
                return;
            }

            if (_isBuildModeActive && _selectedBuildable != null)
            {
                UpdatePreviewPlacement();
            }
            else if (_previewObject != null && _previewObject.activeSelf)
            {
                _previewObject.SetActive(false);
            }
        }

        public bool TryPrimaryBuildOrRepair()
        {
            if (_isBuildModeActive && _selectedBuildable != null)
            {
                return TryPlaceSelected();
            }
            return TryRepairTarget();
        }

        private void UpdatePreviewPlacement()
        {
            if (_raft == null) _raft = FindFirstObjectByType<RaftController>();
            if (_raft == null || _camTransform == null) return;

            if (_previewObject == null) RebuildPreviewMesh();
            if (_previewObject == null) return;

            Ray ray = new Ray(_camTransform.position, _camTransform.forward);
            Plane deckPlane = new Plane(_raft.transform.up, _raft.transform.position);

            if (!deckPlane.Raycast(ray, out float enter) || enter > maxBuildRange || enter < 0.8f)
            {
                _previewObject.SetActive(false);
                _currentPlacementValid = false;
                return;
            }

            Vector3 hitWorld = ray.GetPoint(enter);
            Vector3 hitLocal = _raft.transform.InverseTransformPoint(hitWorld);
            float tile = RaftFoundationTile.TileSize;
            int gx = Mathf.RoundToInt(hitLocal.x / tile);
            int gz = Mathf.RoundToInt(hitLocal.z / tile);
            _previewGridCoord = new Vector2Int(gx, gz);

            if (_selectedBuildable.placementRule == PlacementRule.AdjacentToFoundation)
            {
                _previewLocalPos = new Vector3(gx * tile, 0f, gz * tile);
                _currentPlacementValid = !_raft.HasTile(_previewGridCoord) && HasAdjacentTile(_previewGridCoord) && CanAfford(_selectedBuildable);
            }
            else
            {
                _previewLocalPos = new Vector3(gx * tile, 0.14f, gz * tile);
                _currentPlacementValid = _raft.HasTile(_previewGridCoord) && CanAfford(_selectedBuildable);
            }

            _previewObject.SetActive(true);
            _previewObject.transform.position = _raft.transform.TransformPoint(_previewLocalPos);
            _previewObject.transform.rotation = _raft.transform.rotation * Quaternion.Euler(0f, _rotationSteps * 90f, 0f);

            Material mat = _currentPlacementValid ? _validPreviewMat : _invalidPreviewMat;
            foreach (var r in _previewObject.GetComponentsInChildren<Renderer>())
            {
                if (mat != null) r.sharedMaterial = mat;
            }
        }

        private bool HasAdjacentTile(Vector2Int coord)
        {
            return _raft.HasTile(coord + Vector2Int.up)
                || _raft.HasTile(coord + Vector2Int.down)
                || _raft.HasTile(coord + Vector2Int.left)
                || _raft.HasTile(coord + Vector2Int.right);
        }

        private bool CanAfford(BuildableDefinition def)
        {
            if (def == null || _inventory == null) return false;
            foreach (var req in def.cost)
            {
                if (!_inventory.HasItem(req.itemId, req.count)) return false;
            }
            return true;
        }

        private void ConsumeCost(BuildableDefinition def)
        {
            foreach (var req in def.cost)
            {
                _inventory.RemoveItem(req.itemId, req.count);
            }
        }

        public bool TryPlaceSelected()
        {
            if (!_currentPlacementValid || _selectedBuildable == null || _raft == null) return false;

            if (!CanAfford(_selectedBuildable)) return false;
            ConsumeCost(_selectedBuildable);

            if (_selectedBuildable.kind == BuildableKind.FoundationTile)
            {
                return _raft.AddTile(_previewGridCoord);
            }

            SpawnStructure(_selectedBuildable, _previewLocalPos, Quaternion.Euler(0f, _rotationSteps * 90f, 0f));
            return true;
        }

        public GameObject SpawnStructure(BuildableDefinition def, Vector3 localPos, Quaternion localRot)
        {
            if (_raft == null) return null;

            var go = new GameObject($"Struct_{def.buildableId}");
            go.transform.SetParent(_raft.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;

            var rs = go.AddComponent<RaftStructure>();
            rs.Initialize(def);

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material woodMat = lit != null ? new Material(lit) { color = new Color(0.50f, 0.34f, 0.19f) } : null;
            Material accentMat = lit != null ? new Material(lit) { color = new Color(0.26f, 0.56f, 0.72f) } : null;

            switch (def.kind)
            {
                case BuildableKind.WoodenRailing:
                    MakeBox(go, new Vector3(0, 0.45f, 0.9f), new Vector3(1.9f, 0.9f, 0.12f), woodMat);
                    break;
                case BuildableKind.WoodenWall:
                    MakeBox(go, new Vector3(0, 1.25f, 0.9f), new Vector3(1.98f, 2.5f, 0.16f), woodMat);
                    break;
                case BuildableKind.CropPlot:
                    MakeBox(go, new Vector3(0, 0.16f, 0), new Vector3(1.4f, 0.28f, 1.4f), woodMat);
                    go.AddComponent<CropPlot>();
                    break;
                case BuildableKind.WaterPurifier:
                    MakeBox(go, new Vector3(0, 0.45f, 0), new Vector3(1.0f, 0.9f, 1.0f), accentMat);
                    go.AddComponent<WaterPurifier>();
                    break;
                case BuildableKind.CookingGrill:
                    MakeBox(go, new Vector3(0, 0.40f, 0), new Vector3(0.95f, 0.8f, 0.95f), woodMat);
                    go.AddComponent<CookingGrill>();
                    break;
                case BuildableKind.StorageChest:
                    MakeBox(go, new Vector3(0, 0.36f, 0), new Vector3(1.1f, 0.7f, 0.7f), woodMat);
                    go.AddComponent<StorageChest>();
                    break;
                case BuildableKind.RaftAnchor:
                    MakeBox(go, new Vector3(0, 0.45f, 0), new Vector3(0.6f, 0.9f, 0.6f), accentMat);
                    go.AddComponent<RaftAnchor>();
                    break;
                case BuildableKind.RaftSail:
                    MakeBox(go, new Vector3(0, 1.4f, 0), new Vector3(0.16f, 2.8f, 0.16f), woodMat);
                    MakeBox(go, new Vector3(0, 1.6f, 0.12f), new Vector3(1.6f, 1.8f, 0.08f), accentMat);
                    go.AddComponent<RaftSail>();
                    break;
                case BuildableKind.RadioReceiver:
                    MakeBox(go, new Vector3(0, 0.45f, 0), new Vector3(0.9f, 0.9f, 0.7f), accentMat);
                    go.AddComponent<RadioReceiver>();
                    break;
            }

            return go;
        }

        public bool TryRepairTarget()
        {
            if (_camTransform == null) return false;
            if (!Physics.Raycast(_camTransform.position, _camTransform.forward, out RaycastHit hit, maxBuildRange)) return false;

            var tile = hit.collider.GetComponentInParent<RaftFoundationTile>();
            if (tile != null && tile.CurrentDurability < tile.MaxDurability)
            {
                if (_inventory.RemoveItem("wood_plank", 1))
                {
                    tile.Repair(40f);
                    return true;
                }
            }

            var st = hit.collider.GetComponentInParent<RaftStructure>();
            if (st != null && st.CurrentDurability < st.MaxDurability)
            {
                if (_inventory.RemoveItem("wood_plank", 1))
                {
                    st.Repair(40f);
                    return true;
                }
            }
            return false;
        }

        public bool TrySalvageTarget()
        {
            if (_camTransform == null) return false;
            if (!Physics.Raycast(_camTransform.position, _camTransform.forward, out RaycastHit hit, maxBuildRange)) return false;

            var st = hit.collider.GetComponentInParent<RaftStructure>();
            if (st != null)
            {
                st.Salvage(_inventory);
                return true;
            }

            var tile = hit.collider.GetComponentInParent<RaftFoundationTile>();
            if (tile != null && _raft != null && _raft.RemoveTile(tile.GridCoord))
            {
                _inventory?.AddItem("wood_plank", 1);
                return true;
            }
            return false;
        }

        private void RebuildPreviewMesh()
        {
            if (_previewObject != null) Destroy(_previewObject);
            if (_selectedBuildable == null) return;

            _previewObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _previewObject.name = "BuildPlacementPreview";
            Destroy(_previewObject.GetComponent<Collider>());

            Vector3 scale = _selectedBuildable.kind == BuildableKind.FoundationTile
                ? new Vector3(RaftFoundationTile.TileSize * 0.96f, 0.24f, RaftFoundationTile.TileSize * 0.96f)
                : (_selectedBuildable.kind == BuildableKind.WoodenWall
                    ? new Vector3(1.95f, 2.4f, 0.16f)
                    : new Vector3(1.1f, 0.9f, 1.1f));

            _previewObject.transform.localScale = scale;
            _previewObject.SetActive(false);
        }

        private static void MakeBox(GameObject parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.SetParent(parent.transform, false);
            box.transform.localPosition = localPos;
            box.transform.localScale = scale;
            if (mat != null) box.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
