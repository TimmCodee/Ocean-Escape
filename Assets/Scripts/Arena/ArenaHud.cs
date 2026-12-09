using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OceanEscape
{
    public sealed class ArenaHud : MonoBehaviour
    {
        [SerializeField] private ArenaFight fight;
        [SerializeField] private Image playerBar;
        [SerializeField] private Image bossBar;
        [SerializeField] private Text playerValues;
        [SerializeField] private Text bossValues;
        [SerializeField] private Text lives;
        [SerializeField] private Text bossStatus;
        [SerializeField] private Text activeEffects;
        [SerializeField] private Text controls;
        [SerializeField] private GameObject introduction;
        [SerializeField] private GameObject result;
        [SerializeField] private Text resultTitle;
        [SerializeField] private Text resultDetail;
        [SerializeField] private Button menu;
        [SerializeField] private Button retry;
        [SerializeField] private Button resultMenu;
        private float effectRefreshAt;
        private readonly StringBuilder effects = new();

        private void Start()
        {
            menu.onClick.AddListener(fight.ReturnToMenu);
            retry.onClick.AddListener(fight.Retry);
            resultMenu.onClick.AddListener(fight.ReturnToMenu);
            controls.text = fight.Loadout.Progress.OwnsWeapon
                ? "A/D Move     Space Jump     LMB Attack     1–0 Select"
                : "A/D Move     Space Jump     LMB Bash     1–0 Select";
            UpdateBars(true);
        }

        private void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                Gamepad.current?.selectButton.wasPressedThisFrame == true)
                fight.ReturnToMenu();

            UpdateBars(false);
            introduction.SetActive(fight.State == ArenaFight.Phase.Introduction);
            bossStatus.text = fight.State == ArenaFight.Phase.Victory ? "Defeated"
                : fight.Boss.Enraged ? "RAGE  •  " + AttackStatus() : AttackStatus();
            bossStatus.color = fight.Boss.Enraged ? new Color(1f, .48f, .25f) : new Color(1f, .85f, .54f);

            if (Time.unscaledTime >= effectRefreshAt)
            {
                effectRefreshAt = Time.unscaledTime + 0.1f;
                RefreshEffects();
            }

            if (!result.activeSelf && (fight.State is ArenaFight.Phase.Victory or ArenaFight.Phase.Defeat) &&
                Time.time - fight.FinishedAt >= .9f)
                ShowResult();
        }

        private string AttackStatus() => fight.Boss.CurrentState switch
        {
            CrabBoss.State.Preparation => fight.Boss.CurrentAttack switch
            {
                CrabBoss.Attack.DoubleClaw => "Double Claw",
                CrabBoss.Attack.GroundSlam => "Ground Slam",
                CrabBoss.Attack.Charge => "Charge",
                _ => "Claw Attack"
            },
            CrabBoss.State.Recovery => "Recovering",
            _ => fight.Difficulty.Level.ToString()
        };

        private void UpdateBars(bool immediate)
        {
            ArenaHealth player = fight.Player.Health;
            playerValues.text = $"{player.Current:N0} / {player.Maximum:N0}";
            bossValues.text = $"{fight.Boss.Health:N0} / {fight.Boss.MaxHealth:N0}";
            lives.text = $"Lives {fight.TotalLives}   •   Armor {fight.Loadout.Defense}";
            float step = immediate ? 1f : Time.unscaledDeltaTime * 2.2f;
            playerBar.fillAmount = Mathf.MoveTowards(playerBar.fillAmount, (float)player.Current / player.Maximum, step);
            bossBar.fillAmount = Mathf.MoveTowards(bossBar.fillAmount, (float)fight.Boss.Health / fight.Boss.MaxHealth, step);
            bossBar.color = fight.Boss.Enraged ? new Color(1f, .31f, .14f) : new Color(.93f, .36f, .30f);
        }

        private void RefreshEffects()
        {
            effects.Clear();
            if (fight.Loadout.DamageSeconds > 0)
                effects.Append($"Damage {fight.Loadout.DamageSeconds:0.0}s");
            if (fight.Loadout.SpeedSeconds > 0)
                AppendEffect($"Speed {fight.Loadout.SpeedSeconds:0.0}s");
            var health = fight.Player.Health;
            if (health.ShieldRemaining > 0)
                AppendEffect($"Shield {health.ShieldRemaining}  •  {health.ShieldSeconds:0.0}s");
            activeEffects.text = effects.ToString();
        }

        private void AppendEffect(string text)
        {
            if (effects.Length > 0)
                effects.Append("    /    ");
            effects.Append(text);
        }

        private void ShowResult()
        {
            bool won = fight.State == ArenaFight.Phase.Victory;
            resultTitle.text = won ? "Crab Boss defeated!" : "Try that fight again";
            resultDetail.text = won ? "The tide clears. A path opens beneath the waves."
                : "Retry with the equipment and supplies you brought into the arena.";
            retry.gameObject.SetActive(!won);
            if (won)
            {
                var menuRect = (RectTransform)resultMenu.transform;
                menuRect.anchoredPosition = new Vector2(0, menuRect.anchoredPosition.y);
            }
            result.SetActive(true);
        }
    }
}
