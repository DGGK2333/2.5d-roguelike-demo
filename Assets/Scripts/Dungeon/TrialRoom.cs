using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 限时房：进门锁死，40 秒内清空全部敌人。
    /// 提前清完按剩余时间奖励金币；超时则按剩余敌人数扣血，房间同样解锁（留一件安慰奖）。
    /// </summary>
    public class TrialRoom : MonoBehaviour
    {
        private const float Duration = 40f;

        private DungeonRoom room;
        private TextMesh label;
        private Transform core;
        private float remaining;
        private bool finished;

        private Camera cam;
        private int lastTenths = int.MinValue;
        private int lastAlive = -1;

        public static void Build(DungeonRoom owner)
        {
            var root = new GameObject("TrialRoom");
            root.transform.SetParent(owner.transform, false);
            root.transform.position = owner.Center;

            var trial = root.AddComponent<TrialRoom>();
            trial.room = owner;
            trial.Begin();
        }

        private void Begin()
        {
            BuildDecor();
            SpawnHorde();

            remaining = Duration;
            ChallengeHud.Start("限时讨伐 · 清空敌人", Duration);
            EventManager.OnRoomCleared.AddListener(OnAnyRoomCleared);

            Sfx.Play(SfxType.Boss, 0.5f);
            Toast.Show($"限时讨伐：{Duration:0} 秒内清空 {room.LivingEnemies} 名敌人", new Color(0.55f, 0.95f, 0.9f));
        }

        private void OnDestroy()
        {
            EventManager.OnRoomCleared.RemoveListener(OnAnyRoomCleared);
            if (!finished) ChallengeHud.Hide();
        }

        private void BuildDecor()
        {
            // 地面警戒环
            const int segments = 24;
            for (int i = 0; i < segments; i++)
            {
                float angle = 360f / segments * i;
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * (Vector3.forward * 7.5f);
                var seg = VisualFactory.CreatePrimitive(PrimitiveType.Cube,
                    new Color(0.30f, 0.85f, 0.78f), transform,
                    offset + new Vector3(0f, 0.03f, 0f), new Vector3(0.9f, 0.05f, 0.22f));
                seg.name = "TrialRing";
                Object.Destroy(seg.GetComponent<Collider>());
            }

            // 四角符文柱
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    var pillar = VisualFactory.CreatePrimitive(PrimitiveType.Cylinder,
                        new Color(0.16f, 0.30f, 0.32f), transform,
                        new Vector3(sx * 7.5f, 1.2f, sz * 7.5f), new Vector3(0.5f, 1.2f, 0.5f));
                    pillar.name = "TrialPillar";

                    var rune = VisualFactory.CreateGlow(new Color(0.35f, 0.95f, 0.85f), transform, 0.45f);
                    rune.transform.localPosition = new Vector3(sx * 7.5f, 2.55f, sz * 7.5f);

                    var runeLight = rune.AddComponent<Light>();
                    runeLight.type = LightType.Point;
                    runeLight.color = new Color(0.35f, 0.95f, 0.85f);
                    runeLight.range = 9f;
                    runeLight.intensity = 1.3f;
                    runeLight.shadows = LightShadows.None;
                }
            }

            // 中央悬浮计时核心
            core = VisualFactory.CreateGlow(new Color(0.45f, 0.95f, 0.9f), transform, 0.9f).transform;
            core.localPosition = new Vector3(0f, 3.2f, 0f);

            var light = core.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.4f, 0.95f, 0.9f);
            light.range = 18f;
            light.intensity = 3.2f;
            light.shadows = LightShadows.None;

            label = MakeLabel();
        }

        private TextMesh MakeLabel()
        {
            var go = new GameObject("TrialLabel");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 2.3f, 0f);

            var tm = go.AddComponent<TextMesh>();
            tm.font = UIFactory.Font;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontSize = 42;
            tm.characterSize = 0.055f;
            tm.color = new Color(0.72f, 1f, 0.94f);
            tm.text = "限 时 讨 伐";

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && tm.font != null) mr.sharedMaterial = tm.font.material;
            return tm;
        }

        private void SpawnHorde()
        {
            int floor = GameManager.Instance != null ? GameManager.Instance.Stats.Floor : 1;
            int count = Mathf.Clamp(4 + floor, 4, 10);
            var pool = GameDatabase.DefaultEnemyPool();

            for (int i = 0; i < count; i++)
            {
                var data = GameDatabase.PickWeighted(pool);
                if (data == null) continue;

                float angle = 360f / count * i + Random.Range(-12f, 12f);
                float radius = Random.Range(4f, RoomBuilder.RoomHalf - 2.5f);
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * (Vector3.forward * radius);

                room.SpawnEnemy(data, room.Center + offset);
            }
        }

        private void Update()
        {
            if (finished) return;

            // 玩家阵亡时不再跑计时，先把挑战条撤掉，避免压在结算界面下
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Dead)
            {
                finished = true;
                ChallengeHud.Hide();
                return;
            }

            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            remaining -= Time.deltaTime;
            ChallengeHud.SetRemaining(remaining);

            if (core != null)
            {
                core.Rotate(Vector3.up, 90f * Time.deltaTime, Space.Self);
                float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.08f;
                core.localScale = Vector3.one * (0.9f * pulse);
            }

            if (label != null)
            {
                if (cam == null) cam = Camera.main;
                if (cam != null) label.transform.rotation = cam.transform.rotation;

                int tenths = Mathf.RoundToInt(remaining * 10f);
                int alive = room != null ? room.LivingEnemies : 0;
                if (tenths != lastTenths || alive != lastAlive)
                {
                    lastTenths = tenths;
                    lastAlive = alive;
                    label.text = remaining > 0f
                        ? $"限 时 讨 伐\n剩余 {remaining:0.0} 秒 · 敌人 {alive}"
                        : "限 时 讨 伐";
                }

                label.color = remaining <= 10f
                    ? Color.Lerp(new Color(1f, 0.45f, 0.4f), new Color(1f, 0.9f, 0.5f),
                        Mathf.PingPong(Time.time * 4f, 1f))
                    : new Color(0.72f, 1f, 0.94f);
            }

            if (remaining <= 0f) Fail();
        }

        private void OnAnyRoomCleared()
        {
            if (finished || room == null) return;
            if (!room.IsActive || !room.IsCleared) return;
            Succeed();
        }

        private void Succeed()
        {
            finished = true;
            ChallengeHud.Hide();

            int bonus = 6 + Mathf.CeilToInt(Mathf.Max(0f, remaining) * 0.8f);
            GameManager.Instance?.Stats.AddCoins(bonus);
            SpawnReward(ItemRarity.Rare);

            Toast.Show($"限时讨伐完成！剩余 {remaining:0.0}s　+{bonus} 金币", new Color(0.6f, 1f, 0.75f));
            Sfx.Play(SfxType.Clear, 0.8f);
        }

        private void Fail()
        {
            if (finished) return;
            finished = true;
            ChallengeHud.Hide();

            int alive = room != null ? room.LivingEnemies : 0;
            int damage = Mathf.Clamp(4 + alive * 4, 8, 30);

            var player = GameObject.FindGameObjectWithTag("Player");
            var stats = player != null ? player.GetComponent<PlayerStats>() : null;
            stats?.TakeDamage(damage);

            SpawnReward(ItemRarity.Uncommon);

            Toast.Show($"时间耗尽！{alive} 名敌人残留　生命 -{damage}", new Color(1f, 0.45f, 0.4f));
            Sfx.Play(SfxType.Hurt, 0.8f);

            room?.MarkCleared();
        }

        private void SpawnReward(ItemRarity rarity)
        {
            if (room == null) return;

            float luck = GameManager.Instance != null ? GameManager.Instance.Stats.Luck : 0f;
            var item = GameDatabase.RollItemAtLeast(rarity, luck);
            var pedestal = ItemPedestal.Create(room.Center, room.transform, false, 0, item);
            pedestal.name = "TrialReward";
        }
    }
}
