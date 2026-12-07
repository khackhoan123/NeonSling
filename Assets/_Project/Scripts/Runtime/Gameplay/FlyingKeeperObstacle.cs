using UnityEngine;

namespace NeonSling.Runtime.Gameplay
{
    /// <summary>
    /// Aerial hovering goalkeeper drone (150m+). Bobs vertically and slows ball on hit.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class FlyingKeeperObstacle : MonoBehaviour
    {
        [SerializeField] private float _bobAmplitude = 1.6f;
        [SerializeField] private float _bobSpeed = 2.8f;

        private float _horizontalMultiplier = 0.65f;
        private float _baseY;
        private float _phaseOffset;
        private bool _hit;

        public void ResetState()
        {
            _hit = false;
        }

        public void Initialize(float horizontalMultiplier, float baseY)
        {
            _horizontalMultiplier = horizontalMultiplier;
            _baseY = baseY;
            _phaseOffset = Random.Range(0f, Mathf.PI * 2f);
            _hit = false;
        }

        private void Update()
        {
            float y = _baseY + Mathf.Sin(Time.time * _bobSpeed + _phaseOffset) * _bobAmplitude;
            Vector3 pos = transform.position;
            pos.y = y;
            transform.position = pos;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_hit) return;
            if (!other.TryGetComponent<BallController>(out var ball)) return;

            _hit = true;
            ball.ApplyObstacleSlowdown(_horizontalMultiplier, "BLOCKED!");
            gameObject.SetActive(false);
        }
    }
}
