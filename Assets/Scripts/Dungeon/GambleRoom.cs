using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 赌徒房：安全房，门不锁。走近赌桌按 F 押 15 金币开一次转盘，
    /// 结果可能是高稀有度道具、金币、治疗，也可能只换来一条诅咒。最多 3 次。
    /// </summary>
    public class GambleRoom : MonoBehaviour
    {
        private const int Cost = 15;
        private const int MaxBets = 3;
        private const float SpinTime = 1.6f;

        private DungeonRoom room;
        private TextMesh label;
        private Transform[] drums;
        private Light glow;
        private int bets;
        private bool spinning;
        private float spinEnd;
        private float nextTickTime;

        public static void Build(DungeonRoom owner)
        {
            var root = new GameObject("GambleRoom");
            root.transform.SetParent(owner.transform, false);
            root.transform.position = owner.Center;

            var gamble = root.AddComponent<GambleRoom>();
            gamble.room = owner;
            gamble.BuildMachine();
        }

        private void BuildMachine()
        {
            // 赌桌
            var table = VisualFactory.CreatePrimitive(PrimitiveType.Cylinder,
                new Color(0.30f, 0.24f, 0.15f), transform,
                new Vector3(0f, 0.55f, 0f), new Vector3(4.4f, 0.55f, 4.4f));
            table.name = "GambleTable";

            var trim = VisualFactory.CreatePrimitive(PrimitiveType.Cylinder,
                new Color(0.78f, 0.60f, 0.22f), transform,
                new Vector3(0f, 1.05f, 0f), new Vector3(4.5f, 0.08f, 4.5f));
            trim.name = "GambleTrim";

            // 三根转轴
            drums = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 1.15f;

                var post = VisualFactory.CreatePrimitive(PrimitiveType.Cylinder,
                    new Color(0.20f, 0.20f, 0.24f), transform,
                    new Vector3(x, 1.7f, 0f), new Vector3(0.24f, 0.62f, 0.24f));
                post.name = "DrumPost";

                var drum = VisualFactory.CreatePrimitive(PrimitiveType.Cube,
                    new Color(0.88f, 0.72f, 0.28f), transform,
                    new Vector3(x, 2.32f, 0f), new Vector3(0.86f, 0.98f, 0.86f));
                drum.name = "Drum";
                Object.Destroy(drum.GetComponent<Collider>());
                drums[i] = drum.transform;
            }

            var crown = VisualFactory.CreateGlow(new Color(1f, 0.78f, 0.3f), transform, 0.6f);
            crown.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            crown.name = "GambleCrown";

            glow = gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.72f, 0.32f);
            glow.range = 11f;
            glow.intensity = 1.6f;

            // 两侧筹码堆
            for (int s = -1; s <= 1; s += 2)
            {
                var stack = VisualFactory.CreatePrimitive(PrimitiveType.Cylinder,
                    new Color(0.92f, 0.78f, 0.3f), transform,
                    new Vector3(s * 2.6f, 1.2f, 1.2f), new Vector3(0.55f, 0.38f, 0.55f));
                stack.name = "Chips";
            }

            label = MakeLabel();
            RefreshLabel(new Color(0.95f, 0.82f, 0.45f));
        }

        private TextMesh MakeLabel()
        {
            var go = new GameObject("GambleLabel");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 4.3f, 0f);

            var tm = go.AddComponent<TextMesh>();
            tm.font = UIFactory.Font;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontSize = 40;
            tm.characterSize = 0.055f;

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && tm.font != null) mr.sharedMaterial = tm.font.material;
            return tm;
        }

        private void Update()
        {
            float line = Mathf.Sin(Time.time * 2.4f) * 0.06f;

            if (label != null)
            {
                var cam = Camera.main;
                if (cam != null) label.transform.rotation = cam.transform.rotation;
                label.transform.localPosition = new Vector3(0f, 4.3f + line, 0f);
            }

            if (spinning)
            {
                float speed = Mathf.Lerp(1080f, 180f, 1f - (spinEnd - Time.time) / SpinTime);
                for (int i = 0; i < drums.Length; i++)
                {
                    if (drums[i] == null) continue;
                    drums[i].Rotate(Vector3.up, speed * Time.deltaTime * (i == 1 ? 1.15f : 1f), Space.Self);
                    drums[i].localPosition = new Vector3((i - 1) * 1.15f,
                        2.32f + Mathf.Sin(Time.time * 12f + i) * 0.06f, 0f);
                }

                if (Time.time >= nextTickTime)
                {
                    nextTickTime = Time.time + 0.13f;
                    Sfx.Play(SfxType.Hit, 0.18f);
                }

                if (Time.time >= spinEnd) Resolve();
                return;
            }

            // 静止时轻微浮动，提示可交互
            if (drums != null)
            {
                for (int i = 0; i < drums.Length; i++)
                {
                    if (drums[i] == null) continue;
                    drums[i].localPosition = new Vector3((i - 1) * 1.15f,
                        2.32f + Mathf.Sin(Time.time * 1.8f + i * 1.3f) * 0.04f, 0f);
                }
            }

            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;

            var player = GameUtils.Player != null ? GameUtils.Player.gameObject : null;
            if (player == null) return;
            if (Vector3.Distance(player.transform.position, transform.position) > 3.6f) return;

            if (GameInput.InteractPressed) Bet(player);
        }

        private string StatusText()
        {
            if (bets >= MaxBets) return "赌 徒 的 赌 桌\n已收摊";
            return $"赌 徒 的 赌 桌\n[ F ] 押注 {Cost} 金币　剩 {MaxBets - bets} 次";
        }

        private void RefreshLabel(Color color)
        {
            if (label == null) return;
            label.text = StatusText();
            label.color = color;
        }

        private void Bet(GameObject player)
        {
            if (bets >= MaxBets)
            {
                Toast.Show("赌桌已经收摊", new Color(0.7f, 0.7f, 0.78f));
                Sfx.Play(SfxType.Deny, 0.5f);
                return;
            }

            var stats = GameManager.Instance != null ? GameManager.Instance.Stats : null;
            if (stats == null) return;

            if (stats.Coins < Cost)
            {
                Toast.Show($"金币不足（需要 {Cost}）", new Color(1f, 0.5f, 0.45f));
                Sfx.Play(SfxType.Deny, 0.6f);
                return;
            }

            stats.AddCoins(-Cost);
            bets++;
            spinning = true;
            spinEnd = Time.time + SpinTime;
            nextTickTime = 0f;
            RefreshLabel(new Color(1f, 0.85f, 0.4f));

            Toast.Show("轮盘转动中…", new Color(0.95f, 0.85f, 0.5f));
        }

        private void Resolve()
        {
            spinning = false;

            int roll = Random.Range(0, 100);
            if (roll < 22)
            {
                var item = GameDatabase.RollItemAtLeast(ItemRarity.Rare, Luck());
                Give(item, new Color(0.55f, 0.75f, 1f));
            }
            else if (roll < 32)
            {
                var item = GameDatabase.RollItemAtLeast(ItemRarity.Epic, Luck());
                Give(item, new Color(0.78f, 0.45f, 1f));
            }
            else if (roll < 52)
            {
                GameManager.Instance?.Stats.AddCoins(45);
                Finish("金币翻倍！+45 金币", new Color(1f, 0.86f, 0.35f), SfxType.Pickup);
            }
            else if (roll < 67)
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                var ps = player != null ? player.GetComponent<PlayerStats>() : null;
                ps?.Heal(30f);
                Finish("一杯烈酒：回复 30 生命", new Color(0.55f, 1f, 0.6f), SfxType.Pickup);
            }
            else if (roll < 85)
            {
                GameManager.Instance?.Stats.AddCoins(25);
                var curse = RollCurse();
                CurseSystem.Instance?.Apply(curse, 2);
                Finish($"赢了 25 金币，但染上{CurseSystem.LabelOf(curse)}", new Color(0.82f, 0.5f, 1f), SfxType.Boss);
            }
            else
            {
                Finish("空手而归。赌桌对你笑了笑。", new Color(0.72f, 0.72f, 0.8f), SfxType.Deny);
            }

            RefreshLabel(bets >= MaxBets ? new Color(0.6f, 0.6f, 0.68f) : new Color(0.95f, 0.82f, 0.45f));
        }

        private float Luck() => GameManager.Instance != null ? GameManager.Instance.Stats.Luck : 0f;

        private static CurseType RollCurse()
        {
            var types = new[] { CurseType.Weakness, CurseType.Frenzy, CurseType.Poverty, CurseType.Frailty };
            return types[Random.Range(0, types.Length)];
        }

        private void Give(ItemData item, Color color)
        {
            if (item == null)
            {
                Finish("空手而归。", new Color(0.72f, 0.72f, 0.8f), SfxType.Deny);
                return;
            }

            var player = GameObject.FindGameObjectWithTag("Player");
            var inv = player != null ? player.GetComponent<PlayerInventory>() : null;
            inv?.AddItem(item);

            Finish($"中奖：{item.itemName}", color, SfxType.Pickup);
        }

        private void Finish(string message, Color color, SfxType sfx)
        {
            Toast.Show(message, color);
            Sfx.Play(sfx, 0.7f);

            var burst = VisualFactory.CreateGlow(color, transform, 1.8f);
            burst.transform.localPosition = new Vector3(0f, 2.3f, 0f);
            Object.Destroy(burst, 0.3f);

            if (glow != null) glow.color = color;
            FlashDrums(color);
        }

        private void FlashDrums(Color color)
        {
            if (drums == null) return;
            foreach (var drum in drums)
            {
                if (drum == null) continue;
                VisualFactory.SetColor(drum.gameObject, color);
                drum.localRotation = Quaternion.identity;
            }
        }
    }
}
