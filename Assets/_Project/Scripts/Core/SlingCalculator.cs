using System;
using System.Collections.Generic;

namespace NeonSling.Core
{
    public readonly struct Velocity2D
    {
        public float X { get; }
        public float Y { get; }

        public Velocity2D(float x, float y)
        {
            X = x;
            Y = y;
        }
    }

    public readonly struct LaunchCalculation
    {
        public Velocity2D Velocity { get; }
        public float Speed { get; }
        public bool IsPerfect { get; }

        public LaunchCalculation(Velocity2D velocity, float speed, bool isPerfect)
        {
            Velocity = velocity;
            Speed = speed;
            IsPerfect = isPerfect;
        }
    }

    /// <summary>
    /// Pure C# formulas for launch timing, upgrade scaling, physics bounciness, and coin rewards.
    /// </summary>
    public static class SlingCalculator
    {
        public static bool IsPerfectTiming(float power01, float perfectMin = 0.85f, float perfectMax = 0.96f)
        {
            float clamped = Clamp01(power01);
            return clamped >= perfectMin && clamped <= perfectMax;
        }

        public static LaunchCalculation CalculateLaunchVelocity(
            float power01,
            int powerLevel,
            float baseLaunchSpeed,
            float powerPerLevel,
            float minPowerRatio = 0.35f,
            float angleDegrees = 42f,
            float perfectMin = 0.85f,
            float perfectMax = 0.96f,
            float perfectMultiplier = 1.35f)
        {
            float clampedPower = Clamp01(power01);
            int safeLevel = Math.Max(0, powerLevel);
            bool isPerfect = IsPerfectTiming(clampedPower, perfectMin, perfectMax);

            float effectiveRatio = minPowerRatio + (1f - minPowerRatio) * clampedPower;
            float maxSpeed = baseLaunchSpeed + safeLevel * powerPerLevel;
            float finalSpeed = maxSpeed * effectiveRatio * (isPerfect ? perfectMultiplier : 1f);

            double radians = angleDegrees * Math.PI / 180.0;
            float vx = (float)(finalSpeed * Math.Cos(radians));
            float vy = (float)(finalSpeed * Math.Sin(radians));

            return new LaunchCalculation(new Velocity2D(vx, vy), finalSpeed, isPerfect);
        }

        public static float CalculateBounciness(
            int bounceLevel,
            float baseBounciness,
            float bouncinessPerLevel,
            float maxBounciness = 0.92f)
        {
            int safeLevel = Math.Max(0, bounceLevel);
            float raw = baseBounciness + safeLevel * bouncinessPerLevel;
            if (raw < 0f) return 0f;
            return raw > maxBounciness ? maxBounciness : raw;
        }

        public static int CalculateUpgradeCost(int currentLevel, int baseCost, float costGrowth)
        {
            int safeLevel = Math.Max(0, currentLevel);
            int safeBase = Math.Max(1, baseCost);
            double scaled = safeBase * Math.Pow(Math.Max(1f, costGrowth), safeLevel);
            return Math.Max(1, (int)Math.Round(scaled, MidpointRounding.AwayFromZero));
        }

        public static float CalculateIncomeMultiplier(int incomeLevel, float incomePerLevel)
        {
            int safeLevel = Math.Max(0, incomeLevel);
            return 1f + safeLevel * Math.Max(0f, incomePerLevel);
        }

        public static int CalculateRunCoins(
            float distanceMeters,
            int collectedCoins,
            float coinsPerMeter,
            int incomeLevel,
            float incomePerLevel)
        {
            float safeDistance = Math.Max(0f, distanceMeters);
            int safeCollected = Math.Max(0, collectedCoins);
            float baseCoins = safeDistance * Math.Max(0f, coinsPerMeter) + safeCollected;
            float multiplier = CalculateIncomeMultiplier(incomeLevel, incomePerLevel);
            return Math.Max(0, (int)Math.Floor(baseCoins * multiplier));
        }

        public const float HardMinGroundSpacing = 5.5f;

        public static bool IsGroundPositionClear(float candidateX, List<float> occupiedXs, float minSpacing)
        {
            float safeSpacing = Math.Max(HardMinGroundSpacing, minSpacing);
            if (occupiedXs == null)
            {
                return true;
            }

            for (int i = 0; i < occupiedXs.Count; i++)
            {
                if (Math.Abs(candidateX - occupiedXs[i]) < safeSpacing)
                {
                    return false;
                }
            }

            return true;
        }

        public static float ResolveGroundSpawnX(
            float desiredX,
            List<float> occupiedXs,
            float minSpacing,
            bool reserveMarkerMultiples = false,
            float markerInterval = 0f)
        {
            float safeSpacing = Math.Max(HardMinGroundSpacing, minSpacing);
            float candidate = desiredX;
            bool enforceMarkers = reserveMarkerMultiples && markerInterval >= safeSpacing * 2f;

            for (int pass = 0; pass < 24; pass++)
            {
                bool shifted = false;

                if (enforceMarkers)
                {
                    float nearestMarker = (float)Math.Round(candidate / markerInterval, MidpointRounding.AwayFromZero) * markerInterval;
                    if (nearestMarker >= markerInterval && Math.Abs(candidate - nearestMarker) < safeSpacing)
                    {
                        candidate = nearestMarker + safeSpacing + 0.05f;
                        shifted = true;
                    }
                }

                if (occupiedXs != null)
                {
                    for (int i = 0; i < occupiedXs.Count; i++)
                    {
                        float occupiedX = occupiedXs[i];
                        if (Math.Abs(candidate - occupiedX) < safeSpacing)
                        {
                            candidate = occupiedX + safeSpacing + 0.05f;
                            shifted = true;
                        }
                    }
                }

                if (!shifted)
                {
                    break;
                }
            }

            return candidate;
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }
    }
}
