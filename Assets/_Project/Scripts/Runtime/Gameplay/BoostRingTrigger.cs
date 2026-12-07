using UnityEngine;

namespace NeonSling.Runtime.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class BoostRingTrigger : MonoBehaviour
    {
        private float _speedAdd = 8f;
        private float _upwardLift = 4f;
        private bool _consumed;

        public void ResetState()
        {
            _consumed = false;
        }

        public void Initialize(float speedAdd, float upwardLift)
        {
            _speedAdd = speedAdd;
            _upwardLift = upwardLift;
            _consumed = false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_consumed) return;
            if (!other.TryGetComponent<BallController>(out var ball)) return;

            _consumed = true;
            ball.ApplyBoost(_speedAdd, _upwardLift);
            gameObject.SetActive(false);
        }
    }
}
