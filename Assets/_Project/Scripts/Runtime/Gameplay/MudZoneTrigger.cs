using UnityEngine;

namespace NeonSling.Runtime.Gameplay
{
    /// <summary>
    /// Ground mud zone (80m+). Applies heavy linear damping while ball is inside.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class MudZoneTrigger : MonoBehaviour
    {
        private bool _notified;

        public void ResetState()
        {
            _notified = false;
        }

        public void Initialize()
        {
            _notified = false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent<BallController>(out var ball)) return;

            ball.SetInMud(true);
            if (!_notified)
            {
                _notified = true;
                Feedback.GameEvents.RaiseObstacleHit(ball.transform.position, "MUD!");
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.TryGetComponent<BallController>(out var ball)) return;
            ball.SetInMud(false);
        }
    }
}
