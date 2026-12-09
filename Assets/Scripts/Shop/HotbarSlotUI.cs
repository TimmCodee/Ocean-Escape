using UnityEngine;
using UnityEngine.UI;

namespace OceanEscape
{
    public sealed class HotbarSlotUI : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private Image highlight;
        [SerializeField] private Text quantity;
        [SerializeField] private Text equipped;

        public void Show(ShopItem item, int count, bool selected, bool isEquipped)
        {
            icon.sprite = item == null ? null : item.icon;
            icon.enabled = icon.sprite != null;
            highlight.enabled = selected;
            quantity.text = item != null && !item.IsEquipment ? count.ToString() : "";
            equipped.enabled = isEquipped;
        }
    }
}
