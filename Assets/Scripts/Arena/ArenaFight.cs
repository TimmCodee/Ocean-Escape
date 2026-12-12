using UnityEngine;
using UnityEngine.SceneManagement;

namespace OceanEscape
{
    [DefaultExecutionOrder(-100)]
    public sealed class ArenaFight : MonoBehaviour
    {
        public enum Phase { Introduction, Fighting, Victory, Defeat }

        [SerializeField] private ArenaFighter player;
        [SerializeField] private CrabBoss boss;
        [SerializeField] private ArenaLoadout loadout;
        [SerializeField] private ArenaEffects effects;
        [SerializeField] private Camera arenaCamera;
        [SerializeField] private VictoryCinematicController victoryCinematic;
        [SerializeField, Min(1)] private int playerHealth = 100;
        [SerializeField, Min(1)] private int baseBossHealth = 1000;
        [SerializeField, Min(0.1f)] private float introductionSeconds = 2.4f;
        [SerializeField] private Vector2 horizontalBounds = new(-12.2f, 12.2f);
        [SerializeField] private float floorY = -2.45f;

        private PlayerProgression snapshot;
        private float fightStarts;
        private float initialCameraSize;
        private double combatStarted;
        public double CombatSeconds { get; private set; }
        public int DamageDealt { get; private set; }
        public event System.Action<bool> CombatActiveChanged;
        public Phase State { get; private set; }
        public bool Active => State == Phase.Fighting;
        public float FinishedAt { get; private set; }
        public int Lives { get; private set; }
        public int TotalLives => Lives + loadout.Progress.ExtraLives;
        public DifficultySettings Difficulty { get; private set; }
        public float FloorY => floorY;
        public bool Sloped => slope != null;
        [SerializeField] private PolygonCollider2D shore;
        [SerializeField] private BoxCollider2D[] ledges;
        private Vector2[] slope;

        // The polygon's upper edge runs west to east. The last two points close its base.
        public float Ground(float x)
        {
            if (slope == null) return floorY;
            for (int i = 1; i < slope.Length - 2; i++)
            {
                Vector2 a = slope[i - 1], b = slope[i];
                if (x <= b.x) return Mathf.Lerp(a.y, b.y, Mathf.InverseLerp(a.x,b.x,x));
            }
            return slope[^3].y;
        }

        public bool PlayerLedge(out Bounds surface)
        {
            if (shore)
                foreach (var ledge in ledges)
                {
                    Bounds bounds = ledge.bounds;
                    if (Mathf.Abs(player.Hurtbox.bounds.min.y - bounds.max.y) < .09f &&
                        Mathf.Abs(player.transform.position.x - bounds.center.x) < bounds.extents.x + .2f)
                    {
                        surface = bounds;
                        return true;
                    }
                }
            surface = default;
            return false;
        }
        public ArenaEffects Effects => effects;
        public ArenaLoadout Loadout => loadout;
        public ArenaFighter Player => player;
        public CrabBoss Boss => boss;

        private void Awake()
        {
            if (shore)
            {
                slope = shore.points;
                for (int i = 0; i < slope.Length; i++)
                    slope[i] = shore.transform.TransformPoint(slope[i] + shore.offset);
            }
            var route = LevelRoute.ForScene(gameObject.scene.name);
            if (route != null)
            {
                player.GetComponent<Rigidbody2D>().position = route.playerSpawn;
                boss.transform.position = route.bossSpawn;
            }
            snapshot = PlayerProgression.Current.Snapshot();
            Difficulty = DifficultyManager.Instance.Current;
            Lives = Difficulty.PlayerLives;
            player.Health.Initialize(playerHealth);
            boss.Initialize(Mathf.RoundToInt(baseBossHealth * Difficulty.BossHealthMultiplier));
            fightStarts = Time.time + introductionSeconds;
            if (arenaCamera != null)
                initialCameraSize = arenaCamera.orthographicSize;
        }

        private void Update()
        {
            if (arenaCamera != null && State != Phase.Victory)
                arenaCamera.orthographicSize = Mathf.Max(initialCameraSize, initialCameraSize * (16f / 9f) / arenaCamera.aspect);

            if (State == Phase.Introduction && Time.time >= fightStarts)
            {
                State = Phase.Fighting;
                combatStarted = Time.realtimeSinceStartupAsDouble;
                Soundtrack.BeginBossFight();
                CombatActiveChanged?.Invoke(true);
            }
        }

        public float ClampX(float x, float margin = 0f) =>
            Mathf.Clamp(x, horizontalBounds.x + margin, horizontalBounds.y - margin);

