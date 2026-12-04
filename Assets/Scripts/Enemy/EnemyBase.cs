using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 敌人基类。物理转向移动（不依赖 NavMesh），支持近战/远程/自爆三种行为与触须避障。
    /// </summary>
    public class EnemyBase : MonoBehaviour
    {
        [SerializeField] protected EnemyData enemyData;

        protected Transform player;
        protected Rigidbody rb;
        protected Collider bodyCollider;
        protected DungeonRoom room;

        protected float currentHealth;
        protected float lastAttackTime = -99f;
        protected float lastContactDamageTime = -99f;
        protected bool isDead;
        protected Vector3 knockback;
        protected Color bodyColor = Color.red;
        /// <summary>精英标记：数值与外观强化，掉落更好。</summary>
        protected bool elite;
        protected ModelAnimator modelAnim;

        [Header("避障")]
        [SerializeField] private float whiskerLength = 1.4f;
        [SerializeField] private float whiskerAngle = 35f;

        private static int whiskerMask;

        /// <summary>避障射线只打墙体层；层不存在时退回 Default。</summary>
        private static int WhiskerMask
        {
            get
            {
                if (whiskerMask == 0)
                {
                    whiskerMask = LayerMask.GetMask("Wall");
                    if (whiskerMask == 0) whiskerMask = LayerMask.GetMask("Default");
                }
                return whiskerMask;
            }
        }

        protected float slowMultiplier = 1f;
        protected float slowUntil;
        /// <summary>冲锋等临时加速倍率（由子类驱动）。</summary>
        protected float chargeMultiplier = 1f;

        protected float Speed => (enemyData != null ? enemyData.moveSpeed : 2f)
                                 * slowMultiplier * chargeMultiplier * CurseSystem.EnemySpeedMultiplier;
        protected bool IsRanged => enemyData != null && enemyData.behaviorType == EnemyBehaviorType.Ranged;

        /// <summary>施加减速。</summary>
        public void ApplySlow(float multiplier, float duration)
        {
            slowMultiplier = Mathf.Clamp01(multiplier);
            slowUntil = Time.time + duration;
        }

        public EnemyData Data => enemyData;
        public bool IsElite => elite;

        /// <summary>
        /// 精英化：复制一份数据做加成，避免改到共享的 ScriptableObject。
        /// 必须在 Start 前调用（数值在 Start 里结算）。
        /// </summary>
        public void MarkElite()
        {
            if (elite || enemyData == null || enemyData.isBoss) return;
            elite = true;

            var clone = Instantiate(enemyData);
            clone.enemyName = "精英·" + enemyData.enemyName;
            clone.maxHealth = enemyData.maxHealth * 2.2f;
            clone.damage = enemyData.damage * 1.3f;
            clone.moveSpeed = enemyData.moveSpeed * 0.92f;
            clone.minCoins = Mathf.Max(3, enemyData.minCoins * 3);
            clone.maxCoins = Mathf.Max(5, enemyData.maxCoins * 3);
            clone.itemDropChance = Mathf.Clamp01(enemyData.itemDropChance + 0.35f);
            clone.debugColor = new Color(1f, 0.82f, 0.32f);
            enemyData = clone;

            gameObject.name = clone.enemyName;
            transform.localScale *= 1.3f;
        }
        public bool IsDead => isDead;
        public float HealthPercent => enemyData == null ? 0f : currentHealth / Mathf.Max(1f, enemyData.maxHealth);

        /// <summary>由生成器注入配置（替代序列化字段，便于运行时生成）。</summary>
        public virtual void Configure(EnemyData data, DungeonRoom ownerRoom)
        {
            enemyData = data;
            room = ownerRoom;
            gameObject.name = data != null ? data.enemyName : "Enemy";
            bodyColor = data != null ? data.debugColor : Color.red;
        }

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody>();
            bodyCollider = GetComponent<Collider>();
        }

        protected virtual void Start()
        {
            if (enemyData == null)
            {
                Debug.LogWarning($"{name} 未配置 EnemyData");
                currentHealth = 10f;
            }
            else
            {
                currentHealth = enemyData.maxHealth;
            }

            if (bodyCollider != null) bodyCollider.isTrigger = false;

            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;

            BuildVisual();
            if (elite) AddEliteAura();
            modelAnim = GetComponentInChildren<ModelAnimator>();
            VisualFactory.CreateBlobShadow(transform, 0.5f, -0.48f);
            StartCoroutine(SpawnPop());
            EventManager.OnEnemySpawned.Invoke(gameObject);
        }

        /// <summary>进场动画：从压扁到正常，避免凭空出现。</summary>
        private System.Collections.IEnumerator SpawnPop()
        {
            var visual = transform.Find("Visual");
            if (visual == null) yield break;

            float dur = 0.22f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                float s = Mathf.Lerp(0.25f, 1f, k * k);
                visual.localScale = new Vector3(s, Mathf.Lerp(1.6f, 1f, k), s);
                yield return null;
            }
            visual.localScale = Vector3.one;
        }

        /// <summary>外观目标高度（世界单位）。Boss 会覆盖：它的根节点有额外缩放。</summary>
        protected virtual float VisualHeight => enemyData != null && enemyData.isBoss ? 2.8f : 1.35f;

        /// <summary>构建外观。有美术资源就实例化模型，否则用占位块。</summary>
        protected virtual void BuildVisual()
        {
            var visual = new GameObject("Visual");
            visual.transform.SetParent(transform, false);

            string artKey = !string.IsNullOrEmpty(enemyData != null ? enemyData.artKey : null)
                ? enemyData.artKey
                : null;

            if (artKey != null)
            {
                var model = ArtLibrary.Spawn(ArtLibrary.Category.Enemies, artKey,
                    visual.transform, VisualHeight, Vector3.zero);
                if (model != null) return;
            }

            if (enemyData != null && enemyData.modelPrefab != null)
            {
                var model = Instantiate(enemyData.modelPrefab, visual.transform);
                ArtLibrary.Normalize(model, VisualHeight, Vector3.zero);
                return;
            }

            // 占位块
            var body = VisualFactory.CreatePrimitive(PrimitiveType.Cube, bodyColor, visual.transform,
                Vector3.zero, new Vector3(0.9f, 0.9f, 0.9f));
            body.name = "Body";

            var eye = VisualFactory.CreatePrimitive(PrimitiveType.Cube, Color.white, body.transform,
                new Vector3(0f, 0.15f, 0.45f), new Vector3(0.35f, 0.25f, 0.15f));
            eye.name = "Eye";
            var eyeCol = eye.GetComponent<Collider>();
            if (eyeCol != null) Object.Destroy(eyeCol);
        }

        /// <summary>
        /// 精英光环：脚下金色光环 + 体心一点小光源。
        /// 原先是一个半径 0.9 的实心发光球罩在身上，加上精英还放大 1.3 倍，
        /// 结果整只怪被球盖住、看起来就是「变成一个光球」。改成贴地光环后就只剩轮廓。
        /// </summary>
        private void AddEliteAura()
        {
            var light = gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.78f, 0.3f);
            light.range = 4.5f;
            light.intensity = 1.1f;
            light.shadows = LightShadows.None;

            var aura = VisualFactory.CreateAura(new Color(1f, 0.78f, 0.3f), transform, 0.85f, -0.47f);
            aura.name = "EliteAura";

            var core = VisualFactory.CreateGlow(new Color(1f, 0.86f, 0.5f), transform, 0.42f);
            core.name = "EliteCore";
            core.transform.localPosition = new Vector3(0f, 0.62f, 0f);
        }

        protected void TickSlow()
        {
            if (slowMultiplier < 1f && Time.time >= slowUntil) slowMultiplier = 1f;
        }

        protected virtual void FixedUpdate()
        {
            TickSlow();
            if (isDead || player == null || enemyData == null) return;

            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            Vector3 dir = distance > 0.001f ? toPlayer / distance : Vector3.zero;

            // 房间已激活时全房间仇恨，避免敌人卡在远处不打
            bool aggro = (room != null && room.IsActive) || distance <= enemyData.detectionRange;
            if (!aggro)
            {
                SlowTo(Vector3.zero, 6f);
                return;
            }

            Vector3 moveDir = dir;

            if (IsRanged)
            {
                float ideal = enemyData.attackRange * 0.75f;
                if (distance < ideal * 0.85f) moveDir = -dir;
                else if (distance < ideal * 1.15f) moveDir = Vector3.zero;
            }

            if (moveDir.sqrMagnitude > 0.01f)
            {
                moveDir = AvoidWalls(moveDir);
            }

            Vector3 finalVel = moveDir * Speed + knockback;
            Vector3 next = rb.position + finalVel * Time.fixedDeltaTime;

            if (room != null && !room.ContainsXZ(next, 0.6f))
            {
                finalVel = Vector3.ClampMagnitude(finalVel, Speed * 0.2f);
            }

            rb.velocity = new Vector3(finalVel.x, rb.velocity.y, finalVel.z);
            knockback = Vector3.Lerp(knockback, Vector3.zero, 8f * Time.fixedDeltaTime);

            if (modelAnim != null)
            {
                if (moveDir.sqrMagnitude > 0.01f) modelAnim.Walk();
                else modelAnim.Idle();
            }

            Vector3 faceDir = moveDir.sqrMagnitude > 0.01f ? moveDir : dir;
            if (faceDir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(faceDir, Vector3.up), 10f * Time.fixedDeltaTime);
            }

            switch (enemyData.behaviorType)
            {
                case EnemyBehaviorType.Chase:
                case EnemyBehaviorType.Patrol:
                    if (distance <= enemyData.attackRange) TryAttack();
                    break;
                case EnemyBehaviorType.Ranged:
                    if (distance <= enemyData.attackRange) TryAttack();
                    break;
                case EnemyBehaviorType.Explode:
                    if (distance <= enemyData.attackRange) Explode();
                    break;
            }
        }

        private Vector3 AvoidWalls(Vector3 dir)
        {
            // 只看墙层：原先打 Default 会把旁边的敌人和玩家也当墙，敌人于是绕着同伴打转
            int mask = WhiskerMask;
            Vector3 origin = transform.position + Vector3.up * 0.5f;

            if (!Physics.Raycast(origin, dir, whiskerLength, mask, QueryTriggerInteraction.Ignore))
                return dir;

            Vector3 left = Quaternion.Euler(0, -whiskerAngle, 0) * dir;
            Vector3 right = Quaternion.Euler(0, whiskerAngle, 0) * dir;

            bool leftClear = !Physics.Raycast(origin, left, whiskerLength, mask, QueryTriggerInteraction.Ignore);
            bool rightClear = !Physics.Raycast(origin, right, whiskerLength, mask, QueryTriggerInteraction.Ignore);

            if (leftClear && rightClear) return Random.value < 0.5f ? left : right;
            if (leftClear) return left;
            if (rightClear) return right;

            return Quaternion.Euler(0, 90, 0) * dir;
        }

        private void SlowTo(Vector3 dir, float rate)
        {
            rb.velocity = Vector3.Lerp(rb.velocity, dir, rate * Time.fixedDeltaTime);
        }

        protected virtual void TryAttack()
        {
            if (Time.time < lastAttackTime + enemyData.attackCooldown) return;
            lastAttackTime = Time.time;
            Attack();
        }

        protected virtual void Attack()
        {
            if (IsRanged) FireProjectile();
            else MeleeHit();
        }

        protected virtual void MeleeHit()
        {
            var stats = player.GetComponent<PlayerStats>();
            if (stats != null) stats.TakeDamage(enemyData.damage);
        }

        protected virtual void FireProjectile()
        {
            Vector3 dir = (player.position - transform.position);
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = transform.forward;
            EnemyProjectile.Spawn(transform.position + Vector3.up * 0.4f, dir.normalized,
                enemyData.bulletSpeed, enemyData.damage, new Color(0.9f, 0.3f, 0.9f));
        }

        protected virtual void Explode()
        {
            Vector3 center = transform.position;
            float radius = enemyData.attackRange + 0.8f;
            var hits = Physics.OverlapSphere(center, radius);
            foreach (var hit in hits)
            {
                if (!hit.CompareTag("Player")) continue;
                var stats = hit.GetComponent<PlayerStats>();
                if (stats != null) stats.TakeDamage(enemyData.damage);
            }
            SpawnExplosionVisual(center, radius);
            Die();
        }

        private void SpawnExplosionVisual(Vector3 center, float radius)
        {
            // 光团与粒子都进池，和命中反馈共用同一条路径
            ImpactFx.Explosion(center + Vector3.up * 0.4f, new Color(1f, 0.6f, 0.2f), radius);
        }

        /// <summary>接触伤害（贴脸时持续掉血，受冷却限制）。</summary>
        private void OnCollisionStay(Collision collision)
        {
            if (isDead || enemyData == null) return;
            if (!collision.collider.CompareTag("Player")) return;
            if (enemyData.behaviorType == EnemyBehaviorType.Explode) return;
            if (Time.time < lastContactDamageTime + enemyData.attackCooldown) return;

            lastContactDamageTime = Time.time;
            var stats = collision.collider.GetComponent<PlayerStats>();
            if (stats != null) stats.TakeDamage(enemyData.damage * 0.45f);
        }

        public virtual void TakeDamage(float damage, Vector3? sourcePosition = null)
        {
            if (isDead || enemyData == null) return;

            currentHealth -= damage;
            DamageNumber.Spawn(transform.position + Vector3.up * 1.1f, damage, false);
            ImpactFx.Hit(transform.position + Vector3.up * 0.9f, bodyColor, 5, 3.2f);

            if (sourcePosition.HasValue)
            {
                Vector3 push = transform.position - sourcePosition.Value;
                push.y = 0f;
                if (push.sqrMagnitude > 0.0001f)
                    knockback = push.normalized * Mathf.Min(6f, damage * 0.18f);
            }

            if (currentHealth <= 0f) Die();
        }

        protected virtual void Die()
        {
            if (isDead) return;
            isDead = true;

            if (GameManager.Instance != null) GameManager.Instance.Stats.RecordKill();

            EventManager.OnEnemyDied.Invoke(gameObject);
            if (room != null) room.NotifyEnemyDied(this);

            ImpactFx.Burst(transform.position + Vector3.up * 0.8f, bodyColor, 14, 6f);
            Sfx.Play(SfxType.EnemyDie, 0.4f);

            LootDrop.DropFor(enemyData, transform.position);

            // 死亡动画期间不再参与碰撞和移动
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
            if (rb != null)
            {
                rb.velocity = Vector3.zero;
                rb.isKinematic = true;
            }

            if (modelAnim != null && modelAnim.HasAnimation)
            {
                modelAnim.Death();
                Destroy(gameObject, 1.1f);
            }
            else
            {
                Destroy(gameObject, 0.1f);
            }
        }
    }
}
