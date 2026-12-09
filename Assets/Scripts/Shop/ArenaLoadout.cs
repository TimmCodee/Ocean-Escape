using UnityEngine;

namespace OceanEscape
{
    public sealed class ArenaLoadout : MonoBehaviour
    {
        private float damageUntil;
        private float speedUntil;
        private float damageMultiplier = 1f;
        private float speedMultiplier = 1f;

        public PlayerProgression Progress => PlayerProgression.Current;
        public int Defense => Progress.Defense;
        public float DamageSeconds => Mathf.Max(0, damageUntil - Time.time);
        public float SpeedSeconds => Mathf.Max(0, speedUntil - Time.time);
        public float DamageMultiplier => DamageSeconds > 0 ? damageMultiplier : 1f;
        public float SpeedMultiplier => SpeedSeconds > 0 ? speedMultiplier : 1f;

        public float AttackDamage(float baseDamage) => (baseDamage + Progress.AttackBonus) * DamageMultiplier;

        public bool TryUseHealing(ShopItem item, ArenaHealth health)
        {
            if (!TryUseHealing(item, health.Current, health.Maximum, out int healedHealth))
                return false;

            health.Heal(healedHealth - health.Current);
            return true;
        }

        public bool TryUseHealing(ShopItem item, int currentHealth, int maxHealth, out int healedHealth)
        {
            healedHealth = currentHealth;
            if (item == null || item.kind != ShopItemKind.Healing || item.points <= 0 ||
                currentHealth >= maxHealth || !Progress.TryConsume(item))
                return false;

            healedHealth = Mathf.Min(maxHealth, currentHealth + item.points);
            return true;
        }

        public bool TryActivateBoost(ShopItem item)
        {
            if (item == null || item.durationSeconds <= 0 || item.multiplierBonus <= 0)
                return false;
            switch (item.kind)
            {
                case ShopItemKind.DamageBoost when DamageSeconds <= 0 && Progress.TryConsume(item):
                    damageMultiplier = 1f + item.multiplierBonus;
                    damageUntil = Time.time + item.durationSeconds;
                    return true;
                case ShopItemKind.SpeedBoost when SpeedSeconds <= 0 && Progress.TryConsume(item):
                    speedMultiplier = 1f + item.multiplierBonus;
                    speedUntil = Time.time + item.durationSeconds;
                    return true;
                default:
                    return false;
            }
        }

        public bool TrySpendExtraLife() => Progress.TrySpendExtraLife();
    }
}
