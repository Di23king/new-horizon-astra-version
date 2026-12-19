using System.IO;
using NewHorizon.Ocean;
using NewHorizon.Player;
using NewHorizon.UI;
using NewHorizon.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NewHorizon.Editor
{
    /// <summary>
    /// Создаёт сцены Этапа 1:
    ///  - 00_MainMenu.unity  — меню NEW HORIZON (UI строится в коде);
    ///  - 01_OceanTest.unity — тестовый мир: океан (временный CPU-шидер поверхности),
    ///    небо, солнце, цикл суток, игрок от первого лица, временные объекты для проверки света.
    /// Все временные объекты помечены [TEMP] и будут заменены на Этапе 2.
    /// </summary>
    public static class Stage1SceneBuilder
    {
        const string ScenesDir = "Assets/_Project/Scenes";
        const string MaterialsDir = "Assets/_Project/Art/Materials";
        const string MainMenuPath = ScenesDir + "/00_MainMenu.unity";
        const string OceanTestPath = ScenesDir + "/01_OceanTest.unity";

        [MenuItem("NEW HORIZON/Этап 1/2. Создать сцены (MainMenu + OceanTest)")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder(ScenesDir);
            EnsureFolder(MaterialsDir);

            BuildMainMenu();
            BuildOceanTest();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuPath, true),
                new EditorBuildSettingsScene(OceanTestPath, true)
            };

            EditorSceneManager.OpenScene(MainMenuPath);
            Debug.Log("[NH Scenes] Готово: 00_MainMenu и 01_OceanTest созданы и добавлены в Build Settings.");
        }

        static void EnsureFolder(string path)
        {
            if (Directory.Exists(path)) return;
            Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
        }

        static void BuildMainMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 1f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.043f, 0.086f, 0.133f); // фон меню
            camGo.AddComponent<AudioListener>();

            new GameObject("MainMenu").AddComponent<MainMenuController>();

            EditorSceneManager.SaveScene(scene, MainMenuPath);
            Debug.Log("[NH Scenes] Создана 00_MainMenu.unity");
        }

        static void BuildOceanTest()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // --- небо, туман, ambient ---
            var skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            if (skybox != null) RenderSettings.skybox = skybox;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 420f;
            RenderSettings.fogColor = new Color(0.576f, 0.722f, 0.824f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.55f, 0.65f);

            // --- материалы ---
            var waterMat = GetOrCreateLitMaterial("M_Water_Fallback", new Color(0.02f, 0.13f, 0.22f), 0.95f, 0.12f);
            var greyMat = GetOrCreateLitMaterial("M_Test_Grey", new Color(0.55f, 0.57f, 0.6f), 0.35f, 0f);
            if (waterMat == null || greyMat == null)
            {
                Debug.LogError("[NH Scenes] Материалы не созданы: шейдер URP/Lit не найден. " +
                               "Сначала выполните «1. Настроить проект».");
                return;
            }

            // --- солнце ---
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sun.color = new Color(1f, 0.97f, 0.9f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sunGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.sun = sun;

            // --- системы: цикл суток ---
            var systems = new GameObject("Systems");
            var cycle = systems.AddComponent<DayNightCycle>();
            cycle.Sun = sun;

            // --- океан (временный) ---
            var oceanGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            oceanGo.name = "Ocean [TEMP]";
            oceanGo.transform.position = Vector3.zero;
            oceanGo.transform.localScale = new Vector3(25f, 1f, 25f); // превью в редакторе; при Play сетка строится в метрах
            var oceanRenderer = oceanGo.GetComponent<MeshRenderer>();
            oceanRenderer.sharedMaterial = waterMat;
            oceanRenderer.shadowCastingMode = ShadowCastingMode.Off;
            oceanGo.AddComponent<OceanSimulation>();
            oceanGo.AddComponent<TempWaterWaveDisplacer>();

            // --- игрок от первого лица ---
            var playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(0f, 0.15f, 0f);

            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.slopeLimit = 50f;
            cc.stepOffset = 0.3f;

            playerGo.AddComponent<FirstPersonController>();
            playerGo.AddComponent<MouseLook>();

            var camChild = new GameObject("PlayerCamera");
            camChild.transform.SetParent(playerGo.transform, false);
            camChild.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            var pcam = camChild.AddComponent<Camera>();
            pcam.clearFlags = CameraClearFlags.Skybox;
            pcam.fieldOfView = 72f;
            pcam.nearClipPlane = 0.08f;
            pcam.farClipPlane = 1200f;
            camChild.tag = "MainCamera";
            camChild.AddComponent<AudioListener>();

            // --- временные объекты для проверки света/теней (заменяются на Этапе 2) ---
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "TestSphere [TEMP]";
            sphere.transform.position = new Vector3(3.5f, 0.6f, 2f);
            sphere.GetComponent<MeshRenderer>().sharedMaterial = greyMat;

            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "TestBox [TEMP]";
            box.transform.position = new Vector3(-4f, 1f, 4f);
            box.transform.localScale = new Vector3(1.5f, 2f, 1.5f);
            box.GetComponent<MeshRenderer>().sharedMaterial = greyMat;

            EditorSceneManager.SaveScene(scene, OceanTestPath);
            Debug.Log("[NH Scenes] Создана 01_OceanTest.unity");
        }

        static Material GetOrCreateLitMaterial(string name, Color color, float smoothness, float metallic)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogError("[NH Scenes] Шейдер 'Universal Render Pipeline/Lit' не найден — URP не настроен.");
                return null;
            }

            var mat = new Material(shader) { name = name };
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
