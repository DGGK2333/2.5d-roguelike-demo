using UnityEngine;

namespace RoguelikeGame.Core
{
    [System.Serializable]
    public class MetaSave
    {
        public int soulShards;
        public int damageLevel;
        public int healthLevel;
        public int speedLevel;
        public int luckLevel;
        public int dashLevel;
        public string unlockedItems = "";
        public string unlockedCharacters = "";
        public string selectedCharacter = "runner";
        public int runsCompleted;
        public int runsWon;
        public int bestFloor;
        public int totalKills;
    }

    /// <summary>
    /// 局外进度：魂晶、永久升级、道具解锁。存 PlayerPrefs，跨局生效。
    /// </summary>
    public static class MetaProgress
    {
        private const string Key = "roguelike_meta_v1";

        public const int MaxUpgradeLevel = 5;

        // 升级定义：名称、每级效果、基础花费
        public static readonly string[] UpgradeNames = { "伤害", "生命", "移速", "幸运", "冲刺" };
        public static readonly float[] UpgradeStep = { 1.5f, 12f, 0.18f, 2f, 0.04f };
        public static readonly int[] UpgradeBaseCost = { 12, 12, 14, 10, 16 };

        private static MetaSave data;

        public static MetaSave Data
        {
            get
            {
                if (data == null) data = Load();
                return data;
            }
        }

        public static int SoulShards => Data.soulShards;

        // ---------- 持久化 ----------

