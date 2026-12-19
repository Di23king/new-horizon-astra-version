using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using NewHorizon.Inventory;
using NewHorizon.Raft;
using NewHorizon.Story;
using NewHorizon.Survival;

namespace NewHorizon.Core
{
    [Serializable]
    public class SavedStructureData
    {
        public string buildableId;
        public Vector3 localPosition;
        public Quaternion localRotation;
    }

    [Serializable]
    public class GameSaveData
    {
        public int gameMode;
        public Vector3 playerPosition;
        public float health;
        public float hunger;
        public float thirst;
        public float stamina;
        public InventorySlot[] mainSlots;
        public InventorySlot[] hotbarSlots;
        public InventorySlot backpackSlot;
        public InventorySlot headSlot;
        public InventorySlot bodySlot;
        public Vector3 raftPosition;
        public List<Vector2Int> raftTiles = new List<Vector2Int>();
        public List<SavedStructureData> raftStructures = new List<SavedStructureData>();
        public int storyChapter = 1;
        public bool campaignCompleted;
        public List<string> discoveredJournals = new List<string>();
        public List<string> decodedTransmissions = new List<string>();
    }

    public static class SaveSystem
    {
        private static string SavePath => Path.Combine(Application.persistentDataPath, "newhorizon_save.json");

        public static bool HasSaveFile() => File.Exists(SavePath);

        public static void SaveCurrentGame()
        {
            var data = new GameSaveData();
            if (GameManager.Instance != null) data.gameMode = (int)GameManager.Instance.CurrentMode;

            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                data.playerPosition = player.transform.position;
                var stats = player.GetComponent<SurvivalStats>();
                if (stats != null)
                {
                    data.health = stats.Health;
                    data.hunger = stats.Hunger;
                    data.thirst = stats.Thirst;
                    data.stamina = stats.Stamina;
                }

                var inv = player.GetComponent<InventorySystem>();
                if (inv != null)
                {
                    data.mainSlots = inv.SnapshotMainSlots();
                    data.hotbarSlots = inv.SnapshotHotbarSlots();
                    data.backpackSlot = inv.GetEquipmentSlot(EquipmentSlotType.Backpack);
                    data.headSlot = inv.GetEquipmentSlot(EquipmentSlotType.Head);
                    data.bodySlot = inv.GetEquipmentSlot(EquipmentSlotType.Body);
                }
            }

            var raft = UnityEngine.Object.FindFirstObjectByType<RaftController>();
            if (raft != null)
            {
                data.raftPosition = raft.transform.position;
                foreach (var c in raft.GetTileCoordinates()) data.raftTiles.Add(c);
                foreach (var st in raft.GetComponentsInChildren<RaftStructure>())
                {
                    data.raftStructures.Add(new SavedStructureData
                    {
                        buildableId = st.BuildableId,
                        localPosition = st.transform.localPosition,
                        localRotation = st.transform.localRotation
                    });
                }
            }

            if (StoryManager.Instance != null)
            {
                data.storyChapter = StoryManager.Instance.CurrentChapter;
                data.campaignCompleted = StoryManager.Instance.CampaignCompleted;
                data.discoveredJournals.AddRange(StoryManager.Instance.DiscoveredJournalIds);
                data.decodedTransmissions.AddRange(StoryManager.Instance.DecodedTransmissionIds);
            }

            File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
        }

        public static GameSaveData LoadSaveData()
        {
            if (!HasSaveFile()) return null;
            string json = File.ReadAllText(SavePath);
            return JsonUtility.FromJson<GameSaveData>(json);
        }

        public static void ApplyLoadedState(GameSaveData data)
        {
            if (data == null) return;

            var raft = UnityEngine.Object.FindFirstObjectByType<RaftController>();
            var player = GameObject.FindGameObjectWithTag("Player");

            if (raft != null)
            {
                raft.transform.position = data.raftPosition;
                foreach (var coord in data.raftTiles)
                {
                    raft.AddTile(coord);
                }

                if (player != null)
                {
                    var builder = player.GetComponent<RaftBuildingSystem>();
                    if (builder != null)
                    {
                        foreach (var s in data.raftStructures)
                        {
                            BuildableDefinition def = FindBuildable(s.buildableId);
                            if (def != null) builder.SpawnStructure(def, s.localPosition, s.localRotation);
                        }
                    }
                }
            }

            if (player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = data.playerPosition;
                if (cc != null) cc.enabled = true;

                var inv = player.GetComponent<InventorySystem>();
                inv?.SetRawState(data.mainSlots, data.hotbarSlots, data.backpackSlot, data.headSlot, data.bodySlot);
            }

            StoryManager.Instance?.LoadState(data.storyChapter, data.discoveredJournals, data.decodedTransmissions, data.campaignCompleted);
        }

        private static BuildableDefinition FindBuildable(string id)
        {
            foreach (var b in BuildableDefinition.DefaultCatalog)
            {
                if (b.buildableId == id) return b;
            }
            return null;
        }
    }
}
