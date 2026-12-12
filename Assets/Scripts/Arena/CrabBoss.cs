using System;
using UnityEngine;

namespace OceanEscape
{
    public sealed class CrabBoss : MonoBehaviour
    {
        public enum State { Idle, Approach, Preparation, Attack, Recovery, Rage, Defeated }
        public enum Attack { Claw, DoubleClaw, Charge, GroundSlam }

        [Serializable]
        private struct Pattern
        {
            public Attack kind;
            [Min(1)] public int damage;
            [Min(0.1f)] public float preparation;
            [Min(0.1f)] public float active;
            [Min(0.2f)] public float recovery;
            [Min(0.1f)] public float reach;
            [Min(0.1f)] public float height;
        }

        [SerializeField] private ArenaFight fight;
        [SerializeField] private BoxCollider2D hurtbox;
        [SerializeField] private Transform visual;
        [SerializeField] private SpriteRenderer crab;
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer warningA;
        [SerializeField] private SpriteRenderer warningB;
        [SerializeField] private SpriteRenderer rageAura;
        [SerializeField] private Pattern[] patterns =
        {
            new() { kind = Attack.Claw, damage = 18, preparation = .52f, active = .20f, recovery = .72f, reach = 2.45f, height = 1.30f },
            new() { kind = Attack.DoubleClaw, damage = 29, preparation = .78f, active = .24f, recovery = .96f, reach = 3.15f, height = 1.72f },
            new() { kind = Attack.Charge, damage = 29, preparation = .85f, active = .83f, recovery = 1.05f, reach = 1.55f, height = 1.03f },
            new() { kind = Attack.GroundSlam, damage = 24, preparation = .92f, active = .77f, recovery = .92f, reach = 6.4f, height = .36f }
        };
        [SerializeField, Min(0.1f)] private float speed = 4.2f;
        [SerializeField, Min(0.1f)] private float chargeSpeed = 15f;
        [SerializeField, Min(0.1f)] private float chargeApproachDistance = 7.4f;
        [SerializeField, Min(0.1f)] private float slamApproachDistance = 4.6f;
        [SerializeField, Min(0)] private float attackKnockback = 4.7f;
        [SerializeField, Min(0.1f)] private float minimumPreparation = .34f;
        [SerializeField, Min(0.1f)] private float minimumRecovery = .38f;
        [SerializeField, Min(0.1f)] private float rageTransition = .95f;
        [SerializeField, Min(0.5f)] private float boundaryMargin = 1.43f;
        [SerializeField, Range(0.05f, 0.95f)] private float rageThreshold = 0.25f;
        [SerializeField, Min(1)] private float rageSpeed = 1.28f;
        [SerializeField, Range(0.4f, 1f)] private float rageTiming = .82f;

        private readonly System.Collections.Generic.List<SpriteRenderer> strips = new();
        private int stripCount;
        private float perch;
        private int facing = -1;
        private int nextPattern;
        private Pattern attack;
        private float entered;
        private float deadline;
        private float flashUntil;
        private float recoil;
        private bool attackHit;
        private bool chargeBlocked;
        private bool frozen;
        private Vector3 restPosition;
        private Vector3 restScale;
        private Vector3 attackOrigin;
        private float lastWaveTravel;
        [SerializeField, Min(.01f)] private float poseBlend = .04f;
        private string motion;

        public BoxCollider2D Hurtbox => hurtbox;
        public State CurrentState { get; private set; }
        public Attack CurrentAttack => attack.kind;
        public bool Enraged { get; private set; }
        public int Health { get; private set; }
        public int MaxHealth { get; private set; }
        internal Transform CinematicVisual => visual;
        internal SpriteRenderer CinematicSprite => crab;

        public void Initialize(int health)
        {
            Health = MaxHealth = Mathf.Max(1, health);
            restPosition = visual.localPosition;
            restScale = visual.localScale;
            Enter(State.Idle, 0.35f);
        }

        private void Update()
        {
            if (fight.Active && !frozen)
                Think();
            Render();
        }

        private void Think()
        {
            if (!Enraged && Health <= MaxHealth * rageThreshold &&
                CurrentState is State.Idle or State.Approach or State.Recovery)
            {
                Enraged = true;
                Enter(State.Rage, rageTransition);
                fight.Effects.Burst(transform.position + Vector3.up, new Color(1f, 0.40f, 0.18f));
                fight.Effects.Play(ArenaEffects.Cue.Slam);
                fight.Effects.Shake(.14f);
                return;
            }

            switch (CurrentState)
            {
                case State.Idle or State.Recovery or State.Rage:
                    if (Time.time >= deadline)
                        Enter(State.Approach, 0);
                    break;
                case State.Approach:
                    Approach();
                    break;
                case State.Preparation:
                    if (Time.time >= deadline)
                        BeginAttack();
                    break;
                case State.Attack:
                    UpdateAttack();
                    break;
            }
        }

