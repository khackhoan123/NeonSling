using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NeonSling.Runtime.UI
{
    /// <summary>
    /// Thumb-zone Power Meter shown during AimingState:
    /// - Rounded 9-slice bar track & glossy fill
    /// - Glowing PERFECT zone highlight + needle pip
    /// - Smooth pulsing "TAP TO FIRE!" arcade prompt
    /// </summary>
    public sealed class PowerMeterView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Image _fillImage;
        [SerializeField] private RectTransform _perfectZoneRect;
        [SerializeField] private Image _perfectGlowImage;
        [SerializeField] private RectTransform _needleRect;
        [SerializeField] private TMP_Text _promptText;

        private static readonly Color NormalFillColor = new Color(0.145f, 0.588f, 0.98f, 1f);    // Electric Cyan-Blue
        private static readonly Color PerfectFillColor = new Color(0.133f, 0.773f, 0.369f, 1f);  // MASTER #22C55E Score Green
        private static readonly Color PerfectIdleGlow = new Color(0.133f, 0.773f, 0.369f, 0.45f);
        private static readonly Color PerfectHitGlow = new Color(0.98f, 0.80f, 0.08f, 0.95f);    // Vibrant Gold-Green flash

        private bool _visible;
        private bool _isPerfect;

        public void SetVisible(bool visible)
        {
            _visible = visible;
            if (_root != null)
            {
                _root.SetActive(visible);
            }
            else
            {
                gameObject.SetActive(visible);
            }
        }

        public void SetPower(float value01, bool isPerfect)
        {
            float clamped = Mathf.Clamp01(value01);
            _isPerfect = isPerfect;

            if (_fillImage != null)
            {
                _fillImage.fillAmount = clamped;
                _fillImage.color = isPerfect ? PerfectFillColor : NormalFillColor;
            }

            if (_needleRect != null)
            {
                _needleRect.anchorMin = new Vector2(clamped, 0.5f);
                _needleRect.anchorMax = new Vector2(clamped, 0.5f);
                _needleRect.anchoredPosition = Vector2.zero;
            }

            if (_perfectGlowImage != null)
            {
                _perfectGlowImage.color = isPerfect ? PerfectHitGlow : PerfectIdleGlow;
            }
        }

        public void SetPerfectWindow(float min01, float max01)
        {
            if (_perfectZoneRect == null) return;
            _perfectZoneRect.anchorMin = new Vector2(Mathf.Clamp01(min01), 0f);
            _perfectZoneRect.anchorMax = new Vector2(Mathf.Clamp01(max01), 1f);
            _perfectZoneRect.offsetMin = Vector2.zero;
            _perfectZoneRect.offsetMax = Vector2.zero;
        }

        public void SetPrompt(string text)
        {
            if (_promptText != null)
            {
                _promptText.text = text;
            }
        }

        private void Update()
        {
            if (!_visible) return;

            float t = Time.unscaledTime;
            if (_promptText != null)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(t * 6.5f);
                Color c = _promptText.color;
                c.a = Mathf.Lerp(0.55f, 1f, wave);
                _promptText.color = c;

                float scale = Mathf.Lerp(0.97f, 1.05f, wave);
                _promptText.rectTransform.localScale = new Vector3(scale, scale, 1f);
            }

            if (_perfectZoneRect != null && _isPerfect)
            {
                float pulse = 1f + Mathf.Sin(t * 18f) * 0.04f;
                _perfectZoneRect.localScale = new Vector3(1f, pulse, 1f);
            }
            else if (_perfectZoneRect != null)
            {
                _perfectZoneRect.localScale = Vector3.one;
            }
        }
    }
}
