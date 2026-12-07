using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace NeonSling.Runtime.Feedback
{
    public sealed class FloatingTextSpawner : MonoBehaviour
    {
        private static readonly Color PerfectColor = new Color(0.2f, 1f, 0.75f, 1f);
        private static readonly Color CoinColor = new Color(1f, 0.88f, 0.2f, 1f);
        private static readonly Color BoostColor = new Color(1f, 0.3f, 0.85f, 1f);
        private static readonly Color SpringColor = new Color(0.25f, 1f, 0.55f, 1f);
        private static readonly Color ObstacleColor = new Color(1f, 0.35f, 0.3f, 1f);

        [SerializeField] private FloatingText _floatingTextPrefab;
        [SerializeField] private int _prewarmCount = 12;
        [SerializeField] private int _maxPoolSize = 48;

        private ObjectPool<FloatingText> _pool;
        private int _cachedCoinAmount = int.MinValue;
        private string _cachedCoinText = "+10";

        private void Awake()
        {
            EnsurePoolInitialized(prewarm: true);
        }

        private void OnEnable()
        {
            GameEvents.OnBallLaunched += HandleBallLaunched;
            GameEvents.OnCoinCollected += HandleCoinCollected;
            GameEvents.OnBoostTriggered += HandleBoostTriggered;
            GameEvents.OnSpringPadTriggered += HandleSpringPad;
            GameEvents.OnObstacleHit += HandleObstacleHit;
        }

        private void OnDisable()
        {
            GameEvents.OnBallLaunched -= HandleBallLaunched;
            GameEvents.OnCoinCollected -= HandleCoinCollected;
            GameEvents.OnBoostTriggered -= HandleBoostTriggered;
            GameEvents.OnSpringPadTriggered -= HandleSpringPad;
            GameEvents.OnObstacleHit -= HandleObstacleHit;
        }

        private void OnDestroy()
        {
            _pool?.Clear();
        }

        private void HandleBallLaunched(Vector3 position, bool isPerfect, float _)
        {
            if (isPerfect)
            {
                Spawn(position + Vector3.up * 1.1f, "PERFECT!", PerfectColor);
            }
        }

        private void HandleCoinCollected(Vector3 position, int amount)
        {
            if (amount != _cachedCoinAmount)
            {
                _cachedCoinAmount = amount;
                _cachedCoinText = $"+{amount}";
            }

            Spawn(position + Vector3.up * 0.5f, _cachedCoinText, CoinColor);
        }

        private void HandleBoostTriggered(Vector3 position)
        {
            Spawn(position + Vector3.up * 0.8f, "BOOST!", BoostColor);
        }

        private void HandleSpringPad(Vector3 position)
        {
            Spawn(position + Vector3.up * 0.9f, "BOING!", SpringColor);
        }

        private void HandleObstacleHit(Vector3 position, string label)
        {
            Spawn(position + Vector3.up * 0.8f, label, ObstacleColor);
        }

        private void Spawn(Vector3 position, string text, Color color)
        {
            if (_floatingTextPrefab == null) return;

            EnsurePoolInitialized(prewarm: false);
            FloatingText instance = _pool.Get();
            instance.transform.SetPositionAndRotation(position, Quaternion.identity);
            instance.Show(text, color);
        }

        private void EnsurePoolInitialized(bool prewarm)
        {
            if (_pool != null || _floatingTextPrefab == null) return;

            int capacity = Mathf.Max(4, _prewarmCount);
            int maxSize = Mathf.Max(capacity, _maxPoolSize);

            _pool = new ObjectPool<FloatingText>(
                createFunc: CreateFloatingText,
                actionOnGet: OnGetFloatingText,
                actionOnRelease: OnReleaseFloatingText,
                actionOnDestroy: OnDestroyFloatingText,
                collectionCheck: true,
                defaultCapacity: capacity,
                maxSize: maxSize);

            if (prewarm && _prewarmCount > 0)
            {
                var buffer = new List<FloatingText>(_prewarmCount);
                for (int i = 0; i < _prewarmCount; i++)
                {
                    buffer.Add(_pool.Get());
                }
                for (int i = 0; i < buffer.Count; i++)
                {
                    _pool.Release(buffer[i]);
                }
            }
        }

        private FloatingText CreateFloatingText()
        {
            FloatingText instance = Instantiate(_floatingTextPrefab, transform);
            instance.BindPool(_pool);
            return instance;
        }

        private static void OnGetFloatingText(FloatingText instance)
        {
            instance.ResetState();
            instance.gameObject.SetActive(true);
        }

        private static void OnReleaseFloatingText(FloatingText instance)
        {
            if (instance != null)
            {
                instance.gameObject.SetActive(false);
            }
        }

        private static void OnDestroyFloatingText(FloatingText instance)
        {
            if (instance != null)
            {
                Destroy(instance.gameObject);
            }
        }
    }
}
