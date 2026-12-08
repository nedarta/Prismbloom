using UnityEngine;

namespace Prismbloom
{
    /// <summary>Fits a RectTransform to Screen.safeArea (notches, gesture bars, rounded corners).</summary>
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private Rect _last;

        private void OnEnable() => Apply();
        private void Update() => Apply();

        private void Apply()
        {
            var area = Screen.safeArea;
            if (area == _last) return;
            _last = area;
            var rt = (RectTransform)transform;
            var min = area.position;
            var max = area.position + area.size;
            rt.anchorMin = new Vector2(min.x / Screen.width, min.y / Screen.height);
            rt.anchorMax = new Vector2(max.x / Screen.width, max.y / Screen.height);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
