using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OceanEscape
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class BeachRun : MonoBehaviour
    {
        private const float MaxRunSpeed = 6.6f;
        private const float ShopBrake = 5f;
        private const float CrabBrake = 10f;
        private const float ArrivalHold = 0.45f;

        [SerializeField] private Camera followCamera;
        [SerializeField] private SpriteRenderer beach;
        [SerializeField] private SpriteRenderer runner;
        [SerializeField] private SpriteRenderer crab;
        [SerializeField] private Sprite[] runFrames;
        [SerializeField] private Sprite[] crabFrames;
        [SerializeField] private Transform chaseStart;
        [SerializeField, Min(0f)] private float baseCrabAcceleration = 48f;
        [SerializeField] private Transform finish;
        [SerializeField] private Transform shopStop;
        [SerializeField] private Sprite shopIdle;
        [SerializeField] private Text shellCount;
        [SerializeField] private Text instruction;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultTitle;
        [SerializeField] private Text resultDetail;
        [SerializeField] private int totalShells;

        private readonly ContactPoint2D[] contacts = new ContactPoint2D[8];
        private readonly RaycastHit2D[] terrainHits = new RaycastHit2D[1];
        private Rigidbody2D body;
        private ContactFilter2D terrainFilter;
        private Vector3 beachScale;
        private Vector3 runnerScale;
        private float move;
        private float jumpBuffer;
        private float coyoteTime;
        private float runAnimation;
        private float chaseAnimation;
        private float crabSpeed;
        private float crabSpeedLimit;
        private float crabAcceleration;
        private float courseCameraHeight;
        private float courseCameraSize;
        private float arrivalTime;
        private int shells;
        private bool grounded;
        private bool chasing;
        private bool finished;
        private bool approachingShop;
        private bool loadingShop;

        private void Awake()
        {
            PlayerProgression.BeginRun();
            body = GetComponent<Rigidbody2D>();
            var settings = DifficultyManager.Instance.Current;
            crabSpeedLimit = MaxRunSpeed * settings.CrabSpeedMultiplier;
            crabAcceleration = baseCrabAcceleration * settings.CrabAccelerationMultiplier;
            Vector3 crabSpawn = crab.transform.position;
            crabSpawn.x = body.position.x + (crabSpawn.x - body.position.x) * settings.InitialChaseDistanceMultiplier;
            crab.transform.position = crabSpawn;

            terrainFilter.SetLayerMask(Physics2D.DefaultRaycastLayers);
            terrainFilter.useTriggers = false;
            beachScale = beach.transform.localScale;
            runnerScale = runner.transform.localScale;
            courseCameraHeight = followCamera.transform.position.y;
            courseCameraSize = followCamera.orthographicSize;
            shellCount.text = $"0 / {totalShells}";
        }

        private void Update()
        {
            if (approachingShop)
            {
                AnimateRunner(1f, 14f * Mathf.Abs(body.linearVelocity.x) / MaxRunSpeed);
                if (grounded && arrivalTime > 0f && shopIdle != null)
                {
                    runner.sprite = shopIdle;
                    runner.transform.localScale = new Vector3(runnerScale.x,
                        runnerScale.y * (1f + 0.012f * Mathf.Sin(arrivalTime * 7f)), runnerScale.z);
                }
                return;
            }

            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            if (keyboard?.escapeKey.wasPressedThisFrame == true || pad?.selectButton.wasPressedThisFrame == true)
            {
                SceneManager.LoadScene("MainMenu");
                return;
            }

            if (keyboard?.rKey.wasPressedThisFrame == true || pad?.startButton.wasPressedThisFrame == true)
            {
                SceneManager.LoadScene(gameObject.scene.name);
                return;
            }

            if (finished)
                return;

            bool left = keyboard != null && (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed);
            bool right = keyboard != null && (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed);
            move = (right ? 1f : 0f) - (left ? 1f : 0f);
            if (pad != null && move == 0f)
            {
                move = pad.dpad.x.ReadValue();
                if (Mathf.Abs(move) < 0.1f)
                    move = pad.leftStick.x.ReadValue();
            }

            if (keyboard?.spaceKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true)
                jumpBuffer = 0.13f;

            float x = body.position.x;
            instruction.text = x < chaseStart.position.x ? "MOVE   A / D  or  arrows     •     JUMP   Space"
                : x < 17f ? "Jump over the driftwood"
                : x < 25f ? "Follow the shells over the tide pool"
                : "Reach the checkered flag";

            AnimateRunner(move, 14f);
        }

        private void AnimateRunner(float facing, float framesPerSecond)
        {
            if (!grounded)
                runner.sprite = runFrames[2];
            else if (Mathf.Abs(body.linearVelocity.x) > 0.2f)
            {
                runAnimation += Time.deltaTime * framesPerSecond;
                runner.sprite = runFrames[(int)runAnimation % runFrames.Length];
            }
            else
                runner.sprite = runFrames[0];

            if (Mathf.Abs(facing) > 0.1f)
                runner.flipX = facing < 0f;
        }

        private void FixedUpdate()
        {
            if (approachingShop)
            {
                AdvanceShopApproach();
                return;
            }
            if (finished)
                return;

            grounded = HasFloorContact();
            if (body.position.y < -2.35f)
            {
                EndRun("You landed in the tide pool.");
                return;
            }
            if (body.position.x >= finish.position.x)
            {
                BeginShopApproach();
                return;
            }

            coyoteTime = grounded ? 0.10f : Mathf.Max(0f, coyoteTime - Time.fixedDeltaTime);
            Vector2 velocity = body.linearVelocity;
            velocity.x = move * MaxRunSpeed;
            if (jumpBuffer > 0f && coyoteTime > 0f)
            {
                velocity.y = 8.8f;
                jumpBuffer = 0f;
                coyoteTime = 0f;
            }
            jumpBuffer = Mathf.Max(0f, jumpBuffer - Time.fixedDeltaTime);
            body.linearVelocity = velocity;

            if (chasing || body.position.x >= chaseStart.position.x)
                AdvanceCrab();
        }

        private bool HasFloorContact()
        {
            int count = body.GetContacts(contacts);
            for (int i = 0; i < count; i++)
                if (contacts[i].normal.y > 0.55f)
                    return true;
            return false;
        }

        private void AdvanceCrab()
        {
            if (!chasing)
                Soundtrack.BeginChase(DifficultyManager.Instance.Current.Level == DifficultyLevel.Extreme);
            chasing = true;
            Vector3 position = crab.transform.position;
            crabSpeed = Mathf.MoveTowards(crabSpeed, crabSpeedLimit, crabAcceleration * Time.fixedDeltaTime);
            position.x = Mathf.MoveTowards(position.x, body.position.x, crabSpeed * Time.fixedDeltaTime);
            MoveCrab(position, 12f);
            position = crab.transform.position;

            if (Mathf.Abs(position.x - body.position.x) < 0.75f &&
                Mathf.Abs(position.y - body.position.y) < 0.72f)
                EndRun("The crab caught up.");
        }

        private void MoveCrab(Vector3 position, float framesPerSecond)
        {
            int hits = Physics2D.Raycast(new Vector2(position.x, 4f), Vector2.down, terrainFilter, terrainHits, 5f);
            if (hits > 0)
                position.y = Mathf.MoveTowards(position.y, terrainHits[0].point.y + 0.48f, 4f * Time.fixedDeltaTime);
            chaseAnimation += Time.fixedDeltaTime * framesPerSecond;
            crab.sprite = crabFrames[(int)chaseAnimation % crabFrames.Length];
            crab.transform.position = position;
        }

        private void BeginShopApproach()
        {
            finished = true;
            approachingShop = true;
            jumpBuffer = 0f;
            coyoteTime = 0f;
            instruction.transform.parent.gameObject.SetActive(false);
            PlayerProgression.Current.AddShells(shells);
            if (chasing)
                Soundtrack.EndChase();
        }

        private void AdvanceShopApproach()
        {
            float step = Time.fixedDeltaTime;
            grounded = HasFloorContact();
            float remaining = Mathf.Max(0f, shopStop.position.x - body.position.x);
            float speed = Mathf.Min(MaxRunSpeed, Mathf.Sqrt(2f * ShopBrake * remaining), remaining / step);
            body.linearVelocity = new Vector2(speed, body.linearVelocity.y);

            if (crabSpeed > 0f)
            {
                Vector3 position = crab.transform.position;
                crabSpeed = Mathf.MoveTowards(crabSpeed, 0f, CrabBrake * step);
                float stopX = Mathf.Max(position.x, finish.position.x - 0.4f);
                position.x = Mathf.MoveTowards(position.x, stopX, crabSpeed * step);
                MoveCrab(position, position.x < stopX ? 12f * crabSpeed / crabSpeedLimit : 0f);
                if (position.x >= stopX)
                    crabSpeed = 0f;
            }

            if (remaining > 0.015f || !grounded)
                return;

            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            arrivalTime += step;
            if (arrivalTime >= ArrivalHold && !loadingShop)
            {
                loadingShop = true;
                ShopSceneFade.Play();
            }
        }

        private void LateUpdate()
        {
            Vector3 cameraPosition = followCamera.transform.position;
            float targetX = Mathf.Clamp(transform.position.x + 3.8f, 3.5f, finish.position.x - 1f);
            float targetY = courseCameraHeight;
            float targetSize = courseCameraSize;
            float damping = 8f;
            if (approachingShop)
            {
                float distance = transform.position.x - finish.position.x;
                float framing = Mathf.SmoothStep(0f, 1f, distance / (shopStop.position.x - finish.position.x));
                float follow = Mathf.SmoothStep(0f, 1f, distance / 3f);
                targetX = Mathf.Lerp(targetX, transform.position.x + Mathf.Lerp(3.2f, 1.65f, framing), follow);
                targetY += 0.72f * framing;
                targetSize *= Mathf.Lerp(1f, 0.82f, framing);
                damping = 4.5f;
            }
            float smoothing = 1f - Mathf.Exp(-damping * Time.deltaTime);
            cameraPosition.x = Mathf.Lerp(cameraPosition.x, targetX, smoothing);
            cameraPosition.y = Mathf.Lerp(cameraPosition.y, targetY, smoothing);
            followCamera.transform.position = cameraPosition;
            followCamera.orthographicSize = Mathf.Lerp(followCamera.orthographicSize, targetSize, smoothing);

            float offset = Mathf.Lerp(1.7f, -1.7f, Mathf.InverseLerp(3.5f, finish.position.x - 1f, cameraPosition.x));
            Vector3 beachPosition = beach.transform.position;
            beachPosition.x = cameraPosition.x + offset;
            beach.transform.position = beachPosition;
            float coverage = (followCamera.aspect * followCamera.orthographicSize * 2f + 3.4f) / beach.sprite.bounds.size.x;
            beach.transform.localScale = new Vector3(Mathf.Max(beachScale.x, coverage), beachScale.y, 1f);
        }

        internal bool CollectShell()
        {
            if (finished)
                return false;
            shells++;
            shellCount.text = $"{shells} / {totalShells}";
            return true;
        }

        internal void HitSharpCoral()
        {
            if (!finished)
                EndRun("You hit sharp coral.");
        }

        private void EndRun(string message)
        {
            if (chasing)
                Soundtrack.EndChase();
            finished = true;
            body.simulated = false;
            instruction.transform.parent.gameObject.SetActive(false);
            resultPanel.SetActive(true);
            resultTitle.text = "Try that run again";
            resultDetail.text = $"{message}\n{shells} of {totalShells} shells collected";
        }
    }
}
