using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OceanEscape
{
    [DefaultExecutionOrder(-50)]
    public sealed class ArenaHotbar : MonoBehaviour
    {
        private static readonly Key[] Keys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
            Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0
        };

        [SerializeField] private ArenaFight fight;
        [SerializeField] private Button[] buttons;
        [SerializeField] private Image[] icons;
        [SerializeField] private Image[] highlights;
        [SerializeField] private Text[] quantities;
        [SerializeField] private Text[] equipped;
        [SerializeField] private Text selectedItem;
        private PlayerProgression progress;

        private void Awake()
        {
            progress = fight.Loadout.Progress;
            progress.InventoryChanged += Refresh;
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                buttons[i].onClick.AddListener(() => Select(index));
            }
            Refresh();
            fight.CombatActiveChanged += SetCombatVisible;
            SetCombatVisible(fight.Active);
        }

        private void OnDestroy()
        {
            fight.CombatActiveChanged -= SetCombatVisible;
            if (progress != null)
                progress.InventoryChanged -= Refresh;
        }

        private void SetCombatVisible(bool visible) => gameObject.SetActive(visible);

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            for (int i = 0; i < Keys.Length; i++)
            {
                if (!keyboard[Keys[i]].wasPressedThisFrame)
                    continue;
                Select(i);
                break;
            }
        }

        private void Select(int slot)
        {
            if (!fight.Active)
                return;
            ShopItem weapon = progress.Weapon;
            ShopItem selected = progress.SelectSlot(slot);
            if (weapon != progress.Weapon)
                fight.Player.CancelSwing();
            fight.Activate(selected);
        }

        private void Refresh()
        {
            for (int i = 0; i < icons.Length; i++)
            {
                var item = progress.ItemAt(i);
                icons[i].sprite = item != null ? item.icon : null;
                icons[i].enabled = icons[i].sprite != null;
                highlights[i].enabled = i == progress.SelectedSlot;
                equipped[i].enabled = progress.IsEquipped(item);
                quantities[i].text = item != null && !item.IsUnique ? progress.Count(item).ToString() : "";
            }

            var selected = progress.ItemAt(progress.SelectedSlot);
            selectedItem.text = selected != null ? selected.displayName : "";
        }
    }
}
