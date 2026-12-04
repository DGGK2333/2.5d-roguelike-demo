using System.Collections.Generic;
using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 敌方子弹。池化：原先每发都 new 球体 + new 材质，弹幕一密就抖。
    /// </summary>
    public class EnemyProjectile : MonoBehaviour
    {
        private const int PoolSize = 96;
        private const float MaxLife = 5f;

        private static readonly List<EnemyProjectile> pool = new List<EnemyProjectile>(PoolSize);
        private static Transform poolRoot;
        private static int cursor;

        private Vector3 velocity;
        private float damage;
        private float life;

        public static void Spawn(Vector3 position, Vector3 direction, float speed, float damage, Color color)
        {
            var proj = Take();
            if (proj == null) return;

            var tr = proj.transform;
            tr.position = position;
            tr.localScale = Vector3.one * 0.3f;
            VisualFactory.SetColor(proj.gameObject, color);

            proj.velocity = direction.normalized * speed;
            proj.damage = damage;
            proj.life = MaxLife;

            proj.gameObject.SetActive(true);
            proj.enabled = true;
        }

        private static EnemyProjectile Take()
        {
            EnsureRoot();

            for (int i = pool.Count - 1; i >= 0; i--) if (pool[i] == null) pool.RemoveAt(i);

            if (pool.Count < PoolSize)
            {
                var created = Create();
                pool.Add(created);
                return created;
            }

            var picked = pool[cursor];
            cursor = (cursor + 1) % pool.Count;
            return picked;
        }

        private static void EnsureRoot()
        {
            if (poolRoot != null) return;
            poolRoot = new GameObject("~EnemyProjectiles").transform;
            Object.DontDestroyOnLoad(poolRoot.gameObject);
        }

        private static EnemyProjectile Create()
        {
            var go = VisualFactory.CreateGlow(Color.magenta, poolRoot, 0.3f);
            go.name = "EnemyProjectile";

            var col = go.AddComponent<SphereCollider>();
            col.radius = 1.2f;      // 局部缩放 0.3 → 世界半径约 0.36
            col.isTrigger = true;

            var proj = go.AddComponent<EnemyProjectile>();
            go.SetActive(false);
            return proj;
        }

        private void Update()
        {
            transform.position += velocity * Time.deltaTime;
            life -= Time.deltaTime;
            if (life <= 0f) Release();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                var stats = other.GetComponent<PlayerStats>();
                if (stats != null) stats.TakeDamage(damage);
                Release();
                return;
            }

            // 撞墙
            if (other.GetComponent<WallTag>() != null) Release();
        }

        private void Release()
        {
            enabled = false;
            gameObject.SetActive(false);
        }
    }

    /// <summary>墙体标记组件（避免依赖 Tag 配置）。</summary>
    public class WallTag : MonoBehaviour { }
}
