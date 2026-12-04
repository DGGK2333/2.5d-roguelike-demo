using UnityEngine;

namespace RoguelikeGame.Core
{
    [CreateAssetMenu(fileName = "PlayerStats", menuName = "Roguelike/Player Stats")]
    public class PlayerStatsData : ScriptableObject
    {
        [Header("基础属性")]
        public float maxHealth = 100f;
        public float moveSpeed = 6f;

        [Header("战斗属性")]
        public float damage = 10f;
        public float fireRate = 0.32f;
        public float bulletSpeed = 18f;
        public float attackRange = 18f;
        public int pierce = 0;

        [Header("其他")]
        public float luck = 0f;
        public float invulnDuration = 0.7f;
        public float dashSpeed = 22f;
        public float dashDuration = 0.14f;
        public float dashCooldown = 0.6f;
    }

    /// <summary>
    /// 玩家属性。持有当前值，被道具修改，带无敌帧。
    /// </summary>
    public class PlayerStats : MonoBehaviour
    {
        [SerializeField] private PlayerStatsData baseStats;

        private float invulnUntil;
        private Renderer[] renderers;
        private bool[] baseVisible;

        public float CurrentHealth { get; private set; }
        public float MaxHealth { get; private set; }
        public float MoveSpeed { get; private set; }
        public float Damage { get; private set; }
        public float FireRate { get; private set; }
        public float BulletSpeed { get; private set; }
        public float AttackRange { get; private set; }
        public int Pierce { get; private set; }
        public float Luck => GameManager.Instance != null ? GameManager.Instance.Stats.Luck : 0f;
        public float InvulnDuration => baseStats != null ? baseStats.invulnDuration : 0.7f;
        public float DashSpeed => (baseStats != null ? baseStats.dashSpeed : 22f) * (1f + dashBonus);
        public float DashDuration => baseStats != null ? baseStats.dashDuration : 0.14f;
        public float DashCooldown => baseStats != null ? baseStats.dashCooldown : 0.6f;

        private float dashBonus;

        /// <summary>角色特性用的临时乘区：伤害 / 射速 / 受伤。默认 1，不写回基础属性。</summary>
        public float DamageMultiplier { get; set; } = 1f;
        public float FireRateMultiplier { get; set; } = 1f;
        public float IncomingDamageMultiplier { get; set; } = 1f;

        // ---------- 临时增益（主动道具）----------
        // 独立于上面三个「角色特性乘区」：CharacterPerks 每帧覆写上面三者，
        // 主动增益若共用同一字段会被帧更新冲掉，所以单开一层，由 TempBuffs 写入。
        public float BuffDamageMultiplier { get; set; } = 1f;
        public float BuffFireRateMultiplier { get; set; } = 1f;
        public float BuffIncomingDamageMultiplier { get; set; } = 1f;
        public float BuffMoveSpeedMultiplier { get; set; } = 1f;

        /// <summary>局外升级：冲刺强化（比例加成）。</summary>
        public void ApplyDashBonus(float bonus)
        {
            dashBonus += bonus;
        }

        /// <summary>套用角色：属性倍率 + 外观颜色。</summary>
        public void ApplyCharacter(CharacterData character)
        {
            if (character == null) return;

            MaxHealth = Mathf.Max(10f, baseStats != null ? baseStats.maxHealth * character.healthMul : 100f * character.healthMul);
            CurrentHealth = MaxHealth;

            MoveSpeed = (baseStats != null ? baseStats.moveSpeed : 6.5f) * character.speedMul;
            Damage = (baseStats != null ? baseStats.damage : 10f) * character.damageMul;
            FireRate = Mathf.Max(0.05f, (baseStats != null ? baseStats.fireRate : 0.3f) * character.fireRateMul);

            if (character.luckFlat != 0f && GameManager.Instance != null)
            {
                GameManager.Instance.Stats.Luck = character.luckFlat;
            }

            // 外观
            var body = transform.Find("Body");
            if (body != null)
            {
                var r = body.GetComponent<Renderer>();
                if (r != null) VisualFactory.SetColor(body.gameObject, character.color);
            }
            else
            {
                var r = GetComponent<Renderer>();
                if (r != null) VisualFactory.SetColor(gameObject, character.color);
            }

            EventManager.OnPlayerHealthChanged.Invoke(CurrentHealth / Mathf.Max(1f, MaxHealth));
        }

        /// <summary>
        /// 从存档整体覆盖当前值。存的是"最终值"，所以这里不再重放角色/升级/道具的修饰链
        /// —— 重放会因 ApplyCharacter 的绝对赋值与 luckFlat 覆盖而漂移。
        /// </summary>
        public void ApplySnapshot(float current, float max, float moveSpeed, float damage, float fireRate,
            float bulletSpeed, float attackRange, int pierce, float damageMul, float fireRateMul,
            float incomingMul, float buffDamage, float buffFireRate, float buffIncoming, float buffMove)
        {
            MaxHealth = Mathf.Max(10f, max);
            CurrentHealth = Mathf.Clamp(current, 1f, MaxHealth);
            MoveSpeed = Mathf.Max(0.5f, moveSpeed);
            Damage = Mathf.Max(0.1f, damage);
            FireRate = Mathf.Max(0.05f, fireRate);
            BulletSpeed = Mathf.Max(1f, bulletSpeed);
            AttackRange = Mathf.Max(1f, attackRange);
            Pierce = Mathf.Max(0, pierce);

            DamageMultiplier = damageMul;
            FireRateMultiplier = fireRateMul;
            IncomingDamageMultiplier = incomingMul;
            BuffDamageMultiplier = buffDamage;
            BuffFireRateMultiplier = buffFireRate;
            BuffIncomingDamageMultiplier = buffIncoming;
            BuffMoveSpeedMultiplier = buffMove;

            EventManager.OnPlayerHealthChanged.Invoke(CurrentHealth / Mathf.Max(1f, MaxHealth));
        }

