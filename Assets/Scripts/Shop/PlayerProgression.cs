using System.Collections.Generic;
using UnityEngine;

namespace OceanEscape
{
    public enum PurchaseResult { Purchased, AlreadyOwned, InsufficientShells, InventoryFull }

    public sealed class PlayerProgression
    {
        public const string ShopScene = "ShellShop";
        public const string ArenaScene = "BossArena";

        public static PlayerProgression Current { get; private set; } = new PlayerProgression();

        public const int SlotCount = 10;
        private readonly Dictionary<ShopItem, int> inventory = new();
        private readonly ShopItem[] slots = new ShopItem[SlotCount];

        public int SelectedSlot { get; private set; }
        public ShopItem SelectedItem => ItemAt(SelectedSlot);
        public event System.Action InventoryChanged;

        public ShopItem ItemAt(int index) => index >= 0 && index < slots.Length ? slots[index] : null;

        public void SelectSlot(int index)
        {
            if (index < 0 || index >= slots.Length)
                return;

            SelectedSlot = index;
            ShopItem item = slots[index];
            Weapon = item != null && item.kind == ShopItemKind.Weapon ? item : null;
            if (item != null && item.kind == ShopItemKind.Armor)
                Armor = item;
            InventoryChanged?.Invoke();
        }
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

        public int Count(ShopItem item) => item != null && inventory.TryGetValue(item, out int count) ? count : 0;

        public PurchaseResult TryPurchase(ShopItem item)
        {
            if (item == null)
                throw new System.ArgumentNullException(nameof(item));
            if (item.IsEquipment && Count(item) > 0)
                return PurchaseResult.AlreadyOwned;
            int price = Mathf.Max(0, item.price);
            if (Shells < price)
                return PurchaseResult.InsufficientShells;

            int slot = System.Array.IndexOf(slots, item);
            if (slot < 0)
                slot = System.Array.IndexOf(slots, null);
            if (slot < 0)
                return PurchaseResult.InventoryFull;

            Shells -= price;
            slots[slot] = item;
            inventory[item] = Count(item) + 1;

            if (item.IsEquipment)
                Equip(item);
            else
                InventoryChanged?.Invoke();
            return PurchaseResult.Purchased;
        }

        public bool Equip(ShopItem item)
        {
            if (item == null || !item.IsEquipment || Count(item) == 0)
                return false;
            if (item.kind == ShopItemKind.Weapon)
                SelectSlot(System.Array.IndexOf(slots, item));
            else
            {
                Armor = item;
                InventoryChanged?.Invoke();
            }
            return true;
        }

        public bool IsEquipped(ShopItem item) => item != null && (Weapon == item || Armor == item);

        internal bool TryConsume(ShopItem item)
        {
            int count = Count(item);
            if (count == 0 || item.IsEquipment)
                return false;
            if (count == 1)
            {
                inventory.Remove(item);
                slots[System.Array.IndexOf(slots, item)] = null;
            }
            else
                inventory[item] = count - 1;
            InventoryChanged?.Invoke();
            return true;
        }

        public bool TryBankExtraLife(ShopItem item)
        {
            if (item == null || item.kind != ShopItemKind.ExtraLife || Count(item) == 0)
                return false;
            ExtraLives += item.points;
            return TryConsume(item);
        }

        public bool TrySpendExtraLife()
        {
            if (ExtraLives == 0)
                return false;
            ExtraLives--;
            InventoryChanged?.Invoke();
            return true;
        }
    }
}
