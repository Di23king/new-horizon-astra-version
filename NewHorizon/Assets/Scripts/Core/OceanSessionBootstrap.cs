using UnityEngine;
using NewHorizon.Crafting;
using NewHorizon.Gathering;
using NewHorizon.Inventory;
using NewHorizon.Player;
using NewHorizon.Raft;
using NewHorizon.Story;
using NewHorizon.Survival;
using NewHorizon.UI;
using NewHorizon.World;

namespace NewHorizon.Core
{
    public class OceanSessionBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            EnsureWorldSystems();
            EnsurePlayerSystems();
            EnsureExtendedUI();
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameSaveData pending = GameManager.Instance.ConsumePendingSaveData();
                if (pending != null)
                {
                    SaveSystem.ApplyLoadedState(pending);
                }
            }
        }

        private void EnsureWorldSystems()
        {
            if (FindFirstObjectByType<StoryManager>() == null)
            {
                new GameObject("StoryManager").AddComponent<StoryManager>();
            }
            if (FindFirstObjectByType<WeatherSystem>() == null)
            {
                new GameObject("WeatherSystem").AddComponent<WeatherSystem>();
            }
            if (FindFirstObjectByType<OceanWorldGenerator>() == null)
            {
                new GameObject("OceanWorldGenerator").AddComponent<OceanWorldGenerator>();
            }
            if (FindFirstObjectByType<OceanResourceSpawner>() == null)
            {
                new GameObject("OceanResourceSpawner").AddComponent<OceanResourceSpawner>();
            }
        }

        private void EnsurePlayerSystems()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return;

            EnsureComponent<InventorySystem>(player);
            EnsureComponent<HotbarController>(player);
            EnsureComponent<CraftingSystem>(player);
            EnsureComponent<GrapplingHookController>(player);
            EnsureComponent<RaftBuildingSystem>(player);
            EnsureComponent<PlayerInteractionController>(player);
        }

        private void EnsureExtendedUI()
        {
            if (FindFirstObjectByType<SurvivalUIController>() == null)
            {
                var hud = FindFirstObjectByType<SurvivalHUD>();
                if (hud != null)
                {
                    hud.gameObject.AddComponent<SurvivalUIController>();
                }
                else
                {
                    new GameObject("SurvivalUIController").AddComponent<SurvivalUIController>();
                }
            }
        }

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            return comp != null ? comp : go.AddComponent<T>();
        }
    }
}
