using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>玩家射击：带暴击与子弹池。</summary>
    [RequireComponent(typeof(PlayerStats))]
    public class PlayerCombat : MonoBehaviour
    {
        [SerializeField] private GameObject bulletPrefab;
        [SerializeField] private Transform firePoint;
        [SerializeField] private bool autoFire = true;
        [SerializeField] private int bulletPoolSize = 60;

        private PlayerStats stats;
        private float nextFireTime;
        private BulletPool bulletPool;

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
        }

        /// <summary>运行时注入子弹预制体与发射点。</summary>
        public void Configure(GameObject prefab, Transform origin)
        {
            bulletPrefab = prefab;
            firePoint = origin;
            if (bulletPool == null && bulletPrefab != null)
            {
                bulletPool = new BulletPool(bulletPrefab, bulletPoolSize, true);
            }
        }

        private void Start()
        {
            // Configure 可能已经建过池，别再建第二份
            if (bulletPool == null && bulletPrefab != null)
            {
                bulletPool = new BulletPool(bulletPrefab, bulletPoolSize, true);
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            if (stats.IsDead) return;

            bool wantsFire = autoFire || Input.GetButton("Fire1") || Input.GetKey(KeyCode.Space);
            if (wantsFire && Time.time >= nextFireTime)
            {
                Fire();
                nextFireTime = Time.time + stats.FireRate * stats.FireRateMultiplier * stats.BuffFireRateMultiplier;
            }
        }

        private void Fire()
        {
            if (bulletPool == null) return;

            GameObject bullet = bulletPool.Get();
            if (bullet == null) return;

            Transform origin = firePoint != null ? firePoint : transform;
            bullet.transform.position = origin.position + origin.forward * 0.8f + Vector3.up * 0.35f;
            bullet.transform.rotation = origin.rotation;
            bullet.SetActive(true);          // 先激活，再注入参数

            bool crit = GameUtils.RollCritical(stats.Luck);
            float damage = stats.Damage * stats.DamageMultiplier * stats.BuffDamageMultiplier;
            if (crit) damage *= 2f;

            var b = bullet.GetComponent<Bullet>();
            if (b != null)
            {
                b.Initialize(damage, stats.BulletSpeed, stats.AttackRange, bulletPool);
                b.SetCritical(crit);
                b.SetPierce(stats.Pierce);
            }

            Sfx.Play(SfxType.Shoot, 0.45f);
        }
    }

    /// <summary>通用对象池。</summary>
    public class BulletPool
    {
        private readonly GameObject prefab;
        private readonly System.Collections.Generic.Queue<GameObject> pool;
        private readonly Transform parent;

        public BulletPool(GameObject prefab, int initialSize, bool pooling = true)
        {
            this.prefab = prefab;
            pool = new System.Collections.Generic.Queue<GameObject>(initialSize);
            parent = new GameObject($"Pool_{prefab.name}").transform;

            for (int i = 0; i < initialSize; i++) pool.Enqueue(CreateNew());
        }

        private GameObject CreateNew()
        {
            GameObject obj = Object.Instantiate(prefab, parent);
            obj.SetActive(false);
            return obj;
        }

        public GameObject Get()
        {
            if (pool.Count == 0) return CreateNew();
            return pool.Dequeue();
        }

        public void Return(GameObject obj)
        {
            if (obj == null) return;
            obj.SetActive(false);
            obj.transform.SetParent(parent);
            pool.Enqueue(obj);
        }
    }
}
