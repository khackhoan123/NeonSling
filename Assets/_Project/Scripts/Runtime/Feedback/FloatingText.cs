using TMPro;
using UnityEngine;
using UnityEngine.Pool;

namespace NeonSling.Runtime.Feedback
{
    public sealed class FloatingText : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;
        [SerializeField] private float _riseSpeed = 1.8f;
        [SerializeField] private float _lifetime = 0.85f;

        private IObjectPool<FloatingText> _pool;
        private float _elapsed;
        private Color _baseColor;
        private bool _released;

        private void Awake()
        {
            if (_label == null)
            {
                _label = GetComponentInChildren<TMP_Text>(true);
            }
        }

        public void BindPool(IObjectPool<FloatingText> pool)
        {
            _pool = pool;
        }

        public void ResetState()
        {
            _elapsed = 0f;
            _released = false;
        }

        public void Show(string text, Color color)
        {
            _elapsed = 0f;
            _released = false;
            _baseColor = color;

            if (_label != null)
            {
                _label.text = text;
                _label.color = color;
            }
        }

        private void Update()
        {
            if (_released) return;

            _elapsed += Time.deltaTime;
            transform.position += Vector3.up * (_riseSpeed * Time.deltaTime);

            if (_label != null)
            {
                float alpha = 1f - Mathf.Clamp01(_elapsed / _lifetime);
                _label.color = new Color(_baseColor.r, _baseColor.g, _baseColor.b, alpha);
            }

            if (_elapsed >= _lifetime)
            {
                _released = true;
                if (_pool != null)
                {
                    _pool.Release(this);
                }
                else
                {
                    gameObject.SetActive(false);
                }
            }
        }
    }
}
