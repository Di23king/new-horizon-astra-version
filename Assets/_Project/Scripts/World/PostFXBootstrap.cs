using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NewHorizon.World
{
    /// <summary>
    /// Этап 2: базовая пост-обработка URP — Bloom, Tonemapping (Neutral),
    /// Vignette, Color Adjustments. Профиль создаётся кодом (идемпотентно):
    /// редакторный билдер вызывает ApplyProfile() для превью без Play,
    /// Awake повторяет применение в рантайме, если профиля нет.
    /// Значения вынесены в константы, чтобы редактор и рантайм не разъезжались.
    /// </summary>
    [RequireComponent(typeof(Volume))]
    public class PostFXBootstrap : MonoBehaviour
    {
        public const float DefaultBloomIntensity = 0.22f;
        public const float DefaultBloomThreshold = 1.05f;
        public const float DefaultVignetteIntensity = 0.2f;
        public const float DefaultSaturation = 6f;
        public const float DefaultContrast = 8f;

        [SerializeField] float bloomIntensity = DefaultBloomIntensity;
        [SerializeField] float bloomThreshold = DefaultBloomThreshold;
        [SerializeField] float vignetteIntensity = DefaultVignetteIntensity;
        [SerializeField] float saturation = DefaultSaturation;
        [SerializeField] float contrast = DefaultContrast;

        void Awake() => ApplyProfile();

        /// <summary>Создаёт/чинит профиль глобального Volume. Идемпотентно.</summary>
        public void ApplyProfile()
        {
            var volume = GetComponent<Volume>();
            if (volume == null) return;

            var profile = volume.sharedProfile;
            bool complete = profile != null
                && profile.TryGet<Bloom>(out _)
                && profile.TryGet<Tonemapping>(out _)
                && profile.TryGet<Vignette>(out _)
                && profile.TryGet<ColorAdjustments>(out _);

            if (!complete)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.name = "PF_PostFX";

                var bloom = profile.Add<Bloom>();
                bloom.intensity.Override(bloomIntensity);
                bloom.threshold.Override(bloomThreshold);
                bloom.scatter.Override(0.62f);

                var tone = profile.Add<Tonemapping>();
                tone.mode.Override(TonemappingMode.Neutral);

                var vignette = profile.Add<Vignette>();
                vignette.intensity.Override(vignetteIntensity);
                vignette.smoothness.Override(0.38f);

                var color = profile.Add<ColorAdjustments>();
                color.postExposure.Override(0.05f);
                color.saturation.Override(saturation);
                color.contrast.Override(contrast);

                volume.sharedProfile = profile;
            }
        }
    }
}
