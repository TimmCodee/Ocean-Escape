using UnityEngine;

namespace OceanEscape
{
    // Decorative animation only. These birds never participate in combat.
    public sealed class LagoonMotion : MonoBehaviour
    {
        public SpriteRenderer[] falls, birds;
        public Sprite[] wings;
        public Sprite glint;
        public Transform[] flowers;
        [Min(.1f)] public float current = 1.25f;
        [Min(.1f)] public float flight = 2.4f;
        Transform[] streaks;
        Vector3[] start;
        const int PerFall = 13;

        void Awake()
        {
            var route = LevelRoute.ForScene(gameObject.scene.name);
            foreach (var plant in flowers)
                plant.GetComponent<SpriteRenderer>().sprite = route.foliage;
            start = new Vector3[birds.Length];
            for (int i = 0; i < birds.Length; i++) start[i] = birds[i].transform.position;
            streaks = new Transform[falls.Length * PerFall];
            for (int i = 0; i < streaks.Length; i++)
            {
                var cascade = falls[i / PerFall];
                cascade.sprite = route.waterfall;
                var r = new GameObject("Falling spray").AddComponent<SpriteRenderer>();
                r.sprite = glint;
                r.sortingOrder = cascade.sortingOrder + 1;
                streaks[i] = r.transform;
                r.transform.SetParent(cascade.transform, false);
                r.transform.localScale = new Vector3(.045f, .32f + .1f * (i % 4), 1) / glint.bounds.size.x;
                r.color = new Color(1,1,1,.64f);
            }
        }

        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < streaks.Length; i++)
                streaks[i].localPosition = new Vector3(-1.39f + .23f * (i % PerFall),
                    2.82f - 5.57f * Mathf.Repeat(t * current + i * .38197f, 1), 0);
            for (int i = 0; i < birds.Length; i++)
            {
                float phase = t * flight * (1 + i * .12f);
                var bird = birds[i];
                bird.transform.position = new Vector3(30 - Mathf.Repeat(30 - start[i].x + phase, 60),
                    start[i].y + .4f * Mathf.Sin(phase * .63f + i), 0);
                bird.sprite = wings[Mathf.RoundToInt(Mathf.PingPong(phase * 2 + i, 1) * (wings.Length - 1))];
            }
        }
    }
}
