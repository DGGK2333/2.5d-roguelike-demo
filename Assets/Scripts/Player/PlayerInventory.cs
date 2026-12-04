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
        private TempBuffs buffs;

        // TempBuffs 可能比本组件后挂上（Awake 早于它存在），所以用惰性取，不能只靠 Awake 缓存
        private TempBuffs Buffs => buffs != null ? buffs : (buffs = GetComponent<TempBuffs>());

        public IReadOnlyList<ItemData> Passives => passiveItems;
        public IReadOnlyList<ItemData> Actives => activeItems;

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
            buffs = GetComponent<TempBuffs>();
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            for (int i = 0; i < cooldowns.Length; i++)
            {
                if (cooldowns[i] > 0f) cooldowns[i] -= Time.deltaTime;
            }

            if (GameInput.ActivePressed(0)) UseActive(0);
            if (GameInput.ActivePressed(1)) UseActive(1);
        }

        /// <summary>
        /// 从存档重建背包：被动走 ApplyPassive（会改属性，随后由快照覆盖），
        /// 主动直接落槽（避开 AddItem 的"满槽替换 0 号"后置逻辑）。
        /// </summary>
        public void RestoreItems(string[] passiveNames, string[] activeNames, float[] savedCooldowns)
        {
            passiveItems.Clear();
            activeItems.Clear();
            for (int i = 0; i < cooldowns.Length; i++) cooldowns[i] = 0f;

            if (passiveNames != null)
            {
                foreach (var name in passiveNames)
                {
                    var item = GameDatabase.FindItemByName(name);
                    if (item != null) ApplyPassive(item);
                }
            }

            if (activeNames != null)
            {
                foreach (var name in activeNames)
                {
                    if (activeItems.Count >= maxActiveItems) break;
                    var item = GameDatabase.FindItemByName(name);
                    if (item != null) activeItems.Add(item);
                }
            }

            if (savedCooldowns != null)
            {
                for (int i = 0; i < cooldowns.Length && i < savedCooldowns.Length; i++)
                {
                    cooldowns[i] = Mathf.Max(0f, savedCooldowns[i]);
                }
            }
        }

        public void AddItem(ItemData item)        {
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

        private void UseActive(int slot) => TryUseActive(slot);

        /// <summary>使用主动槽 0/1。资源不足或槽位为空时返回 false 且不进冷却。</summary>
        public bool TryUseActive(int slot)
        {
            if (slot < 0 || slot >= activeItems.Count) return false;
            if (cooldowns[slot] > 0f)
            {
                Toast.Show($"冷却中 {cooldowns[slot]:0.0}s");
                return false;
            }

            var item = activeItems[slot];
            if (item == null) return false;

            // 拒绝释放（资源不足等）时不进冷却
            if (!ExecuteActive(item)) return false;
            cooldowns[slot] = Mathf.Max(1f, item.cooldown);
            return true;
        }

        /// <summary>清空所有主动槽与冷却（换角色 / 自动化测试用）。</summary>
        public void ResetActives()
        {
            activeItems.Clear();
            for (int i = 0; i < cooldowns.Length; i++) cooldowns[i] = 0f;
        }

        /// <summary>当前槽位剩余冷却（秒）。</summary>
        public float CooldownOf(int slot)
        {
            return slot >= 0 && slot < cooldowns.Length ? cooldowns[slot] : 0f;
        }

        private bool ExecuteActive(ItemData item)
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
                if (dm == null || dm.CurrentRoom == null) return false;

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
            // ---------- 角色专属主动 ----------
            else if (n.Contains("残影冲刺"))
            {
                Vector3 dest = transform.position + transform.forward * 3.4f;
                var dm = DungeonManager.Instance;
                if (dm != null && dm.CurrentRoom != null)
                {
                    dest = dm.CurrentRoom.Center + Vector3.ClampMagnitude(
                        dest - dm.CurrentRoom.Center, dm.CurrentRoom.HalfExtent - 1.4f);
                }
                dest.y = transform.position.y;

                var rb = GetComponent<Rigidbody>();
                if (rb != null) rb.position = dest;
                transform.position = dest;

                stats.GrantInvuln(0.8f);

                var trail = VisualFactory.CreateGlow(new Color(0.4f, 0.7f, 1f), null, 1.6f);
                if (trail != null)
                {
                    trail.transform.position = dest + Vector3.up * 0.6f;
                    Destroy(trail, 0.25f);
                }
                Toast.Show("残影冲刺！", new Color(0.5f, 0.8f, 1f));
            }
            else if (n.Contains("锻造壁垒"))
            {
                Buffs?.AddIncomingDamage(0.2f, 3f);
                stats.Heal(15f);
                Toast.Show("壁垒成型：3 秒内受伤减免 80%", new Color(1f, 0.72f, 0.42f));
            }
            else if (n.Contains("鲜血祭术"))
            {
                if (stats.CurrentHealth <= 20f)
                {
                    Toast.Show("生命不足（需 20 以上）", new Color(1f, 0.6f, 0.6f));
                    return false;   // 没献成，不吞冷却
                }

                stats.Heal(-12f);

                var room = DungeonManager.Instance != null ? DungeonManager.Instance.CurrentRoom : null;
                if (room != null)
                {
                    foreach (var enemy in Object.FindObjectsOfType<EnemyBase>())
                    {
                        if (enemy == null || enemy.IsDead) continue;
                        if (!room.ContainsXZ(enemy.transform.position, 1f)) continue;
                        enemy.TakeDamage(stats.Damage * 3f, transform.position);
                    }
                }

                ImpactFx.Burst(transform.position + Vector3.up * 0.8f, new Color(0.75f, 0.4f, 1f), 20, 7f);
                Toast.Show("鲜血祭术！", new Color(0.78f, 0.45f, 1f));
            }
            else if (n.Contains("磁力抓取"))
            {
                var dm = DungeonManager.Instance;
                int picked = dm != null && dm.CurrentRoom != null
                    ? CoinPickup.Vacuum(transform.position, dm.CurrentRoom.HalfExtent * 1.6f)
                    : CoinPickup.Vacuum(transform.position, 12f);

                Buffs?.AddMoveSpeed(1.35f, 2.5f);
                Toast.Show(picked > 0 ? $"吸走 {picked} 金币" : "附近没有金币",
                    new Color(0.6f, 0.9f, 0.5f));
            }
            else if (n.Contains("过载"))
            {
                Buffs?.AddFireRate(0.5f, 5f);
                Buffs?.AddDamage(1.5f, 5f);
                StartCoroutine(OverloadRecover());
                Toast.Show("过载！5 秒爆发", new Color(1f, 0.5f, 0.75f));
            }
            else
            {
                Toast.Show($"使用：{item.itemName}");
            }

            return true;
        }

        /// <summary>过载结束后的虚弱窗口：更容易受伤。</summary>
        private System.Collections.IEnumerator OverloadRecover()
        {
            yield return new WaitForSeconds(5f);
            Buffs?.AddIncomingDamage(1.25f, 2f);
            Toast.Show("过载反噬：2 秒内更易受伤", new Color(1f, 0.65f, 0.7f));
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
