using System;
using UnityEngine;

namespace Mossbound.Player
{
    public class PlayerGold : MonoBehaviour
    {
        private static int levelStartGold;

        public static int TotalGold { get; private set; }
        public static event Action<int> GoldChanged;

        public static void AddGold(int amount)
        {
            if (amount <= 0) return;

            TotalGold += amount;
            GoldChanged?.Invoke(TotalGold);
            Debug.Log($"Total Gold: {TotalGold}");
        }

        public static bool TrySpend(int amount)
        {
            if (amount <= 0 || TotalGold < amount) return false;

            TotalGold -= amount;
            GoldChanged?.Invoke(TotalGold);
            return true;
        }

        public static void ResetGold()
        {
            TotalGold = 0;
            levelStartGold = 0;
            GoldChanged?.Invoke(TotalGold);
        }

        public static void CommitLevelStart()
        {
            levelStartGold = TotalGold;
        }

        public static void RestoreLevelStart()
        {
            TotalGold = levelStartGold;
            GoldChanged?.Invoke(TotalGold);
        }
    }
}