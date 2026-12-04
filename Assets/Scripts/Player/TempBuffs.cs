using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 临时增益计时器（主动道具用）。
    /// 只写 <see cref="PlayerStats"/> 的 Buff 乘区（Damage / FireRate / Incoming），
    /// 不碰 CharacterPerks 每帧覆写的角色乘区，两者可叠加互不干扰。
    /// </summary>
    public class TempBuffs : MonoBehaviour
    {
        private PlayerStats stats;

        private float damageMul = 1f, damageUntil;
        private float fireMul = 1f, fireUntil;
        private float incomingMul = 1f, incomingUntil;
        private float moveMul = 1f, moveUntil;

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
        }

        private void Update()
        {
            if (stats == null) return;

            if (damageUntil > 0f && Time.time >= damageUntil) { damageMul = 1f; damageUntil = 0f; }
            if (fireUntil > 0f && Time.time >= fireUntil) { fireMul = 1f; fireUntil = 0f; }
            if (incomingUntil > 0f && Time.time >= incomingUntil) { incomingMul = 1f; incomingUntil = 0f; }
            if (moveUntil > 0f && Time.time >= moveUntil) { moveMul = 1f; moveUntil = 0f; }

            stats.BuffDamageMultiplier = damageMul;
            stats.BuffFireRateMultiplier = fireMul;
            stats.BuffIncomingDamageMultiplier = incomingMul;
            stats.BuffMoveSpeedMultiplier = moveMul;
        }

        /// <summary>伤害倍率增益（&gt;1 增伤）。</summary>
        public void AddDamage(float multiplier, float seconds)
        {
            damageMul = multiplier;
            damageUntil = Time.time + Mathf.Max(0.1f, seconds);
            if (stats != null) stats.BuffDamageMultiplier = damageMul;
        }

        /// <summary>射速增益：传递增间隔倍率（&lt;1 更快）。</summary>
        public void AddFireRate(float intervalMultiplier, float seconds)
        {
            fireMul = intervalMultiplier;
            fireUntil = Time.time + Mathf.Max(0.1f, seconds);
            if (stats != null) stats.BuffFireRateMultiplier = fireMul;
        }

        /// <summary>减伤增益：传承伤倍率（&lt;1 更硬）。</summary>
        public void AddIncomingDamage(float multiplier, float seconds)
        {
            incomingMul = multiplier;
            incomingUntil = Time.time + Mathf.Max(0.1f, seconds);
            if (stats != null) stats.BuffIncomingDamageMultiplier = incomingMul;
        }

        /// <summary>移速增益（&gt;1 更快）。</summary>
        public void AddMoveSpeed(float multiplier, float seconds)
        {
            moveMul = multiplier;
            moveUntil = Time.time + Mathf.Max(0.1f, seconds);
            if (stats != null) stats.BuffMoveSpeedMultiplier = moveMul;
        }

        /// <summary>清空全部增益（换角色 / 重开时回滚）。</summary>
        public void ClearAll()
        {
            damageMul = fireMul = incomingMul = moveMul = 1f;
            damageUntil = fireUntil = incomingUntil = moveUntil = 0f;
            if (stats != null)
            {
                stats.BuffDamageMultiplier = 1f;
                stats.BuffFireRateMultiplier = 1f;
                stats.BuffIncomingDamageMultiplier = 1f;
                stats.BuffMoveSpeedMultiplier = 1f;
            }
        }
    }
}
