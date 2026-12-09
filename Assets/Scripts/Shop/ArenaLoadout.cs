using System;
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
        public float DamageMultiplier => Time.time < damageUntil ? damageMultiplier : 1f;
        public float SpeedMultiplier => Time.time < speedUntil ? speedMultiplier : 1f;
        public event Action Changed;

        public float AttackDamage(float baseDamage) => (baseDamage + Progress.AttackBonus) * DamageMultiplier;

        public bool TryUseHealing(ShopItem item, int currentHealth, int maxHealth, out int healedHealth)
        {
            healedHealth = currentHealth;
            if (item == null || item.kind != ShopItemKind.Healing ||
                currentHealth >= maxHealth || !Progress.TryConsume(item))
                return false;

            healedHealth = Mathf.Min(maxHealth, currentHealth + item.points);
            Changed?.Invoke();
            return true;
        }

        public bool TryActivateBoost(ShopItem item)
        {
            if (item == null)
                return false;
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
            Changed?.Invoke();
            return true;
        }

        public bool TrySpendExtraLife()
        {
            if (!Progress.TrySpendExtraLife())
                return false;
            Changed?.Invoke();
            return true;
        }
    }
}
