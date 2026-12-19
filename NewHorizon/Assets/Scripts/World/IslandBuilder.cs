using System.Collections.Generic;
using UnityEngine;
using NewHorizon.Gathering;
using NewHorizon.Inventory;
using NewHorizon.Story;

namespace NewHorizon.World
{
    public static class IslandBuilder
    {
        public static GameObject BuildProceduralAtoll(Vector3 center, int seed, Transform parent)
        {
            var rng = new System.Random(seed);
            var root = new GameObject($"ProceduralIsland_{seed}");
            root.tag = "Island";
            root.transform.SetParent(parent, true);
            root.transform.position = center;

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material sandMat = MakeMat(lit, new Color(0.84f, 0.77f, 0.56f));
            Material rockMat = MakeMat(lit, new Color(0.38f, 0.39f, 0.42f));
            Material grassMat = MakeMat(lit, new Color(0.28f, 0.54f, 0.26f));
            Material trunkMat = MakeMat(lit, new Color(0.45f, 0.30f, 0.16f));
            Material leafMat = MakeMat(lit, new Color(0.22f, 0.58f, 0.24f));

            float radius = 14f + (float)rng.NextDouble() * 12f;
            float height = 3.2f + (float)rng.NextDouble() * 4.0f;

            // Sandy base mound
            var sandBase = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            sandBase.name = "SandShoal";
            sandBase.transform.SetParent(root.transform, false);
            sandBase.transform.localPosition = new Vector3(0f, height * 0.15f - 1.5f, 0f);
            sandBase.transform.localScale = new Vector3(radius * 2f, height * 0.55f, radius * 2f);
            if (sandMat != null) sandBase.GetComponent<Renderer>().sharedMaterial = sandMat;

            // Inner grassy crown
            var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.name = "IslandCrown";
            crown.transform.SetParent(root.transform, false);
            crown.transform.localPosition = new Vector3(0f, height * 0.35f, 0f);
            crown.transform.localScale = new Vector3(radius * 1.15f, height * 0.8f, radius * 1.15f);
            if (grassMat != null) crown.GetComponent<Renderer>().sharedMaterial = grassMat;

            // Harvestable Palms
            int palmCount = rng.Next(2, 6);
            for (int i = 0; i < palmCount; i++)
            {
                float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float dist = (float)(rng.NextDouble() * radius * 0.55f);
                Vector3 p = new Vector3(Mathf.Cos(angle) * dist, height * 0.65f, Mathf.Sin(angle) * dist);
                CreatePalmNode(root.transform, p, trunkMat, leafMat);
            }

            // Harvestable Basalt Rocks / Metal Scrap
            int rockCount = rng.Next(2, 5);
            for (int i = 0; i < rockCount; i++)
            {
                float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float dist = radius * 0.45f + (float)(rng.NextDouble() * radius * 0.35f);
                Vector3 p = new Vector3(Mathf.Cos(angle) * dist, height * 0.42f, Mathf.Sin(angle) * dist);
                CreateRockNode(root.transform, p, rockMat);
            }

            return root;
        }

        public static GameObject BuildStoryHaven4(Vector3 center, Transform parent)
        {
            var root = CreateStoryRoot("StoryIsland_Haven4", center, parent);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material concreteMat = MakeMat(lit, new Color(0.50f, 0.52f, 0.50f));
            Material rustMat = MakeMat(lit, new Color(0.52f, 0.30f, 0.18f));
            Material woodMat = MakeMat(lit, new Color(0.48f, 0.32f, 0.18f));
            Material journalMat = MakeMat(lit, new Color(0.95f, 0.80f, 0.25f));

            // Half-flooded concrete seawall & pier
            MakeBox(root.transform, "Seawall", new Vector3(0f, 0.5f, 0f), new Vector3(26f, 3.0f, 22f), concreteMat);
            MakeBox(root.transform, "PierDeck", new Vector3(-14f, 0.6f, 0f), new Vector3(10f, 0.4f, 5f), woodMat);

            // Abandoned settlement rooftops
            MakeBox(root.transform, "HarbourBuildingA", new Vector3(-4f, 3.8f, 4f), new Vector3(8f, 4.2f, 7f), concreteMat);
            MakeBox(root.transform, "HarbourBuildingB", new Vector3(6f, 3.2f, -4f), new Vector3(7f, 3.4f, 8f), rustMat);
            MakeBox(root.transform, "LookoutTower", new Vector3(7f, 6.2f, 6f), new Vector3(3.2f, 8.5f, 3.2f), rustMat);

            // Journals on settlement platforms
            CreateJournalPickup(root.transform, "Journal_Haven1", new Vector3(-4f, 6.1f, 4f), "j_haven_1", "Seawall Breach Report", "rope", journalMat);
            CreateJournalPickup(root.transform, "Journal_Haven2", new Vector3(6f, 5.1f, -4f), "j_haven_2", "Evacuation Manifest", "potato_seed", journalMat);

            // Harvestable scrap pile
            CreateScrapNode(root.transform, new Vector3(0f, 2.3f, 0f), rustMat);
            return root;
        }

