using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using NewHorizon.Core;
using NewHorizon.Crafting;
using NewHorizon.Gathering;
using NewHorizon.Inventory;
using NewHorizon.Ocean;
using NewHorizon.Player;
using NewHorizon.Raft;
using NewHorizon.Story;
using NewHorizon.Survival;
using NewHorizon.UI;
using NewHorizon.World;

namespace NewHorizon.Editor
{
    [InitializeOnLoad]
    public static class NewHorizonProjectSetup
    {
        private const string UrpRendererPath = "Assets/Settings/URP_Renderer.asset";
        private const string UrpAssetPath = "Assets/Settings/URP_PipelineAsset.asset";
        private const string OceanMatPath = "Assets/Materials/Mat_OceanWater.mat";
        private const string WoodMatPath = "Assets/Materials/Mat_RaftWood.mat";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string OceanTestScenePath = "Assets/Scenes/OceanTest.unity";
        private const string InputActionsPath = "Assets/Input/NewHorizonInput.inputactions";

        static NewHorizonProjectSetup()
        {
            EditorApplication.delayCall += EnsureUrpConfiguredOnce;
        }

        private static void EnsureUrpConfiguredOnce()
        {
            if (GraphicsSettings.defaultRenderPipeline == null)
            {
                EnsureUrpAssets();
            }
        }

        [MenuItem("NewHorizon/Setup Project, Databases & Scenes")]
        public static void SetupStage1All()
        {
            EnsureFolders();
            EnsureUrpAssets();
            EnsureDatabases();
            Material oceanMat = EnsureOceanMaterial();
            Material woodMat = EnsureWoodMaterial();

            BuildMainMenuScene(oceanMat);
            BuildOceanTestScene(oceanMat, woodMat);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(OceanTestScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[NEW HORIZON] URP project, ScriptableObject databases, materials, and scenes configured.");
        }

        [MenuItem("NewHorizon/Build Windows 64-bit Standalone (.exe)")]
        public static void BuildWindowsStandalone()
        {
            SetupStage1All();
            string buildDir = "Builds/Windows64";
            if (!Directory.Exists(buildDir)) Directory.CreateDirectory(buildDir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainMenuScenePath, OceanTestScenePath },
                locationPathName = Path.Combine(buildDir, "NewHorizon.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildPipeline.BuildPlayer(options);
        }

        private static void EnsureDatabases()
        {
            if (!Directory.Exists("Assets/Resources")) Directory.CreateDirectory("Assets/Resources");

            if (AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/Resources/ItemDatabase.asset") == null)
            {
                var itemDb = ItemDatabase.CreateDefaultDatabase();
                AssetDatabase.CreateAsset(itemDb, "Assets/Resources/ItemDatabase.asset");
                foreach (var item in itemDb.AllItems)
                {
                    AssetDatabase.AddObjectToAsset(item, itemDb);
                }
            }

            if (AssetDatabase.LoadAssetAtPath<CraftingDatabase>("Assets/Resources/CraftingDatabase.asset") == null)
            {
                var craftDb = CraftingDatabase.CreateDefaultDatabase();
                AssetDatabase.CreateAsset(craftDb, "Assets/Resources/CraftingDatabase.asset");
                foreach (var rec in craftDb.AllRecipes)
                {
                    AssetDatabase.AddObjectToAsset(rec, craftDb);
                }
            }
        }

        private static void EnsureFolders()
        {
            string[] dirs =
            {
                "Assets/Settings",
                "Assets/Materials",
                "Assets/Scenes",
                "Assets/Prefabs"
            };
            foreach (string d in dirs)
            {
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
            }
        }

        public static void EnsureUrpAssets()
        {
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(UrpRendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, UrpRendererPath);
            }

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                urpAsset.shadowDistance = 90f;
                urpAsset.supportsCameraDepthTexture = true;
                urpAsset.supportsCameraOpaqueTexture = true;
                AssetDatabase.CreateAsset(urpAsset, UrpAssetPath);
            }

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            QualitySettings.renderPipeline = urpAsset;
            EditorUtility.SetDirty(urpAsset);
        }

        private static Material EnsureOceanMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(OceanMatPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("NewHorizon/URP/OceanWater")
                             ?? Shader.Find("Universal Render Pipeline/Lit");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, OceanMatPath);
            }
            return mat;
        }

