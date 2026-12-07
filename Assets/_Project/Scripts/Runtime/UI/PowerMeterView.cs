using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NeonSling.Runtime.UI
{
    public sealed class PowerMeterView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Image _fillImage;
        [SerializeField] private RectTransform _perfectZoneRect;
        [SerializeField] private TMP_Text _promptText;

        public void SetVisible(bool visible)
        {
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
            if (_fillImage != null)
            {
                _fillImage.fillAmount = Mathf.Clamp01(value01);
                _fillImage.color = isPerfect
                    ? new Color(0.2f, 1f, 0.75f, 1f)
                    : new Color(0.15f, 0.75f, 1f, 1f);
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
    }
}
