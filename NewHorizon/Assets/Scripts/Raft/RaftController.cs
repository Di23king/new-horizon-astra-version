using System.Collections.Generic;
using UnityEngine;
using NewHorizon.Ocean;

namespace NewHorizon.Raft
{
    [RequireComponent(typeof(BuoyancyBody))]
    public class RaftController : MonoBehaviour
    {
        [Header("Starter Raft")]
        [SerializeField] private bool buildStarterRaftIfEmpty = true;
        [SerializeField] private Material woodMaterial;

        [Header("Drift")]
        [SerializeField] private Vector2 oceanCurrentDrift = new Vector2(0.18f, 0.06f);
        [SerializeField] private bool isAnchored;

        private readonly Dictionary<Vector2Int, RaftFoundationTile> _tiles = new Dictionary<Vector2Int, RaftFoundationTile>();
        private BuoyancyBody _buoyancy;

        public Vector3 FrameDeltaPosition { get; private set; }
        public Quaternion FrameDeltaRotation { get; private set; } = Quaternion.identity;
        public bool IsAnchored => isAnchored;
        public int TileCount => _tiles.Count;

        private void Awake()
        {
            _buoyancy = GetComponent<BuoyancyBody>();
            RegisterExistingTiles();

            if (_tiles.Count == 0 && buildStarterRaftIfEmpty)
            {
                BuildStarter2x2Raft();
            }

            RecalculateBuoyancyFootprint();
        }

        private void Update()
        {
            Vector3 moveDelta = Vector3.zero;
            if (!isAnchored)
            {
                Vector3 velocity = new Vector3(oceanCurrentDrift.x, 0f, oceanCurrentDrift.y);
                var sails = GetComponentsInChildren<RaftSail>();
                foreach (var sail in sails)
                {
                    if (sail != null && sail.IsSailOpen)
                    {
                        velocity += sail.SailDirectionWorld * sail.SailSpeed;
                    }
                }

                moveDelta = velocity * Time.deltaTime;
                transform.position += moveDelta;
            }

            FrameDeltaPosition = moveDelta + (_buoyancy != null ? _buoyancy.FrameDeltaPosition : Vector3.zero);
            FrameDeltaRotation = _buoyancy != null ? _buoyancy.FrameDeltaRotation : Quaternion.identity;
        }

        public IEnumerable<Vector2Int> GetTileCoordinates() => _tiles.Keys;

        private void RegisterExistingTiles()
        {
            _tiles.Clear();
            var found = GetComponentsInChildren<RaftFoundationTile>();
            foreach (var tile in found)
            {
                _tiles[tile.GridCoord] = tile;
            }
        }

        public void BuildStarter2x2Raft()
        {
            if (woodMaterial == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (shader != null)
                {
                    woodMaterial = new Material(shader)
                    {
                        color = new Color(0.46f, 0.30f, 0.17f, 1f)
                    };
                }
            }

            // Center 2x2 raft around local origin (-1..+1) -> grid coords (0,0), (1,0), (0,1), (1,1) shifted or (-0.5)
            // Using integer coordinates (0,0), (1,0), (0,1), (1,1) and centering later structures cleanly
            Vector2Int[] starterCoords = new[]
            {
                new Vector2Int(0, 0),
                new Vector2Int(1, 0),
                new Vector2Int(0, 1),
                new Vector2Int(1, 1)
            };

            foreach (var coord in starterCoords)
            {
                AddTile(coord);
            }

            BuildCornerDetails();
        }

        public bool HasTile(Vector2Int coord) => _tiles.ContainsKey(coord);

        public bool AddTile(Vector2Int coord)
        {
            if (_tiles.ContainsKey(coord)) return false;

            RaftFoundationTile tile = RaftFoundationTile.CreateStarterTile(transform, coord, woodMaterial);
            _tiles[coord] = tile;
            RecalculateBuoyancyFootprint();
            return true;
        }

        public bool RemoveTile(Vector2Int coord)
        {
            if (_tiles.Count <= 1) return false;
            if (!_tiles.TryGetValue(coord, out var tile)) return false;

            _tiles.Remove(coord);
            if (tile != null) Destroy(tile.gameObject);
            RecalculateBuoyancyFootprint();
            return true;
        }

        public Vector3 GetDeckCenterWorld()
        {
            if (_tiles.Count == 0) return transform.position;
            Vector3 sum = Vector3.zero;
            foreach (var kv in _tiles)
            {
                sum += kv.Value.transform.position;
            }
            return sum / _tiles.Count;
        }

        public void SetAnchored(bool anchored)
        {
            isAnchored = anchored;
        }

        private void RecalculateBuoyancyFootprint()
        {
            if (_buoyancy == null || _tiles.Count == 0) return;

            int minX = int.MaxValue, maxX = int.MinValue;
            int minZ = int.MaxValue, maxZ = int.MinValue;
            foreach (var coord in _tiles.Keys)
            {
                if (coord.x < minX) minX = coord.x;
                if (coord.x > maxX) maxX = coord.x;
                if (coord.y < minZ) minZ = coord.y;
                if (coord.y > maxZ) maxZ = coord.y;
            }

            float width = (maxX - minX + 1) * RaftFoundationTile.TileSize;
            float length = (maxZ - minZ + 1) * RaftFoundationTile.TileSize;
            _buoyancy.SetSampleFootprint(Mathf.Max(1.2f, width * 0.45f), Mathf.Max(1.2f, length * 0.45f));
        }

        private void BuildCornerDetails()
        {
            // Small wooden lantern post at (1,1) corner so the starter raft feels grounded and atmospheric
            var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = "LanternPost";
            Destroy(post.GetComponent<Collider>());
            post.transform.SetParent(transform, false);
            post.transform.localPosition = new Vector3(2.8f, 0.85f, 2.8f);
            post.transform.localScale = new Vector3(0.11f, 0.85f, 0.11f);
            if (woodMaterial != null) post.GetComponent<Renderer>().sharedMaterial = woodMaterial;

            var lantern = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lantern.name = "LanternHead";
            Destroy(lantern.GetComponent<Collider>());
            lantern.transform.SetParent(post.transform, false);
            lantern.transform.localPosition = new Vector3(-1.2f, 0.95f, 0f);
            lantern.transform.localScale = new Vector3(1.8f, 0.28f, 1.8f);

            var lightGo = new GameObject("LanternPointLight");
            lightGo.transform.SetParent(lantern.transform, false);
            var pointLight = lightGo.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(1.0f, 0.72f, 0.36f);
            pointLight.intensity = 2.6f;
            pointLight.range = 9f;
        }
    }
}
