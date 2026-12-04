using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 道具数据配置 - ScriptableObject
    /// </summary>
    [CreateAssetMenu(fileName = "ItemData", menuName = "Roguelike/Item Data")]
    public class ItemData : ScriptableObject
    {
        [Header("基础信息")]
        public string itemName = "道具";
        [TextArea(2, 3)] public string description = "道具描述";
        public Sprite icon;                       // 预留：正式 UI 图标
        public Color iconColor = Color.white;     // 占位：用颜色区分
        public GameObject worldModelPrefab;       // 预留：替换为正式 3D 模型
        public string artKey;                     // Resources/Art/Items/{artKey}.prefab

        [Header("类型")]
        public ItemType itemType = ItemType.Passive;
        public ItemRarity rarity = ItemRarity.Common;

        [Header("属性修改（被动）")]
        public StatModifier[] statModifiers;

        [Header("主动效果")]
        public float cooldown = 5f;
        public int maxCharges = 1;                // -1 = 无限

        [Header("获取途径")]
        /// <summary>角色专属：不进随机池 / 商店 / 局外解锁列表，只靠开局发放。</summary>
        public bool exclusive = false;

        [Header("经济")]
        public int shopPrice = 15;
    }

    public enum ItemType
    {
        Passive,    // 被动（永久属性）
        Active,     // 主动（Q/E 触发）
        Consumable  // 消耗品（立即生效）
    }

    public enum ItemRarity
    {
        Common,
        Uncommon,
        Rare,
        Epic,
        Legendary
    }

    [System.Serializable]
    public class StatModifier
    {
        public string statName;   // maxhealth / damage / movespeed / firerate / bulletspeed / range / luck
        public float value;
        public bool isMultiplier = false;

        [TextArea(1, 2)]
        public string displayText;
    }
}
