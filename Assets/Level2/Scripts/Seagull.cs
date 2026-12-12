using UnityEngine;

namespace OceanEscape
{
    [RequireComponent(typeof(Rigidbody2D), typeof(AudioSource))]
    public sealed class Seagull : MonoBehaviour
    {
        [Min(1)] public float speed = 5;
        [Range(.99f,1.35f)] public float height = 1.13f;
        [Min(1)] public float flapRate = 3.4f;
        public Sprite[] wings;
        PalmTrail trail;
        Rigidbody2D motor;
        SpriteRenderer art;
        float launch, age;

        public void Launch(PalmTrail route, float delay)
        {
            trail = route;
            motor = GetComponent<Rigidbody2D>();
            art = GetComponent<SpriteRenderer>();
            launch = Time.time + delay;
            GetComponent<AudioSource>().Play();
        }

        void FixedUpdate()
        {
            if (!trail || transform.position.x < trail.view.transform.position.x -
                trail.view.orthographicSize * trail.view.aspect - 2)
            {
                Destroy(gameObject);
                return;
            }
            if (Time.time < launch) return;
            age += Time.fixedDeltaTime;
            float x = motor.position.x - speed * Time.fixedDeltaTime;
            motor.MovePosition(new Vector2(x, trail.Height(x) + height + .035f * Mathf.Sin(age * 8)));
            int frame = Mathf.RoundToInt(Mathf.PingPong(age * flapRate * 2, 1) * (wings.Length - 1));
            art.sprite = wings[frame];
        }

        void OnTriggerEnter2D(Collider2D other) => Check(other);
        void OnTriggerStay2D(Collider2D other) => Check(other);

        void Check(Collider2D other)
        {
            if (other.TryGetComponent(out BeachRun player)) player.HitGull();
        }
    }
}
