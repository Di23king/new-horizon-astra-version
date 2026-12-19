using System;
using System.IO;
using NewHorizon.Ocean;
using NewHorizon.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NewHorizon.Editor
{
    /// <summary>
    /// Этап 2: применяет графику к существующей сцене 01_OceanTest без её пересборки.
    /// Идемпотентно: повторный запуск не ломает сцену.
    ///  1) включает Depth Texture в URP-ассете (нужен шейдеру воды);
    ///  2) создаёт материалы M_Water (NewHorizon/Ocean Water) и M_Sky (NewHorizon/Sky);
    ///  3) назначает небо, воду, отключает CPU-анимацию волны (визуал берёт GPU);
    ///  4) выставляет глобальные цвета неба для превью в Edit Mode;
    ///  5) добавляет глобальный Volume пост-обработки (PostFXBootstrap).
    /// Острова сюда не входят — система островов разрабатывается отдельно.
    /// </summary>
    public static class Stage2GraphicsSetup
    {
        const string MaterialsDir = "Assets/_Project/Art/Materials";
        const string OceanTestPath = "Assets/_Project/Scenes/01_OceanTest.unity";
        const string PipelinePath = "Assets/_Project/Settings/URP_Pipeline.asset";
        const string WaterShaderName = "NewHorizon/Ocean Water";
        const string SkyShaderName = "NewHorizon/Sky";
        const string WaterMatPath = MaterialsDir + "/M_Water.mat";
        const string SkyMatPath = MaterialsDir + "/M_Sky.mat";

        [MenuItem("NEW HORIZON/Этап 2/Применить графику (вода, небо, пост-обработка)")]
        public static void ApplyGraphics()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureDepthTexture();

            var waterShader = Shader.Find(WaterShaderName);
            var skyShader = Shader.Find(SkyShaderName);
            if (waterShader == null || skyShader == null)
            {
                Debug.LogError("[NH Stage2] Шейдеры не найдены (импорт не завершился?): " +
                               $"'{WaterShaderName}', '{SkyShaderName}'. Подождите импорт и повторите.");
                return;
            }

            var waterMat = GetOrCreateMaterial(waterShader, WaterMatPath, m =>
            {
                m.SetColor("_ShallowColor", new Color(0.09f, 0.42f, 0.47f, 1f));
                m.SetColor("_DeepColor", new Color(0.012f, 0.06f, 0.13f, 1f));
            });
            var skyMat = GetOrCreateMaterial(skyShader, SkyMatPath, null);

            if (!File.Exists(OceanTestPath))
            {
                Debug.LogError("[NH Stage2] Сцена 01_OceanTest не найдена. " +
                               "Сначала: NEW HORIZON → Этап 1 → 2. Создать сцены.");
                return;
            }

            var scene = EditorSceneManager.OpenScene(OceanTestPath, OpenSceneMode.Single);
            bool changed = false;

            // --- небо ---
            if (RenderSettings.skybox != skyMat)
            {
                RenderSettings.skybox = skyMat;
                changed = true;
            }

            // --- океан: материал + отключение CPU-дисплейсмента ---
            var sim = UnityEngine.Object.FindAnyObjectByType<OceanSimulation>();
            if (sim != null)
            {
                var renderer = sim.GetComponent<MeshRenderer>();
                if (renderer != null && renderer.sharedMaterial != waterMat)
                {
                    renderer.sharedMaterial = waterMat;
                    changed = true;
                }

                var displacer = sim.GetComponent<TempWaterWaveDisplacer>();
                if (displacer != null && displacer.AnimateOnCpu)
                {
                    displacer.AnimateOnCpu = false; // визуал теперь GPU-шейдер; сетка/коллайдер остаются
                    changed = true;
                }

                sim.PushShaderGlobals(); // превью волн в Edit Mode
            }
            else
            {
                Debug.LogWarning("[NH Stage2] OceanSimulation в сцене не найден — вода не назначена.");
            }

            // --- глобальные цвета неба для превью без Play ---
            var cycle = UnityEngine.Object.FindAnyObjectByType<DayNightCycle>();
            if (cycle != null)
            {
                cycle.PushShaderGlobals();
            }
            else if (RenderSettings.sun != null)
            {
                var f = RenderSettings.sun.transform.forward;
                Shader.SetGlobalVector("_NH_SunDirWS", new Vector4(-f.x, -f.y, -f.z, 1f));
            }

            // --- пост-обработка ---
            var postGo = GameObject.Find("PostFX");
            if (postGo == null)
            {
                postGo = new GameObject("PostFX");
                changed = true;
            }

            var volume = postGo.GetComponent<Volume>();
            if (volume == null) volume = postGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0f;

            var bootstrap = postGo.GetComponent<PostFXBootstrap>();
            if (bootstrap == null) bootstrap = postGo.AddComponent<PostFXBootstrap>();
            bootstrap.ApplyProfile();

            if (changed || !Application.isPlaying)
                EditorSceneManager.MarkSceneDirty(scene);

            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[NH Stage2] Графика применена к 01_OceanTest:\n" +
                      "  • вода: M_Water (GPU-Герстнер, глубина, пенa, fresnel);\n" +
                      "  • небо: M_Sky (градиент, солнце, звёзды, облака);\n" +
                      "  • пост-обработка: PostFX (Bloom/Neutral tonemap/Vignette/Color);\n" +
                      "  • Depth Texture включён в URP-ассете.\n" +
                      "Запустите Play: 01_OceanTest. Глобальные цвета неба обновятся с первым кадром.");
        }

        /// <summary>Шейдеру воды нужен _CameraDepthTexture для цвета по глубине.</summary>
        static void EnsureDepthTexture()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                Debug.LogWarning("[NH Stage2] URP_Pipeline не найден — Depth Texture не включён.");
                return;
            }

            var so = new SerializedObject(pipeline);
            var prop = so.FindProperty("m_RequireDepthTexture");
            if (prop != null && !prop.boolValue)
            {
                prop.boolValue = true;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(pipeline);
                AssetDatabase.SaveAssets();
                Debug.Log("[NH Stage2] URP: Depth Texture = ON (для цвета воды по глубине).");
            }
        }

        static Material GetOrCreateMaterial(Shader shader, string path, Action<Material> configure)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
                configure?.Invoke(mat);
                AssetDatabase.CreateAsset(mat, path);
                Debug.Log($"[NH Stage2] Создан материал {path}");
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
            }

            return mat;
        }
    }
}
