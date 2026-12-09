using UnityEngine;
using UnityEngine.UI;

namespace OceanEscape
{
    public sealed class ArenaHud : MonoBehaviour
    {
        [SerializeField] private ArenaEncounter encounter;
        [SerializeField] private Image playerBar;
        [SerializeField] private Image crabBar;
        [SerializeField] private Text playerHealth;
        [SerializeField] private Text crabHealth;
        [SerializeField] private Text difficulty;
        [SerializeField] private Text equipment;
        [SerializeField] private Text supplies;
        [SerializeField] private Button menu;

        private void Start()
        {
            encounter.HealthChanged += RefreshHealth;
            encounter.Loadout.Progress.InventoryChanged += RefreshLoadout;
            menu.onClick.AddListener(encounter.ReturnToMenu);
            difficulty.text = encounter.Difficulty.Level.ToString();
            RefreshHealth();
            RefreshLoadout();
        }

        private void OnDestroy()
        {
            encounter.HealthChanged -= RefreshHealth;
            encounter.Loadout.Progress.InventoryChanged -= RefreshLoadout;
        }

        private void RefreshHealth()
        {
            playerBar.fillAmount = (float)encounter.PlayerHealth / encounter.PlayerMaxHealth;
            crabBar.fillAmount = (float)encounter.CrabHealth / encounter.CrabMaxHealth;
            playerHealth.text = $"{encounter.PlayerHealth} / {encounter.PlayerMaxHealth}";
            crabHealth.text = encounter.CrabHealth == 0 ? "Defeated" : $"{encounter.CrabHealth} / {encounter.CrabMaxHealth}";
            supplies.text = $"Lives: {encounter.RemainingLives}";
        }

        private void RefreshLoadout()
        {
            var progress = encounter.Loadout.Progress;
            string weapon = progress.Weapon != null ? progress.Weapon.displayName : "No weapon";
            string armor = progress.Armor != null ? progress.Armor.displayName : "No armor";
            equipment.text = $"{weapon}   /   {armor}";
            supplies.text = $"Lives: {encounter.RemainingLives}";
        }
    }
}
