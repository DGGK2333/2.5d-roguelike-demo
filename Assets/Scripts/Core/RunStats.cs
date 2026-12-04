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
