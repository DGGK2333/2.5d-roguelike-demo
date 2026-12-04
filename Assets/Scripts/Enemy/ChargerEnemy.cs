using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>冲锋怪：周期性高速直线冲刺，冲刺时碰撞伤害翻倍。</summary>
    public class ChargerEnemy : EnemyBase
    {
        private float nextChargeTime;
        private float chargeUntil;
        private Vector3 chargeDir;

        private const float ChargeInterval = 3.4f;
        private const float ChargeDuration = 0.42f;
        private const float ChargeMultiplier = 3.2f;

        protected override void Start()
        {
            base.Start();
            nextChargeTime = Time.time + 1.5f;
        }

        protected override void FixedUpdate()
        {
            TickSlow();

            // 死亡后 rb 已转 kinematic，再写 velocity 会被静默忽略并每物理步刷一条警告
            if (isDead) return;

            bool charging = Time.time < chargeUntil;
            chargeMultiplier = charging ? ChargeMultiplier : 1f;

            if (charging)
            {
                rb.velocity = new Vector3(chargeDir.x * Speed, rb.velocity.y, chargeDir.z * Speed);
                transform.rotation = Quaternion.LookRotation(chargeDir);
                return;
            }

            base.FixedUpdate();

            if (player != null && enemyData != null &&
                Time.time >= nextChargeTime &&
                Vector3.Distance(transform.position, player.position) <= enemyData.detectionRange)
            {
                BeginCharge();
            }
        }

        private void BeginCharge()
        {
            Vector3 dir = player.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;

            chargeDir = dir.normalized;
            chargeUntil = Time.time + ChargeDuration;
            nextChargeTime = Time.time + ChargeInterval;
            Sfx.Play(SfxType.Hit, 0.25f);
        }

        private void OnCollisionStay(Collision collision)
        {
            if (isDead || Time.time >= chargeUntil) return;
            if (!collision.collider.CompareTag("Player")) return;

            var stats = collision.collider.GetComponent<PlayerStats>();
            if (stats != null) stats.TakeDamage(enemyData.damage);
        }
    }
}
