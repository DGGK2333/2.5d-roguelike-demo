using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>敌方子弹。</summary>
    public class EnemyProjectile : MonoBehaviour
    {
        private Vector3 velocity;
        private float damage;
        private float life;

        public static void Spawn(Vector3 position, Vector3 direction, float speed, float damage, Color color)
        {
            var go = VisualFactory.CreateGlow(color, null, 0.3f);
            go.name = "EnemyProjectile";
            go.transform.position = position;

            var col = go.AddComponent<SphereCollider>();
            col.radius = 1.2f;      // 局部缩放 0.3 → 世界半径约 0.36
            col.isTrigger = true;

            var proj = go.AddComponent<EnemyProjectile>();
            proj.velocity = direction.normalized * speed;
            proj.damage = damage;
            proj.life = 5f;
        }

        private void Update()
        {
            transform.position += velocity * Time.deltaTime;
            life -= Time.deltaTime;
            if (life <= 0f) Destroy(gameObject);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                var stats = other.GetComponent<PlayerStats>();
                if (stats != null) stats.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }

            // 撞墙
            var wall = other.GetComponent<WallTag>();
            if (wall != null) Destroy(gameObject);
        }
    }

    /// <summary>墙体标记组件（避免依赖 Tag 配置）。</summary>
    public class WallTag : MonoBehaviour { }
}
