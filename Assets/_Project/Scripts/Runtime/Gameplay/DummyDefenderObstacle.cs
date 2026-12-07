using UnityEngine;

namespace NeonSling.Runtime.Gameplay
{
    /// <summary>
    /// Training dummy defender (40m+). Slows ball horizontally and flies off spinning comically.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class DummyDefenderObstacle : MonoBehaviour
    {
        private float _horizontalMultiplier = 0.70f;
        private bool _hit;
        private Vector2 _knockVelocity;
        private float _spinSpeed;

        public void ResetState()
        {
            _hit = false;
            _knockVelocity = Vector2.zero;
            _spinSpeed = 0f;
            transform.rotation = Quaternion.identity;
        }

        public void Initialize(float horizontalMultiplier)
        {
            _horizontalMultiplier = horizontalMultiplier;
            ResetState();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_hit) return;
            if (!other.TryGetComponent<BallController>(out var ball)) return;

            _hit = true;
            ball.ApplyObstacleSlowdown(_horizontalMultiplier, "OOF!");
            _knockVelocity = new Vector2(Mathf.Max(6f, ball.CurrentVelocity.x * 0.6f), 9.5f);
            _spinSpeed = -720f;
        }

        private void Update()
        {
            if (!_hit) return;

            _knockVelocity.y -= 24f * Time.deltaTime;
            transform.position += (Vector3)(_knockVelocity * Time.deltaTime);
            transform.Rotate(0f, 0f, _spinSpeed * Time.deltaTime);
        }
    }
}
