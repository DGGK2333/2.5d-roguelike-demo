using System.Collections.Generic;
using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 玩家背包与主动道具。Q/E 使用主动槽，被动即时生效，消耗品立即消耗。
    /// </summary>
    public class PlayerInventory : MonoBehaviour
    {
        [SerializeField] private int maxActiveItems = 2;

        private readonly List<ItemData> passiveItems = new List<ItemData>();
        private readonly List<ItemData> activeItems = new List<ItemData>();
        private readonly float[] cooldowns = new float[2];

        private PlayerStats stats;

        public IReadOnlyList<ItemData> Passives => passiveItems;
        public IReadOnlyList<ItemData> Actives => activeItems;

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            for (int i = 0; i < cooldowns.Length; i++)
            {
                if (cooldowns[i] > 0f) cooldowns[i] -= Time.deltaTime;
            }

            if (Input.GetKeyDown(KeyCode.Q)) UseActive(0);
            if (Input.GetKeyDown(KeyCode.E)) UseActive(1);
        }

        public void AddItem(ItemData item)
        {
            if (item == null) return;

            switch (item.itemType)
            {
                case ItemType.Passive:
                    ApplyPassive(item);
                    break;
                case ItemType.Active:
                    if (activeItems.Count >= maxActiveItems)
                    {
                        // 满槽时替换第一个
                        activeItems[0] = item;
                        cooldowns[0] = 0f;
                        Toast.Show($"主动槽已满，替换为：{item.itemName}");
                    }
                    else
                    {
                        activeItems.Add(item);
                    }
                    break;
                case ItemType.Consumable:
                    Consume(item);
                    break;
            }

            EventManager.OnItemPickedUp.Invoke(item);
        }

        private void ApplyPassive(ItemData item)
        {
            passiveItems.Add(item);
            if (item.statModifiers == null) return;

            foreach (var mod in item.statModifiers)
            {
                stats?.ModifyStat(mod.statName, mod.value, mod.isMultiplier);
            }
        }

        private void Consume(ItemData item)
        {
            if (item.itemName.Contains("浓缩"))
            {
                stats?.Heal(65f);
                Toast.Show("回复 65 生命", new Color(0.5f, 1f, 0.55f));
            }
            else if (item.itemName.Contains("治疗"))
            {
                stats?.Heal(35f);
                Toast.Show("回复 35 生命", new Color(0.5f, 1f, 0.55f));
            }
        }

        private void UseActive(int slot)
        {
            if (slot < 0 || slot >= activeItems.Count) return;
            if (cooldowns[slot] > 0f)
            {
                Toast.Show($"冷却中 {cooldowns[slot]:0.0}s");
                return;
            }

            var item = activeItems[slot];
            if (item == null) return;

            ExecuteActive(item);
            cooldowns[slot] = Mathf.Max(1f, item.cooldown);
        }

        private void ExecuteActive(ItemData item)
        {
            string n = item.itemName;

            if (n.Contains("爆破"))
            {
                Vector3 center = transform.position;
                const float radius = 7f;
                var hits = Physics.OverlapSphere(center, radius);
                foreach (var hit in hits)
                {
                    var enemy = hit.GetComponentInParent<EnemyBase>();
                    if (enemy != null) enemy.TakeDamage(stats.Damage * 3f, center);
                }
                var burst = VisualFactory.CreateGlow(new Color(1f, 0.6f, 0.2f), null, radius * 1.8f);
                burst.transform.position = center + Vector3.up * 0.5f;
                Destroy(burst, 0.2f);
                Toast.Show("引爆！", new Color(1f, 0.7f, 0.3f));
            }
            else if (n.Contains("沙漏"))
            {
                var enemies = Object.FindObjectsOfType<EnemyBase>();
                foreach (var e in enemies)
                {
                    if (e != null) e.ApplySlow(0.35f, 4f);
                }
                Toast.Show("时间放缓！", new Color(0.6f, 0.85f, 1f));
            }
            else if (n.Contains("闪现"))
            {
                var dm = DungeonManager.Instance;
                if (dm == null || dm.CurrentRoom == null) return;

                Vector3 target = transform.position + transform.forward * 7f;
                Vector3 clamped = dm.CurrentRoom.Center + Vector3.ClampMagnitude(
                    target - dm.CurrentRoom.Center, dm.CurrentRoom.HalfExtent - 1.6f);
                clamped.y = transform.position.y;

                var rb = GetComponent<Rigidbody>();
                if (rb != null) rb.position = clamped;
                transform.position = clamped;

                var flash = VisualFactory.CreateGlow(new Color(0.6f, 1f, 0.9f), null, 1.6f);
                flash.transform.position = clamped;
                Destroy(flash, 0.2f);

                Toast.Show("闪现！", new Color(0.6f, 1f, 0.9f));
            }
            else if (n.Contains("弹幕"))
            {
                const int count = 12;
                for (int i = 0; i < count; i++)
                {
                    float angle = 360f / count * i;
                    Vector3 dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                    EnemyProjectile.Spawn(transform.position + Vector3.up * 0.4f, dir,
                        16f, stats.Damage * 0.8f, new Color(1f, 0.8f, 0.35f));
                }
                Toast.Show("弹幕风暴！", new Color(1f, 0.8f, 0.35f));
            }
            else
            {
                Toast.Show($"使用：{item.itemName}");
            }
        }

        public List<ItemData> GetPassiveItems() => new List<ItemData>(passiveItems);

        /// <summary>主动槽剩余冷却（秒），空槽返回 0。</summary>
        public float GetCooldown(int slot)
        {
            if (slot < 0 || slot >= cooldowns.Length) return 0f;
            return Mathf.Max(0f, cooldowns[slot]);
        }

        /// <summary>冷却进度 0~1（1 = 刚放完），HUD 用来画遮罩。</summary>
        public float GetCooldownFraction(int slot)
        {
            if (slot < 0 || slot >= activeItems.Count) return 0f;
            var item = activeItems[slot];
            float total = item != null ? Mathf.Max(1f, item.cooldown) : 1f;
            return Mathf.Clamp01(GetCooldown(slot) / total);
        }
    }
}
