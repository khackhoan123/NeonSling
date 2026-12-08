using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonSling.Runtime.UI
{
    /// <summary>
    /// Tactile arcade 3D button press feedback (smooth unscaled-time scale & Y-sink without shifting sibling layout bounds).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TactileButtonFX : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private float _pressedScale = 0.94f;
        [SerializeField] private float _sinkOffsetY = -5f;
        [SerializeField] private float _animSpeed = 24f;
        [SerializeField] private RectTransform _visualTarget;

        private Selectable _selectable;
        private Vector3 _baseScale = Vector3.one;
        private Vector2 _baseAnchoredPos;
        private bool _isPressed;
        private bool _initialized;

        private void Awake()
        {
            _selectable = GetComponent<Selectable>();
            CaptureBaseTransform();
        }

        private void OnEnable()
        {
            CaptureBaseTransform();
            _isPressed = false;
            ApplyInstant();
        }

        private void OnDisable()
        {
            _isPressed = false;
            ApplyInstant();
        }

        private void CaptureBaseTransform()
        {
            if (_initialized) return;
            _initialized = true;

            Transform target = _visualTarget != null ? _visualTarget : transform;
            _baseScale = target.localScale;
            if (_visualTarget != null)
            {
                _baseAnchoredPos = _visualTarget.anchoredPosition;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_selectable != null && !_selectable.interactable) return;
            _isPressed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isPressed = false;
        }

        private void Update()
        {
            Transform target = _visualTarget != null ? _visualTarget : transform;
            Vector3 desiredScale = _isPressed ? _baseScale * _pressedScale : _baseScale;
            float t = 1f - Mathf.Exp(-_animSpeed * Time.unscaledDeltaTime);

            if ((target.localScale - desiredScale).sqrMagnitude > 0.00001f)
            {
                target.localScale = Vector3.Lerp(target.localScale, desiredScale, t);
            }
            else
            {
                target.localScale = desiredScale;
            }

            if (_visualTarget != null)
            {
                Vector2 desiredPos = _isPressed
                    ? new Vector2(_baseAnchoredPos.x, _baseAnchoredPos.y + _sinkOffsetY)
                    : _baseAnchoredPos;

                if ((_visualTarget.anchoredPosition - desiredPos).sqrMagnitude > 0.01f)
                {
                    _visualTarget.anchoredPosition = Vector2.Lerp(_visualTarget.anchoredPosition, desiredPos, t);
                }
                else
                {
                    _visualTarget.anchoredPosition = desiredPos;
                }
            }
        }

        private void ApplyInstant()
        {
            if (!_initialized) return;
            Transform target = _visualTarget != null ? _visualTarget : transform;
            target.localScale = _baseScale;
            if (_visualTarget != null)
            {
                _visualTarget.anchoredPosition = _baseAnchoredPos;
            }
        }
    }
}
