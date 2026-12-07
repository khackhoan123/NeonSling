using NeonSling.Core;
using UnityEngine;

namespace NeonSling.Runtime.Config
{
    [CreateAssetMenu(fileName = "UpgradeDefinition", menuName = "NeonSling/Upgrade Definition")]
    public sealed class UpgradeDefinitionSO : ScriptableObject
    {
        public UpgradeType UpgradeType = UpgradeType.Power;
        public string DisplayName = "POWER";
        [Min(1)] public int BaseCost = 20;
        [Min(0)] public int MaxLevel = 0;

        public UpgradeSpec ToSpec(float costGrowth)
        {
            return new UpgradeSpec(UpgradeType, DisplayName, BaseCost, costGrowth, MaxLevel);
        }
    }
}