        public static bool Hits(Rect area, Collider2D target)
        {
            Bounds bounds = target.bounds;
            return area.Overlaps(Rect.MinMaxRect(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y));
        }

        public bool StrikeBoss(Rect area, int damage, Vector2 source)
        {
            if (!Active || !Hits(area, boss.Hurtbox))
                return false;

            int dealt = boss.TakeDamage(damage, source);
            DamageDealt += dealt;
            effects.Number(boss.Hurtbox.bounds.center, dealt.ToString(), new Color(1f, 0.87f, 0.43f));
            effects.Play(ArenaEffects.Cue.Hit);
            effects.Burst(boss.Hurtbox.ClosestPoint(source), new Color(1f, 0.83f, 0.45f));
            if (boss.Health == 0)
                Finish(Phase.Victory);
            return true;
        }

        public bool StrikePlayer(Rect area, int baseDamage, float knockback)
        {
            if (!Active || !Hits(area, player.Hurtbox))
                return false;

            int scaled = Mathf.RoundToInt(baseDamage * Difficulty.EnemyDamageMultiplier);
            if (!player.Health.TryDamage(scaled, loadout.Defense, out int damage, out int absorbed))
                return true;

            string label = damage > 0 ? $"-{damage}" : absorbed > 0 ? "Shielded" : "Blocked";
            effects.Number(player.Hurtbox.bounds.center, label, damage > 0 ? new Color(1f, 0.48f, 0.43f) : Color.cyan);
            if (damage > 0)
            {
                player.OnHit(knockback);
                effects.Play(ArenaEffects.Cue.Hit);
            }

            if (player.Health.Alive)
                return true;
            if (Lives > 1)
            {
                Lives--;
                player.Respawn();
            }
            else if (loadout.Progress.TrySpendExtraLife())
                player.Respawn();
            else
            {
                Lives = 0;
                Finish(Phase.Defeat);
            }
            return true;
        }

        public void Activate(ShopItem item)
        {
            if (!Active || item == null)
                return;

            int before = player.Health.Current;
            bool used = item.kind switch
            {
                ShopItemKind.Healing => loadout.TryUseHealing(item, player.Health),
                ShopItemKind.DamageBoost or ShopItemKind.SpeedBoost => loadout.TryActivateBoost(item),
                ShopItemKind.Shield => UseShield(item),
                _ => false
            };
            if (!used)
            {
                if (item.kind == ShopItemKind.Healing && before == player.Health.Maximum)
                    effects.Number(player.Hurtbox.bounds.center, "Health full", new Color(.73f, 1f, .74f));
                return;
            }

            int restored = player.Health.Current - before;
            if (restored > 0)
                effects.Number(player.Hurtbox.bounds.center, $"+{restored}", new Color(0.51f, 1f, 0.6f));

            var color = item.kind == ShopItemKind.Healing ? new Color(0.51f, 1f, 0.6f) : Color.cyan;
            effects.Burst(player.Hurtbox.bounds.center, color);
            effects.Play(item.kind == ShopItemKind.Shield ? ArenaEffects.Cue.Shield : ArenaEffects.Cue.Heal);
        }

        private bool UseShield(ShopItem item)
        {
            if (loadout.Progress.Count(item) == 0 || !player.Health.ActivateShield(item.damageAbsorption, item.durationSeconds))
                return false;

            if (item.consumableShield)
                loadout.Progress.TryConsume(item);
            player.Health.Heal(item.points);
            return true;
        }

        private void Finish(Phase result)
        {
            if (!Active)
                return;
            State = result;
            CombatSeconds = Time.realtimeSinceStartupAsDouble - combatStarted;
            CombatActiveChanged?.Invoke(false);
            if (result == Phase.Victory)
                loadout.Progress.MarkArenaCleared();
            FinishedAt = Time.time;
            boss.EndFight(result == Phase.Victory);
            player.EndFight();
            Soundtrack.EndBossFight();
            if (result == Phase.Victory && victoryCinematic != null)
            {
                victoryCinematic.Begin(this);
                return;
            }
            effects.Play(result == Phase.Victory ? ArenaEffects.Cue.Victory : ArenaEffects.Cue.Defeat);
        }

        public void Retry()
        {
            if (State != Phase.Defeat)
                return;
            PlayerProgression.Restore(snapshot);
            SceneManager.LoadScene(PlayerProgression.ArenaScene);
        }

        public void ReturnToMenu() => SceneManager.LoadScene("MainMenu");
    }
}
