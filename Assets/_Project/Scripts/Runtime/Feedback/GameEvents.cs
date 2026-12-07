using System;
using UnityEngine;

namespace NeonSling.Runtime.Feedback
{
    /// <summary>
    /// Event-driven bridge decoupling gameplay state from VFX, camera, and audio feedback.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<Vector3, bool, float> OnBallLaunched;
        public static event Action<Vector3, float> OnBallBounced;
        public static event Action<Vector3, int> OnCoinCollected;
        public static event Action<Vector3> OnBoostTriggered;
        public static event Action<Vector3> OnSpringPadTriggered;
        public static event Action<Vector3, string> OnObstacleHit;
        public static event Action<float, bool> OnRunFinished;
        public static event Action OnUpgraded;
        public static event Action<int> OnRunCoinsDoubled;
        public static event Action<string> OnSkinUnlocked;
        public static event Action<string> OnSkinEquipped;

        public static void RaiseBallLaunched(Vector3 position, bool isPerfect, float launchSpeed)
            => OnBallLaunched?.Invoke(position, isPerfect, launchSpeed);

        public static void RaiseBallBounced(Vector3 position, float impactSpeed)
            => OnBallBounced?.Invoke(position, impactSpeed);

        public static void RaiseCoinCollected(Vector3 position, int amount)
            => OnCoinCollected?.Invoke(position, amount);

        public static void RaiseBoostTriggered(Vector3 position)
            => OnBoostTriggered?.Invoke(position);

        public static void RaiseSpringPadTriggered(Vector3 position)
            => OnSpringPadTriggered?.Invoke(position);

        public static void RaiseObstacleHit(Vector3 position, string label)
            => OnObstacleHit?.Invoke(position, label);

        public static void RaiseRunFinished(float distanceMeters, bool isNewBest)
            => OnRunFinished?.Invoke(distanceMeters, isNewBest);

        public static void RaiseUpgraded()
            => OnUpgraded?.Invoke();

        public static void RaiseRunCoinsDoubled(int bonusCoins)
            => OnRunCoinsDoubled?.Invoke(bonusCoins);

        public static void RaiseSkinUnlocked(string skinId)
            => OnSkinUnlocked?.Invoke(skinId);

        public static void RaiseSkinEquipped(string skinId)
            => OnSkinEquipped?.Invoke(skinId);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearAll()
        {
            OnBallLaunched = null;
            OnBallBounced = null;
            OnCoinCollected = null;
            OnBoostTriggered = null;
            OnSpringPadTriggered = null;
            OnObstacleHit = null;
            OnRunFinished = null;
            OnUpgraded = null;
            OnRunCoinsDoubled = null;
            OnSkinUnlocked = null;
            OnSkinEquipped = null;
        }
    }
}
