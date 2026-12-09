using UnityEngine;
using UnityEngine.UI;

namespace OceanEscape
{
    public sealed class ArenaTransient : MonoBehaviour
    {
        private SpriteRenderer sprite;
        private Text label;
        private Color tint;
        private float expires;
        private float lifetime;
        public Vector2 Velocity { private get; set; }

        public void Configure(SpriteRenderer renderer, float duration)
        {
            sprite = renderer;
            SetLifetime(renderer.color, duration);
        }

        public void Configure(Text text, float duration)
        {
            label = text;
            SetLifetime(text.color, duration);
        }

        private void SetLifetime(Color color, float duration)
        {
            tint = color;
            lifetime = duration;
            expires = Time.time + duration;
            Destroy(gameObject, duration);
        }

        private void Update()
        {
            float fade = Mathf.Clamp01((expires - Time.time) / lifetime);
            var color = tint;
            color.a *= fade;
            if (sprite != null)
            {
                transform.position += (Vector3)(Velocity * Time.deltaTime);
                sprite.color = color;
            }
            else if (label != null)
            {
                label.rectTransform.anchoredPosition += Velocity * Time.deltaTime;
                label.color = color;
            }
        }
    }
}
