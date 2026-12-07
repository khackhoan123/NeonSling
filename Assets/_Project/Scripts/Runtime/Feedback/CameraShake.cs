using UnityEngine;

namespace NeonSling.Runtime.Feedback
{
    public sealed class CameraShake : MonoBehaviour
    {
        [SerializeField] private float _decaySpeed = 4.5f;
        [SerializeField] private float _maxOffset = 0.55f;

        private float _trauma;

        private void OnEnable()
        {
            GameEvents.OnBallBounced += HandleBallBounced;
            GameEvents.OnBoostTriggered += HandleBoostTriggered;
            GameEvents.OnSpringPadTriggered += HandleSpringPadTriggered;
            GameEvents.OnBallLaunched += HandleBallLaunched;
        }

        private void OnDisable()
        {
            GameEvents.OnBallBounced -= HandleBallBounced;
            GameEvents.OnBoostTriggered -= HandleBoostTriggered;
            GameEvents.OnSpringPadTriggered -= HandleSpringPadTriggered;
            GameEvents.OnBallLaunched -= HandleBallLaunched;
        }

        private void LateUpdate()
        {
            if (_trauma > 0f)
            {
                float shake = _trauma * _trauma * _maxOffset;
                float x = (Random.value * 2f - 1f) * shake;
                float y = (Random.value * 2f - 1f) * shake;
                transform.localPosition = new Vector3(x, y, 0f);
                _trauma = Mathf.Max(0f, _trauma - Time.unscaledDeltaTime * _decaySpeed);
            }
            else if (transform.localPosition != Vector3.zero)
            {
                transform.localPosition = Vector3.zero;
            }
        }

        private void HandleBallLaunched(Vector3 _, bool isPerfect, float launchSpeed)
        {
            float speedFactor = Mathf.Clamp01(launchSpeed / 36f);
            AddTrauma((isPerfect ? 0.5f : 0.25f) + speedFactor * 0.35f);
        }

        private void HandleBallBounced(Vector3 _, float impactSpeed)
        {
            float strength = Mathf.Clamp01(impactSpeed / 24f) * 0.55f;
            AddTrauma(strength);
        }

        private void HandleBoostTriggered(Vector3 _) => AddTrauma(0.75f);

        private void HandleSpringPadTriggered(Vector3 _) => AddTrauma(0.55f);

        private void AddTrauma(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }
    }
}
