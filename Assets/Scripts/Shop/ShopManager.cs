using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OceanEscape
{
    public sealed class ShopManager : MonoBehaviour
    {
        [Serializable]
        private sealed class Card
        {
            public ShopItem item;
            public Text title;
            public Image icon;
            public Text description;
            public Text status;
            public Button button;
            public Text action;
        }

        [SerializeField] private Text shellCount;
        [SerializeField] private Text feedback;
        [SerializeField] private Button enterArena;
        [SerializeField] private Card[] cards;

        private PlayerProgression Progress => PlayerProgression.Current;

        private void Start()
        {
            foreach (Card card in cards)
            {
                card.title.text = card.item.displayName;
                if (card.icon != null)
                    card.icon.sprite = card.item.icon;
                card.description.text = card.item.Description;
                card.button.onClick.AddListener(() => SelectItem(card.item));
            }
            enterArena.onClick.AddListener(() => SceneManager.LoadScene(PlayerProgression.ArenaScene));
            Refresh();
        }

        private void SelectItem(ShopItem item)
        {
            if (item.IsEquipment && Progress.Equip(item))
                SetFeedback($"Equipped {item.displayName}.", true);
            else
            {
                PurchaseResult result = Progress.TryPurchase(item);
                if (result == PurchaseResult.Purchased)
                    SetFeedback(item.IsEquipment ? $"Bought and equipped {item.displayName}." : $"Bought {item.displayName}.", true);
                else if (result == PurchaseResult.InventoryFull)
                    SetFeedback("Your hotbar is full.", false);
                else if (result == PurchaseResult.AlreadyOwned)
                    SetFeedback($"You already own {item.displayName}.", true);
                else
                    SetFeedback($"Need {item.price - Progress.Shells} more shells for {item.displayName}.", false);
            }
            Refresh();
        }

        private void SetFeedback(string message, bool success)
        {
            feedback.text = message;
            feedback.color = success ? new Color32(222, 255, 226, 255) : new Color32(255, 211, 170, 255);
        }

        private void Refresh()
        {
            shellCount.text = $"{Progress.Shells} shells";
            foreach (Card card in cards)
            {
                ShopItem item = card.item;
                bool equipped = Progress.IsEquipped(item);
                int count = item.kind == ShopItemKind.ExtraLife ? Progress.ExtraLives : Progress.Count(item);
                bool ownedEquipment = item.IsEquipment && count > 0;
                card.status.text = equipped ? $"{item.price} shells"
                    : ownedEquipment ? $"Owned · {item.price} shells"
                    : count > 0 ? $"In pack: {count}" : "";
                bool ownedShield = item.kind == ShopItemKind.Shield && item.IsUnique && count > 0;
                card.action.text = ownedShield ? "Owned" : equipped ? "Equipped" : ownedEquipment ? "Equip" : $"Buy  ·  {item.price}";
                card.button.interactable = !equipped && !ownedShield;
            }
        }
    }
}
