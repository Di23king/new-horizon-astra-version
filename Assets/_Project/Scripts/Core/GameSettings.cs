using System;
using UnityEngine;

namespace NewHorizon.Core
{
    /// <summary>
    /// Игровые настройки игрока (чувствительность мыши, инверсия Y, качество графики).
    /// Хранятся в PlayerPrefs (настройки не привязаны к сейву слота).
    /// </summary>
    [Serializable]
    public class GameSettings
    {
        public const float MinSensitivity = 0.1f;
        public const float MaxSensitivity = 5f;

        public float mouseSensitivity = 1f;
        public bool invertY = false;
        public int qualityLevel = 1; // 0 = Low, 1 = Medium, 2 = High

        const string KeySensitivity = "nh.sens";
        const string KeyInvertY = "nh.invy";
        const string KeyQuality = "nh.qual";

        public static GameSettings Load()
        {
            var s = new GameSettings
            {
                mouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(KeySensitivity, 1f), MinSensitivity, MaxSensitivity),
                invertY = PlayerPrefs.GetInt(KeyInvertY, 0) == 1,
                qualityLevel = PlayerPrefs.GetInt(KeyQuality, 1)
            };
            return s;
        }

        public void Save()
        {
            PlayerPrefs.SetFloat(KeySensitivity, mouseSensitivity);
            PlayerPrefs.SetInt(KeyInvertY, invertY ? 1 : 0);
            PlayerPrefs.SetInt(KeyQuality, qualityLevel);
            PlayerPrefs.Save();
        }

        /// <summary>Применяет уровень качества к QualitySettings (безопасно при любом числе уровней).</summary>
        public void ApplyQuality()
        {
            int max = QualitySettings.names.Length - 1;
            if (max < 0) return;
            qualityLevel = Mathf.Clamp(qualityLevel, 0, max);
            QualitySettings.SetQualityLevel(qualityLevel, true);
        }
    }
}
