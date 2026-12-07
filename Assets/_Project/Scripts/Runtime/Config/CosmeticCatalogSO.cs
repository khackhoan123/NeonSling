using System.Collections.Generic;
using NeonSling.Core;
using UnityEngine;

namespace NeonSling.Runtime.Config
{
    [CreateAssetMenu(fileName = "CosmeticCatalog", menuName = "NeonSling/Cosmetic Catalog")]
    public sealed class CosmeticCatalogSO : ScriptableObject
    {
        public const string DefaultBallSkinId = "ball_default";
        public const string DefaultLauncherSkinId = "launcher_default";

        [SerializeField] private CosmeticSkinSO[] _skins;

        public IReadOnlyList<CosmeticSkinSO> Skins => _skins;

        public bool TryGetSkin(string skinId, out CosmeticSkinSO skin)
        {
            skin = null;
            if (_skins == null || string.IsNullOrWhiteSpace(skinId)) return false;

            for (int i = 0; i < _skins.Length; i++)
            {
                CosmeticSkinSO candidate = _skins[i];
                if (candidate != null && string.Equals(candidate.SkinId, skinId, System.StringComparison.Ordinal))
                {
                    skin = candidate;
                    return true;
                }
            }

            return false;
        }

        public List<CosmeticDefinition> BuildCoreDefinitions()
        {
            var list = new List<CosmeticDefinition>();
            bool hasDefaultBall = false;
            bool hasDefaultLauncher = false;

            if (_skins != null)
            {
                for (int i = 0; i < _skins.Length; i++)
                {
                    CosmeticSkinSO skin = _skins[i];
                    if (skin == null || string.IsNullOrWhiteSpace(skin.SkinId))
                    {
                        continue;
                    }

                    CosmeticDefinition def = skin.ToCoreDefinition();
                    list.Add(def);

                    if (def.Category == CosmeticCategory.Ball && def.UnlockMethod == UnlockMethod.Default)
                    {
                        hasDefaultBall = true;
                    }
                    else if (def.Category == CosmeticCategory.Launcher && def.UnlockMethod == UnlockMethod.Default)
                    {
                        hasDefaultLauncher = true;
                    }
                }
            }

            EnsureFallbackDefaults(list, hasDefaultBall, hasDefaultLauncher);
            return list;
        }

        public static List<CosmeticDefinition> BuildFallbackCatalog()
        {
            return new List<CosmeticDefinition>(8)
            {
                new CosmeticDefinition(DefaultBallSkinId, "Neon Cyber Soccer", CosmeticCategory.Ball, UnlockMethod.Default),
                new CosmeticDefinition("ball_fireball", "Blazing Fireball", CosmeticCategory.Ball, UnlockMethod.Coins, coinCost: 150),
                new CosmeticDefinition("ball_frost_orb", "Cryo Frost Orb", CosmeticCategory.Ball, UnlockMethod.Coins, coinCost: 260),
                new CosmeticDefinition("ball_plasma_volt", "Plasma Volt", CosmeticCategory.Ball, UnlockMethod.RewardedAd, requiredAds: 3),
                new CosmeticDefinition(DefaultLauncherSkinId, "Cyber Neon Sling", CosmeticCategory.Launcher, UnlockMethod.Default),
                new CosmeticDefinition("launcher_inferno", "Inferno Cannon", CosmeticCategory.Launcher, UnlockMethod.Coins, coinCost: 200),
                new CosmeticDefinition("launcher_cryo", "Cryo Crystal Sling", CosmeticCategory.Launcher, UnlockMethod.Coins, coinCost: 320),
                new CosmeticDefinition("launcher_golden_apex", "Golden Apex Sling", CosmeticCategory.Launcher, UnlockMethod.RewardedAd, requiredAds: 3)
            };
        }

        private static void EnsureFallbackDefaults(List<CosmeticDefinition> list, bool hasDefaultBall, bool hasDefaultLauncher)
        {
            if (!hasDefaultBall)
            {
                list.Insert(0, new CosmeticDefinition(DefaultBallSkinId, "Neon Cyber Soccer", CosmeticCategory.Ball, UnlockMethod.Default));
            }

            if (!hasDefaultLauncher)
            {
                list.Add(new CosmeticDefinition(DefaultLauncherSkinId, "Cyber Neon Sling", CosmeticCategory.Launcher, UnlockMethod.Default));
            }
        }
    }
}
