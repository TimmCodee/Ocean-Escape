using UnityEngine;

namespace OceanEscape
{
    [ExecuteAlways]
    public sealed class MenuComposition : MonoBehaviour
    {
        [SerializeField] private RectTransform composition;

        private void OnEnable() => Fit();
        private void OnRectTransformDimensionsChange() => Fit();

        private void Fit()
        {
            if (composition == null)
                return;

            var layout = (RectTransform)transform;
            composition.localScale = Vector3.one * (layout.rect.width / composition.rect.width);
        }
    }
}
