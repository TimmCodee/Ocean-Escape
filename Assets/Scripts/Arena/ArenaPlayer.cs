using UnityEngine;
using UnityEngine.InputSystem;

namespace OceanEscape
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class ArenaPlayer : MonoBehaviour
    {
        [SerializeField] private ArenaLoadout loadout;
        [SerializeField] private SpriteRenderer renderer2D;
        [SerializeField] private Sprite idle;
        [SerializeField] private Sprite[] runFrames;
        [SerializeField, Min(0.1f)] private float runSpeed = 6.6f;
        [SerializeField, Min(0.1f)] private float jumpSpeed = 9.2f;

        private readonly ContactPoint2D[] contacts = new ContactPoint2D[8];
        private Rigidbody2D body;
        private float move;
        private float jumpBuffer;
        private float coyoteTime;
        private float runFrame;
        public bool IsGrounded { get; private set; }

        private void Awake() => body = GetComponent<Rigidbody2D>();

        private void Update()
        {
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            bool left = keyboard != null && (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed);
            bool right = keyboard != null && (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed);
            move = (right ? 1f : 0f) - (left ? 1f : 0f);
            if (move == 0f && pad != null)
            {
                move = pad.dpad.x.ReadValue();
                if (Mathf.Abs(move) < 0.1f)
                    move = pad.leftStick.x.ReadValue();
            }

            if (keyboard?.spaceKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true)
                jumpBuffer = 0.13f;

            if (Mathf.Abs(move) > 0.1f)
                renderer2D.flipX = move < 0f;
            if (!IsGrounded)
                renderer2D.sprite = runFrames[2];
            else if (Mathf.Abs(body.linearVelocity.x) > 0.2f)
            {
                runFrame += Time.deltaTime * 14f * loadout.SpeedMultiplier;
                renderer2D.sprite = runFrames[(int)runFrame % runFrames.Length];
            }
            else
                renderer2D.sprite = idle;
        }

        private void FixedUpdate()
        {
            IsGrounded = HasFloorContact();
            coyoteTime = IsGrounded ? 0.10f : Mathf.Max(0f, coyoteTime - Time.fixedDeltaTime);
            var velocity = body.linearVelocity;
            velocity.x = move * runSpeed * loadout.SpeedMultiplier;
            if (jumpBuffer > 0f && coyoteTime > 0f && velocity.y <= 0f)
            {
                velocity.y = jumpSpeed;
                jumpBuffer = 0f;
                coyoteTime = 0f;
                IsGrounded = false;
            }
            jumpBuffer = Mathf.Max(0f, jumpBuffer - Time.fixedDeltaTime);
            body.linearVelocity = velocity;
        }

        private bool HasFloorContact()
        {
            int count = body.GetContacts(contacts);
            for (int i = 0; i < count; i++)
                if (contacts[i].normal.y > 0.55f)
                    return true;
            return false;
        }
    }
}
