using System;
using System.Collections.Generic;
using UnityEngine;

namespace OceanEscape
{
    public sealed class DifficultyManager : MonoBehaviour
    {
        private const string PreferenceKey = "OceanEscape.Difficulty";
        private const string SettingsFolder = "Difficulty";

        private static DifficultyManager instance;
        private readonly Dictionary<DifficultyLevel, DifficultySettings> settingsByLevel = new();

        public static DifficultyManager Instance => instance;
        public DifficultySettings Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (instance == null)
                new GameObject("Difficulty Manager").AddComponent<DifficultyManager>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(this);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            foreach (var settings in Resources.LoadAll<DifficultySettings>(SettingsFolder))
                settingsByLevel.Add(settings.Level, settings);

            foreach (DifficultyLevel level in Enum.GetValues(typeof(DifficultyLevel)))
                if (!settingsByLevel.ContainsKey(level))
                    throw new InvalidOperationException($"Missing difficulty configuration for {level}.");

            var saved = (DifficultyLevel)PlayerPrefs.GetInt(PreferenceKey, (int)DifficultyLevel.Normal);
            Current = settingsByLevel.TryGetValue(saved, out var settingsForSavedLevel)
                ? settingsForSavedLevel
                : GetSettings(DifficultyLevel.Normal);
        }

        public DifficultySettings GetSettings(DifficultyLevel level) => settingsByLevel[level];

        public void Select(DifficultyLevel level)
        {
            Current = GetSettings(level);
            PlayerPrefs.SetInt(PreferenceKey, (int)level);
            PlayerPrefs.Save();
        }
    }
}
