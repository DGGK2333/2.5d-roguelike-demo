using System.Collections.Generic;
using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 全局内容数据库：敌人池、Boss、道具库、商店价格。全部运行时构建，无需预先制作资产。
    /// </summary>
    public static class GameDatabase
    {
        private static List<ItemData> itemLibrary;
        private static EnemySpawnConfig[] defaultPool;

        // ---------- 敌人 ----------

        public static EnemySpawnConfig[] DefaultEnemyPool()
        {
            if (defaultPool != null) return defaultPool;

            defaultPool = new[]
            {                new EnemySpawnConfig { enemyData = MakeEnemy("小爬虫", 22f, 2.6f, 8f,
                    EnemyBehaviorType.Chase, 12f, 1.4f, 0.8f, new Color(0.85f, 0.35f, 0.30f)), weight = 6 },

                new EnemySpawnConfig { enemyData = MakeEnemy("冲撞者", 45f, 3.4f, 14f,
                    EnemyBehaviorType.Chase, 14f, 1.6f, 1.0f, new Color(0.72f, 0.22f, 0.18f)), weight = 4 },

                new EnemySpawnConfig { enemyData = MakeEnemy("弹射手", 18f, 2.2f, 9f,
                    EnemyBehaviorType.Ranged, 16f, 9f, 1.5f, new Color(0.62f, 0.35f, 0.85f)), weight = 4 },

                new EnemySpawnConfig { enemyData = MakeEnemy("爆破虫", 14f, 3.8f, 18f,
                    EnemyBehaviorType.Explode, 13f, 1.8f, 0f, new Color(0.95f, 0.72f, 0.20f)), weight = 3 },

                new EnemySpawnConfig { enemyData = MakeEnemy("游荡者", 60f, 1.9f, 12f,
                    EnemyBehaviorType.Patrol, 11f, 1.7f, 1.1f, new Color(0.35f, 0.55f, 0.65f)), weight = 2 },

                new EnemySpawnConfig { enemyData = MakeEnemy("冲锋者", 50f, 3.0f, 13f,
                    EnemyBehaviorType.Chase, 16f, 1.6f, 1.0f, new Color(0.9f, 0.45f, 0.2f),
                    EnemyArchetype.Charger), weight = 3 },

                new EnemySpawnConfig { enemyData = MakeEnemy("分裂体", 38f, 2.4f, 9f,
                    EnemyBehaviorType.Chase, 13f, 1.5f, 0.9f, new Color(0.85f, 0.4f, 0.7f),
                    EnemyArchetype.Splitter), weight = 3 },

                new EnemySpawnConfig { enemyData = MakeEnemy("固定炮台", 40f, 0.5f, 11f,
                    EnemyBehaviorType.Ranged, 18f, 13f, 1.9f, new Color(0.4f, 0.75f, 0.85f)), weight = 2 },

                new EnemySpawnConfig { enemyData = MakeEnemy("重甲兵", 95f, 1.5f, 17f,
                    EnemyBehaviorType.Chase, 12f, 1.9f, 1.4f, new Color(0.5f, 0.5f, 0.56f)), weight = 2 },
            };

            // 美术键（Resources/Art/Enemies/{key}.prefab，缺文件就回落占位块）
            string[] keys = { "crawler", "brute", "spitter", "bomber", "wanderer", "charger", "splitter", "turret", "armored" };
            for (int i = 0; i < defaultPool.Length && i < keys.Length; i++)
            {
                defaultPool[i].enemyData.artKey = keys[i];
            }

            return defaultPool;
        }

        public static EnemyData MakeEnemy(string name, float hp, float speed, float damage,
            EnemyBehaviorType behavior, float detection, float attackRange, float cooldown, Color color,
            EnemyArchetype archetype = EnemyArchetype.Basic)
        {
            var data = ScriptableObject.CreateInstance<EnemyData>();
            data.enemyName = name;
            data.maxHealth = hp;
            data.moveSpeed = speed;
            data.damage = damage;
            data.behaviorType = behavior;
            data.detectionRange = detection;
            data.attackRange = attackRange;
            data.attackCooldown = cooldown;
            data.bulletSpeed = 9f;
            data.minCoins = 1;
            data.maxCoins = 3;
            data.debugColor = color;
            data.isBoss = false;
            data.archetype = archetype;
            return data;
        }

        public static bool RollElite(int floor)
        {
            float chance = Mathf.Clamp(0.05f + (floor - 1) * 0.03f, 0.05f, 0.22f);
            return Random.value < chance;
        }

        public static EnemyData CreateBossData(int floor)
        {
            float scale = 1f + (floor - 1) * 0.6f;
            var data = ScriptableObject.CreateInstance<EnemyData>();

            // 每层轮换一种 Boss 风格：冲撞 / 弹幕 / 召唤
            var pattern = (BossPattern)((floor - 1) % 3);
            data.bossPattern = pattern;

            switch (pattern)
            {
                case BossPattern.Arcanist:
                    data.enemyName = floor <= 1 ? "腐化术士" : $"腐化术士 Lv.{floor}";
                    data.maxHealth = 200f * scale;
                    data.moveSpeed = 2.0f;
                    data.damage = 12f * scale;
                    data.behaviorType = EnemyBehaviorType.Ranged;
                    data.detectionRange = 40f;
                    data.attackRange = 14f;
                    data.attackCooldown = 1.35f;
                    data.bulletSpeed = 11f;
                    data.debugColor = new Color(0.42f, 0.20f, 0.62f);
                    data.artKey = "boss_arcanist";
                    break;

                case BossPattern.Summoner:
                    data.enemyName = floor <= 1 ? "虫巢母体" : $"虫巢母体 Lv.{floor}";
                    data.maxHealth = 230f * scale;
                    data.moveSpeed = 1.9f;
                    data.damage = 14f * scale;
                    data.behaviorType = EnemyBehaviorType.Chase;
                    data.detectionRange = 40f;
                    data.attackRange = 2.8f;
                    data.attackCooldown = 1.5f;
                    data.bulletSpeed = 9f;
                    data.debugColor = new Color(0.24f, 0.48f, 0.28f);
                    data.artKey = "boss_summoner";
                    break;

                default:
                    data.enemyName = floor <= 1 ? "腐化巨像" : $"腐化巨像 Lv.{floor}";
                    data.maxHealth = 260f * scale;
                    data.moveSpeed = 2.4f;
                    data.damage = 18f * scale;
                    data.behaviorType = EnemyBehaviorType.Chase;
                    data.detectionRange = 40f;
                    data.attackRange = 3.2f;
                    data.attackCooldown = 1.2f;
                    data.bulletSpeed = 10f;
                    data.debugColor = new Color(0.55f, 0.10f, 0.16f);
                    data.artKey = "boss";
                    break;
            }

            data.minCoins = 12;
            data.maxCoins = 20;
            data.isBoss = true;
            data.archetype = EnemyArchetype.Boss;
            return data;
        }

        public static EnemyData PickWeighted(EnemySpawnConfig[] pool)
        {
            if (pool == null || pool.Length == 0) return null;
            int total = 0;
            foreach (var c in pool) total += Mathf.Max(1, c.weight);
            int roll = Random.Range(0, total);
            int acc = 0;
            foreach (var c in pool)
            {
                acc += Mathf.Max(1, c.weight);
                if (roll < acc) return c.enemyData;
            }
            return pool[0].enemyData;
        }

        // ---------- 道具 ----------

        public static List<ItemData> Items
        {
            get
            {
                if (itemLibrary == null) BuildItemLibrary();
                return itemLibrary;
            }
        }

        private static ItemData MakeItem(string name, string desc, ItemRarity rarity, ItemType type,
            Color color, int price, params StatModifier[] mods)
        {
            var item = ScriptableObject.CreateInstance<ItemData>();
            item.itemName = name;
            item.description = desc;
            item.rarity = rarity;
            item.itemType = type;
            item.iconColor = color;
            item.shopPrice = price;
            item.statModifiers = mods;
            item.cooldown = type == ItemType.Active ? 8f : 0f;
            return item;
        }

        private static StatModifier Mod(string stat, float value, bool mult, string text)
            => new StatModifier { statName = stat, value = value, isMultiplier = mult, displayText = text };

        /// <summary>角色专属主动：不进随机池，只由开局按角色发放。</summary>
        private static ItemData MakeExclusiveActive(string name, string desc, ItemRarity rarity,
            Color color, float cooldown)
        {
            var item = MakeItem(name, desc, rarity, ItemType.Active, color, 0);
            item.cooldown = cooldown;
            item.exclusive = true;
            return item;
        }

        private static void BuildItemLibrary()
        {
            itemLibrary = new List<ItemData>
            {
                // ---- 被动：伤害 ----
                MakeItem("痛苦之钉", "伤害 +3", ItemRarity.Common, ItemType.Passive,
                    new Color(0.9f, 0.45f, 0.35f), 12, Mod("damage", 3f, false, "伤害 +3")),
                MakeItem("裂魂之刃", "伤害 +7", ItemRarity.Uncommon, ItemType.Passive,
                    new Color(0.85f, 0.3f, 0.5f), 22, Mod("damage", 7f, false, "伤害 +7")),
                MakeItem("狂怒核心", "伤害 ×1.4", ItemRarity.Rare, ItemType.Passive,
                    new Color(0.9f, 0.15f, 0.2f), 38, Mod("damage", 1.4f, true, "伤害 ×1.4")),
                MakeItem("泰坦之力", "伤害 +15", ItemRarity.Epic, ItemType.Passive,
                    new Color(0.6f, 0.2f, 0.85f), 55, Mod("damage", 15f, false, "伤害 +15")),

                // ---- 被动：射速 ----
                MakeItem("快速扳机", "射速 +25%", ItemRarity.Common, ItemType.Passive,
                    new Color(0.35f, 0.8f, 0.9f), 14, Mod("firerate", 0.75f, true, "射击间隔 -25%")),
                MakeItem("连发装置", "射速 ×0.6", ItemRarity.Rare, ItemType.Passive,
                    new Color(0.25f, 0.7f, 0.95f), 34, Mod("firerate", 0.6f, true, "射击间隔 ×0.6")),

                // ---- 被动：生存 ----
                MakeItem("铁皮护心", "生命上限 +25", ItemRarity.Common, ItemType.Passive,
                    new Color(0.3f, 0.75f, 0.45f), 15, Mod("maxhealth", 25f, false, "生命上限 +25")),
                MakeItem("巨兽之心", "生命上限 +60", ItemRarity.Rare, ItemType.Passive,
                    new Color(0.2f, 0.62f, 0.35f), 36, Mod("maxhealth", 60f, false, "生命上限 +60")),
                MakeItem("轻盈之靴", "移速 +20%", ItemRarity.Common, ItemType.Passive,
                    new Color(0.75f, 0.85f, 0.35f), 13, Mod("movespeed", 1.2f, true, "移速 +20%")),
                MakeItem("疾风斗篷", "移速 +35%", ItemRarity.Uncommon, ItemType.Passive,
                    new Color(0.6f, 0.9f, 0.5f), 24, Mod("movespeed", 1.35f, true, "移速 +35%")),

                // ---- 被动：弹道 ----
                MakeItem("加长枪管", "射程 +8", ItemRarity.Common, ItemType.Passive,
                    new Color(0.55f, 0.6f, 0.75f), 11, Mod("range", 8f, false, "射程 +8")),
                MakeItem("穿透弹芯", "子弹速度 +60%", ItemRarity.Uncommon, ItemType.Passive,
                    new Color(0.45f, 0.75f, 0.9f), 20, Mod("bulletspeed", 1.6f, true, "子弹速度 +60%")),

                // ---- 被动：幸运 ----
                MakeItem("幸运硬币", "幸运 +8（暴击与掉落）", ItemRarity.Uncommon, ItemType.Passive,
                    new Color(0.95f, 0.85f, 0.3f), 18, Mod("luck", 8f, false, "幸运 +8")),
                MakeItem("赌徒之骰", "幸运 +20", ItemRarity.Epic, ItemType.Passive,
                    new Color(0.9f, 0.7f, 0.15f), 48, Mod("luck", 20f, false, "幸运 +20")),

                // ---- 组合道具 ----
                MakeItem("暴君王冠", "伤害 +10 / 射速 +15%", ItemRarity.Epic, ItemType.Passive,
                    new Color(0.85f, 0.6f, 0.2f), 60,
                    Mod("damage", 10f, false, "伤害 +10"),
                    Mod("firerate", 0.85f, true, "射击间隔 -15%")),
                MakeItem("献祭契约", "伤害 ×1.5 / 生命上限 -30", ItemRarity.Legendary, ItemType.Passive,
                    new Color(0.75f, 0.1f, 0.35f), 70,
                    Mod("damage", 1.5f, true, "伤害 ×1.5"),
                    Mod("maxhealth", -30f, false, "生命上限 -30")),
                MakeItem("完美有机体", "全属性提升", ItemRarity.Legendary, ItemType.Passive,
                    new Color(0.95f, 0.75f, 0.9f), 80,
                    Mod("damage", 8f, false, "伤害 +8"),
                    Mod("maxhealth", 30f, false, "生命上限 +30"),
                    Mod("movespeed", 1.15f, true, "移速 +15%"),
                    Mod("firerate", 0.85f, true, "射击间隔 -15%")),

                // ---- 扩展：弹道与位移 ----
                MakeItem("双生弹芯", "子弹穿透 +1", ItemRarity.Rare, ItemType.Passive,
                    new Color(0.55f, 0.85f, 0.75f), 32, Mod("pierce", 1f, false, "穿透 +1")),
                MakeItem("长弓", "射程 +30%", ItemRarity.Common, ItemType.Passive,
                    new Color(0.62f, 0.55f, 0.35f), 12, Mod("range", 1.3f, true, "射程 +30%")),
                MakeItem("强酸弹头", "子弹速度 +40% / 伤害 +3", ItemRarity.Uncommon, ItemType.Passive,
                    new Color(0.65f, 0.85f, 0.3f), 22,
                    Mod("bulletspeed", 1.4f, true, "子弹速度 +40%"),
                    Mod("damage", 3f, false, "伤害 +3")),
                MakeItem("铁靴", "移速 +0.8", ItemRarity.Common, ItemType.Passive,
                    new Color(0.55f, 0.55f, 0.6f), 10, Mod("movespeed", 0.8f, false, "移速 +0.8")),
                MakeItem("干瘪心脏", "生命上限 +15 / 幸运 +4", ItemRarity.Uncommon, ItemType.Passive,
                    new Color(0.7f, 0.25f, 0.3f), 19,
                    Mod("maxhealth", 15f, false, "生命上限 +15"),
                    Mod("luck", 4f, false, "幸运 +4")),
                MakeItem("玻璃大炮", "伤害 ×1.8 / 生命上限 -40", ItemRarity.Epic, ItemType.Passive,
                    new Color(0.85f, 0.95f, 1f), 52,
                    Mod("damage", 1.8f, true, "伤害 ×1.8"),
                    Mod("maxhealth", -40f, false, "生命上限 -40")),
                MakeItem("幸运符", "幸运 +12", ItemRarity.Rare, ItemType.Passive,
                    new Color(0.95f, 0.8f, 0.45f), 28, Mod("luck", 12f, false, "幸运 +12")),
                MakeItem("连打手套", "射击间隔 ×0.8", ItemRarity.Uncommon, ItemType.Passive,
                    new Color(0.8f, 0.6f, 0.45f), 21, Mod("firerate", 0.8f, true, "射击间隔 -20%")),

                // ---- 主动 ----
                MakeItem("爆破囊", "主动：向四周引爆（Q/E）", ItemRarity.Uncommon, ItemType.Active,
                    new Color(1f, 0.5f, 0.15f), 25),
                MakeItem("时间沙漏", "主动：减速所有敌人 4 秒", ItemRarity.Rare, ItemType.Active,
                    new Color(0.5f, 0.8f, 1f), 40),
                MakeItem("闪现石", "主动：向前方瞬移一段距离", ItemRarity.Rare, ItemType.Active,
                    new Color(0.6f, 0.95f, 0.85f), 36),
                MakeItem("弹幕风暴", "主动：向四周倾泻 12 发子弹", ItemRarity.Epic, ItemType.Active,
                    new Color(1f, 0.75f, 0.3f), 48),

                // ---- 角色专属主动（不进随机池，开局按角色发放）----
                MakeExclusiveActive("残影冲刺", "向前突进一段距离，并进入 0.8 秒无敌", ItemRarity.Rare,
                    new Color(0.35f, 0.65f, 0.95f), 7f),
                MakeExclusiveActive("锻造壁垒", "3 秒内受伤减免 80%，并回复 15 生命", ItemRarity.Rare,
                    new Color(0.85f, 0.45f, 0.25f), 11f),
                MakeExclusiveActive("鲜血祭术", "献祭 12 生命，对全房间敌人造成 3 倍伤害", ItemRarity.Epic,
                    new Color(0.7f, 0.4f, 0.95f), 9f),
                MakeExclusiveActive("磁力抓取", "吸走房间内全部金币，并短暂加速", ItemRarity.Uncommon,
                    new Color(0.55f, 0.85f, 0.45f), 8f),
                MakeExclusiveActive("过载", "5 秒内射速翻倍、伤害 ×1.5，结束后 2 秒更易受伤", ItemRarity.Epic,
                    new Color(0.95f, 0.35f, 0.65f), 12f),

                // ---- 消耗品 ----
                MakeItem("治疗药剂", "消耗品：回复 35 生命", ItemRarity.Common, ItemType.Consumable,
                    new Color(0.4f, 0.9f, 0.45f), 10),
                MakeItem("浓缩血瓶", "消耗品：回复 65 生命", ItemRarity.Uncommon, ItemType.Consumable,
                    new Color(0.3f, 0.85f, 0.4f), 20),
            };

            ApplyItemArtKeys();
        }

        /// <summary>道具名 → 美术键。缺文件时 ItemPedestal 会自动回落方块。</summary>
        private static void ApplyItemArtKeys()
        {
            var map = new Dictionary<string, string>
            {
                { "痛苦之钉", "thorn" }, { "裂魂之刃", "soulblade" }, { "狂怒核心", "rage_core" },
                { "泰坦之力", "titan" }, { "快速扳机", "trigger" }, { "连发装置", "autoloader" },
                { "铁皮护心", "heart_plate" }, { "巨兽之心", "beast_heart" }, { "轻盈之靴", "light_boots" },
                { "疾风斗篷", "gale_cloak" }, { "加长枪管", "barrel" }, { "穿透弹芯", "pierce_core" },
                { "幸运硬币", "lucky_coin" }, { "赌徒之骰", "dice" }, { "暴君王冠", "crown" },
                { "献祭契约", "pact" }, { "完美有机体", "organic" }, { "双生弹芯", "twin_core" },
                { "长弓", "longbow" }, { "强酸弹头", "acid" }, { "铁靴", "iron_boots" },
                { "干瘪心脏", "dry_heart" }, { "玻璃大炮", "glass_cannon" }, { "幸运符", "charm" },
                { "连打手套", "gloves" }, { "爆破囊", "bomb_pouch" }, { "时间沙漏", "hourglass" },
                { "闪现石", "blink_stone" }, { "弹幕风暴", "barrage" }, { "治疗药剂", "potion" },
                { "浓缩血瓶", "big_potion" }
            };

            foreach (var item in itemLibrary)
            {
                if (map.TryGetValue(item.itemName, out var key)) item.artKey = key;
            }
        }

        /// <summary>按稀有度权重抽一个道具。只从已解锁的池子里抽。</summary>
        public static ItemData RollItem(float luck = 0f)
        {
            var all = Items;
            float weightSum = 0f;
            var weights = new float[all.Count];
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].exclusive) { weights[i] = 0f; continue; }   // 角色专属不进随机池
                if (!MetaProgress.IsItemUnlocked(all[i].itemName)) { weights[i] = 0f; continue; }
                weights[i] = RarityWeight(all[i].rarity, luck);
                weightSum += weights[i];
            }

            if (weightSum <= 0f) return all[0];

            float roll = Random.value * weightSum;
            float acc = 0f;
            for (int i = 0; i < all.Count; i++)
            {
                acc += weights[i];
                if (roll <= acc) return all[i];
            }
            return all[all.Count - 1];
        }

        /// <summary>按最低稀有度抽一个道具（祭坛/诅咒房用）。</summary>
        public static ItemData RollItemAtLeast(ItemRarity minRarity, float luck = 0f)
        {
            var pool = new List<ItemData>();
            foreach (var it in Items)
            {
                if (it.exclusive) continue;                              // 角色专属不进祭坛/诅咒池
                if (it.rarity < minRarity) continue;
                if (!MetaProgress.IsItemUnlocked(it.itemName)) continue;
                pool.Add(it);
            }
            if (pool.Count == 0) return RollItem(luck);
            return pool[Random.Range(0, pool.Count)];
        }

        private static float RarityWeight(ItemRarity rarity, float luck)
        {
            float luckBonus = 1f + luck * 0.03f;
            return rarity switch
            {
                ItemRarity.Common => 40f,
                ItemRarity.Uncommon => 24f,
                ItemRarity.Rare => 14f * luckBonus,
                ItemRarity.Epic => 7f * luckBonus,
                ItemRarity.Legendary => 3f * luckBonus,
                _ => 10f
            };
        }

        public static int ShopPrice(int slotIndex)
        {
            return slotIndex switch
            {
                0 => 15,
                1 => 28,
                _ => 45
            };
        }

        public static ItemData FindItemByName(string itemName)
        {
            foreach (var it in Items)
            {
                if (it.itemName == itemName) return it;
            }
            return null;
        }

        /// <summary>调试用：随机敌人（用于测试场景）。</summary>
        public static EnemyData RandomEnemy() => PickWeighted(DefaultEnemyPool());
    }
}
