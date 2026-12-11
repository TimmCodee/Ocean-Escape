using UnityEngine;
using UnityEngine.UI;

namespace OceanEscape
{
    // Bend the tail and ponytail independently across a subdivided sprite.
    public sealed class MermaidSwimGraphic : RawImage
    {
        private float time;
        private float strength;
        private float reveal;

        public void Pose(float seconds, float amplitude, float appearance)
        {
            time = seconds;
            strength = amplitude;
            reveal = appearance;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (texture == null)
                return;

            const int columns = 22;
            const int rows = 22;
            Rect bounds = GetPixelAdjustedRect();
            for (int y = 0; y <= rows; y++)
            for (int x = 0; x <= columns; x++)
            {
                float u = (float)x / columns;
                float v = (float)y / rows;
                float tail = Mathf.Pow(Mathf.Clamp01((.55f - v) / .55f), 1.5f);
                float hair = Mathf.Clamp01((.54f - u) * 2.4f) * Mathf.SmoothStep(0, 1, (v - .52f) * 4f);
                float wave = strength * (Mathf.Sin(time * 8f - u * 5f) * tail +
                    .55f * Mathf.Sin(time * 5f + u * 7f) * hair);
                Vector2 position = new(bounds.xMin + bounds.width * (u + wave * .42f),
                    bounds.yMin + bounds.height * (v + wave));
                Color tint = color;
                tint.a *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(v - .12f, v + .12f, reveal));
                mesh.AddVert(position, tint, new Vector2(u, v));
                if (x == 0 || y == 0)
                    continue;
                int index = y * (columns + 1) + x;
                mesh.AddTriangle(index - columns - 2, index - 1, index);
                mesh.AddTriangle(index - columns - 2, index, index - columns - 1);
            }
        }
    }
}
