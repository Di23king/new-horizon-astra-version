using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NewHorizon.Editor
{
    /// <summary>
    /// Настройка проекта Этапа 1: URP, Linear color space, уровни качества,
    /// Active Input Handling (New Input System), базовые PlayerSettings.
    /// Идемпотентно: повторный запуск не ломает существующие ассеты.
    /// </summary>
    public static class Stage1Setup
    {
        const string SettingsDir = "Assets/_Project/Settings";
        const string RendererPath = SettingsDir + "/URP_Renderer.asset";
        const string PipelinePath = SettingsDir + "/URP_Pipeline.asset";

        [MenuItem("NEW HORIZON/Этап 1/Выполнить всё (настройка + сцены)")]
        public static void SetupAll()
        {
            SetupProject();
            Stage1SceneBuilder.BuildAll();
        }

        [MenuItem("NEW HORIZON/Этап 1/1. Настроить проект (URP, качество, ввод)")]
        public static void SetupProject()
        {
            ConfigurePlayerSettings();
            bool inputChanged = ConfigureInputHandler();
            ConfigureUrp();
            ConfigureQualityLevels();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[NH Setup] Настройка проекта завершена.");

            if (inputChanged)
            {
                Debug.LogWarning("[NH Setup] ⚠ Active Input Handling переключён на Input System (New). " +
                                 "РЕКОМЕНДУЕТСЯ перезапустить Unity Editor, иначе ввод может не работать.");
            }

            Debug.Log("[NH Setup] Следующий шаг: «NEW HORIZON → Этап 1 → 2. Создать сцены».");
        }

        static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "NewHorizonStudio";
            PlayerSettings.productName = "NEW HORIZON";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;

            Debug.Log("[NH Setup] PlayerSettings: имя, Linear color space, 1920×1080.");
        }

        /// <summary>0 = старый Input Manager, 1 = Input System (New), 2 = оба.</summary>
        static bool ConfigureInputHandler()
        {
            var objects = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");

            if (objects == null || objects.Length == 0 || objects[0] == null)
            {
                Debug.LogError("[NH Setup] Не удалось открыть ProjectSettings.asset для настройки ввода.");
                return false;
            }

            var so = new SerializedObject(objects[0]);
            var prop = so.FindProperty("activeInputHandler");

            if (prop == null)
            {
                Debug.LogWarning("[NH Setup] Поле activeInputHandler не найдено. " +
                                 "Настройте вручную: Project Settings → Player → Other Settings → Active Input Handling = Input System Package (New).");
                return false;
            }

            if (prop.intValue == 1)
            {
                Debug.Log("[NH Setup] Ввод: Input System (New) — уже настроено.");
                return false;
            }

            prop.intValue = 1;
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();

            Debug.Log("[NH Setup] Ввод переключён на Input System (New).");
            return true;
        }

        static UniversalRenderPipelineAsset ConfigureUrp()
        {
            if (!Directory.Exists(SettingsDir))
            {
                Directory.CreateDirectory(SettingsDir);
                AssetDatabase.Refresh();
            }

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);

            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                rendererData.name = "URP_Renderer";
                AssetDatabase.CreateAsset(rendererData, RendererPath);

                Debug.Log("[NH Setup] Создан URP_Renderer.");
            }

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);

            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                pipeline.name = "URP_Pipeline";
                AssetDatabase.CreateAsset(pipeline, PipelinePath);

                Debug.Log("[NH Setup] Создан URP_Pipeline и назначен Renderer.");
            }
            else
            {
                var so = new SerializedObject(pipeline);
                var list = so.FindProperty("m_RendererDataList");

                if (list != null && list.arraySize > 0 &&
                    list.GetArrayElementAtIndex(0).objectReferenceValue == null)
                {
                    list.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
                    so.ApplyModifiedProperties();
                }
            }

            pipeline.supportsHDR = true;
            pipeline.msaaSampleCount = 2;
            pipeline.renderScale = 1f;
            pipeline.shadowDistance = 150f;
            pipeline.shadowCascadeCount = 2;

            GraphicsSettings.defaultRenderPipeline = pipeline;

            EditorUtility.SetDirty(pipeline);
            AssetDatabase.SaveAssets();

            Debug.Log("[NH Setup] URP назначен как основной рендер-пайплайн.");

            return pipeline;
        }

        static void ConfigureQualityLevels()
        {
            var objects = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");

            if (objects == null || objects.Length == 0 || objects[0] == null)
            {
                Debug.LogError("[NH Setup] QualitySettings.asset не найден.");
                return;
            }

            var qualityAsset = objects[0];
            var so = new SerializedObject(qualityAsset);

            var names = so.FindProperty("names");
            var levels = so.FindProperty("m_QualitySettings");

            if (names != null && levels != null)
            {
                levels.arraySize = 3;
                names.arraySize = 3;

                names.GetArrayElementAtIndex(0).stringValue = "Low";
                names.GetArrayElementAtIndex(1).stringValue = "Medium";
                names.GetArrayElementAtIndex(2).stringValue = "High";

                so.ApplyModifiedProperties();

                Debug.Log("[NH Setup] Качество: созданы уровни Low / Medium / High.");
            }
            else
            {
                Debug.LogWarning("[NH Setup] Не удалось переименовать уровни качества программно.");
            }

            try
            {
                // LOW
                QualitySettings.SetQualityLevel(0, false);
                QualitySettings.pixelLightCount = 1;
                QualitySettings.shadows = UnityEngine.ShadowQuality.HardOnly;
                QualitySettings.shadowDistance = 60f;
                QualitySettings.shadowResolution = UnityEngine.ShadowResolution.Low;
                QualitySettings.antiAliasing = 0;

                // MEDIUM
                QualitySettings.SetQualityLevel(1, false);
                QualitySettings.pixelLightCount = 2;
                QualitySettings.shadows = UnityEngine.ShadowQuality.All;
                QualitySettings.shadowDistance = 100f;
                QualitySettings.shadowResolution = UnityEngine.ShadowResolution.Medium;
                QualitySettings.antiAliasing = 2;

                // HIGH
                QualitySettings.SetQualityLevel(2, false);
                QualitySettings.pixelLightCount = 4;
                QualitySettings.shadows = UnityEngine.ShadowQuality.All;
                QualitySettings.shadowDistance = 150f;
                QualitySettings.shadowResolution = UnityEngine.ShadowResolution.High;
                QualitySettings.antiAliasing = 4;
            }
            finally
            {
                QualitySettings.SetQualityLevel(1, true);
            }

            EditorUtility.SetDirty(qualityAsset);
            AssetDatabase.SaveAssets();

            Debug.Log("[NH Setup] Профили качества: Low / Medium / High.");
        }
    }
}