        private static Material EnsureWoodMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(WoodMatPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader)
                {
                    color = new Color(0.46f, 0.30f, 0.17f, 1f)
                };
                AssetDatabase.CreateAsset(mat, WoodMatPath);
            }
            return mat;
        }

        private static void BuildMainMenuScene(Material oceanMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera looking over calm sunlit ocean horizon
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.77f, 0.90f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.transform.position = new Vector3(0f, 3.2f, -8f);
            camGo.transform.rotation = Quaternion.Euler(8f, 14f, 0f);

            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.92f, 0.78f);
            sun.intensity = 1.25f;
            sunGo.transform.rotation = Quaternion.Euler(22f, 150f, 0f);
            sunGo.AddComponent<UniversalAdditionalLightData>();

            // Ocean background
            var oceanGo = new GameObject("OceanSurface");
            oceanGo.AddComponent<MeshFilter>();
            var mr = oceanGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = oceanMat;
            oceanGo.AddComponent<OceanMeshGenerator>();
            oceanGo.AddComponent<OceanSurface>();

            // EventSystem
            CreateEventSystem();

            // Main Menu Canvas
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasGo = CreateCanvas("MainMenuCanvas");
            var menuUi = canvasGo.AddComponent<MainMenuUI>();

            // Dark translucent backdrop card
            var homePanel = CreatePanel(canvasGo.transform, "HomePanel", new Vector2(460f, 440f), new Color(0.05f, 0.10f, 0.16f, 0.86f));
            CreateLabel(homePanel.transform, "Title", "NEW HORIZON", 42, FontStyle.Bold, new Vector2(0f, 145f), new Vector2(400f, 60f), new Color(0.92f, 0.97f, 1f), font);
            CreateLabel(homePanel.transform, "Subtitle", "OCEAN SURVIVAL", 15, FontStyle.Normal, new Vector2(0f, 102f), new Vector2(360f, 28f), new Color(0.58f, 0.80f, 0.92f), font);

            Button playBtn = CreateButton(homePanel.transform, "PlayButton", "NEW VOYAGE", new Vector2(0f, 25f), new Vector2(280f, 52f), font);
            Button settingsBtn = CreateButton(homePanel.transform, "SettingsButton", "SETTINGS", new Vector2(0f, -45f), new Vector2(280f, 52f), font);
            Button quitBtn = CreateButton(homePanel.transform, "QuitButton", "QUIT TO DESKTOP", new Vector2(0f, -115f), new Vector2(280f, 52f), font);

            // Mode Selection Panel
            var modePanel = CreatePanel(canvasGo.transform, "ModeSelectPanel", new Vector2(540f, 500f), new Color(0.05f, 0.10f, 0.16f, 0.90f));
            CreateLabel(modePanel.transform, "ModeHeader", "SELECT GAME MODE", 28, FontStyle.Bold, new Vector2(0f, 195f), new Vector2(460f, 44f), Color.white, font);

            Button creativeBtn = CreateButton(modePanel.transform, "CreativeBtn", "CREATIVE MODE", new Vector2(0f, 115f), new Vector2(360f, 48f), font);
            Button easyBtn = CreateButton(modePanel.transform, "EasyBtn", "EASY SURVIVAL", new Vector2(0f, 52f), new Vector2(360f, 48f), font);
            Button normalBtn = CreateButton(modePanel.transform, "NormalBtn", "NORMAL SURVIVAL", new Vector2(0f, -11f), new Vector2(360f, 48f), font);
            Button hardBtn = CreateButton(modePanel.transform, "HardBtn", "HARD SURVIVAL", new Vector2(0f, -74f), new Vector2(360f, 48f), font);
            Text modeDesc = CreateLabel(modePanel.transform, "ModeDesc", "Choose your voyage difficulty.", 14, FontStyle.Italic, new Vector2(0f, -135f), new Vector2(440f, 40f), new Color(0.75f, 0.88f, 0.96f), font);
            Button modeBackBtn = CreateButton(modePanel.transform, "ModeBackBtn", "BACK", new Vector2(0f, -195f), new Vector2(180f, 42f), font);
            modePanel.SetActive(false);

            // Settings Panel
            var settingsPanel = CreatePanel(canvasGo.transform, "SettingsPanel", new Vector2(500f, 420f), new Color(0.05f, 0.10f, 0.16f, 0.90f));
            CreateLabel(settingsPanel.transform, "SettingsHeader", "SETTINGS", 28, FontStyle.Bold, new Vector2(0f, 155f), new Vector2(400f, 42f), Color.white, font);
            Slider sensSlider = CreateSliderRow(settingsPanel.transform, "Sensitivity", new Vector2(0f, 65f), font, out Text sensVal);
            Slider volSlider = CreateSliderRow(settingsPanel.transform, "Master Volume", new Vector2(0f, -15f), font, out Text volVal);
            Button settingsBackBtn = CreateButton(settingsPanel.transform, "SettingsBackBtn", "BACK", new Vector2(0f, -140f), new Vector2(180f, 44f), font);
            settingsPanel.SetActive(false);

            // Wire serialized fields via SerializedObject
            var so = new SerializedObject(menuUi);
            so.FindProperty("homePanel").objectReferenceValue = homePanel;
            so.FindProperty("modeSelectPanel").objectReferenceValue = modePanel;
            so.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
            so.FindProperty("playButton").objectReferenceValue = playBtn;
            so.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            so.FindProperty("quitButton").objectReferenceValue = quitBtn;
            so.FindProperty("creativeButton").objectReferenceValue = creativeBtn;
            so.FindProperty("easyButton").objectReferenceValue = easyBtn;
            so.FindProperty("normalButton").objectReferenceValue = normalBtn;
            so.FindProperty("hardButton").objectReferenceValue = hardBtn;
            so.FindProperty("modeBackButton").objectReferenceValue = modeBackBtn;
            so.FindProperty("modeDescriptionText").objectReferenceValue = modeDesc;
            so.FindProperty("sensitivitySlider").objectReferenceValue = sensSlider;
            so.FindProperty("sensitivityValueText").objectReferenceValue = sensVal;
            so.FindProperty("volumeSlider").objectReferenceValue = volSlider;
            so.FindProperty("volumeValueText").objectReferenceValue = volVal;
            so.FindProperty("settingsBackButton").objectReferenceValue = settingsBackBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static void BuildOceanTestScene(Material oceanMat, Material woodMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Sun + DayNightCycle
            var sunGo = new GameObject("SunDirectionalLight");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sunGo.AddComponent<UniversalAdditionalLightData>();
            var cycle = sunGo.AddComponent<DayNightCycle>();

            // Ocean
            var oceanGo = new GameObject("OceanSurface");
            oceanGo.tag = "Ocean";
            oceanGo.AddComponent<MeshFilter>();
            var mr = oceanGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = oceanMat;
            oceanGo.AddComponent<OceanMeshGenerator>();
            var oceanSurface = oceanGo.AddComponent<OceanSurface>();

            // Starter Raft
            var raftGo = new GameObject("StarterRaft");
            raftGo.transform.position = Vector3.zero;
            raftGo.AddComponent<BuoyancyBody>();
            var raftCtrl = raftGo.AddComponent<RaftController>();
            var raftSo = new SerializedObject(raftCtrl);
            raftSo.FindProperty("woodMaterial").objectReferenceValue = woodMat;
            raftSo.ApplyModifiedPropertiesWithoutUndo();

            // First-Person Player spawned on the 2x2 starter raft
            var playerGo = new GameObject("Player");
            playerGo.tag = "Player";
            playerGo.transform.position = new Vector3(1.0f, 0.35f, 1.0f);
            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.45f;

            var stats = playerGo.AddComponent<SurvivalStats>();
            var fpc = playerGo.AddComponent<FirstPersonController>();
            playerGo.AddComponent<InventorySystem>();
            playerGo.AddComponent<HotbarController>();
            playerGo.AddComponent<CraftingSystem>();
            playerGo.AddComponent<GrapplingHookController>();
            playerGo.AddComponent<RaftBuildingSystem>();
            playerGo.AddComponent<PlayerInteractionController>();

            // World & Story Managers
            new GameObject("OceanSessionBootstrap").AddComponent<OceanSessionBootstrap>();
            new GameObject("StoryManager").AddComponent<StoryManager>();
            new GameObject("WeatherSystem").AddComponent<WeatherSystem>();
            new GameObject("OceanWorldGenerator").AddComponent<OceanWorldGenerator>();
            new GameObject("OceanResourceSpawner").AddComponent<OceanResourceSpawner>();

            var camPivot = new GameObject("CameraPivot");
            camPivot.transform.SetParent(playerGo.transform, false);
            camPivot.transform.localPosition = new Vector3(0f, 1.62f, 0f);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(camPivot.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 600f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var handsGo = new GameObject("FirstPersonHands");
            handsGo.transform.SetParent(camGo.transform, false);
            handsGo.AddComponent<PlayerHandsController>();

            var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            var fpcSo = new SerializedObject(fpc);
            fpcSo.FindProperty("cameraPivot").objectReferenceValue = camPivot.transform;
            if (inputAsset != null) fpcSo.FindProperty("inputActions").objectReferenceValue = inputAsset;
            fpcSo.ApplyModifiedPropertiesWithoutUndo();

            var oceanSo = new SerializedObject(oceanSurface);
            oceanSo.FindProperty("followTarget").objectReferenceValue = playerGo.transform;
            oceanSo.ApplyModifiedPropertiesWithoutUndo();

            // EventSystem & Survival HUD
            CreateEventSystem();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var hudCanvas = CreateCanvas("SurvivalHUDCanvas");
            var hud = hudCanvas.AddComponent<SurvivalHUD>();
            hudCanvas.AddComponent<SurvivalUIController>();

            // Crosshair
            var crosshair = new GameObject("Crosshair");
            crosshair.transform.SetParent(hudCanvas.transform, false);
            var chImg = crosshair.AddComponent<Image>();
            chImg.color = new Color(1f, 1f, 1f, 0.85f);
            chImg.rectTransform.sizeDelta = new Vector2(6f, 6f);

            // Top-right Day/Time & Mode
            Text dayText = CreateLabel(hudCanvas.transform, "DayTimeText", "DAY 1  ·  08:10", 18, FontStyle.Bold, Vector2.zero, new Vector2(260f, 32f), Color.white, font);
            SetAnchorTopRight(dayText.rectTransform, new Vector2(-24f, -20f));
            Text modeText = CreateLabel(hudCanvas.transform, "ModeBadge", "NORMAL SURVIVAL", 13, FontStyle.Bold, Vector2.zero, new Vector2(260f, 24f), new Color(0.60f, 0.86f, 0.98f), font);
            SetAnchorTopRight(modeText.rectTransform, new Vector2(-24f, -48f));

            // Bottom-left Vitals
            Image hpFill = CreateVitalBar(hudCanvas.transform, "HealthBar", "HEALTH", new Vector2(24f, 126f), new Color(0.84f, 0.24f, 0.24f), font, out Text hpText);
            Image huFill = CreateVitalBar(hudCanvas.transform, "HungerBar", "HUNGER", new Vector2(24f, 92f), new Color(0.88f, 0.56f, 0.18f), font, out Text huText);
            Image thFill = CreateVitalBar(hudCanvas.transform, "ThirstBar", "THIRST", new Vector2(24f, 58f), new Color(0.20f, 0.68f, 0.92f), font, out Text thText);
            Image stFill = CreateVitalBar(hudCanvas.transform, "StaminaBar", "STAMINA", new Vector2(24f, 24f), new Color(0.32f, 0.80f, 0.44f), font, out Text stText);

            // Bottom-center controls hint
            Text hintText = CreateLabel(hudCanvas.transform, "StatusHint", "", 14, FontStyle.Normal, Vector2.zero, new Vector2(640f, 28f), new Color(0.92f, 0.96f, 1f, 0.85f), font);
            hintText.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            hintText.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            hintText.rectTransform.anchoredPosition = new Vector2(0f, 26f);

            // Pause Panel
            var pausePanel = CreatePanel(hudCanvas.transform, "PausePanel", new Vector2(360f, 360f), new Color(0.04f, 0.08f, 0.14f, 0.90f));
            CreateLabel(pausePanel.transform, "PauseTitle", "PAUSED", 28, FontStyle.Bold, new Vector2(0f, 130f), new Vector2(300f, 40f), Color.white, font);
            Button resumeBtn = CreateButton(pausePanel.transform, "ResumeBtn", "RESUME", new Vector2(0f, 55f), new Vector2(240f, 44f), font);
            Button restartBtn = CreateButton(pausePanel.transform, "RestartBtn", "RESTART", new Vector2(0f, -5f), new Vector2(240f, 44f), font);
            Button menuBtn = CreateButton(pausePanel.transform, "MenuBtn", "MAIN MENU", new Vector2(0f, -65f), new Vector2(240f, 44f), font);
            Button quitBtn = CreateButton(pausePanel.transform, "QuitBtn", "QUIT", new Vector2(0f, -125f), new Vector2(240f, 44f), font);
            pausePanel.SetActive(false);

            // Death Panel
            var deathPanel = CreatePanel(hudCanvas.transform, "DeathPanel", new Vector2(380f, 260f), new Color(0.18f, 0.03f, 0.04f, 0.92f));
            CreateLabel(deathPanel.transform, "DeathTitle", "YOU PERISHED AT SEA", 24, FontStyle.Bold, new Vector2(0f, 75f), new Vector2(340f, 40f), Color.white, font);
            Button deathRestartBtn = CreateButton(deathPanel.transform, "DeathRestartBtn", "TRY AGAIN", new Vector2(0f, 0f), new Vector2(240f, 44f), font);
            Button deathMenuBtn = CreateButton(deathPanel.transform, "DeathMenuBtn", "MAIN MENU", new Vector2(0f, -60f), new Vector2(240f, 44f), font);
            deathPanel.SetActive(false);

            var hudSo = new SerializedObject(hud);
            hudSo.FindProperty("healthFill").objectReferenceValue = hpFill;
            hudSo.FindProperty("healthText").objectReferenceValue = hpText;
            hudSo.FindProperty("hungerFill").objectReferenceValue = huFill;
            hudSo.FindProperty("hungerText").objectReferenceValue = huText;
            hudSo.FindProperty("thirstFill").objectReferenceValue = thFill;
            hudSo.FindProperty("thirstText").objectReferenceValue = thText;
            hudSo.FindProperty("staminaFill").objectReferenceValue = stFill;
            hudSo.FindProperty("staminaText").objectReferenceValue = stText;
            hudSo.FindProperty("dayTimeText").objectReferenceValue = dayText;
            hudSo.FindProperty("modeBadgeText").objectReferenceValue = modeText;
            hudSo.FindProperty("statusHintText").objectReferenceValue = hintText;
            hudSo.FindProperty("pausePanel").objectReferenceValue = pausePanel;
            hudSo.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
            hudSo.FindProperty("restartButton").objectReferenceValue = restartBtn;
            hudSo.FindProperty("mainMenuButton").objectReferenceValue = menuBtn;
            hudSo.FindProperty("quitButton").objectReferenceValue = quitBtn;
            hudSo.FindProperty("deathPanel").objectReferenceValue = deathPanel;
            hudSo.FindProperty("deathRestartButton").objectReferenceValue = deathRestartBtn;
            hudSo.FindProperty("deathMenuButton").objectReferenceValue = deathMenuBtn;
            hudSo.FindProperty("playerStats").objectReferenceValue = stats;
            hudSo.FindProperty("playerController").objectReferenceValue = fpc;
            hudSo.FindProperty("dayNightCycle").objectReferenceValue = cycle;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, OceanTestScenePath);
        }

        private static void CreateEventSystem()
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        private static GameObject CreateCanvas(string name)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.rectTransform.sizeDelta = size;
            return go;
        }

        private static Text CreateLabel(Transform parent, string name, string content, int fontSize, FontStyle style, Vector2 pos, Vector2 size, Color color, Font font)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.text = content;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.rectTransform.anchoredPosition = pos;
            txt.rectTransform.sizeDelta = size;
            return txt;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Font font)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.14f, 0.34f, 0.48f, 1f);
            img.rectTransform.anchoredPosition = pos;
            img.rectTransform.sizeDelta = size;

            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.22f, 0.50f, 0.68f, 1f);
            colors.pressedColor = new Color(0.10f, 0.24f, 0.36f, 1f);
            btn.colors = colors;

            CreateLabel(go.transform, "Label", label, 17, FontStyle.Bold, Vector2.zero, size, Color.white, font);
            return btn;
        }

        private static Slider CreateSliderRow(Transform parent, string label, Vector2 pos, Font font, out Text valueLabel)
        {
            var row = new GameObject(label + "Row");
            row.transform.SetParent(parent, false);
            var rt = row.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(420f, 48f);

            var lbl = CreateLabel(row.transform, "Label", label, 16, FontStyle.Normal, new Vector2(-125f, 0f), new Vector2(160f, 36f), Color.white, font);
            lbl.alignment = TextAnchor.MiddleLeft;

            valueLabel = CreateLabel(row.transform, "Value", "100%", 15, FontStyle.Bold, new Vector2(175f, 0f), new Vector2(65f, 36f), new Color(0.7f, 0.9f, 1f), font);

            var sliderGo = new GameObject("Slider");
            sliderGo.transform.SetParent(row.transform, false);
            var sliderRt = sliderGo.AddComponent<RectTransform>();
            sliderRt.anchoredPosition = new Vector2(30f, 0f);
            sliderRt.sizeDelta = new Vector2(190f, 22f);

            var bg = new GameObject("Background");
            bg.transform.SetParent(sliderGo.transform, false);
            var bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color(0.1f, 0.16f, 0.22f);
            bgImg.rectTransform.anchorMin = Vector2.zero;
            bgImg.rectTransform.anchorMax = Vector2.one;
            bgImg.rectTransform.sizeDelta = Vector2.zero;

            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderGo.transform, false);
            var faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.sizeDelta = Vector2.zero;

            var fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.24f, 0.62f, 0.84f);
            fillImg.rectTransform.sizeDelta = Vector2.zero;

            var slider = sliderGo.AddComponent<Slider>();
            slider.fillRect = fillImg.rectTransform;
            slider.targetGraphic = bgImg;
            return slider;
        }

        private static Image CreateVitalBar(Transform parent, string name, string title, Vector2 bottomLeftPos, Color fillColor, Font font, out Text valueText)
        {
            var container = new GameObject(name);
            container.transform.SetParent(parent, false);
            var crt = container.AddComponent<RectTransform>();
            crt.anchorMin = Vector2.zero;
            crt.anchorMax = Vector2.zero;
            crt.pivot = Vector2.zero;
            crt.anchoredPosition = bottomLeftPos;
            crt.sizeDelta = new Vector2(250f, 26f);

            var bg = container.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.08f, 0.12f, 0.78f);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(container.transform, false);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = fillColor;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.rectTransform.anchorMin = new Vector2(0f, 0f);
            fillImg.rectTransform.anchorMax = new Vector2(1f, 1f);
            fillImg.rectTransform.offsetMin = new Vector2(3f, 3f);
            fillImg.rectTransform.offsetMax = new Vector2(-3f, -3f);

            var lbl = CreateLabel(container.transform, "Title", title, 12, FontStyle.Bold, new Vector2(-52f, 0f), new Vector2(120f, 22f), Color.white, font);
            lbl.alignment = TextAnchor.MiddleLeft;

            valueText = CreateLabel(container.transform, "Value", "100", 12, FontStyle.Bold, new Vector2(92f, 0f), new Vector2(48f, 22f), Color.white, font);
            valueText.alignment = TextAnchor.MiddleRight;

            return fillImg;
        }

        private static void SetAnchorTopRight(RectTransform rt, Vector2 pos)
        {
            rt.anchorMin = Vector2.one;
            rt.anchorMax = Vector2.one;
            rt.pivot = Vector2.one;
            rt.anchoredPosition = pos;
        }
    }
}
