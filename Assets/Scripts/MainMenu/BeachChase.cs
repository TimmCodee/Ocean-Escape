using UnityEngine;
using UnityEngine.UI;

namespace OceanEscape
{
    public sealed class BeachChase : MonoBehaviour
    {
        [SerializeField] private Image runner;
        [SerializeField] private Image crab;
        [SerializeField] private Sprite[] runFrames;
        [SerializeField] private Sprite[] crabFrames;
        [SerializeField] private RectTransform runnerShadow;
        [SerializeField] private RectTransform crabShadow;
        [SerializeField] private Image shoreFoam;
        [SerializeField] private Image[] sandPuffs;

        private Vector2 runnerStart;
        private Vector2 crabStart;
        private Vector2 runnerShadowStart;
        private Vector2 crabShadowStart;
        private Vector2 foamStart;
        private Vector2[] puffStarts;

        private void Awake()
        {
            runnerStart = runner.rectTransform.anchoredPosition;
            crabStart = crab.rectTransform.anchoredPosition;
            if (runnerShadow != null) runnerShadowStart = runnerShadow.anchoredPosition;
            if (crabShadow != null) crabShadowStart = crabShadow.anchoredPosition;
            if (shoreFoam != null) foamStart = shoreFoam.rectTransform.anchoredPosition;

            if (sandPuffs == null)
                return;

            puffStarts = new Vector2[sandPuffs.Length];
            for (int i = 0; i < sandPuffs.Length; i++)
                puffStarts[i] = sandPuffs[i].rectTransform.anchoredPosition;
        }

        private void Update()
        {
            float time = Time.unscaledTime;
            float drift = Mathf.Sin(time * 1.65f);
            float lunge = Mathf.Pow((1f + Mathf.Sin(time * 3.3f)) * 0.5f, 4f);
            int runFrame = Mathf.FloorToInt(time * 12f);
            float stride = (time * 12f) / runFrames.Length;
            float runnerX = drift * 29f + lunge * 14f;
            float crabX = drift * 16f + lunge * 67f;

            runner.rectTransform.anchoredPosition = runnerStart + new Vector2(runnerX, 9f + Mathf.Cos(stride * 4f * Mathf.PI) * 9f);
            crab.rectTransform.anchoredPosition = crabStart + new Vector2(crabX, Mathf.Abs(Mathf.Sin(time * 14f)) * 10f);
            crab.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -lunge * 6f);
            runner.sprite = runFrames[runFrame % runFrames.Length];
            crab.sprite = crabFrames[Mathf.FloorToInt(time * 10f) % crabFrames.Length];

            if (runnerShadow != null) runnerShadow.anchoredPosition = runnerShadowStart + Vector2.right * runnerX;
            if (crabShadow != null) crabShadow.anchoredPosition = crabShadowStart + Vector2.right * crabX;
            AnimateBeach(time);
        }

        private void AnimateBeach(float time)
        {
            if (shoreFoam != null)
            {
                float tide = Mathf.Sin(time * 1.35f);
                shoreFoam.rectTransform.anchoredPosition = foamStart + new Vector2(tide * 18f, tide * 11f);
                Color foamColor = shoreFoam.color;
                foamColor.a = 0.48f + tide * 0.18f;
                shoreFoam.color = foamColor;
            }

            if (puffStarts == null)
                return;

            for (int i = 0; i < puffStarts.Length; i++)
            {
                float age = Mathf.Repeat(time * 1.4f + (float)i / puffStarts.Length, 1f);
                Image puff = sandPuffs[i];
                puff.rectTransform.anchoredPosition = puffStarts[i] + new Vector2(-72f, 33f) * age;
                puff.rectTransform.localScale = Vector3.one * Mathf.Lerp(.65f, 1.35f, age);
                Color color = puff.color;
                color.a = Mathf.Sin(age * Mathf.PI) * .75f;
                puff.color = color;
            }
        }
    }
}
