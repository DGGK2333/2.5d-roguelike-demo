using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// Boss：血量过半进入二阶段。按 bossPattern 轮换三种风格：
    /// 巨像（近战 + 冲撞）、术士（弹幕压制）、母体（召唤小怪）。
    /// </summary>
    public class BossEnemy : EnemyBase
    {
        private int attackCounter;
        private float chargeStartAt;
        private float chargeUntil;
        private Vector3 chargeDir;
        private bool phaseTwo;
        private int summonedCount;

        /// <summary>Boss 整体尺寸放大倍率（碰撞体也跟着放大）。</summary>
        private const float BossScale = 1.9f;
        /// <summary>Boss 外观的世界高度（ArtLibrary 按世界包围盒归一化，所以这里是世界单位）。</summary>
        private const float BossWorldHeight = 2.8f;

        private BossPattern Pattern => enemyData != null ? enemyData.bossPattern : BossPattern.Colossus;

        protected override float VisualHeight => BossWorldHeight;

        protected override void Start()
        {
            // 先放大根节点再建外观：原来的顺序是「按 2.8 建好模型 → 再整体 ×1.9」，
            // 结果 Boss 实际有 5.3 米高，穿出 3 米的墙顶，碰撞体却只有 2.2 米。
            transform.localScale = Vector3.one * BossScale;
            base.Start();
        }

        protected override void BuildVisual()
        {
            var visual = new GameObject("Visual");
            visual.transform.SetParent(transform, false);

            string artKey = enemyData != null && !string.IsNullOrEmpty(enemyData.artKey)
                ? enemyData.artKey
                : "boss";

            var model = ArtLibrary.Spawn(ArtLibrary.Category.Enemies, artKey,
                visual.transform, VisualHeight, Vector3.zero);

            // 术士 / 母体还没有专属模型，缺文件就退回通用 Boss 模型，别掉到占位方块
            if (model == null && artKey != "boss")
            {
                model = ArtLibrary.Spawn(ArtLibrary.Category.Enemies, "boss",
                    visual.transform, VisualHeight, Vector3.zero);
            }

            if (model != null)
            {
                AddBossLight();
                return;
            }

            var body = VisualFactory.CreatePrimitive(PrimitiveType.Cube, bodyColor, visual.transform,
                Vector3.zero, new Vector3(1f, 1f, 1f));
            body.name = "Body";

            var crown = VisualFactory.CreatePrimitive(PrimitiveType.Cylinder, new Color(1f, 0.82f, 0.25f),
                body.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.75f, 0.08f, 0.75f));
            crown.name = "Crown";
            Destroy(crown.GetComponent<Collider>());

            var eye = VisualFactory.CreatePrimitive(PrimitiveType.Cube, new Color(1f, 0.25f, 0.25f),
                body.transform, new Vector3(0f, 0.1f, 0.5f), new Vector3(0.5f, 0.18f, 0.15f));
            eye.name = "Eye";
            Destroy(eye.GetComponent<Collider>());

            AddBossLight();
        }

        private void AddBossLight()
        {
            var light = gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Pattern switch
            {
                BossPattern.Arcanist => new Color(0.62f, 0.4f, 1f),
                BossPattern.Summoner => new Color(0.4f, 1f, 0.55f),
                _ => new Color(1f, 0.4f, 0.4f)
            };
            light.range = 9f;
            light.intensity = 2f;
        }

        protected override void FixedUpdate()
        {
            TickSlow();
            if (isDead || player == null || enemyData == null) return;

            if (!phaseTwo && currentHealth < enemyData.maxHealth * 0.5f)
            {
                EnterPhaseTwo();
            }

            // 冲撞阶段：预警后直线高速推进（术士不用这招）
            if (Pattern != BossPattern.Arcanist &&
                Time.time >= chargeStartAt && Time.time < chargeUntil)
            {
                rb.velocity = new Vector3(chargeDir.x * Speed * 2.6f, rb.velocity.y, chargeDir.z * Speed * 2.6f);
                transform.rotation = Quaternion.LookRotation(chargeDir);
                return;
            }

            base.FixedUpdate();
        }

        private void EnterPhaseTwo()
        {
            phaseTwo = true;
            enemyData.moveSpeed *= 1.35f;
            enemyData.attackCooldown = Mathf.Max(0.4f, enemyData.attackCooldown * 0.65f);

            // 根部没有渲染体，外观在 Visual 下
            var visual = transform.Find("Visual");
            if (visual != null)
                VisualFactory.Tint(visual.gameObject, Color.Lerp(enemyData.debugColor, new Color(1f, 0.25f, 0.35f), 0.55f));

            Toast.Show("Boss 狂暴！", new Color(1f, 0.4f, 0.4f));
        }

        protected override void TryAttack()
        {
            if (Time.time < lastAttackTime + enemyData.attackCooldown) return;
            lastAttackTime = Time.time;

            attackCounter++;

            switch (Pattern)
            {
                case BossPattern.Arcanist:
                    AttackAsArcanist();
                    break;
                case BossPattern.Summoner:
                    AttackAsSummoner();
                    break;
                default:
                    AttackAsColossus();
                    break;
            }
        }

        // ---------- 巨像：近战为主，偶尔冲撞 / 环形弹 ----------
        private void AttackAsColossus()
        {
            if (attackCounter % 3 == 0) RadialBurst(phaseTwo ? 16 : 10);
            else if (attackCounter % 3 == 1) Charge();
            else MeleeHit();
        }

        // ---------- 术士：扇形弹幕为主，间歇环形齐射 ----------
        private void AttackAsArcanist()
        {
            if (attackCounter % 4 == 0) RadialBurst(phaseTwo ? 20 : 14);
            else FanVolley(phaseTwo ? 7 : 5);
        }

        private void FanVolley(int count)
        {
            if (player == null) return;

            StartCoroutine(Telegraph(new Color(0.7f, 0.45f, 1f)));

            Vector3 baseDir = player.position - transform.position;
            baseDir.y = 0f;
            if (baseDir.sqrMagnitude < 0.01f) baseDir = transform.forward;

            float spread = 42f;
            float step = count > 1 ? spread / (count - 1) : 0f;
            float start = -spread * 0.5f;

            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, start + step * i, 0f) * baseDir.normalized;
                EnemyProjectile.Spawn(transform.position + Vector3.up * 0.7f, dir,
                    enemyData.bulletSpeed, enemyData.damage * 0.5f, new Color(0.7f, 0.45f, 1f));
            }
        }

        // ---------- 母体：召唤小怪，偶尔冲撞 ----------
        private void AttackAsSummoner()
        {
            if (attackCounter % 3 == 0 && summonedCount < 6) Summon();
            else if (attackCounter % 3 == 2) Charge();
            else MeleeHit();
        }

        private void Summon()
        {
            if (room == null) return;

            StartCoroutine(Telegraph(new Color(0.5f, 1f, 0.6f)));

            int count = phaseTwo ? 3 : 2;
            for (int i = 0; i < count; i++)
            {
                float angle = Random.Range(0f, 360f);
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * (Vector3.forward * 3.2f);
                Vector3 pos = transform.position + offset;

                if (!room.ContainsXZ(pos, 1.5f)) pos = room.Center + offset;

                var data = GameDatabase.MakeEnemy("幼虫", 16f, 3f, 7f,
                    EnemyBehaviorType.Chase, 14f, 1.4f, 0.9f, new Color(0.45f, 0.85f, 0.5f));
                data.artKey = "crawler";
                room.SpawnEnemy(data, pos);
                summonedCount++;
            }

            Toast.Show("母体产卵！", new Color(0.5f, 1f, 0.6f));
        }

        private void Charge()
        {
            Vector3 dir = player.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;

            chargeDir = dir.normalized;
            StartCoroutine(Telegraph(new Color(1f, 0.9f, 0.4f)));
            chargeStartAt = Time.time + 0.26f;
            chargeUntil = chargeStartAt + 0.45f;
        }

        private void RadialBurst(int count)
        {
            StartCoroutine(Telegraph(new Color(1f, 0.45f, 0.75f)));

            float step = 360f / count;
            float offset = Random.value * step;
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Quaternion.Euler(0, offset + step * i, 0) * Vector3.forward;
                EnemyProjectile.Spawn(transform.position + Vector3.up * 0.6f, dir,
                    enemyData.bulletSpeed * 0.85f, enemyData.damage * 0.55f,
                    new Color(1f, 0.35f, 0.55f));
            }
            Toast.Show("弹幕！", new Color(1f, 0.5f, 0.6f));
        }

        /// <summary>出招前闪一下，给出反应窗口。</summary>
        private System.Collections.IEnumerator Telegraph(Color flashColor)
        {
            // Visual 只是容器，渲染体在模型/占位块子级上，必须用子级查找
            var visual = transform.Find("Visual");
            if (visual == null || VisualFactory.FirstRenderer(visual.gameObject) == null) yield break;

            VisualFactory.Tint(visual.gameObject, flashColor);
            yield return new WaitForSeconds(0.22f);
            if (visual != null)
                VisualFactory.Tint(visual.gameObject, bodyColor);
        }

        protected override void Die()
        {
            if (isDead) return;
            base.Die();
        }
    }
}
