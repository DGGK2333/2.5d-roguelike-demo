using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 实用工具类
    /// </summary>
    public static class GameUtils
    {
        public static Color GetRarityColor(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Common:
                    return Color.white;
                case ItemRarity.Uncommon:
                    return Color.green;
                case ItemRarity.Rare:
                    return Color.blue;
                case ItemRarity.Epic:
                    return new Color(0.6f, 0.2f, 0.8f);
                case ItemRarity.Legendary:
                    return new Color(1f, 0.5f, 0f);
                default:
                    return Color.white;
            }
        }

        public static bool RollCritical(float luckValue)
        {
            float critChance = Mathf.Clamp(0.05f + luckValue * 0.01f, 0f, 0.5f);
            return Random.value < critChance;
        }

        public static float CalculateCriticalDamage(float baseDamage, bool isCritical)
        {
            return isCritical ? baseDamage * 2f : baseDamage;
        }

        public static Vector3 GetRandomPositionInCircle(Vector3 center, float radius)
        {
            Vector2 randomCircle = Random.insideUnitCircle * radius;
            return center + new Vector3(randomCircle.x, 0, randomCircle.y);
        }

        // ---------- 玩家引用缓存 ----------

        private static Transform cachedPlayer;

        /// <summary>
        /// 玩家 Transform 的缓存入口。原先各房间/道具在每个 Update 里
        /// FindGameObjectWithTag("Player")，场景里道具一多就是持续的全局搜索；
        /// 这里缓存一次，物体被销毁（重开场景）后自动失效并重新查找。
        /// </summary>
        public static Transform Player
        {
            get
            {
                if (cachedPlayer != null) return cachedPlayer;
                var go = GameObject.FindGameObjectWithTag("Player");
                cachedPlayer = go != null ? go.transform : null;
                return cachedPlayer;
            }
        }

        /// <summary>主动清缓存（换场景/重开时调用，正常靠销毁自愈即可）。</summary>
        public static void ClearPlayerCache() => cachedPlayer = null;
    }
}
