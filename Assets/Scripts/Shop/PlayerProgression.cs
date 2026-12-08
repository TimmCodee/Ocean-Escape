using System.Collections.Generic;
using UnityEngine;

namespace OceanEscape
{
    public enum PurchaseResult { Purchased, AlreadyOwned, InsufficientShells }

    public sealed class PlayerProgression
    {
        public const string ShopScene = "ShellShop";
        public const string ArenaScene = "BossArena";

        public static PlayerProgression Current { get; private set; } = new PlayerProgression();

        private readonly Dictionary<ShopItem, int> inventory = new();
        public IEnumerable<KeyValuePair<ShopItem, int>> Inventory => inventory;
        public int Shells { get; private set; }
        public ShopItem Weapon { get; private set; }
        public ShopItem Armor { get; private set; }
        public int ExtraLives { get; private set; }
        public int AttackBonus => Weapon != null ? Weapon.points : 0;
        public int Defense => Armor != null ? Armor.points : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void BeginRun() => Current = new PlayerProgression();

        public void AddShells(int amount) => Shells += Mathf.Max(0, amount);

        public int Count(ShopItem item) => inventory.TryGetValue(item, out int count) ? count : 0;

        public PurchaseResult TryPurchase(ShopItem item)
        {
            if (item.IsEquipment && Count(item) > 0)
                return PurchaseResult.AlreadyOwned;
            int price = Mathf.Max(0, item.price);
            if (Shells < price)
                return PurchaseResult.InsufficientShells;

            Shells -= price;
            if (item.kind == ShopItemKind.ExtraLife)
                ExtraLives += item.points;
            else
                inventory[item] = Count(item) + 1;

            if (item.IsEquipment)
                Equip(item);
            return PurchaseResult.Purchased;
        }

        public bool Equip(ShopItem item)
        {
            if (!item.IsEquipment || Count(item) == 0)
                return false;
            if (item.kind == ShopItemKind.Weapon)
                Weapon = item;
            else
                Armor = item;
            return true;
        }

        public bool IsEquipped(ShopItem item) => Weapon == item || Armor == item;

        internal bool TryConsume(ShopItem item)
        {
            int count = Count(item);
            if (item.IsEquipment || count == 0)
                return false;
            if (count == 1)
                inventory.Remove(item);
            else
                inventory[item] = count - 1;
            return true;
        }

        public bool TrySpendExtraLife()
        {
            if (ExtraLives == 0)
                return false;
            ExtraLives--;
            return true;
        }
    }
}