        public bool IsInvulnerable => Time.time < invulnUntil;
        public bool IsDead => CurrentHealth <= 0f;

        public PlayerStatsData BaseStats => baseStats;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>(true);

            // 记录初始可见性：无敌闪烁只隐藏「本来可见」的部件，
            // 否则会把占位胶囊之类被主动关掉的渲染体又打开。
            baseVisible = new bool[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                baseVisible[i] = renderers[i] != null && renderers[i].enabled;
            }

            InitializeStats();
        }

        /// <summary>运行时注入配置（因为 Awake 早于 AddComponent 之后的赋值）。</summary>
        public void SetBaseStats(PlayerStatsData data)
        {
            baseStats = data;
            InitializeStats();
        }

        private void Update()
        {
            // 无敌帧闪烁
            if (renderers == null || renderers.Length == 0) return;

            bool invulnerable = IsInvulnerable;
            bool blink = invulnerable && Mathf.FloorToInt(Time.time * 16f) % 2 == 0;

            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                r.enabled = baseVisible[i] && !blink;
            }
        }

        private void InitializeStats()
        {
            if (baseStats == null) return;
            DamageMultiplier = 1f;
            FireRateMultiplier = 1f;
            IncomingDamageMultiplier = 1f;
            BuffDamageMultiplier = 1f;
            BuffFireRateMultiplier = 1f;
            BuffIncomingDamageMultiplier = 1f;
            BuffMoveSpeedMultiplier = 1f;
            MaxHealth = baseStats.maxHealth;
            CurrentHealth = MaxHealth;
            MoveSpeed = baseStats.moveSpeed;
            Damage = baseStats.damage;
            FireRate = baseStats.fireRate;
            BulletSpeed = baseStats.bulletSpeed;
            AttackRange = baseStats.attackRange;
            Pierce = baseStats.pierce;
            EventManager.OnPlayerHealthChanged.Invoke(1f);
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || IsInvulnerable) return;
            if (GameManager.Instance != null && GameManager.Instance.godMode) return;

            amount *= Mathf.Max(0.05f, IncomingDamageMultiplier * BuffIncomingDamageMultiplier);

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            invulnUntil = Time.time + InvulnDuration;

            EventManager.OnPlayerHealthChanged.Invoke(CurrentHealth / Mathf.Max(1f, MaxHealth));
            EventManager.OnPlayerDamaged.Invoke();

            Sfx.Play(SfxType.Hurt, 0.6f);
            CameraFollower.Shake(0.28f, 0.18f);

            if (CurrentHealth <= 0f) Die();
        }

        public void Heal(float amount)
        {
            if (IsDead) return;
            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
            EventManager.OnPlayerHealthChanged.Invoke(CurrentHealth / Mathf.Max(1f, MaxHealth));
        }

        /// <summary>直接给一段无敌时间（主动道具的「后撤无敌」用）。</summary>
        public void GrantInvuln(float seconds)
        {
            invulnUntil = Mathf.Max(invulnUntil, Time.time + Mathf.Max(0f, seconds));
        }

        /// <summary>道具属性修改。maxhealth 提升时同步补血。</summary>
        public void ModifyStat(string statName, float value, bool isMultiplier)
        {
            switch (statName.ToLowerInvariant())
            {
                case "maxhealth":
                {
                    float before = MaxHealth;
                    MaxHealth = isMultiplier ? MaxHealth * value : MaxHealth + value;
                    MaxHealth = Mathf.Max(10f, MaxHealth);
                    if (MaxHealth > before) CurrentHealth += MaxHealth - before;
                    CurrentHealth = Mathf.Min(CurrentHealth, MaxHealth);
                    EventManager.OnPlayerHealthChanged.Invoke(CurrentHealth / Mathf.Max(1f, MaxHealth));
                    break;
                }
                case "movespeed":
                    MoveSpeed = Mathf.Clamp(isMultiplier ? MoveSpeed * value : MoveSpeed + value, 2f, 24f);
                    break;
                case "damage":
                    Damage = Mathf.Max(1f, isMultiplier ? Damage * value : Damage + value);
                    break;
                case "firerate":
                    FireRate = Mathf.Clamp(isMultiplier ? FireRate * value : FireRate + value, 0.05f, 2f);
                    break;
                case "bulletspeed":
                    BulletSpeed = isMultiplier ? BulletSpeed * value : BulletSpeed + value;
                    break;
                case "range":
                    AttackRange = isMultiplier ? AttackRange * value : AttackRange + value;
                    break;
                case "pierce":
                    Pierce += Mathf.RoundToInt(value);
                    break;
                case "luck":
                    if (GameManager.Instance != null)
                        GameManager.Instance.Stats.Luck = Mathf.Max(0f, GameManager.Instance.Stats.Luck + value);
                    break;
            }
        }

        private void Die()
        {
            GameManager.Instance?.GameOver();
            gameObject.SetActive(false);
        }

        public void ResetStats() => InitializeStats();
    }
}
