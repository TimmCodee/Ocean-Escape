using System;
using UnityEngine;
using UnityEngine.UI;

namespace OceanEscape
{
    public sealed class DifficultyMenu : MonoBehaviour
    {
        [Serializable]
        private sealed class Option
        {
            public DifficultyLevel level;
            public Button button;
            public Text description;
            public GameObject selectedMarker;
        }

        [SerializeField] private Option[] options;
        [SerializeField] private Text chaseValues;
        [SerializeField] private Text combatValues;

        private void Awake()
        {
            foreach (var option in options)
            {
                option.description.text = DifficultyManager.Instance.GetSettings(option.level).Description;
                option.button.onClick.AddListener(() =>
                {
                    DifficultyManager.Instance.Select(option.level);
                    Refresh();
                });
            }
        }

        public Selectable Refresh()
        {
            var settings = DifficultyManager.Instance.Current;
            Selectable selected = null;
            foreach (var option in options)
            {
                bool isSelected = option.level == settings.Level;
                option.selectedMarker.SetActive(isSelected);
                if (isSelected)
                    selected = option.button;
            }

            chaseValues.text = $"{settings.CrabSpeedMultiplier * 100f:0.#}%\n" +
                $"{Multiplier(settings.CrabAccelerationMultiplier)}\n" +
                Multiplier(settings.InitialChaseDistanceMultiplier);
            combatValues.text = $"{settings.PlayerLives}\n" +
                $"{Multiplier(settings.BossHealthMultiplier)}\n" +
                $"{Multiplier(settings.EnemyDamageMultiplier)}\n" +
                $"{Multiplier(settings.EnemyAttackFrequencyMultiplier)}\n" +
                $"{settings.RequiredShellPercentage}%";
            return selected;
        }

        private static string Multiplier(float value) => $"{value:0.00}×";
    }
}
