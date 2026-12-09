using UnityEngine;
using UnityEngine.UI;

namespace OceanEscape
{
    public sealed class ArenaEffects : MonoBehaviour
    {
        public enum Cue { Swing, Hit, Warn, Claw, Slam, Heal, Shield, Victory, Defeat }

        [SerializeField] private Camera arenaCamera;
        [SerializeField] private RectTransform overlay;
        [SerializeField] private Font font;
        [SerializeField] private Sprite swipeArt;
        [SerializeField] private Sprite burstArt;
        [SerializeField] private AudioSource speaker;
        [SerializeField] private AudioClip[] sounds;
        [SerializeField, Min(0.1f)] private float cameraSize = 7.3f;
        [SerializeField, Min(0.1f)] private float cameraHalfWidth = 13.4f;

        private Vector3 restPosition;
        private float shake;

        private void Awake() => restPosition = arenaCamera.transform.localPosition;

        private void LateUpdate()
        {
            arenaCamera.orthographicSize = Mathf.Max(cameraSize, cameraHalfWidth / arenaCamera.aspect);
            Vector2 offset = new Vector2(Mathf.Sin(Time.time * 98f), Mathf.Sin(Time.time * 131f)) * shake;
            arenaCamera.transform.localPosition = restPosition + (Vector3)offset;
            shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * .77f);
        }

        public void Shake(float strength) => shake = Mathf.Max(shake, strength);

        public void Play(Cue cue)
        {
            int index = (int)cue;
            if (index < sounds.Length && sounds[index] != null)
                speaker.PlayOneShot(sounds[index]);
        }

        public void Slash(Vector2 center, int facing, float width)
        {
            var sprite = Spawn("Weapon swipe", swipeArt, center, new Color(1f, .92f, .59f), .22f);
            sprite.flipX = facing < 0;
            sprite.transform.localScale = new Vector3(width, 1.15f, 1f);
        }

        public void ClawSwipe(Vector2 center, int facing, float width, bool strong)
        {
            var first = Spawn("Claw swipe", swipeArt, center, new Color(1f, .52f, .34f), .27f);
            first.flipX = facing < 0;
            first.transform.localScale = new Vector3(width, strong ? 1.65f : 1.25f, 1f);
            if (!strong)
                return;
            var second = Spawn("Second claw swipe", swipeArt, center + new Vector2(.28f * facing, .34f),
                new Color(1f, .80f, .48f), .30f);
            second.flipX = facing < 0;
            second.flipY = true;
            second.transform.localScale = new Vector3(width * .86f, 1.35f, 1f);
        }

        public void Burst(Vector2 center, Color color)
        {
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3f + .3f;
                Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
                var sprite = Spawn("Hit spark", burstArt, center + direction * .16f, color, .30f);
                sprite.transform.localScale = Vector3.one * .23f;
                sprite.GetComponent<ArenaTransient>().Velocity = direction * (2.4f + .32f * i);
            }
        }

        private SpriteRenderer Spawn(string name, Sprite art, Vector2 center, Color color, float lifetime)
        {
            var go = new GameObject(name, typeof(SpriteRenderer), typeof(ArenaTransient));
            go.transform.position = center;
            var sprite = go.GetComponent<SpriteRenderer>();
            sprite.sprite = art;
            sprite.sortingOrder = 18;
            sprite.color = color;
            go.GetComponent<ArenaTransient>().Configure(sprite, lifetime);
            return sprite;
        }

        public void Number(Vector2 world, string value, Color color)
        {
            var go = new GameObject("Combat number", typeof(RectTransform), typeof(Text), typeof(Outline), typeof(ArenaTransient));
            var rect = (RectTransform)go.transform;
            rect.SetParent(overlay, false);
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.sizeDelta = new Vector2(180, 44);
            var screen = arenaCamera.WorldToScreenPoint(world + Vector2.up * .55f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, screen, null, out Vector2 position);
            rect.anchoredPosition = position - overlay.rect.min;
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontStyle = FontStyle.Bold;
            text.fontSize = 29;
            text.alignment = TextAnchor.MiddleCenter;
            text.text = value;
            text.color = color;
            text.raycastTarget = false;
            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(.07f, .17f, .20f, .95f);
            outline.effectDistance = new Vector2(2, -2);
            var motion = go.GetComponent<ArenaTransient>();
            motion.Configure(text, .75f);
            motion.Velocity = Vector2.up * 65f;
        }
    }
}
