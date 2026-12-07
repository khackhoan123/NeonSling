using UnityEngine;

namespace NeonSling.Runtime.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class SpringPadTrigger : MonoBehaviour
    {
        private static readonly Vector3 DefaultScale = new Vector3(1.8f, 0.35f, 1f);
        private static readonly Vector3 TriggeredScale = new Vector3(2.1f, 0.65f, 1f);

        private float _upwardSpeed = 14.5f;
        private float _forwardBoost = 6.5f;
        private bool _triggered;

        public void ResetState()
        {
            _triggered = false;
            transform.localScale = DefaultScale;
        }

        public void Initialize(float upwardSpeed, float forwardBoost)
        {
            _upwardSpeed = upwardSpeed;
            _forwardBoost = forwardBoost;
            ResetState();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_triggered) return;
            if (!other.TryGetComponent<BallController>(out var ball)) return;

            _triggered = true;
            ball.ApplySpringPad(_upwardSpeed, _forwardBoost);
            transform.localScale = TriggeredScale;
        }
    }
}
