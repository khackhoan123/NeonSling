using System;

namespace NeonSling.Core
{
    /// <summary>
    /// Pure C# coin wallet with safe spending and change notification.
    /// </summary>
    public sealed class PlayerWallet
    {
        public int Coins { get; private set; }

        public event Action<int> OnCoinsChanged;

        public PlayerWallet(int initialCoins = 0)
        {
            Coins = Math.Max(0, initialCoins);
        }

        public void SetCoins(int amount)
        {
            Coins = Math.Max(0, amount);
            OnCoinsChanged?.Invoke(Coins);
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            Coins += amount;
            OnCoinsChanged?.Invoke(Coins);
        }

        public bool CanAfford(int cost)
        {
            return cost >= 0 && Coins >= cost;
        }

        public bool TrySpend(int cost)
        {
            if (!CanAfford(cost))
            {
                return false;
            }

            Coins -= cost;
            OnCoinsChanged?.Invoke(Coins);
            return true;
        }
    }
}
