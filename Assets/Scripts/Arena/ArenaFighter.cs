using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OceanEscape
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class ArenaFighter : MonoBehaviour
    {
        [SerializeField] private ArenaFight fight;
        [SerializeField] private ArenaHealth health;
        [SerializeField] private BoxCollider2D hurtbox;
        [SerializeField] private SpriteRenderer runner;
        [SerializeField] private SpriteRenderer weapon;
        [SerializeField] private SpriteRenderer shield;
        [SerializeField] private Sprite idle;
        [SerializeField] private Sprite[] runFrames;
        [SerializeField] private Vector2 idleHand = new(0.667f, 0.415f);
        [SerializeField] private Vector2[] runHands;
        [SerializeField, Min(0.1f)] private float runSpeed = 7.3f;
        [SerializeField, Min(0.1f)] private float jumpSpeed = 9.8f;
        [SerializeField, Min(0.1f)] private float hitHeight = 1.1f;
        [SerializeField, Min(0.03f)] private float swingWindup = 0.085f;
        [SerializeField, Min(0.05f)] private float swingDuration = 0.25f;
        [SerializeField, Min(1)] private int fallbackDamage = 20;
        [SerializeField, Min(0.1f)] private float fallbackRange = 1.1f;
        [SerializeField, Min(0.1f)] private float fallbackCooldown = 0.33f;

        private readonly ContactPoint2D[] contacts = new ContactPoint2D[8];
        private readonly List<RaycastResult> uiHits = new();
        private Rigidbody2D body;
        private Vector2 spawn;
        private float movement;
        private RunnerPose pose;
        private float frame;
        private float flashUntil;
        private float knockback;
        private float coyoteUntil;
        private float jumpUntil;
        private float cooldownUntil;
        private float swingUntil;
        private float hitAt;
        private bool pendingHit;
        private int facing = 1;
        private int swingFacing;
        private int swingDamage;
        private float swingRange;
        private ShopItem swingWeapon;

        public ArenaHealth Health => health;
        public BoxCollider2D Hurtbox => hurtbox;
        internal SpriteRenderer CinematicRunner => runner;
        internal SpriteRenderer CinematicWeapon => weapon;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            spawn = body.position;
            pose = runner.GetComponent<RunnerPose>();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            movement = 0;
            if (fight.Active)
            {
                bool left = keyboard != null && (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed);
                bool right = keyboard != null && (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed);
                movement = (right ? 1f : 0f) - (left ? 1f : 0f);
                if (movement == 0 && pad != null)
                    movement = Mathf.Abs(pad.leftStick.x.ReadValue()) > 0.15f ? pad.leftStick.x.ReadValue() : pad.dpad.x.ReadValue();
                if (keyboard?.spaceKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true)
                    jumpUntil = Time.time + 0.13f;
                if (Time.time >= swingUntil && Mathf.Abs(movement) > 0.1f)
                    facing = movement > 0 ? 1 : -1;
                if (Mouse.current?.leftButton.wasPressedThisFrame == true && !PointerHitsUI(Mouse.current.position.ReadValue()))
                    TrySwing();
                if (pad?.buttonWest.wasPressedThisFrame == true)
                    TrySwing();
                if (pendingHit && Time.time >= hitAt)
                    ResolveSwing();
            }

            runner.flipX = facing < 0;
            bool airborne = Time.time > coyoteUntil;
            pose?.Animate(airborne && fight.Active, fight.Active && Mathf.Abs(movement) > .1f,
                Time.time < flashUntil, Time.time < swingUntil, fight.State == ArenaFight.Phase.Victory);
            if (airborne && fight.Active)
                runner.sprite = runFrames[2];
            else if (fight.Active && Mathf.Abs(movement) > 0.1f)
            {
                frame += Time.deltaTime * 14f * fight.Loadout.SpeedMultiplier;
                runner.sprite = runFrames[(int)frame % runFrames.Length];
            }
            else
                runner.sprite = idle;

            runner.color = Time.time < flashUntil ? new Color(1f, 0.55f, 0.52f) : Color.white;
            shield.enabled = health.ShieldRemaining > 0 && (fight.State is ArenaFight.Phase.Introduction or ArenaFight.Phase.Fighting);
            if (shield.enabled)
                shield.color = new Color(0.35f, 0.96f, 1f, 0.72f + 0.18f * Mathf.Sin(Time.time * 12f));
        }

        private void FixedUpdate()
        {
            int count = body.GetContacts(contacts);
            for (int i = 0; i < count; i++)
            {
                if (contacts[i].normal.y < 0.58f)
                    continue;
                coyoteUntil = Time.time + 0.10f;
                break;
            }

            var velocity = body.linearVelocity;
            velocity.x = fight.Active ? movement * runSpeed * fight.Loadout.SpeedMultiplier + knockback : 0;
            knockback = Mathf.MoveTowards(knockback, 0, Time.fixedDeltaTime * 23f);
            if (fight.Active && jumpUntil > Time.time && coyoteUntil > Time.time && velocity.y <= 0.1f)
            {
                velocity.y = jumpSpeed;
                jumpUntil = coyoteUntil = 0;
            }
            body.linearVelocity = velocity;
            float clampedX = fight.ClampX(body.position.x, 0.42f);
            if (clampedX != body.position.x)
                body.position = new Vector2(clampedX, body.position.y);
        }

        private bool PointerHitsUI(Vector2 position)
        {
            if (EventSystem.current == null)
                return false;
            uiHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, uiHits);
            foreach (var hit in uiHits)
                if (hit.module is GraphicRaycaster)
                    return true;
            return false;
        }

        private void TrySwing()
        {
            if (!fight.Active || Time.time < cooldownUntil)
                return;
            var progress = fight.Loadout.Progress;
            var item = progress.Weapon;
            if (item == null && progress.OwnsWeapon)
                return;

            swingWeapon = item;
            swingFacing = facing;
            swingRange = item != null ? item.attackRange : fallbackRange;
            swingDamage = Mathf.RoundToInt((item != null ? item.WeaponDamage : fallbackDamage) * fight.Loadout.DamageMultiplier);
            hitAt = Time.time + swingWindup;
            swingUntil = Time.time + Mathf.Max(swingDuration, swingWindup);
            cooldownUntil = Time.time + Mathf.Max(swingUntil - Time.time, item != null ? item.attackCooldown : fallbackCooldown);
            pendingHit = true;
            fight.Effects.Play(ArenaEffects.Cue.Swing);
        }

        private void ResolveSwing()
        {
            pendingHit = false;
            Vector2 origin = hurtbox.bounds.center;
            float start = origin.x - 0.24f * swingFacing;
            float end = origin.x + swingFacing * swingRange;
            var area = new Rect(Mathf.Min(start, end), origin.y - hitHeight * 0.5f, Mathf.Abs(end - start), hitHeight);
            fight.Effects.Slash(area.center, swingFacing, area.width);
            fight.StrikeBoss(area, swingDamage, origin);
        }

        private void LateUpdate()
        {
            bool swinging = Time.time < swingUntil;
            var item = swinging ? swingWeapon : fight.Loadout.Progress.Weapon;
            weapon.enabled = item != null && item.icon != null;
            if (!weapon.enabled)
                return;

            weapon.sprite = item.icon;
            weapon.flipX = facing < 0;
            int frameIndex = Array.IndexOf(runFrames, runner.sprite);
            Vector2 hand = frameIndex >= 0 && frameIndex < runHands.Length ? runHands[frameIndex] : idleHand;
            Bounds actorArt = runner.sprite.bounds;
            Bounds heldArt = item.icon.bounds;
            Vector2 handPoint = actorArt.min + Vector3.Scale(actorArt.size, hand);
            Vector2 grip = heldArt.min + Vector3.Scale(heldArt.size, item.weaponGrip);
            float scale = actorArt.size.y * item.heldSize / Mathf.Max(heldArt.size.x, heldArt.size.y);
            float angle = 0;
            if (swinging)
            {
                float windup = 1 - (hitAt - Time.time) / swingWindup;
                float follow = (Time.time - hitAt) / Mathf.Max(.001f, swingUntil - hitAt);
                // Sweep through horizontal on the same tick as ResolveSwing.
                angle = windup < .5f ? Mathf.SmoothStep(0, 68, windup * 2)
                    : windup < 1 ? Mathf.Lerp(68, 0, Mathf.Pow(windup * 2 - 1, 2))
                    : follow < .32f ? -64 * (1 - Mathf.Pow(1 - follow / .32f, 2))
                    : Mathf.SmoothStep(-64, 0, (follow - .32f) / .68f);
            }
            Quaternion rotation = Quaternion.Euler(0, 0, angle * facing);
            Vector2 offset = rotation * new Vector2(facing * grip.x * scale, grip.y * scale);
            weapon.transform.localPosition = new Vector2(handPoint.x * facing, handPoint.y) - offset;
            weapon.transform.localRotation = rotation;
            weapon.transform.localScale = Vector3.one * scale;
        }

        public void OnHit(float push)
        {
            flashUntil = Time.time + 0.24f;
            knockback = push;
        }

        public void Respawn()
        {
            health.Revive();
            body.position = spawn;
            body.linearVelocity = Vector2.zero;
            knockback = 0;
            pendingHit = false;
            swingUntil = 0;
            Physics2D.SyncTransforms();
            fight.Effects.Burst(hurtbox.bounds.center, Color.cyan);
        }

        public void CancelSwing()
        {
            pendingHit = false;
            swingUntil = 0;
        }

        private void OnDisable()
        {
            // The victory cinematic takes ownership of the artwork.
            if (pose != null) pose.CinematicPosition = true;
        }

        public void EndFight()
        {
            if (fight.State == ArenaFight.Phase.Victory)
                pose?.Animate(false, false, false, false, true);
            pendingHit = false;
            swingUntil = 0;
            body.linearVelocity = Vector2.zero;
        }
    }
}
