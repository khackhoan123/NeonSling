using UnityEngine;

namespace NeonSling.Runtime.Feedback
{
    /// <summary>
    /// Expanding neon shockwave ring triggered at the striker's foot on launch.
    /// </summary>
    public sealed class ShockwaveEffect : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _ringRenderer;
        [SerializeField] private float _duration = 0.32f;
        [SerializeField] private float _maxScale = 4.2f;

        private float _elapsed;
        private bool _playing;
        private Color _baseColor;

        private void Awake()
        {
            if (_ringRenderer == null) _ringRenderer = GetComponent<SpriteRenderer>();
            if (_ringRenderer != null) _ringRenderer.enabled = false;
        }

        private void OnEnable()
        {
            GameEvents.OnBallLaunched += HandleBallLaunched;
        }

        private void OnDisable()
        {
            GameEvents.OnBallLaunched -= HandleBallLaunched;
        }

        private void HandleBallLaunched(Vector3 position, bool isPerfect, float _)
        {
            if (_ringRenderer == null) return;

            transform.position = position;
            transform.localScale = Vector3.one * 0.4f;
            _baseColor = isPerfect
                ? new Color(0.2f, 1f, 0.75f, 0.95f)
                : new Color(0.18f, 0.92f, 1f, 0.85f);

            _ringRenderer.color = _baseColor;
            _ringRenderer.enabled = true;
            _elapsed = 0f;
            _playing = true;
        }

        private void Update()
        {
            if (!_playing || _ringRenderer == null) return;

            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            float eased = 1f - (1f - t) * (1f - t);

            float scale = Mathf.Lerp(0.4f, _maxScale, eased);
            transform.localScale = new Vector3(scale, scale, 1f);
            _ringRenderer.color = new Color(_baseColor.r, _baseColor.g, _baseColor.b, _baseColor.a * (1f - t));

            if (t >= 1f)
            {
                _playing = false;
                _ringRenderer.enabled = false;
            }
        }
    }
}
