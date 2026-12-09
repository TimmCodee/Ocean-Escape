using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OceanEscape
{
    [DefaultExecutionOrder(-50)]
    public sealed class InventoryUI : MonoBehaviour
    {
        private static readonly Key[] SlotKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
            Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0
        };

        [SerializeField] private HotbarSlotUI[] slots;
        [SerializeField] private Text selectedItem;
        [SerializeField] private ArenaEncounter arena;
        private PlayerProgression progress;

        private void Start()
        {
            progress = PlayerProgression.Current;
            progress.InventoryChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (progress != null)
                progress.InventoryChanged -= Refresh;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            for (int i = 0; i < SlotKeys.Length; i++)
            {
                if (keyboard[SlotKeys[i]].wasPressedThisFrame)
                {
                    progress.SelectSlot(i);
                    break;
                }
            }

            if (arena != null && keyboard.fKey.wasPressedThisFrame)
                arena.UseSelectedItem();
        }

        private void Refresh()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                ShopItem item = progress.ItemAt(i);
                slots[i].Show(item, progress.Count(item), progress.SelectedSlot == i, progress.IsEquipped(item));
            }

            var selected = progress.SelectedItem;
            selectedItem.text = selected == null ? string.Empty
                : selected.IsEquipment || arena == null ? selected.displayName
                : selected.kind == ShopItemKind.ExtraLife ? selected.displayName + "   ·   F to bank revive"
                : selected.displayName + "   ·   F to use";
        }
    }
}
