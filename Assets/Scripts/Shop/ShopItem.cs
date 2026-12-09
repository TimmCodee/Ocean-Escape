using UnityEngine;

namespace OceanEscape
{
    public enum ShopItemKind { Weapon, Armor, Healing, DamageBoost, SpeedBoost, ExtraLife, Shield }

    [CreateAssetMenu(menuName = "Ocean Escape/Shop Item")]
    public sealed class ShopItem : ScriptableObject
    {
        public string displayName;
        public ShopItemKind kind;
        public Sprite icon;
        [Min(0)] public int price;
        [Min(0)] public int points;
        [Min(0)] public float multiplierBonus;
        [Min(0)] public float durationSeconds;

        [Header("Weapon")]
        [Min(0)] public int baseAttackDamage = 30;
        [Min(0.1f)] public float attackRange = 1.35f;
        [Min(0.1f)] public float attackCooldown = 0.38f;
        public Vector2 weaponGrip = new(0.28f, 0.30f);
        [Min(0.1f)] public float heldSize = 0.75f;

        [Header("Shield")]
        [Min(0)] public int damageAbsorption;
        public bool consumableShield = true;

        public float HeldSize => heldSize;
        public Vector2 WeaponGrip => weaponGrip;

        public bool IsEquipment => kind == ShopItemKind.Weapon || kind == ShopItemKind.Armor;
        public bool IsUnique => IsEquipment || (kind == ShopItemKind.Shield && !consumableShield);
        public int WeaponDamage => baseAttackDamage + points;

        public string Description => kind switch
        {
            ShopItemKind.Weapon => $"{WeaponDamage} damage · {attackCooldown:0.00}s cooldown",
            ShopItemKind.Armor => $"+{points} damage blocked",
            ShopItemKind.Healing => $"Restores {points} health",
            ShopItemKind.DamageBoost => $"+{multiplierBonus:P0} damage for {durationSeconds:0} sec",
            ShopItemKind.SpeedBoost => $"+{multiplierBonus:P0} speed for {durationSeconds:0} sec",
            ShopItemKind.Shield => $"Heal {points} · Absorb {damageAbsorption} for {durationSeconds:0}s",
            _ => $"+{points} extra life"
        };
    }
}