        private void Approach()
        {
            float delta = fight.Player.transform.position.x - transform.position.x;
            if (Mathf.Abs(delta) > .05f)
                facing = delta < 0 ? -1 : 1;

            var target = patterns[nextPattern];
            float distance = target.kind switch
            {
                Attack.Charge => chargeApproachDistance,
                Attack.GroundSlam => slamApproachDistance,
                _ => target.reach - .46f
            };

            // Follow a perched player for claws. Charges and waves stay on the sand.
            if (fight.Sloped)
            {
                float targetY = fight.Ground(transform.position.x);
                if (target.kind is Attack.Claw or Attack.DoubleClaw && fight.PlayerLedge(out var ledge))
                {
                    float edge = Mathf.Clamp(fight.Player.transform.position.x - facing * 1.15f,
                        ledge.min.x + .55f, ledge.max.x - .55f);
                    if (Mathf.Abs(edge - transform.position.x) > .04f &&
                        (Mathf.Abs(delta) > distance || transform.position.x < ledge.min.x || transform.position.x > ledge.max.x))
                    {
                        float step = speed * fight.Difficulty.BossMovementMultiplier * (Enraged ? rageSpeed : 1f) * Time.deltaTime;
                        float x = Mathf.MoveTowards(transform.position.x, edge, step);
                        if (perch > .05f && transform.position.x >= ledge.min.x && transform.position.x <= ledge.max.x)
                        {
                            transform.position = new Vector3(x, transform.position.y, 0);
                            perch = transform.position.y - fight.Ground(x);
                        }
                        else Move(x - transform.position.x);
                        return;
                    }
                    targetY = ledge.max.y;
                }
                Vector3 p = transform.position;
                p.y = Mathf.MoveTowards(p.y, targetY, 6f * Time.deltaTime);
                transform.position = p;
                perch = p.y - fight.Ground(p.x);
                if (Mathf.Abs(p.y - targetY) > .01f) return;
            }

            if (Mathf.Abs(delta) <= distance)
            {
                attack = target;
                nextPattern = (nextPattern + 1) % patterns.Length;
                float prep = attack.preparation * fight.Difficulty.BossPreparationMultiplier * (Enraged ? rageTiming : 1f);
                Enter(State.Preparation, Mathf.Max(minimumPreparation, prep));
                fight.Effects.Play(ArenaEffects.Cue.Warn);
                return;
            }

            Move(facing * speed * fight.Difficulty.BossMovementMultiplier * (Enraged ? rageSpeed : 1f) * Time.deltaTime);
        }

        private void BeginAttack()
        {
            attackOrigin = transform.position;
            attackHit = chargeBlocked = false;
            lastWaveTravel = 0;
            Enter(State.Attack, attack.active);
            fight.Effects.Play(attack.kind is Attack.GroundSlam or Attack.Charge ? ArenaEffects.Cue.Slam : ArenaEffects.Cue.Claw);
            if (attack.kind is Attack.Claw or Attack.DoubleClaw)
            {
                Rect area = ClawArea(attackOrigin);
                if (fight.Sloped) area.y = Surface(area.center.x, area.y);
                fight.Effects.ClawSwipe(area.center, facing, area.width, attack.kind == Attack.DoubleClaw);
            }
            if (attack.kind is Attack.GroundSlam or Attack.DoubleClaw)
                fight.Effects.Shake(attack.kind == Attack.GroundSlam ? .19f : .105f);
            UpdateAttack();
        }

        private void UpdateAttack()
        {
            Vector3 position = transform.position;
            switch (attack.kind)
            {
                case Attack.Claw or Attack.DoubleClaw:
                    Hit(ClawArea(position));
                    break;
                case Attack.Charge:
                    float previous = position.x;
                    chargeBlocked |= Move(facing * chargeSpeed * (Enraged ? rageSpeed : 1f) * Time.deltaTime);
                    Hit(ChargeArea(previous, transform.position.x));
                    if (chargeBlocked)
                    {
                        fight.Effects.Burst(transform.position + Vector3.up * .45f, new Color(1f, .72f, .35f));
                        fight.Effects.Shake(.13f);
                    }
                    break;
                case Attack.GroundSlam:
                    float travel = Mathf.Lerp(.38f, attack.reach, PhaseProgress);
                    Hit(WaveArea(-1, lastWaveTravel, travel), -1);
                    Hit(WaveArea(1, lastWaveTravel, travel), 1);
                    lastWaveTravel = travel;
                    break;
            }

            if (chargeBlocked || Time.time >= deadline)
            {
                float frequency = Mathf.Max(.1f, fight.Difficulty.EnemyAttackFrequencyMultiplier);
                float recovery = attack.recovery * fight.Difficulty.BossRecoveryMultiplier / frequency;
                Enter(State.Recovery, Mathf.Max(minimumRecovery, recovery * (Enraged ? rageTiming : 1f)));
            }
        }

