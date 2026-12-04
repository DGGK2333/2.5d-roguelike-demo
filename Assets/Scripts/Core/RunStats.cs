using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 单局运行数据（金币、击杀、发现房间等）。GameManager 持有。
    /// </summary>
    public class RunStats
    {
        public int Floor = 1;
        public int Coins;
        public int Kills;
        public int RoomsCleared;
        public int RoomsDiscovered;
        public float RunTime;
        public float Luck;

        public void Reset()
        {
            Floor = 1;
            Coins = 0;
            Kills = 0;
            RoomsCleared = 0;
            RoomsDiscovered = 0;
            RunTime = 0f;
            Luck = 0f;
        }

        public void AddCoins(int amount)
        {
            Coins = Mathf.Max(0, Coins + amount);
            EventManager.OnCoinsChanged.Invoke(Coins);
        }

        /// <summary>从存档整体回填（不触发结算类副作用，只把金币读数推给 HUD）。</summary>
        public void Restore(int floor, int coins, int kills, int roomsCleared, int roomsDiscovered,
            float runTime, float luck)
        {
            Floor = Mathf.Max(1, floor);
            Coins = Mathf.Max(0, coins);
            Kills = Mathf.Max(0, kills);
            RoomsCleared = Mathf.Max(0, roomsCleared);
            RoomsDiscovered = Mathf.Max(0, roomsDiscovered);
            RunTime = Mathf.Max(0f, runTime);
            Luck = luck;
            EventManager.OnCoinsChanged.Invoke(Coins);
        }

        public void RecordKill()
        {
            Kills++;
        }

        public void RecordRoomCleared()
        {
            RoomsCleared++;
            AddCoins(2);
        }

        public void RecordRoomDiscovered()
        {
            RoomsDiscovered++;
        }
    }
}
