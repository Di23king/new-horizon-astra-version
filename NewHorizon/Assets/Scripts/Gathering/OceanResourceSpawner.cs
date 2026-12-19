using System.Collections.Generic;
using UnityEngine;
using NewHorizon.Core;
using NewHorizon.Raft;

namespace NewHorizon.Gathering
{
    public class OceanResourceSpawner : MonoBehaviour
    {
        [Header("Spawn Settings")]
        [SerializeField] private float spawnInterval = 2.6f;
        [SerializeField] private int maxActiveDebris = 28;
        [SerializeField] private float spawnAheadDistance = 42f;
        [SerializeField] private float streamHalfWidth = 22f;

        private float _timer;
        private Transform _raftTransform;
        private Material _woodMat;
        private Material _plasticMat;
        private Material _leafMat;
        private Material _crateMat;

        private void Awake()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (lit != null)
            {
                _woodMat = new Material(lit) { color = new Color(0.56f, 0.37f, 0.20f) };
                _plasticMat = new Material(lit) { color = new Color(0.24f, 0.62f, 0.84f) };
                _leafMat = new Material(lit) { color = new Color(0.28f, 0.62f, 0.28f) };
                _crateMat = new Material(lit) { color = new Color(0.66f, 0.49f, 0.28f) };
            }
        }

        private void Start()
        {
            var raft = FindFirstObjectByType<RaftController>();
            if (raft != null) _raftTransform = raft.transform;

            // Populate initial visible floating debris around the starter raft
            for (int i = 0; i < 12; i++)
            {
                SpawnDebris(Random.Range(-18f, 36f));
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

            _timer += Time.deltaTime;
            if (_timer >= spawnInterval)
            {
                _timer = 0f;
                if (transform.childCount < maxActiveDebris)
                {
                    SpawnDebris(-spawnAheadDistance);
                }
            }
        }

        private void SpawnDebris(float xOffset)
        {
            Vector3 anchor = _raftTransform != null ? _raftTransform.position : Vector3.zero;
            float zOffset = Random.Range(-streamHalfWidth, streamHalfWidth);
            Vector3 spawnPos = new Vector3(anchor.x + xOffset, 0f, anchor.z + zOffset);

            float roll = Random.value;
            GameObject go;
            FloatingResource res;

            if (roll < 0.36f)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "FloatingPlank";
                go.transform.localScale = new Vector3(1.35f, 0.14f, 0.38f);
                if (_woodMat != null) go.GetComponent<Renderer>().sharedMaterial = _woodMat;
                res = go.AddComponent<FloatingResource>();
                res.Configure("Driftwood Plank", new List<LootEntry> { new LootEntry { itemId = "wood_plank", amount = Random.Range(1, 3) } });
            }
            else if (roll < 0.65f)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "FloatingPlastic";
                go.transform.localScale = new Vector3(0.55f, 0.28f, 0.55f);
                if (_plasticMat != null) go.GetComponent<Renderer>().sharedMaterial = _plasticMat;
                res = go.AddComponent<FloatingResource>();
                res.Configure("Plastic Scrap", new List<LootEntry> { new LootEntry { itemId = "plastic_scrap", amount = Random.Range(1, 3) } });
            }
            else if (roll < 0.88f)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "FloatingPalm";
                go.transform.localScale = new Vector3(0.95f, 0.08f, 0.60f);
                if (_leafMat != null) go.GetComponent<Renderer>().sharedMaterial = _leafMat;
                res = go.AddComponent<FloatingResource>();
                res.Configure("Palm Frond", new List<LootEntry> { new LootEntry { itemId = "palm_leaf", amount = Random.Range(1, 3) } });
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "FloatingSalvageCrate";
                go.transform.localScale = new Vector3(0.92f, 0.78f, 0.92f);
                if (_crateMat != null) go.GetComponent<Renderer>().sharedMaterial = _crateMat;
                res = go.AddComponent<FloatingResource>();
                res.Configure("Salvage Crate", new List<LootEntry>
                {
                    new LootEntry { itemId = "wood_plank", amount = 2 },
                    new LootEntry { itemId = "metal_scrap", amount = Random.Range(1, 3) },
                    new LootEntry { itemId = "rope", amount = 1 },
                    new LootEntry { itemId = "raw_potato", amount = Random.value > 0.5f ? 1 : 0 }
                });
            }

            go.transform.SetParent(transform, true);
            go.transform.position = spawnPos;
        }
    }
}