        private float PhaseProgress => Mathf.Clamp01((Time.time - entered) / Mathf.Max(.001f, deadline - entered));

        private Rect ClawArea(Vector3 position)
        {
            float back = position.x - facing * .47f;
            float front = position.x + facing * attack.reach;
            return new Rect(Mathf.Min(back, front), fight.FloorY + .15f, Mathf.Abs(front - back), attack.height);
        }

        private Rect ChargeArea(float start, float end) => Rect.MinMaxRect(
            Mathf.Min(start, end) - attack.reach, fight.FloorY + .06f,
            Mathf.Max(start, end) + attack.reach, fight.FloorY + .06f + attack.height);

        private Rect WaveArea(int side, float from, float to)
        {
            float a = attackOrigin.x + side * from;
            float b = attackOrigin.x + side * to;
            return Rect.MinMaxRect(Mathf.Min(a, b) - .56f, fight.FloorY,
                Mathf.Max(a, b) + .56f, fight.FloorY + attack.height);
        }

        private void Hit(Rect area, int direction = 0)
        {
            if (attackHit)
                return;
            if (fight.Sloped)
                area.y = Surface(fight.Player.transform.position.x, area.y);
            int push = direction == 0 ? (fight.Player.transform.position.x < area.center.x ? -1 : 1) : direction;
            attackHit = fight.StrikePlayer(area, attack.damage, attackKnockback * push);
        }

        private bool Move(float distance)
        {
            Vector3 p = transform.position;
            float requested = p.x + distance;
            p.x = fight.ClampX(requested, boundaryMargin);
            if (fight.Sloped)
            {
                perch = 0;
                p.y = fight.Ground(p.x);
            }
            transform.position = p;
            return p.x != requested;
        }

        private void Enter(State state, float duration)
        {
            CurrentState = state;
            entered = Time.time;
            deadline = entered + duration;
        }

        public int TakeDamage(int amount, Vector2 source)
        {
            int dealt = Mathf.Min(Health, Mathf.Max(0, amount));
            Health -= dealt;
            flashUntil = Time.time + .13f;
            recoil = Mathf.Sign(transform.position.x - source.x) * .18f;
            return dealt;
        }

        public void EndFight(bool defeated)
        {
            frozen = true;
            warningA.enabled = warningB.enabled = false;
            foreach (var strip in strips) strip.enabled = false;
            rageAura.enabled = false;
            // The victory cinematic can disable Update before the next render.
            if (defeated && animator != null)
            {
                motion = "Defeat";
                animator.CrossFadeInFixedTime("Base Layer.Defeat", poseBlend, 0, 0);
            }
            Enter(defeated ? State.Defeated : State.Idle, defeated ? 1f : 0f);
        }

