using UnityEngine;

namespace OceanEscape
{
    [CreateAssetMenu(menuName = "Ocean Escape/Difficulty Settings")]
    public sealed class DifficultySettings : ScriptableObject
    {
        [SerializeField] private DifficultyLevel level;
        [SerializeField, TextArea] private string description;

        [Header("Crab Chase")]
        [SerializeField, Min(0f), Tooltip("Crab top speed as a fraction of the player's maximum run speed.")]
        private float crabSpeedMultiplier = 1f;
        [SerializeField, Min(0f)] private float crabAccelerationMultiplier = 1f;
        [SerializeField, Min(0f)] private float initialChaseDistanceMultiplier = 1f;

        [Header("Future Combat")]
        [SerializeField, Min(1)] private int playerLives = 3;
        [SerializeField, Min(0f)] private float bossHealthMultiplier = 1f;
        [SerializeField, Min(0f)] private float enemyDamageMultiplier = 1f;
        [SerializeField, Min(0f)] private float enemyAttackFrequencyMultiplier = 1f;
        [SerializeField, Range(0, 100)] private int requiredShellPercentage = 60;

        public DifficultyLevel Level => level;
        public string Description => description;
        public float CrabSpeedMultiplier => crabSpeedMultiplier;
        public float CrabAccelerationMultiplier => crabAccelerationMultiplier;
        public float InitialChaseDistanceMultiplier => initialChaseDistanceMultiplier;
        public int PlayerLives => playerLives;
        public float BossHealthMultiplier => bossHealthMultiplier;
        public float EnemyDamageMultiplier => enemyDamageMultiplier;
        public float EnemyAttackFrequencyMultiplier => enemyAttackFrequencyMultiplier;
        public int RequiredShellPercentage => requiredShellPercentage;
    }
}
