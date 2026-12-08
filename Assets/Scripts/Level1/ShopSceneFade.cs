using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OceanEscape
{
    internal sealed class ShopSceneFade : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(17, 47, 51, 255);

        internal static void Play()
        {
            var overlay = new GameObject("Shop Scene Fade", typeof(RectTransform), typeof(Canvas));
            DontDestroyOnLoad(overlay);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;

            var image = new GameObject("Fade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            RectTransform rect = image.rectTransform;
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            image.raycastTarget = false;
            overlay.AddComponent<ShopSceneFade>().StartCoroutine(CrossIntoShop(image));
        }

        private static IEnumerator CrossIntoShop(Image image)
        {
            yield return Fade(image, 0f, 1f, 0.62f);
            yield return SceneManager.LoadSceneAsync(PlayerProgression.ShopScene);
            yield return Fade(image, 1f, 0f, 0.55f);
            Destroy(image.canvas.gameObject);
        }

        private static IEnumerator Fade(Image image, float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                var color = Ink;
                color.a = Mathf.SmoothStep(from, to, elapsed / duration);
                image.color = color;
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            var endColor = Ink;
            endColor.a = to;
            image.color = endColor;
        }
    }
}