        private static MetaSave Load()
        {
            string json = PlayerPrefs.GetString(Key, string.Empty);
            if (string.IsNullOrEmpty(json))
            {
                // 首次进入送一点启动魂晶，保证菜单不是空的
                var fresh = new MetaSave { soulShards = 24 };
                PlayerPrefs.SetString(Key, JsonUtility.ToJson(fresh));
                PlayerPrefs.Save();
                return fresh;
            }

            try
            {
                var parsed = JsonUtility.FromJson<MetaSave>(json);
                return parsed ?? new MetaSave();
            }
            catch
            {
                return new MetaSave();
            }
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        public static void ResetAll()
        {
            data = new MetaSave();
            Save();
        }

        // ---------- 魂晶 ----------

        public static void AddShards(int amount)
        {
            if (amount == 0) return;
            Data.soulShards = Mathf.Max(0, Data.soulShards + amount);
            Save();
        }

        /// <summary>结算一局：按层数与击杀折算魂晶。</summary>
        public static int SettleRun(RunStats stats)
        {
            if (stats == null) return 0;

            int reward = Mathf.Max(1, stats.Floor * 3 + stats.Kills / 2);
            AddShards(reward);

            Data.runsCompleted++;
            Data.bestFloor = Mathf.Max(Data.bestFloor, stats.Floor);
            Data.totalKills += stats.Kills;
            Save();
            return reward;
        }

        /// <summary>通关记录：胜利局数 + 最高层。</summary>
        public static void RecordVictory()
        {
            var d = Data;
            d.runsWon++;
            Save();
        }

        // ---------- 升级 ----------

        public static int GetLevel(int index)
        {
            var d = Data;
            return index switch
            {
                0 => d.damageLevel,
                1 => d.healthLevel,
                2 => d.speedLevel,
                3 => d.luckLevel,
                4 => d.dashLevel,
                _ => 0
            };
        }

        public static int UpgradeCost(int index)
        {
            return UpgradeBaseCost[index] * (GetLevel(index) + 1);
        }

        public static bool CanBuy(int index)
        {
            return GetLevel(index) < MaxUpgradeLevel && SoulShards >= UpgradeCost(index);
        }

        public static bool BuyUpgrade(int index)
        {
            if (!CanBuy(index)) return false;

            AddShards(-UpgradeCost(index));
            var d = Data;
            switch (index)
            {
                case 0: d.damageLevel++; break;
                case 1: d.healthLevel++; break;
                case 2: d.speedLevel++; break;
                case 3: d.luckLevel++; break;
                case 4: d.dashLevel++; break;
            }
            Save();
            return true;
        }

        /// <summary>把已购升级套到本局玩家身上。</summary>
        public static void ApplyTo(PlayerStats stats)
        {
            if (stats == null) return;

            if (Data.damageLevel > 0)
                stats.ModifyStat("damage", UpgradeStep[0] * Data.damageLevel, false);
            if (Data.healthLevel > 0)
                stats.ModifyStat("maxhealth", UpgradeStep[1] * Data.healthLevel, false);
            if (Data.speedLevel > 0)
                stats.ModifyStat("movespeed", UpgradeStep[2] * Data.speedLevel, false);
            if (Data.luckLevel > 0)
                stats.ModifyStat("luck", UpgradeStep[3] * Data.luckLevel, false);
            if (Data.dashLevel > 0)
                stats.ApplyDashBonus(UpgradeStep[4] * Data.dashLevel);
        }

        // ---------- 道具解锁 ----------

        public static bool IsItemUnlocked(string itemName)
        {
            // 同名默认解锁：common 全部可用
            var item = FindItem(itemName);
            if (item == null) return true;
            if (item.exclusive) return true;      // 角色专属不参与解锁流程
            if (item.rarity == ItemRarity.Common) return true;

            return UnlockedSet().Contains(itemName);
        }

        public static bool UnlockItem(string itemName, int cost)
        {
            if (IsItemUnlocked(itemName)) return false;
            if (SoulShards < cost) return false;

            AddShards(-cost);
            var d = Data;
            d.unlockedItems = string.IsNullOrEmpty(d.unlockedItems)
                ? itemName
                : d.unlockedItems + "|" + itemName;
            Save();
            return true;
        }

        private static readonly System.Collections.Generic.HashSet<string> unlockedCache = new();

        private static System.Collections.Generic.HashSet<string> UnlockedSet()
        {
            unlockedCache.Clear();
            if (!string.IsNullOrEmpty(Data.unlockedItems))
            {
                foreach (var n in Data.unlockedItems.Split('|'))
                {
                    if (!string.IsNullOrEmpty(n)) unlockedCache.Add(n);
                }
            }
            return unlockedCache;
        }

        private static ItemData FindItem(string itemName)
        {
            foreach (var item in GameDatabase.Items)
            {
                if (item.itemName == itemName) return item;
            }
            return null;
        }

        public static int UnlockCost(ItemRarity rarity) => rarity switch
        {
            ItemRarity.Uncommon => 18,
            ItemRarity.Rare => 30,
            ItemRarity.Epic => 45,
            ItemRarity.Legendary => 70,
            _ => 12
        };

        /// <summary>可解锁道具总数（不含角色专属主动）。</summary>
        public static int UnlockableItemCount
        {
            get
            {
                int n = 0;
                foreach (var item in GameDatabase.Items)
                {
                    if (item != null && !item.exclusive) n++;
                }
                return n;
            }
        }

        /// <summary>其中已解锁的数量，图鉴与菜单用来显示进度。</summary>
        public static int UnlockedItemCount
        {
            get
            {
                int n = 0;
                foreach (var item in GameDatabase.Items)
                {
                    if (item != null && !item.exclusive && IsItemUnlocked(item.itemName)) n++;
                }
                return n;
            }
        }

        // ---------- 角色 ----------

        public static string SelectedCharacter
        {
            get => string.IsNullOrEmpty(Data.selectedCharacter) ? "runner" : Data.selectedCharacter;
        }

        public static void SelectCharacter(string id)
        {
            if (!IsCharacterUnlocked(id)) return;
            Data.selectedCharacter = id;
            Save();
        }

        public static bool IsCharacterUnlocked(string id)
        {
            var character = CharacterDatabase.Get(id);
            if (character.unlockCost <= 0) return true;

            foreach (var c in Data.unlockedCharacters.Split('|'))
            {
                if (c == id) return true;
            }
            return false;
        }

        public static bool UnlockCharacter(string id)
        {
            var character = CharacterDatabase.Get(id);
            if (IsCharacterUnlocked(id)) return false;
            if (SoulShards < character.unlockCost) return false;

            AddShards(-character.unlockCost);
            var d = Data;
            d.unlockedCharacters = string.IsNullOrEmpty(d.unlockedCharacters)
                ? id
                : d.unlockedCharacters + "|" + id;
            Save();
            return true;
        }
    }
}
