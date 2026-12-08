using UnityEngine;

namespace OceanEscape
{
    public enum ShopItemKind { Weapon, Armor, Healing, DamageBoost, SpeedBoost, ExtraLife }

    [CreateAssetMenu(menuName = "Ocean Escape/Shop Item")]
    public sealed class ShopItem : ScriptableObject
    {
        public string displayName;
        public ShopItemKind kind;
        [Min(0)] public int price;
        [Min(0)] public int points;
        [Min(0)] public float multiplierBonus;
        [Min(0)] public float durationSeconds;

        public bool IsEquipment => kind == ShopItemKind.Weapon || kind == ShopItemKind.Armor;

        public string Description => kind switch
        {
            ShopItemKind.Weapon => $"+{points} attack damage",
            ShopItemKind.Armor => $"+{points} damage blocked",
            ShopItemKind.Healing => $"Restores {points} health",
            ShopItemKind.DamageBoost => $"+{multiplierBonus:P0} damage for {durationSeconds:0} sec",
            ShopItemKind.SpeedBoost => $"+{multiplierBonus:P0} speed for {durationSeconds:0} sec",
            _ => $"+{points} extra life"
        };
    }
}
