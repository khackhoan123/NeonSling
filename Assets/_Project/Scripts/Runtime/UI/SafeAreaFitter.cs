using UnityEngine;

namespace NeonSling.Runtime.UI
{
    /// <summary>
    /// Fits a RectTransform inside Screen.safeArea to protect HUD and controls
    /// from iOS Dynamic Island / notches and Android navigation gesture bars.
    /// Zero-GC in Update: only writes anchors when screen dimensions or safeArea change.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        [SerializeField] private bool _applyTop = true;
        [SerializeField] private bool _applyBottom = true;
        [SerializeField] private bool _applyLeft = true;
        [SerializeField] private bool _applyRight = true;

        private RectTransform _rectTransform;
        private Rect _lastSafeArea = Rect.zero;
        private int _lastScreenWidth = -1;
        private int _lastScreenHeight = -1;
        private ScreenOrientation _lastOrientation = ScreenOrientation.AutoRotation;

        private void Awake()
        {
            _rectTransform = (RectTransform)transform;
            ApplySafeAreaIfChanged();
        }

        private void OnEnable()
        {
            if (_rectTransform == null)
            {
                _rectTransform = (RectTransform)transform;
            }
            ApplySafeAreaIfChanged();
        }

        private void Update()
        {
            ApplySafeAreaIfChanged();
        }

        public void ApplySafeAreaIfChanged()
        {
            if (_rectTransform == null) return;

            int width = Screen.width;
            int height = Screen.height;
            if (width <= 0 || height <= 0) return;

            Rect safeArea = Screen.safeArea;
            ScreenOrientation orientation = Screen.orientation;

            if (safeArea == _lastSafeArea &&
                width == _lastScreenWidth &&
                height == _lastScreenHeight &&
                orientation == _lastOrientation)
            {
                return;
            }

            _lastSafeArea = safeArea;
            _lastScreenWidth = width;
            _lastScreenHeight = height;
            _lastOrientation = orientation;

            Vector2 anchorMin = safeArea.position;
            Vector2 anchorMax = safeArea.position + safeArea.size;

            anchorMin.x = _applyLeft ? Mathf.Clamp01(anchorMin.x / width) : 0f;
            anchorMin.y = _applyBottom ? Mathf.Clamp01(anchorMin.y / height) : 0f;
            anchorMax.x = _applyRight ? Mathf.Clamp01(anchorMax.x / width) : 1f;
            anchorMax.y = _applyTop ? Mathf.Clamp01(anchorMax.y / height) : 1f;

            _rectTransform.anchorMin = anchorMin;
            _rectTransform.anchorMax = anchorMax;
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }
    }
}
