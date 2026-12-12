using UnityEngine;
using UnityEngine.UI;

namespace OceanEscape
{
    [RequireComponent(typeof(BeachRun))]
    public sealed class PalmTrail : MonoBehaviour
    {
        public Vector2[] profile;
        public Camera view;
        public Transform skyline;
        public Transform islands;
        public Transform surf;
        public Seagull gull;
        [Tooltip("One encounter per marker. Leave a flat approach on either side.")]
        public float[] encounters = {24,76,122,188,216};
        [Min(5)] public float warningDistance = 11;
        [Min(.5f)] public float minimumInterval = 2.5f;
        public float SkyY { get; private set; }

        BeachRun run;
        int next;
        float last = -100, learned = -1;
        CanvasGroup hint;
        Seagull incoming;

        void Awake()
        {
            run = GetComponent<BeachRun>();
            SkyY = skyline.position.y;
        }

        public float Height(float x)
        {
            for (int i = 1; i < profile.Length; i++)
            {
                Vector2 a = profile[i-1], b = profile[i];
                if (x <= b.x) return Mathf.Lerp(a.y, b.y, Mathf.InverseLerp(a.x,b.x,x));
            }
            return profile[^1].y;
        }

        void LateUpdate()
        {
            Vector3 p = view.transform.position;
            islands.position = new Vector3(p.x * .72f, p.y * .84f, 0);
            surf.position = new Vector3(p.x * .48f, p.y * .78f, 0);
        }

        void FixedUpdate()
        {
            if (!run.Running || next >= encounters.Length) return;
            float target = encounters[next];
            float distance = target - transform.position.x;
            if (distance > warningDistance) return;
            if (distance < 4) { next++; return; }
            if (Time.time - last < minimumInterval) return;
            last = Time.time;
            next++;
            float edge = view.transform.position.x + view.orthographicSize * view.aspect + .8f;
            float start = Mathf.Max(edge, transform.position.x + 8);
            float travelTime = distance / BeachRun.MaxRunSpeed;
            // Keep the crossing on the marked flat, including on ultrawide displays.
            float wait = Mathf.Max(0, travelTime - (start - target) / gull.speed);
            start = Mathf.Max(start, target + gull.speed * (travelTime - wait));
            incoming = Instantiate(gull, new Vector3(start, Height(target) + gull.height, 0), Quaternion.identity);
            incoming.Launch(this, wait);
        }

        public void Hint(Text label, float x, bool duck)
        {
            if (!hint)
            {
                if (!label.transform.parent.TryGetComponent(out hint))
                    hint = label.transform.parent.gameObject.AddComponent<CanvasGroup>();
            }
            if (duck && x > 8 && learned < 0) learned = Time.time;
            // Wait until the preceding jump is clear before showing the duck cue.
            bool warning = incoming && incoming.transform.position.x > x &&
                incoming.transform.position.x - x < 7.5f;
            label.text = warning ? "Seagull!   Hold S or CTRL to duck!" :
                x < 5 ? "PALM TRAIL     Move A / D     Jump Space" :
                x < 30 ? "Hold S or CTRL to duck!" : "Gold arrows: jump     Blue arrows: duck";
            float opacity = warning || x < 30 && (learned < 0 || Time.time < learned + .6f)
                || x >= 30 && x < 37 ? 1 : 0;
            hint.alpha = Mathf.MoveTowards(hint.alpha, opacity, Time.deltaTime * 4);
        }
    }
}
