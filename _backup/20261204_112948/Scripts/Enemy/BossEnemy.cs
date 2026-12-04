using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// Boss：血量过半进入二阶段，交替使用冲撞与环形弹幕。
    /// </summary>
    public class BossEnemy : EnemyBase
    {
        private int attackCounter;
        private float chargeStartAt;
        private float chargeUntil;
        private Vector3 chargeDir;
        private bool phaseTwo;

        protected override void Start()
        {
            base.Start();
            transform.localScale = Vector3.one * 1.9f;
        }

        protected override void BuildVisual()
        {
            var visual = new GameObject("Visual");
            visual.transform.SetParent(transform, false);

            string artKey = enemyData != null && !string.IsNullOrEmpty(enemyData.artKey)
                ? enemyData.artKey
                : "boss";

            var model = ArtLibrary.Spawn(ArtLibrary.Category.Enemies, artKey,
                visual.transform, 2.8f, Vector3.zero);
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
            light.color = new Color(1f, 0.4f, 0.4f);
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

            // 冲撞阶段：预警后直线高速推进
            if (Time.time >= chargeStartAt && Time.time < chargeUntil)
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
            VisualFactory.SetColor(gameObject, new Color(0.85f, 0.15f, 0.35f));
            Toast.Show("Boss 狂暴！", new Color(1f, 0.4f, 0.4f));
        }

        protected override void TryAttack()
        {
            if (Time.time < lastAttackTime + enemyData.attackCooldown) return;
            lastAttackTime = Time.time;

            attackCounter++;
            if (attackCounter % 3 == 0)
            {
                RadialBurst(phaseTwo ? 16 : 10);
            }
            else if (attackCounter % 3 == 1)
            {
                Charge();
            }
            else
            {
                MeleeHit();
            }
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
            var body = transform.Find("Visual");
            var r = body != null ? body.GetComponent<Renderer>() : null;
            if (r == null) yield break;

            VisualFactory.SetColor(body.gameObject, flashColor);
            yield return new WaitForSeconds(0.22f);
            if (gameObject != null)
                VisualFactory.SetColor(body.gameObject, bodyColor);
        }

        protected override void Die()
        {
            if (isDead) return;
            base.Die();
        }
    }
}
