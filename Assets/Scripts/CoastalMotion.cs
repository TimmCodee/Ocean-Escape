using UnityEngine;

namespace OceanEscape
{
    public sealed class CoastalMotion : MonoBehaviour
    {
        public bool surf;
        [Min(0)] public float swayDegrees = 2.4f, waveHeight = .038f;
        Quaternion rest;
        Vector3 start;
        float phase;
        SpriteRenderer art;

        void Awake()
        {
            art = GetComponent<SpriteRenderer>();
            rest = transform.localRotation;
            start = transform.localPosition;
            phase = transform.position.x * .73f + rest.z;
        }

        void Update()
        {
            if (art && !art.isVisible) return;
            float t = Time.time;
            float wave = Mathf.Sin(phase + t * 1.65f) + .28f * Mathf.Sin(phase * 2 + t * 3.7f);
            if (surf)
                transform.localPosition = start + Vector3.up * (waveHeight * wave);
            else
                transform.localRotation = rest * Quaternion.Euler(0, 0, swayDegrees * wave);
        }
    }
}
