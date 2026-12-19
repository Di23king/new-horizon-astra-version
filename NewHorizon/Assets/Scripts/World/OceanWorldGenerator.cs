using System.Collections.Generic;
using UnityEngine;
using NewHorizon.Story;

namespace NewHorizon.World
{
    public class OceanWorldGenerator : MonoBehaviour
    {
        [Header("Procedural Streaming")]
        [SerializeField] private int worldSeed = 202612;
        [SerializeField] private float chunkSize = 160f;
        [SerializeField] private int viewRadiusChunks = 2;
        [SerializeField, Range(0f, 1f)] private float proceduralIslandChance = 0.35f;

        private Transform _playerTransform;
        private readonly Dictionary<Vector2Int, GameObject> _loadedChunks = new Dictionary<Vector2Int, GameObject>();

        private void Start()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) _playerTransform = player.transform;

            SpawnStoryIslands();
            UpdateProceduralChunks();
        }

        private void Update()
        {
            if (_playerTransform == null) return;
            UpdateProceduralChunks();
        }

        private void SpawnStoryIslands()
        {
            var storyRoot = new GameObject("StoryIslands").transform;
            storyRoot.SetParent(transform, false);

            IslandBuilder.BuildStoryHaven4(new Vector3(95f, 0f, 85f), storyRoot);
            IslandBuilder.BuildStoryBorealis(new Vector3(-135f, 0f, 165f), storyRoot);
            IslandBuilder.BuildStoryAegis9(new Vector3(160f, 0f, -190f), storyRoot);
            IslandBuilder.BuildStorySanctuary(new Vector3(0f, 0f, 320f), storyRoot);
        }

        private void UpdateProceduralChunks()
        {
            Vector3 p = _playerTransform != null ? _playerTransform.position : Vector3.zero;
            int cx = Mathf.RoundToInt(p.x / chunkSize);
            int cz = Mathf.RoundToInt(p.z / chunkSize);

            var needed = new HashSet<Vector2Int>();
            for (int dz = -viewRadiusChunks; dz <= viewRadiusChunks; dz++)
            {
                for (int dx = -viewRadiusChunks; dx <= viewRadiusChunks; dx++)
                {
                    var coord = new Vector2Int(cx + dx, cz + dz);
                    needed.Add(coord);
                    if (!_loadedChunks.ContainsKey(coord))
                    {
                        CreateChunk(coord);
                    }
                }
            }

            var toRemove = new List<Vector2Int>();
            foreach (var kv in _loadedChunks)
            {
                if (!needed.Contains(kv.Key))
                {
                    if (kv.Value != null) Destroy(kv.Value);
                    toRemove.Add(kv.Key);
                }
            }
            foreach (var k in toRemove) _loadedChunks.Remove(k);
        }

        private void CreateChunk(Vector2Int coord)
        {
            var chunkGo = new GameObject($"OceanChunk_{coord.x}_{coord.y}");
            chunkGo.transform.SetParent(transform, false);
            _loadedChunks[coord] = chunkGo;

            // Keep immediate starter origin chunk clear so the player starts in open ocean
            if (coord == Vector2Int.zero) return;

            int hash = worldSeed ^ (coord.x * 73856093) ^ (coord.y * 19349663);
            var rng = new System.Random(hash);

            if (rng.NextDouble() <= proceduralIslandChance)
            {
                float ox = ((float)rng.NextDouble() - 0.5f) * (chunkSize * 0.5f);
                float oz = ((float)rng.NextDouble() - 0.5f) * (chunkSize * 0.5f);
                Vector3 pos = new Vector3(coord.x * chunkSize + ox, 0f, coord.y * chunkSize + oz);

                // Avoid overlapping story island zones
                if (!IsNearStoryIsland(pos, 55f))
                {
                    IslandBuilder.BuildProceduralAtoll(pos, hash, chunkGo.transform);
                }
            }
        }

        private static bool IsNearStoryIsland(Vector3 pos, float minDist)
        {
            Vector3[] storyCoords =
            {
                new Vector3(95f, 0f, 85f),
                new Vector3(-135f, 0f, 165f),
                new Vector3(160f, 0f, -190f),
                new Vector3(0f, 0f, 320f)
            };
            foreach (var sc in storyCoords)
            {
                if (Vector3.Distance(pos, sc) < minDist) return true;
            }
            return false;
        }
    }
}
