using System.Collections.Generic;
using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 玩家子弹。用 transform 推进（Kinematic）而不是物理速度，
    /// 避免「在未激活对象上写 velocity 被静默忽略」这类问题。
    /// </summary>
    public class Bullet : MonoBehaviour
    {
        private float damage;
        private float speed;
        private float maxDistance;
        private Vector3 startPosition;
        private BulletPool pool;
        private int remainingPierce;
        private bool critical;
        private bool active;
        private readonly HashSet<EnemyBase> hitEnemies = new HashSet<EnemyBase>();

        public void Initialize(float damage, float speed, float maxDistance, BulletPool bulletPool)
        {
            this.damage = damage;
            this.speed = speed;
            this.maxDistance = maxDistance;
            this.pool = bulletPool;
            this.startPosition = transform.position;
            this.active = true;
            hitEnemies.Clear();
        }

        public void SetCritical(bool crit)
        {
            critical = crit;
            VisualFactory.SetColor(gameObject, crit
                ? new Color(1f, 0.85f, 0.2f)
                : new Color(0.55f, 0.92f, 1f));
        }

        public void SetPierce(int pierce) => remainingPierce = Mathf.Max(0, pierce);

        private void Update()
        {
            if (!active) return;

            float step = speed * Time.deltaTime;
            transform.position += transform.forward * step;

            // 高速时补一条射线，防止穿模漏判
            if (Physics.Raycast(transform.position - transform.forward * step, transform.forward,
                    out var hit, step, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != null) HitTarget(hit.collider, hit.point);
            }

            if (Vector3.Distance(startPosition, transform.position) > maxDistance)
            {
                ReturnToPool();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!active) return;
            HitTarget(other, transform.position);
        }

        /// <summary>命中结算（触发体与射线补投共用）。</summary>
        private void HitTarget(Collider other, Vector3 point)
        {
            if (!active || other == null) return;
            if (other.CompareTag("Player")) return;

            var enemy = other.GetComponentInParent<EnemyBase>();
            if (enemy != null)
            {
                if (hitEnemies.Contains(enemy)) return;
                hitEnemies.Add(enemy);

                enemy.TakeDamage(damage, point);
                if (critical) DamageNumber.Spawn(enemy.transform.position + Vector3.up * 1.3f, damage, true);

                SpawnHitFlash(enemy.transform.position);

                // 暴击给更强的迸溅和短促顿帧，普通命中只给小火星
                var impact = enemy.transform.position + Vector3.up * 1.1f;
                if (critical)
                {
                    ImpactFx.Burst(impact, new Color(1f, 0.85f, 0.3f), 16, 7f);
                    ImpactFx.HitStop(0.05f);
                }
                else
                {
                    ImpactFx.Hit(impact, new Color(0.6f, 0.92f, 1f), 7, 4f);
                }

                Sfx.Play(SfxType.Hit, 0.3f);

                if (remainingPierce > 0) remainingPierce--;
                else ReturnToPool();
                return;
            }

            if (other.GetComponent<WallTag>() != null || other.GetComponent<DoorTrigger>() != null)
            {
                SpawnHitFlash(point);
                ReturnToPool();
            }
        }

        private void SpawnHitFlash(Vector3 pos)
        {
            var flash = VisualFactory.CreateGlow(new Color(0.6f, 0.9f, 1f), null, 0.5f);
            flash.transform.position = pos + Vector3.up * 0.6f;
            Object.Destroy(flash, 0.08f);
        }

        private void ReturnToPool()
        {
            active = false;
            if (pool != null) pool.Return(gameObject);
            else Destroy(gameObject);
        }
    }
}
