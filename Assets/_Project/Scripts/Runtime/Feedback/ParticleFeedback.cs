using UnityEngine;

namespace NeonSling.Runtime.Feedback
{
    public sealed class ParticleFeedback : MonoBehaviour
    {
        [SerializeField] private ParticleSystem _sparkParticles;

        private Color _ballParticleColor = new Color(0.2f, 0.9f, 1f, 1f);

        public void SetBallParticleColor(Color color)
        {
            color.a = 1f;
            _ballParticleColor = color;
        }

        private void OnEnable()
        {
            GameEvents.OnBallLaunched += HandleBallLaunched;
            GameEvents.OnBallBounced += HandleBallBounced;
            GameEvents.OnCoinCollected += HandleCoinCollected;
            GameEvents.OnBoostTriggered += HandleBoostTriggered;
            GameEvents.OnSpringPadTriggered += HandleSpringPad;
            GameEvents.OnObstacleHit += HandleObstacleHit;
        }

        private void OnDisable()
        {
            GameEvents.OnBallLaunched -= HandleBallLaunched;
            GameEvents.OnBallBounced -= HandleBallBounced;
            GameEvents.OnCoinCollected -= HandleCoinCollected;
            GameEvents.OnBoostTriggered -= HandleBoostTriggered;
            GameEvents.OnSpringPadTriggered -= HandleSpringPad;
            GameEvents.OnObstacleHit -= HandleObstacleHit;
        }

        private void HandleBallLaunched(Vector3 position, bool isPerfect, float _)
        {
            int count = isPerfect ? 24 : 14;
            EmitBurst(position, _ballParticleColor, count);
        }

        private void HandleBallBounced(Vector3 position, float impactSpeed)
        {
            int count = Mathf.Clamp(Mathf.RoundToInt(impactSpeed * 1.1f), 6, 20);
            EmitBurst(position, _ballParticleColor, count);
        }

        private void HandleCoinCollected(Vector3 position, int _)
        {
            EmitBurst(position, new Color(1f, 0.85f, 0.15f, 1f), 14);
        }

        private void HandleBoostTriggered(Vector3 position)
        {
            EmitBurst(position, new Color(1f, 0.25f, 0.85f, 1f), 26);
        }

        private void HandleSpringPad(Vector3 position)
        {
            EmitBurst(position, new Color(0.25f, 1f, 0.55f, 1f), 22);
        }

        private void HandleObstacleHit(Vector3 position, string _)
        {
            EmitBurst(position, new Color(1f, 0.35f, 0.25f, 1f), 18);
        }

        private void EmitBurst(Vector3 position, Color color, int count)
        {
            if (_sparkParticles == null) return;

            _sparkParticles.transform.position = position;
            var main = _sparkParticles.main;
            main.startColor = color;
            _sparkParticles.Emit(count);
        }
    }
}