        private void Render()
        {
            bool preparing = CurrentState == State.Preparation;
            bool attacking = CurrentState == State.Attack;
            bool defeated = CurrentState == State.Defeated;
            float phase = PhaseProgress;
            crab.flipX = facing > 0;
            recoil = Mathf.MoveTowards(recoil, 0f, Time.deltaTime * 2.3f);
            Color tint = Enraged ? new Color(1f, .65f, .47f) : Color.white;
            if (preparing)
                tint = Color.Lerp(tint, new Color(1f, .67f, .25f), .45f + .35f * Mathf.Sin(Time.time * 24f));
            if (Time.time < flashUntil)
                tint = new Color(1f, .44f, .40f);
            if (defeated)
                tint.a = 1f - .74f * phase;
            crab.color = tint;

            bool hit = Time.time < flashUntil;
            string next = defeated ? "Defeat" : hit ? "Hit" : preparing ? "Windup" :
                attacking ? "Attack" : CurrentState == State.Rage ? "Rage" :
                CurrentState == State.Approach ? "Scuttle" : "Idle";
            if (animator != null && motion != next)
            {
                motion = next;
                animator.CrossFadeInFixedTime("Base Layer." + next, poseBlend, 0, 0);
            }

            float stride = Mathf.Sin(Time.time * (Enraged ? 23 : 16));
            float coil = preparing ? Mathf.SmoothStep(0, 1, phase) : 0;
            float strike = attacking ? 1 - Mathf.SmoothStep(0, 1, phase) : 0;
            float rage = CurrentState == State.Rage ? Mathf.Sin(phase * Mathf.PI) : 0;
            float flinch = Mathf.Clamp01((flashUntil - Time.time) / .13f);
            float tilt = -12 * coil + 14 * strike - 10 * flinch + rage * stride * 6;
            float squash = .016f * Mathf.Sin(Time.time * 4) + rage * .14f - flinch * .11f;
            float rise = 0;
            if (CurrentState == State.Approach)
            {
                tilt += stride * 3;
                rise = Mathf.Abs(stride) * .065f;
            }
            if (attack.kind == Attack.GroundSlam)
            {
                rise += coil * .48f;
                squash += .1f * coil - .18f * strike;
            }
            else
                squash += -.13f * coil + .12f * strike;
            float lunge = facing * (-.22f * coil + (attack.kind == Attack.Charge ? 0 : .34f * strike));
            if (defeated)
            {
                squash = -.46f * phase;
                tilt = -24 * phase;
            }

            float weight = 1 - Mathf.Exp(-Time.deltaTime * (attacking ? 2 : 1) / poseBlend);
            visual.localRotation = Quaternion.Lerp(visual.localRotation, Quaternion.Euler(0, 0, tilt * facing), weight);
            var size = Vector3.Scale(restScale, new Vector3(1 - squash * .25f, 1 + squash, 1));
            visual.localScale = Vector3.Lerp(visual.localScale, size, weight);
            var offset = new Vector3(recoil + lunge, squash * 1.25f + rise, 0);
            visual.localPosition = Vector3.Lerp(visual.localPosition, restPosition + offset, weight);

            rageAura.enabled = Enraged && !frozen;
            if (rageAura.enabled)
                rageAura.color = new Color(1f, .30f, .12f, .55f + .24f * Mathf.Sin(Time.time * 9f));
            for (int i = 0; i < stripCount; i++) strips[i].enabled = false;
            stripCount = 0;
            warningA.enabled = warningB.enabled = false;
            if (preparing || attacking)
                RenderAttack(preparing);
        }

        private void RenderAttack(bool preparing)
        {
            Color tint = preparing ? new Color(1f, .64f, .21f, .25f + .18f * Mathf.PingPong(PhaseProgress * 2f, 1))
                : new Color(1f, .33f, .16f, .66f);
            Vector3 p = transform.position;
            switch (attack.kind)
            {
                case Attack.Claw or Attack.DoubleClaw:
                    ShowArea(warningA, ClawArea(p), tint);
                    break;
                case Attack.Charge:
                    float end = preparing ? fight.ClampX(p.x + facing * chargeSpeed * attack.active * (Enraged ? rageSpeed : 1f), boundaryMargin) : p.x;
                    ShowArea(warningA, ChargeArea(p.x, end), tint);
                    break;
                case Attack.GroundSlam:
                    if (preparing)
                    {
                        var span = new Rect(p.x - attack.reach, fight.FloorY, attack.reach * 2f, attack.height);
                        ShowArea(warningA, span, tint);
                    }
                    else
                    {
                        ShowArea(warningA, WaveArea(-1, lastWaveTravel, lastWaveTravel), tint);
                        ShowArea(warningB, WaveArea(1, lastWaveTravel, lastWaveTravel), tint);
                    }
                    break;
            }
        }

        private float Surface(float x, float y) =>
            (perch > .05f ? transform.position.y : fight.Ground(x)) + y - fight.FloorY;

        private void ShowArea(SpriteRenderer renderer, Rect area, Color color)
        {
            if (!fight.Sloped)
            {
                DrawArea(renderer, area, color);
                return;
            }
            int count = Mathf.CeilToInt(area.width / .45f);
            float width = area.width / count;
            for (int i = 0; i < count; i++)
            {
                if (stripCount == strips.Count)
                    strips.Add(Instantiate(renderer, renderer.transform.parent));
                float x = area.x + i * width;
                DrawArea(strips[stripCount++], new Rect(x, Surface(x + width * .5f, area.y),
                    width + .004f, area.height), color);
            }
        }

        private static void DrawArea(SpriteRenderer renderer, Rect area, Color color)
        {
            renderer.enabled = true;
            renderer.color = color;
            renderer.transform.position = area.center;
            renderer.size = area.size;
        }
    }
}
