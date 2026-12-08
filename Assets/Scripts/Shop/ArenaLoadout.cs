using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OceanEscape
{
    public sealed class ArenaLoadout : MonoBehaviour
    {
        [SerializeField] private Text loadoutSummary;
        [SerializeField] private Button returnToMenu;

        private float damageUntil;
        private float speedUntil;
        private float damageMultiplier = 1f;
        private float speedMultiplier = 1f;

        public PlayerProgression Progress => PlayerProgression.Current;
        public int Defense => Progress.Defense;
        public float DamageMultiplier => Time.time < damageUntil ? damageMultiplier : 1f;
        public float SpeedMultiplier => Time.time < speedUntil ? speedMultiplier : 1f;

        private void Start()
        {
            RefreshSummary();
            returnToMenu.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));
        }

        public float AttackDamage(float baseDamage) => (baseDamage + Progress.AttackBonus) * DamageMultiplier;

        public bool TryUseHealing(ShopItem item, int currentHealth, int maxHealth, out int healedHealth)
        {
            healedHealth = currentHealth;
            if (item.kind != ShopItemKind.Healing || currentHealth >= maxHealth || !Progress.TryConsume(item))
                return false;

            healedHealth = Mathf.Min(maxHealth, currentHealth + item.points);
            RefreshSummary();
            return true;
        }

        public bool TryActivateBoost(ShopItem item)
        {
            bool isDamage = item.kind == ShopItemKind.DamageBoost;
            if ((!isDamage && item.kind != ShopItemKind.SpeedBoost) || !Progress.TryConsume(item))
                return false;

            if (isDamage)
            {
                damageMultiplier = 1f + item.multiplierBonus;
                damageUntil = Time.time + item.durationSeconds;
            }
            else
            {
                speedMultiplier = 1f + item.multiplierBonus;
                speedUntil = Time.time + item.durationSeconds;
            }
            RefreshSummary();
            return true;
        }

        public bool TrySpendExtraLife()
        {
            if (!Progress.TrySpendExtraLife())
                return false;
            RefreshSummary();
            return true;
        }

        private void RefreshSummary()
        {
            if (loadoutSummary == null)
                return;

            var text = new StringBuilder()
                .AppendLine($"Weapon   {(Progress.Weapon != null ? Progress.Weapon.displayName : "None")}")
                .AppendLine($"Armor   {(Progress.Armor != null ? Progress.Armor.displayName : "None")}")
                .AppendLine($"Extra lives   {Progress.ExtraLives}")
                .AppendLine($"Shells remaining   {Progress.Shells}");
            foreach (var entry in Progress.Inventory)
                if (!entry.Key.IsEquipment)
                    text.AppendLine($"{entry.Key.displayName}  ×{entry.Value}");
            loadoutSummary.text = text.ToString();
        }
    }
}
