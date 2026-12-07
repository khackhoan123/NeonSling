using NeonSling.Core;
using UnityEngine;

namespace NeonSling.Runtime.Config
{
    [CreateAssetMenu(fileName = "CosmeticSkin", menuName = "NeonSling/Cosmetic Skin")]
    public sealed class CosmeticSkinSO : ScriptableObject
    {
        [Header("Identity & Shop Rules")]
        public string SkinId = "ball_default";
        public string DisplayName = "Classic Neon";
        public CosmeticCategory Category = CosmeticCategory.Ball;
        public UnlockMethod UnlockMethod = UnlockMethod.Default;
        [Min(0)] public int CoinCost = 0;
        [Min(0)] public int RequiredAds = 0;

        [Header("Visual Presentation")]
        public Sprite Icon;
        public Sprite PrimarySprite;
        public Color PrimaryColor = Color.white;
        public Color AccentColor = new Color(0.18f, 0.95f, 0.88f, 1f);
        public Color ParticleColor = new Color(0.2f, 0.9f, 1f, 1f);
        public Color EnergyBandColor = new Color(0.18f, 0.95f, 0.88f, 1f);
        public Gradient TrailGradient;

        public CosmeticDefinition ToCoreDefinition()
        {
            return new CosmeticDefinition(
                SkinId,
                DisplayName,
                Category,
                UnlockMethod,
                CoinCost,
                RequiredAds);
        }
    }
}
