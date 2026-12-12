using UnityEngine;

namespace OceanEscape
{
    [RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
    public sealed class RunnerPose : MonoBehaviour
    {
        [SerializeField, Min(.01f)] float blend = .045f;
        [SerializeField, Min(.04f)] float launchTime = .12f, landingTime = .15f;
        // These channels are keyed in the Runner controller.
        [SerializeField] float stretch, lean, lift;
        Animator driver;
        SpriteRenderer art;
        Vector3 scale, origin;
        string current;
        bool airborne, initialized;
        public bool CinematicPosition { get; set; }
        float transitionUntil;

        void Awake()
        {
            driver = GetComponent<Animator>();
            art = GetComponent<SpriteRenderer>();
            scale = transform.localScale;
            origin = transform.localPosition;
        }

        public void Animate(bool air, bool running, bool hurt, bool attack, bool victory, bool duck = false)
        {
            if (air != airborne && initialized)
                transitionUntil = Time.time + (air ? launchTime : landingTime);
            initialized = true;
            airborne = air;
            string next = victory ? "Victory" : hurt ? "Hurt" : attack ? "Attack" :
                duck ? (running ? "Duck Walk" : "Duck") :
                Time.time < transitionUntil ? (air ? "Jump Start" : "Land") :
                air ? "In Air" : running ? "Run" : "Idle";
            if (next == current) return;
            current = next;
            driver.CrossFadeInFixedTime("Base Layer." + next, blend, 0, 0);
        }

        void LateUpdate()
        {
            transform.localScale = Vector3.Scale(scale, new Vector3(1 - stretch * .48f, 1 + stretch, 1));
            transform.localRotation = Quaternion.Euler(0, 0, art.flipX ? -lean : lean);
            if (!CinematicPosition)
                transform.localPosition = origin + Vector3.up * lift;
        }
    }
}
