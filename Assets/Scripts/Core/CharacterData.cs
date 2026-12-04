using System.Collections.Generic;
using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>可选角色：属性倍率 + 初始道具 + 解锁成本。</summary>
    public class CharacterData
    {
        public string id;
        public string name;
        public string desc;
        /// <summary>角色专属被动的一句话说明（同时显示在准备界面）。</summary>
        public string perk;
        public Color color = Color.white;

        // 相对基础值的倍率
        public float healthMul = 1f;
        public float speedMul = 1f;
        public float damageMul = 1f;
        public float fireRateMul = 1f;
        public float luckFlat;

        public int unlockCost;
        public string startingItemName;
        /// <summary>角色专属主动道具名（开局直接进主动槽 1）。</summary>
        public string startingActiveName;
    }

    /// <summary>角色表。</summary>
    public static class CharacterDatabase
    {
        private static List<CharacterData> all;

        public static List<CharacterData> All
        {
            get
            {
                if (all == null) Build();
                return all;
            }
        }

        public static CharacterData Default => All[0];

        private static void Build()
        {
            all = new List<CharacterData>
            {
                new CharacterData
                {
                    id = "runner",
                    name = "逃亡者",
                    desc = "均衡。没有短板，也没有长处。",
                    perk = "冲刺后的 0.7 秒内伤害 +35%",
                    color = new Color(0.35f, 0.65f, 0.95f),
                    unlockCost = 0,
                    startingActiveName = "残影冲刺"
                },
                new CharacterData
                {
                    id = "smith",
                    name = "铁匠",
                    desc = "生命上限 +40%，伤害 +15%，移速 −12%。",
                    perk = "每进入新房间，第一次受伤减免 60%",
                    color = new Color(0.85f, 0.45f, 0.25f),
                    healthMul = 1.4f,
                    speedMul = 0.88f,
                    damageMul = 1.15f,
                    fireRateMul = 1.12f,
                    unlockCost = 25,
                    startingActiveName = "锻造壁垒"
                },
                new CharacterData
                {
                    id = "warlock",
                    name = "术士",
                    desc = "伤害 +35%，幸运 +6，生命上限 −20%。",
                    perk = "击杀敌人有 25% 概率回复 4 生命",
                    color = new Color(0.7f, 0.4f, 0.95f),
                    healthMul = 0.8f,
                    speedMul = 1.05f,
                    damageMul = 1.35f,
                    luckFlat = 6f,
                    unlockCost = 35,
                    startingActiveName = "鲜血祭术"
                },
                new CharacterData
                {
                    id = "scavenger",
                    name = "拾荒者",
                    desc = "移速 +22%，幸运 +5，生命上限 −10%。自带幸运符。",
                    perk = "每清空一个房间额外获得 3 金币",
                    color = new Color(0.55f, 0.85f, 0.45f),
                    healthMul = 0.9f,
                    speedMul = 1.22f,
                    luckFlat = 5f,
                    startingItemName = "幸运符",
                    unlockCost = 30,
                    startingActiveName = "磁力抓取"
                },
                new CharacterData
                {
                    id = "maniac",
                    name = "疯子",
                    desc = "伤害 +20%、射速 +15%，只有 75% 生命。自带爆破囊。",
                    perk = "生命低于 40% 时射速大幅提升、伤害 +15%",
                    color = new Color(0.95f, 0.35f, 0.65f),
                    healthMul = 0.75f,
                    speedMul = 1.1f,
                    damageMul = 1.2f,
                    fireRateMul = 0.85f,
                    startingItemName = "爆破囊",
                    unlockCost = 45,
                    startingActiveName = "过载"
                }
            };
        }

        public static CharacterData Get(string id)
        {
            foreach (var c in All)
            {
                if (c.id == id) return c;
            }
            return Default;
        }
    }
}
