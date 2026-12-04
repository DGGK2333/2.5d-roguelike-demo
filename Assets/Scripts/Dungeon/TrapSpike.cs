using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 地刺陷阱：预警 → 突出伤血 → 收回。循环周期错开。
    /// </summary>
    public class TrapSpike : MonoBehaviour
    {
        private enum Phase { Idle, Telegraph, Active, Retract }

        private Phase phase = Phase.Idle;
        private float timer;
        private float cycleOffset;

        private Transform spikeBody;
        private Renderer[] spikeRenders;
        private Phase paintedPhase = (Phase)(-1);
        private Collider hitArea;
        private float lastDamageTime;

        private const float IdleTime = 1.35f;
        private const float TelegraphTime = 0.45f;
        private const float ActiveTime = 0.5f;
        private const float RetractTime = 0.25f;
        private const float Damage = 14f;

        public static TrapSpike Create(Transform parent, Vector3 worldPos, float phase01)
        {
            var root = new GameObject("TrapSpike");
            root.transform.SetParent(parent, true);
            root.transform.position = worldPos;

            var comp = root.AddComponent<TrapSpike>();
            comp.cycleOffset = phase01 * (IdleTime + TelegraphTime + ActiveTime + RetractTime);
            comp.Build();
            return comp;
        }

        private void Build()
        {
            // 底座
            var baseGo = VisualFactory.CreatePrimitive(PrimitiveType.Cylinder,
                new Color(0.18f, 0.19f, 0.22f), transform,
                new Vector3(0f, 0.05f, 0f), new Vector3(1.1f, 0.05f, 1.1f));
            baseGo.name = "SpikeBase";
            Destroy(baseGo.GetComponent<Collider>());

            // 刺身（可被正式模型替换）
            var bodyRoot = new GameObject("SpikeBody");
            bodyRoot.transform.SetParent(transform, false);
            spikeBody = bodyRoot.transform;

            var spikeModel = ArtLibrary.Spawn(ArtLibrary.Category.Props, "Spike",
                bodyRoot.transform, 1.05f, Vector3.zero);
            if (spikeModel == null)
            {
                var body = VisualFactory.CreatePrimitive(PrimitiveType.Cube,
                    new Color(0.4f, 0.42f, 0.46f), bodyRoot.transform,
                    Vector3.zero, new Vector3(0.7f, 0.06f, 0.7f));
                body.name = "SpikeMesh";
            }

            // 伤害区：必须挂在带脚本的同一 GameObject 上，否则收不到 OnTriggerStay
            hitArea = gameObject.AddComponent<BoxCollider>();
            ((BoxCollider)hitArea).size = new Vector3(1.15f, 0.9f, 1.15f);
            ((BoxCollider)hitArea).center = new Vector3(0f, 0.45f, 0f);
            hitArea.isTrigger = true;

            // 刺身可能是正式模型也可能是占位块，统一缓存子级渲染体
            spikeRenders = bodyRoot.GetComponentsInChildren<Renderer>(true);
        }

        private void Start()
        {
            timer = cycleOffset;
        }

        private void Update()
        {
            timer -= Time.deltaTime;

            if (timer <= 0f) Advance();

            // 视觉插值
            if (spikeBody != null)
            {
                float targetHeight = phase switch
                {
                    Phase.Telegraph => 0.18f,
                    Phase.Active => 1.05f,
                    Phase.Retract => 0.3f,
                    _ => 0.06f
                };
                float targetY = targetHeight * 0.5f;

                var current = spikeBody.localScale;
                float h = Mathf.MoveTowards(current.y, targetHeight, 6f * Time.deltaTime);
                spikeBody.localScale = new Vector3(current.x, h, current.z);
                spikeBody.localPosition = new Vector3(0f, targetY, 0f);

                // 刺身是容器，渲染体在子级；只在阶段切换时刷色，避免每帧遍历子级
                if (phase != paintedPhase)
                {
                    paintedPhase = phase;
                    VisualFactory.Tint(spikeRenders, phase switch
                    {
                        Phase.Telegraph => new Color(0.85f, 0.45f, 0.25f),
                        Phase.Active => new Color(0.95f, 0.25f, 0.25f),
                        _ => new Color(0.4f, 0.42f, 0.46f)
                    });
                }
            }
        }

        private void Advance()
        {
            switch (phase)
            {
                case Phase.Idle:
                    phase = Phase.Telegraph;
                    timer = TelegraphTime;
                    break;
                case Phase.Telegraph:
                    phase = Phase.Active;
                    timer = ActiveTime;
                    Sfx.Play(SfxType.Hit, 0.18f);
                    break;
                case Phase.Active:
                    phase = Phase.Retract;
                    timer = RetractTime;
                    break;
                default:
                    phase = Phase.Idle;
                    timer = IdleTime * Random.Range(0.85f, 1.2f);
                    break;
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (phase != Phase.Active) return;
            if (!other.CompareTag("Player")) return;
            if (Time.time < lastDamageTime + 0.4f) return;

            var stats = other.GetComponent<PlayerStats>();
            if (stats == null) return;

            lastDamageTime = Time.time;
            stats.TakeDamage(Damage);
        }
    }
}
