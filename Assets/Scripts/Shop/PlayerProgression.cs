using System;
using System.Collections.Generic;
using UnityEngine;

namespace OceanEscape
{
    public enum PurchaseResult { Purchased, AlreadyOwned, InsufficientShells, InventoryFull }

    public sealed class PlayerProgression
    {
        public static string ShopScene => LevelRoute.Current.shop;
        public static string ArenaScene => LevelRoute.Current.arena;
        public const int SlotCount = 10;
        public static PlayerProgression Current { get; private set; } = new();

        private readonly Dictionary<ShopItem, int> inventory = new();
        private readonly ShopItem[] slots = new ShopItem[SlotCount];
        private readonly List<ShopItem> purchasedEquipment = new();
        private double runStarted = Time.realtimeSinceStartupAsDouble;

        public IEnumerable<KeyValuePair<ShopItem, int>> Inventory => inventory;
        public int Shells { get; private set; }
        public int ShellsCollected { get; private set; }
        public int ShellsSpent { get; private set; }
        public double ElapsedSeconds => Time.realtimeSinceStartupAsDouble - runStarted;
        public IReadOnlyList<ShopItem> PurchasedEquipment => purchasedEquipment;
        public ShopItem Weapon { get; private set; }
        public ShopItem Armor { get; private set; }
        public int ExtraLives { get; private set; }
        public bool ArenaCleared { get; private set; }
        public int SelectedSlot { get; private set; }
        public int AttackBonus => Weapon != null ? Weapon.points : 0;
        public ShopItem SelectedItem => ItemAt(SelectedSlot);
        public int Defense => Armor != null ? Armor.points : 0;
        public bool OwnsWeapon
        {
            get
            {
                foreach (var item in slots)
                    if (item != null && item.kind == ShopItemKind.Weapon)
                        return true;
                return false;
            }
        }

        public event Action InventoryChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void BeginRun() => Current = new PlayerProgression();

        public ShopItem ItemAt(int index) => index >= 0 && index < slots.Length ? slots[index] : null;
        public int Count(ShopItem item) => item != null && inventory.TryGetValue(item, out var count) ? count : 0;
        public void AddShells(int amount)
        {
            int collected = Mathf.Max(0, amount);
            Shells += collected;
            ShellsCollected += collected;
        }

        public PurchaseResult TryPurchase(ShopItem item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));
            if (item.IsUnique && Count(item) > 0)
                return PurchaseResult.AlreadyOwned;
            int price = Mathf.Max(0, item.price);
            if (Shells < price)
                return PurchaseResult.InsufficientShells;

            if (item.kind == ShopItemKind.ExtraLife)
            {
                Shells -= price;
                ShellsSpent += price;
                ExtraLives += item.points;
                InventoryChanged?.Invoke();
                return PurchaseResult.Purchased;
            }

            int slot = Count(item) > 0 ? Array.IndexOf(slots, item) : Array.IndexOf(slots, null);
            if (slot < 0)
                return PurchaseResult.InventoryFull;

            Shells -= price;
            ShellsSpent += price;
            slots[slot] = item;
            inventory[item] = Count(item) + 1;
            if (item.IsEquipment)
            {
                purchasedEquipment.Add(item);
                Equip(item);
            }
            else
                InventoryChanged?.Invoke();
            return PurchaseResult.Purchased;
        }

        public ShopItem SelectSlot(int index)
        {
            if (index < 0 || index >= slots.Length)
                return null;
            SelectedSlot = index;
            ShopItem item = slots[index];
            Weapon = item != null && item.kind == ShopItemKind.Weapon ? item : null;
            if (item != null && item.kind == ShopItemKind.Armor)
                Armor = item;
            InventoryChanged?.Invoke();
            return item;
        }

        public bool Equip(ShopItem item)
        {
            if (item == null || !item.IsEquipment || Count(item) == 0)
                return false;
            if (item.kind == ShopItemKind.Weapon)
                SelectSlot(Array.IndexOf(slots, item));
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
            if (count == 0 || item.IsUnique)
                return false;
            if (count == 1)
            {
                inventory.Remove(item);
                slots[Array.IndexOf(slots, item)] = null;
            }
            else
                inventory[item] = count - 1;
            InventoryChanged?.Invoke();
            return true;
        }

        public bool TryBankExtraLife(ShopItem item)
        {
            if (item == null || item.kind != ShopItemKind.ExtraLife || item.points <= 0 || Count(item) == 0)
                return false;

            ExtraLives += item.points;
            return TryConsume(item);
        }

        public bool TrySpendExtraLife()
        {
            if (ExtraLives <= 0)
                return false;
            ExtraLives--;
            InventoryChanged?.Invoke();
            return true;
        }

        public void MarkArenaCleared() => ArenaCleared = true;

        public PlayerProgression Snapshot()
        {
            var copy = new PlayerProgression
            {
                Shells = Shells,
                ShellsCollected = ShellsCollected,
                ShellsSpent = ShellsSpent,
                runStarted = runStarted,
                Weapon = Weapon,
                Armor = Armor,
                ExtraLives = ExtraLives,
                ArenaCleared = ArenaCleared,
                SelectedSlot = SelectedSlot
            };
            Array.Copy(slots, copy.slots, SlotCount);
            copy.purchasedEquipment.AddRange(purchasedEquipment);
            foreach (var entry in inventory)
                copy.inventory.Add(entry.Key, entry.Value);
            return copy;
        }

        public static void Restore(PlayerProgression snapshot) => Current = snapshot.Snapshot();
    }
}