        public static GameObject BuildStoryBorealis(Vector3 center, Transform parent)
        {
            var root = CreateStoryRoot("StoryIsland_Borealis", center, parent);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material steelMat = MakeMat(lit, new Color(0.36f, 0.42f, 0.48f));
            Material beaconMat = MakeMat(lit, new Color(0.96f, 0.34f, 0.18f));
            Material journalMat = MakeMat(lit, new Color(0.95f, 0.80f, 0.25f));

            MakeBox(root.transform, "RigDeck", new Vector3(0f, 1.4f, 0f), new Vector3(20f, 1.2f, 20f), steelMat);
            MakeBox(root.transform, "CommsRoom", new Vector3(-4f, 3.8f, 0f), new Vector3(7f, 3.6f, 8f), steelMat);
            MakeBox(root.transform, "RadioMast", new Vector3(4f, 10.5f, 0f), new Vector3(1.2f, 18f, 1.2f), steelMat);
            MakeBox(root.transform, "MastBeacon", new Vector3(4f, 19.8f, 0f), new Vector3(1.6f, 1.0f, 1.6f), beaconMat);

            var lightGo = new GameObject("BorealisBeaconLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(4f, 20.5f, 0f);
            var pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(1f, 0.35f, 0.2f);
            pt.intensity = 6f;
            pt.range = 45f;

            CreateJournalPickup(root.transform, "Journal_Borealis", new Vector3(-4f, 5.9f, 0f), "j_borealis_1", "Encrypted Atmospheric Telemetry", "circuit_board", journalMat);
            CreateScrapNode(root.transform, new Vector3(4f, 2.3f, 5f), steelMat);
            return root;
        }

        public static GameObject BuildStoryAegis9(Vector3 center, Transform parent)
        {
            var root = CreateStoryRoot("StoryIsland_Aegis9", center, parent);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material labMat = MakeMat(lit, new Color(0.76f, 0.80f, 0.84f));
            Material glassMat = MakeMat(lit, new Color(0.20f, 0.72f, 0.88f));
            Material journalMat = MakeMat(lit, new Color(0.95f, 0.80f, 0.25f));

            MakeBox(root.transform, "AegisPlatform", new Vector3(0f, 0.8f, 0f), new Vector3(24f, 2.0f, 24f), labMat);
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "ResearchDome";
            dome.transform.SetParent(root.transform, false);
            dome.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            dome.transform.localScale = new Vector3(11f, 8f, 11f);
            if (glassMat != null) dome.GetComponent<Renderer>().sharedMaterial = glassMat;

            var coreLight = new GameObject("HeliosCoreLight");
            coreLight.transform.SetParent(root.transform, false);
            coreLight.transform.localPosition = new Vector3(0f, 5f, -7f);
            var pt = coreLight.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(0.2f, 0.88f, 1f);
            pt.intensity = 6f;
            pt.range = 40f;

            CreateJournalPickup(root.transform, "Journal_Aegis", new Vector3(0f, 2.2f, -8f), "j_aegis_1", "Project Helios Final Assessment", "beacon_core", journalMat);
            return root;
        }

        public static GameObject BuildStorySanctuary(Vector3 center, Transform parent)
        {
            var root = BuildProceduralAtoll(center, 9999, parent);
            root.name = "StoryIsland_SanctuaryAtoll";

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material woodMat = MakeMat(lit, new Color(0.50f, 0.34f, 0.18f));
            Material goldMat = MakeMat(lit, new Color(0.98f, 0.82f, 0.24f));

            MakeBox(root.transform, "SanctuaryDock", new Vector3(0f, 0.7f, -18f), new Vector3(6f, 0.5f, 10f), woodMat);
            MakeBox(root.transform, "BeaconPedestal", new Vector3(0f, 4.8f, 0f), new Vector3(2.4f, 2.8f, 2.4f), woodMat);

            var lightGo = new GameObject("SanctuaryBeaconLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 8.5f, 0f);
            var pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(1f, 0.85f, 0.4f);
            pt.intensity = 8f;
            pt.range = 60f;

            CreateJournalPickup(root.transform, "Journal_Sanctuary", new Vector3(0f, 6.4f, 0f), "j_sanctuary_1", "First Landfall Sanctuary Terminal", "medkit", goldMat);
            return root;
        }

        private static GameObject CreateStoryRoot(string name, Vector3 pos, Transform parent)
        {
            var go = new GameObject(name);
            go.tag = "Island";
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            return go;
        }

        private static void CreatePalmNode(Transform parent, Vector3 localPos, Material trunkMat, Material leafMat)
        {
            var go = new GameObject("IslandPalmNode");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.transform.SetParent(go.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            trunk.transform.localScale = new Vector3(0.45f, 2.2f, 0.45f);
            if (trunkMat != null) trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

            var canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            canopy.transform.SetParent(go.transform, false);
            canopy.transform.localPosition = new Vector3(0f, 4.6f, 0f);
            canopy.transform.localScale = new Vector3(2.8f, 1.1f, 2.8f);
            if (leafMat != null) canopy.GetComponent<Renderer>().sharedMaterial = leafMat;

            var node = go.AddComponent<ResourceNode>();
            node.Configure("Coconut Palm", ToolType.Axe, 50f, new List<LootEntry>
            {
                new LootEntry { itemId = "wood_plank", amount = 4 },
                new LootEntry { itemId = "palm_leaf", amount = 4 },
                new LootEntry { itemId = "coconut", amount = 2 },
                new LootEntry { itemId = "palm_seed", amount = 1 }
            });
        }

        private static void CreateRockNode(Transform parent, Vector3 localPos, Material rockMat)
        {
            var go = new GameObject("BasaltRockNode");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var mesh = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mesh.transform.SetParent(go.transform, false);
            mesh.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            mesh.transform.localScale = new Vector3(1.8f, 1.2f, 1.6f);
            if (rockMat != null) mesh.GetComponent<Renderer>().sharedMaterial = rockMat;

            var node = go.AddComponent<ResourceNode>();
            node.Configure("Basalt Deposit", ToolType.Pickaxe, 60f, new List<LootEntry>
            {
                new LootEntry { itemId = "stone", amount = 4 },
                new LootEntry { itemId = "metal_scrap", amount = 2 }
            });
        }

        private static void CreateScrapNode(Transform parent, Vector3 localPos, Material rustMat)
        {
            var go = new GameObject("SalvagePileNode");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesh.transform.SetParent(go.transform, false);
            mesh.transform.localScale = new Vector3(1.5f, 0.9f, 1.3f);
            if (rustMat != null) mesh.GetComponent<Renderer>().sharedMaterial = rustMat;

            var node = go.AddComponent<ResourceNode>();
            node.Configure("Rusted Salvage Pile", ToolType.Pickaxe, 45f, new List<LootEntry>
            {
                new LootEntry { itemId = "metal_scrap", amount = 4 },
                new LootEntry { itemId = "plastic_scrap", amount = 3 }
            });
        }

        private static void CreateJournalPickup(Transform parent, string name, Vector3 localPos, string journalId, string title, string bonusItem, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.tag = "Interactable";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(0.55f, 0.14f, 0.72f);
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;

            var jp = go.AddComponent<JournalPickup>();
            jp.Configure(journalId, title, bonusItem);
        }

        private static void MakeBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static Material MakeMat(Shader shader, Color color)
        {
            if (shader == null) return null;
            return new Material(shader) { color = color };
        }
    }
}
