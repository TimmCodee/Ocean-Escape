using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace OceanEscape
{
    public sealed class ArenaEncounter : MonoBehaviour
    {
        [SerializeField] private ArenaLoadout loadout;
        [SerializeField] private ArenaPlayer player;
        [SerializeField] private Collider2D crabHitbox;
        [SerializeField] private Camera arenaCamera;
        [SerializeField, Min(1)] private int playerMaxHealth = 100;
        [SerializeField, Min(1)] private int baseCrabHealth = 200;

        private int baseRevives;
        private float nextAttack;
        private float nextCrabHit;
        private float initialCameraSize;
        private float initialCameraWidth;

        public event Action HealthChanged;
        public ArenaLoadout Loadout => loadout;
        public ArenaPlayer Player => player;
        public Collider2D CrabHitbox => crabHitbox;
        public DifficultySettings Difficulty { get; private set; }
        public int PlayerMaxHealth => playerMaxHealth;
        public int PlayerHealth { get; private set; }
        public int CrabMaxHealth { get; private set; }
        public int CrabHealth { get; private set; }
        public int RemainingLives => (PlayerHealth > 0 ? 1 : 0) + baseRevives + Loadout.Progress.ExtraLives;

        private void Awake()
        {
            Difficulty = DifficultyManager.Instance.Current;
            baseRevives = Difficulty.PlayerLives - 1;
            PlayerHealth = PlayerMaxHealth;
            CrabMaxHealth = Mathf.Max(1, Mathf.RoundToInt(baseCrabHealth * Difficulty.BossHealthMultiplier));
            CrabHealth = CrabMaxHealth;
            initialCameraSize = arenaCamera.orthographicSize;
            initialCameraWidth = initialCameraSize * (16f / 9f);
            FrameArena();
        }

        private void Start() => Soundtrack.BeginBossFight();

        private void Update()
        {
            FrameArena();
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                Gamepad.current?.selectButton.wasPressedThisFrame == true)
            {
                ReturnToMenu();
                return;
            }

            if (PlayerHealth <= 0 || CrabHealth <= 0)
                return;

            float distance = Vector2.Distance(player.transform.position, crabHitbox.ClosestPoint(player.transform.position));
            if (Keyboard.current?.jKey.wasPressedThisFrame == true && distance <= 1.4f && Time.time >= nextAttack)
            {
                nextAttack = Time.time + 0.35f;
                ApplyCrabDamage(10f);
            }

            if (CrabHealth > 0 && distance < 0.65f && Time.time >= nextCrabHit)
            {
                nextCrabHit = Time.time + 1.1f / Mathf.Max(0.1f, Difficulty.EnemyAttackFrequencyMultiplier);
                ApplyPlayerDamage(16f);
            }
        }

        private void FrameArena() =>
            arenaCamera.orthographicSize = Mathf.Max(initialCameraSize, initialCameraWidth / arenaCamera.aspect);

        public void ReturnToMenu() => SceneManager.LoadScene("MainMenu");

        public void ApplyCrabDamage(float baseDamage)
        {
            if (baseDamage <= 0f)
                return;
            CrabHealth = Mathf.Max(0, CrabHealth - Mathf.RoundToInt(Loadout.AttackDamage(baseDamage)));
            HealthChanged?.Invoke();
        }

        public void ApplyPlayerDamage(float baseDamage)
        {
            if (baseDamage <= 0f)
                return;
            int blockedDamage = Mathf.Max(0, Mathf.RoundToInt(baseDamage * Difficulty.EnemyDamageMultiplier) - Loadout.Defense);
            PlayerHealth = Mathf.Max(0, PlayerHealth - blockedDamage);
            if (PlayerHealth == 0)
            {
                if (baseRevives > 0)
                {
                    baseRevives--;
                    PlayerHealth = PlayerMaxHealth;
                }
                else if (loadout.TrySpendExtraLife())
                    PlayerHealth = PlayerMaxHealth;
            }
            HealthChanged?.Invoke();
        }

        public bool UseSelectedItem()
        {
            if (PlayerHealth <= 0 || CrabHealth <= 0)
                return false;

            ShopItem item = loadout.Progress.SelectedItem;
            if (item == null)
                return false;

            return item.kind switch
            {
                ShopItemKind.Healing => TryUseHealing(item),
                ShopItemKind.DamageBoost or ShopItemKind.SpeedBoost => loadout.TryActivateBoost(item),
                ShopItemKind.ExtraLife => loadout.Progress.TryBankExtraLife(item),
                _ => false
            };
        }

        public bool TryUseHealing(ShopItem item)
        {
            if (PlayerHealth <= 0 || !Loadout.TryUseHealing(item, PlayerHealth, PlayerMaxHealth, out int healedHealth))
                return false;
            PlayerHealth = healedHealth;
            HealthChanged?.Invoke();
            return true;
        }
    }
}
