using UnityEngine;

namespace OceanEscape
{
    public sealed class BeachShell : MonoBehaviour
    {
        [SerializeField] private Transform artwork;
        private Vector3 artworkStart;
        private float collectedAt = -1f;

        private readonly System.Collections.Generic.List<(Transform part, Vector3 size)> glints = new();

        private void Awake()
        {
            artworkStart = artwork.localPosition;
            foreach (Transform child in artwork)
                if (child.name == "Glint")
                    glints.Add((child, child.localScale));
        }

        private void Update()
        {
            if (collectedAt < 0f)
            {
                float pulse = Mathf.Pow(Mathf.Max(0, Mathf.Sin(Time.time * 3f + transform.position.x)), 8);
                foreach (var glint in glints)
                    glint.part.localScale = glint.size * (.45f + pulse * 1.15f);
                float bob = Mathf.Sin(Time.time * 4f + transform.position.x) * 0.065f;
                artwork.localPosition = artworkStart + Vector3.up * bob;
                return;
            }

            float progress = (Time.time - collectedAt) / 0.28f;
            artwork.localPosition = artworkStart + Vector3.up * (progress * 0.55f);
            artwork.localScale = Vector3.one * Mathf.Lerp(1.35f, 0f, progress);
            if (progress >= 1f)
                gameObject.SetActive(false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collectedAt >= 0f || other.attachedRigidbody == null ||
                !other.attachedRigidbody.TryGetComponent(out BeachRun beachRun) || !beachRun.CollectShell())
                return;

            collectedAt = Time.time;
        }
    }
}
