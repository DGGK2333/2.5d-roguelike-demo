using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 角色专属被动。开局时按所选角色挂到玩家身上，换角色互不串味。
    /// 全部走事件与临时乘区，不改写基础属性，卸载时统一回滚。
    /// </summary>
    public class CharacterPerks : MonoBehaviour
    {
        private CharacterData data;
        private PlayerStats stats;
        private PlayerController controller;
        private bool bound;
        private bool frenzyAnnounced;
        private float runnerBuffUntil;

        public void Configure(CharacterData character)
        {
            data = character;
            stats = GetComponent<PlayerStats>();
            controller = GetComponent<PlayerController>();

            EventManager.OnPlayerDamaged.AddListener(OnDamaged);
            EventManager.OnEnemyDied.AddListener(OnEnemyDied);
            EventManager.OnRoomCleared.AddListener(OnRoomCleared);
            EventManager.OnRoomEntered.AddListener(OnRoomEntered);
            bound = true;

            if (data != null && data.id == "smith") stats.IncomingDamageMultiplier = 0.4f;
        }

        private void OnDisable()
        {
            Unbind();
            ResetMultipliers();
        }

        private void OnDestroy() => Unbind();

        private void Unbind()
        {
            if (!bound) return;
            EventManager.OnPlayerDamaged.RemoveListener(OnDamaged);
            EventManager.OnEnemyDied.RemoveListener(OnEnemyDied);
            EventManager.OnRoomCleared.RemoveListener(OnRoomCleared);
            EventManager.OnRoomEntered.RemoveListener(OnRoomEntered);
            bound = false;
        }

        private void ResetMultipliers()
        {
            if (stats == null) return;
            stats.DamageMultiplier = 1f;
            stats.FireRateMultiplier = 1f;
            stats.IncomingDamageMultiplier = 1f;
        }

        private void Update()
        {
            if (data == null || stats == null) return;

            switch (data.id)
            {
                case "runner":
                    if (controller != null && controller.IsDashing) runnerBuffUntil = Time.time + 0.7f;
                    stats.DamageMultiplier = Time.time < runnerBuffUntil ? 1.35f : 1f;
                    break;

                case "maniac":
                {
                    if (stats.MaxHealth <= 0f) break;
                    float hp = stats.CurrentHealth / stats.MaxHealth;
                    bool frenzied = hp < 0.4f;

                    stats.FireRateMultiplier = frenzied ? 0.62f : 1f;
                    stats.DamageMultiplier = frenzied ? 1.15f : 1f;

                    if (frenzied && !frenzyAnnounced)
                    {
                        frenzyAnnounced = true;
                        Toast.Show("狂热：射速提升！", new Color(1f, 0.55f, 0.7f));
                    }
                    else if (!frenzied && hp > 0.55f)
                    {
                        frenzyAnnounced = false;
                    }
                    break;
                }
            }
        }

        // ---------- 事件 ----------

        private void OnDamaged()
        {
            // 铁匠：每个房间的第一次受伤减免 60%
            if (data != null && data.id == "smith" && stats != null)
                stats.IncomingDamageMultiplier = 1f;
        }

        private void OnEnemyDied(GameObject enemy)
        {
            // 术士：击杀有 25% 概率回 4 点生命
            if (data == null || data.id != "warlock" || stats == null) return;
            if (Random.value > 0.25f) return;

            stats.Heal(4f);
            var spark = VisualFactory.CreateGlow(new Color(0.72f, 0.45f, 1f), transform.parent, 0.35f);
            if (spark != null)
            {
                spark.transform.position = transform.position + Vector3.up * 1.1f;
                Object.Destroy(spark, 0.25f);
            }
        }

        private void OnRoomCleared()
        {
            // 拾荒者：每清空一个房间多捡 3 金币
            if (data == null || data.id != "scavenger") return;
            GameManager.Instance?.Stats.AddCoins(3);
        }

        private void OnRoomEntered(string roomName)
        {
            // 铁匠：进入新房间重新获得一次护甲
            if (data != null && data.id == "smith" && stats != null)
                stats.IncomingDamageMultiplier = 0.4f;
        }
    }
}
