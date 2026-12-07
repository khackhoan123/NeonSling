using System;
using NeonSling.Runtime.Feedback;
using UnityEngine;

namespace NeonSling.Runtime.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class CoinPickup : MonoBehaviour
    {
        private int _coinValue = 10;
        private Action<int> _onCollected;
        private bool _consumed;

        public void ResetState()
        {
            _consumed = false;
            _onCollected = null;
        }

        public void Initialize(int coinValue, Action<int> onCollected)
        {
            _coinValue = coinValue;
            _onCollected = onCollected;
            _consumed = false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_consumed) return;
            if (!other.TryGetComponent<BallController>(out _)) return;

            _consumed = true;
            _onCollected?.Invoke(_coinValue);
            GameEvents.RaiseCoinCollected(transform.position, _coinValue);
            gameObject.SetActive(false);
        }
    }
}
