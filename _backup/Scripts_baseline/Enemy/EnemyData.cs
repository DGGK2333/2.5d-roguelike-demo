using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 敌人数据配置 - ScriptableObject
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyData", menuName = "Roguelike/Enemy Data")]
    public class EnemyData : ScriptableObject
    {
        [Header("基础属性")]
        public string enemyName = "敌人";
        public float maxHealth = 50f;
        public float moveSpeed = 3f;
        public float damage = 10f;

        [Header("AI行为")]
        public EnemyBehaviorType behaviorType = EnemyBehaviorType.Chase;
        public float detectionRange = 10f;
        public float attackRange = 2f;
        public float attackCooldown = 1f;
        public float bulletSpeed = 9f;

        [Header("Boss")]
        public bool isBoss = false;
        /// <summary>Boss 出招风格（由层数轮换）。</summary>
        public BossPattern bossPattern = BossPattern.Colossus;

        [Header("组件类型")]
        public EnemyArchetype archetype = EnemyArchetype.Basic;

        [Header("掉落物")]
        public int minCoins = 1;
        public int maxCoins = 5;
        [Range(0f, 1f)] public float itemDropChance = 0.08f;

        [Header("视觉")]
        public GameObject modelPrefab;      // 旧接口：直接指定预制体
        public string artKey;               // 新接口：Resources/Art/Enemies/{artKey}.prefab
        public Color debugColor = Color.red;
    }

    /// <summary>
    /// 敌人AI行为类型
    /// </summary>
    public enum EnemyBehaviorType
    {
        Chase,      // 追逐玩家
        Ranged,     // 远程攻击（保持距离）
        Explode,    // 靠近后自爆
        Patrol      // 巡逻（未发现玩家时）
    }

    /// <summary>使用哪种组件实现（决定特殊机制）。</summary>
    public enum EnemyArchetype
    {
        Basic,
        Boss,
        Charger,
        Splitter
    }

    /// <summary>Boss 出招风格：轮换不同压力来源，避免每层都是同一套。</summary>
    public enum BossPattern
    {
        Colossus,   // 近战 + 重冲撞
        Arcanist,   // 弹幕压制
        Summoner    // 召唤小怪干扰
    }
}
