using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// HUD：顶部信息条、血量卡、金币、主动槽、被动列表、结算。
    /// 全部带底板与阴影，保证在亮地面上也读得清。
    /// </summary>
    public class HUD : MonoBehaviour
    {
        private Image healthFill;
        private Text healthText;
        private Image healthCard;
        private Text coinText;
        private Text floorText;
        private Text curseText;
        private Image curseCard;
        private RectTransform passiveList;
        private readonly List<GameObject> activeSlots = new List<GameObject>();
        private readonly List<Image> activeSwatches = new List<Image>();
        private PlayerStats playerStats;
        private PlayerInventory inventory;

        private GameObject pausePanel;
        private GameObject gameOverPanel;
        private Text gameOverStats;
        private Image damageFlash;
        private Image vignette;
        private Image bossCard;
        private Image bossFill;
        private Text bossLabel;

        private int lastPassiveCount = -1;

        public static HUD Create(Transform parent, PlayerStats stats, PlayerInventory inv)
        {
            var canvas = UIFactory.CreateCanvas("HUDCanvas", 100);
            canvas.transform.SetParent(parent, false);

            var hud = canvas.gameObject.AddComponent<HUD>();
            hud.playerStats = stats;
            hud.inventory = inv;
            hud.Build(canvas.transform);
            return hud;
        }

        private void Build(Transform canvas)
        {
            // 顶部信息条
            var topBar = UIFactory.CreateImage(canvas, new Color(0.03f, 0.03f, 0.05f, 0.78f),
                new Vector2(0f, 104f));
            var trt = topBar.rectTransform;
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = Vector2.zero;
            trt.sizeDelta = new Vector2(0f, 104f);

            floorText = UIFactory.CreateText(canvas, "第 1 层", 34, new Color(0.95f, 0.96f, 1f), TextAnchor.MiddleCenter, true, true);
            UIFactory.Anchor(floorText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -18f), new Vector2(500f, 40f));

            curseCard = UIFactory.CreateImage(canvas, new Color(0.22f, 0.10f, 0.32f, 0.8f),
                new Vector2(560f, 34f), true);
            UIFactory.Anchor(curseCard.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -60f), new Vector2(560f, 34f));
            curseCard.gameObject.SetActive(false);

            curseText = UIFactory.CreateText(curseCard.transform, "", 22, new Color(0.9f, 0.72f, 1f), TextAnchor.MiddleCenter);
            UIFactory.Anchor(curseText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(540f, 30f));

            // 血量卡
            healthCard = UIFactory.CreateCard(canvas,
                new Color(0.08f, 0.08f, 0.10f, 0.85f),
                new Color(0.35f, 0.35f, 0.42f, 0.9f), 2f);
            UIFactory.Anchor(healthCard.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(30f, 34f), new Vector2(430f, 56f));

            var barBg = UIFactory.CreateImage(healthCard.transform, new Color(0.14f, 0.05f, 0.06f, 1f),
                new Vector2(400f, 26f), true);
            UIFactory.Anchor(barBg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(36f, 0f), new Vector2(324f, 26f));

            healthFill = UIFactory.CreateImage(barBg.transform, new Color(0.85f, 0.25f, 0.28f),
                new Vector2(324f, 26f), true);
            var hfrt = healthFill.rectTransform;
            hfrt.anchorMin = new Vector2(0f, 0f);
            hfrt.anchorMax = new Vector2(0f, 1f);
            hfrt.pivot = new Vector2(0f, 0.5f);
            hfrt.offsetMin = new Vector2(0f, 0f);
            hfrt.sizeDelta = new Vector2(324f, 0f);

            var heart = UIFactory.CreateText(healthCard.transform, "♥", 30,
                new Color(0.95f, 0.45f, 0.45f), TextAnchor.MiddleCenter);
            UIFactory.Anchor(heart.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(16f, 0f), new Vector2(30f, 30f));

            healthText = UIFactory.CreateText(healthCard.transform, "100", 26,
                new Color(1f, 0.97f, 0.94f), TextAnchor.MiddleRight, true, true);
            UIFactory.Anchor(healthText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-18f, 0f), new Vector2(110f, 30f));

            // 金币卡
            var coinCard = UIFactory.CreateCard(canvas,
                new Color(0.10f, 0.09f, 0.05f, 0.85f),
                new Color(0.55f, 0.45f, 0.18f, 0.9f), 2f);
            UIFactory.Anchor(coinCard.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(30f, 100f), new Vector2(180f, 48f));

            var coinDot = UIFactory.CreateImage(coinCard.transform, new Color(1f, 0.84f, 0.3f),
                new Vector2(24f, 24f));
            coinDot.sprite = UIFactory.Circle;
            UIFactory.Anchor(coinDot.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(14f, 0f), new Vector2(24f, 24f));

            coinText = UIFactory.CreateText(coinCard.transform, "0", 28,
                new Color(1f, 0.92f, 0.6f), TextAnchor.MiddleLeft, true, true);
            UIFactory.Anchor(coinText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(48f, 0f), new Vector2(120f, 30f));

            // 被动列表
            var passivePanel = UIFactory.CreatePanel(canvas, "Passives");
            UIFactory.Anchor(passivePanel, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(30f, -130f), new Vector2(300f, 460f));
            var vlg = passivePanel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 4f;
            vlg.childForceExpandHeight = false;
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            passiveList = passivePanel;

            // 主动槽
            for (int i = 0; i < 2; i++)
            {
                var slot = UIFactory.CreateCard(canvas,
                    new Color(0.10f, 0.10f, 0.14f, 0.85f),
                    new Color(0.32f, 0.32f, 0.38f, 0.9f), 2f);
                UIFactory.Anchor(slot.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(-52f + i * 108f, 30f), new Vector2(78f, 78f));

                var swatch = UIFactory.CreateImage(slot.transform, new Color(0.10f, 0.10f, 0.14f, 0.85f),
                    new Vector2(58f, 58f), true);
                UIFactory.Anchor(swatch.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 2f), new Vector2(58f, 58f));
                activeSwatches.Add(swatch);

                var key = UIFactory.CreateText(slot.transform, i == 0 ? "Q" : "E", 18,
                    new Color(0.85f, 0.85f, 0.9f), TextAnchor.LowerCenter);
                UIFactory.Anchor(key.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 2f), new Vector2(60f, 20f));

                activeSlots.Add(slot.gameObject);
            }

            // Boss 血条（只在 Boss 房显示）
            bossCard = UIFactory.CreateCard(canvas,
                new Color(0.12f, 0.05f, 0.07f, 0.9f),
                new Color(0.75f, 0.25f, 0.30f, 0.95f), 2f);
            UIFactory.Anchor(bossCard.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -118f), new Vector2(760f, 42f));
            bossCard.gameObject.SetActive(false);

            bossFill = UIFactory.CreateImage(bossCard.transform, new Color(0.85f, 0.25f, 0.30f),
                new Vector2(700f, 20f), true);
            var bfrt = bossFill.rectTransform;
            bfrt.anchorMin = new Vector2(0f, 0.5f);
            bfrt.anchorMax = new Vector2(0f, 0.5f);
            bfrt.pivot = new Vector2(0f, 0.5f);
            bfrt.anchoredPosition = new Vector2(28f, 0f);
            bfrt.sizeDelta = new Vector2(700f, 20f);

            bossLabel = UIFactory.CreateText(bossCard.transform, "BOSS", 22,
                new Color(1f, 0.85f, 0.85f), TextAnchor.MiddleLeft);
            UIFactory.Anchor(bossLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(10f, 0f), new Vector2(70f, 24f));

            // 暗角
            vignette = UIFactory.CreateImage(canvas, Color.white, new Vector2(0f, 0f));
            var vrt = vignette.rectTransform;
            vrt.anchorMin = Vector2.zero;
            vrt.anchorMax = Vector2.one;
            vrt.offsetMin = Vector2.zero;
            vrt.offsetMax = Vector2.zero;
            vignette.sprite = BuildVignette();
            vignette.color = new Color(1f, 1f, 1f, 0.55f);

            // 受击闪屏
            var flash = UIFactory.CreateImage(canvas, new Color(0.85f, 0.1f, 0.15f, 0f), new Vector2(0f, 0f));
            var frt = flash.rectTransform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            damageFlash = flash;

            // 覆盖层
            pausePanel = BuildOverlay(canvas, "暂停", "ESC 继续", out _, 200);
            pausePanel.SetActive(false);

            gameOverPanel = BuildOverlay(canvas, "你死了", "按 R 重新开始", out gameOverStats, 240);
            gameOverPanel.SetActive(false);

            EventManager.OnPlayerHealthChanged.AddListener(UpdateHealth);
            EventManager.OnCoinsChanged.AddListener(UpdateCoins);
            EventManager.OnPlayerDamaged.AddListener(OnDamaged);
        }

        private static Sprite BuildVignette()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float ny = (y / (float)(size - 1)) * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny) / 1.414f;
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - 0.45f) / 0.55f));
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private GameObject BuildOverlay(Transform canvas, string title, string hint,
            out Text statsOut, int height)
        {
            var panel = UIFactory.CreatePanel(canvas, title);
            var bg = panel.gameObject.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.03f, 0.05f, 0.86f);

            var card = UIFactory.CreateCard(panel,
                new Color(0.09f, 0.09f, 0.12f, 0.96f),
                new Color(0.55f, 0.22f, 0.25f, 0.95f), 3f);
            UIFactory.Anchor(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(620f, height + 60f));

            var t = UIFactory.CreateText(card.transform, title, 62, Color.white, TextAnchor.MiddleCenter);
            UIFactory.Anchor(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -26f), new Vector2(560f, 80f));

            var h = UIFactory.CreateText(card.transform, hint, 26, new Color(0.8f, 0.8f, 0.86f), TextAnchor.MiddleCenter);
            UIFactory.Anchor(h.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 24f), new Vector2(560f, 36f));

            var s = UIFactory.CreateText(card.transform, "", 24, new Color(0.92f, 0.9f, 0.62f), TextAnchor.MiddleCenter);
            UIFactory.Anchor(s.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -20f), new Vector2(560f, 120f));

            statsOut = s;
            return panel.gameObject;
        }

        private void OnDestroy()
        {
            EventManager.OnPlayerHealthChanged.RemoveListener(UpdateHealth);
            EventManager.OnCoinsChanged.RemoveListener(UpdateCoins);
            EventManager.OnPlayerDamaged.RemoveListener(OnDamaged);
        }

        private void OnDamaged()
        {
            if (damageFlash != null) damageFlash.color = new Color(0.85f, 0.1f, 0.15f, 0.30f);
            if (healthCard != null) healthCard.rectTransform.localScale = Vector3.one * 1.06f;
        }

        private void Update()
        {
            if (GameManager.Instance == null) return;

            if (playerStats != null && playerStats.MaxHealth > 0f)
                UpdateHealth(playerStats.CurrentHealth / playerStats.MaxHealth);

            if (coinText != null) coinText.text = GameManager.Instance.Stats.Coins.ToString();

            if (floorText != null)
                floorText.text = $"第 {GameManager.Instance.Stats.Floor} 层";

            UpdateCurse();
            UpdateBossBar();
            UpdatePassives();
            UpdateActiveSlots();
            UpdateFlash();
            PulseLowHealth();

            pausePanel.SetActive(GameManager.Instance.State == GameState.Paused);

            bool dead = GameManager.Instance.State == GameState.Dead;
            if (gameOverPanel.activeSelf != dead)
            {
                gameOverPanel.SetActive(dead);
                if (dead) FillGameOverStats();
            }

            if (dead && Input.GetKeyDown(KeyCode.R)) GameManager.Instance.RestartRun();

            // 暂停时把暗角让位给覆盖层
            if (vignette != null) vignette.enabled = !dead;
        }

        private void UpdateCurse()
        {
            var curse = CurseSystem.Instance;
            bool active = curse != null && curse.Active != null;
            if (curseCard.gameObject.activeSelf != active) curseCard.gameObject.SetActive(active);
            if (active && curseText != null)
                curseText.text = $"{curse.ActiveLabel}：{curse.ActiveDesc}　剩 {curse.RoomsRemaining} 房";
        }

        private void UpdateBossBar()
        {
            var dungeon = DungeonManager.Instance;
            bool inBossRoom = dungeon != null && dungeon.CurrentRoom != null &&
                              dungeon.CurrentRoom.Type == RoomType.Boss;

            if (!inBossRoom)
            {
                if (bossCard.gameObject.activeSelf) bossCard.gameObject.SetActive(false);
                return;
            }

            var boss = FindObjectOfType<BossEnemy>();
            if (boss == null || boss.IsDead)
            {
                if (bossCard.gameObject.activeSelf) bossCard.gameObject.SetActive(false);
                return;
            }

            if (!bossCard.gameObject.activeSelf) bossCard.gameObject.SetActive(true);
            bossFill.rectTransform.sizeDelta = new Vector2(700f * Mathf.Clamp01(boss.HealthPercent), 20f);
        }

        private void UpdateFlash()
        {
            if (damageFlash == null || damageFlash.color.a <= 0f) return;
            var c = damageFlash.color;
            c.a = Mathf.MoveTowards(c.a, 0f, 1.7f * Time.unscaledDeltaTime);
            damageFlash.color = c;
        }

        private void PulseLowHealth()
        {
            if (healthFill == null || playerStats == null || playerStats.MaxHealth <= 0f) return;

            bool low = playerStats.CurrentHealth / playerStats.MaxHealth < 0.3f;
            float pulse = low ? 0.35f + Mathf.PingPong(Time.unscaledTime * 2.4f, 0.45f) : 0.32f;

            var c = healthFill.color;
            c.a = pulse;
            healthFill.color = c;

            if (healthCard != null && playerStats.IsInvulnerable)
                healthCard.rectTransform.localScale = Vector3.one * 1.04f;
            else if (healthCard != null)
                healthCard.rectTransform.localScale =
                    Vector3.Lerp(healthCard.rectTransform.localScale, Vector3.one, 12f * Time.unscaledDeltaTime);
        }

        private void UpdateHealth(float percent)
        {
            if (healthFill == null) return;

            float p = Mathf.Clamp01(percent);
            healthFill.rectTransform.sizeDelta = new Vector2(324f * p, 0f);
            healthFill.color = Color.Lerp(new Color(0.88f, 0.22f, 0.24f),
                new Color(0.35f, 0.85f, 0.42f), p);

            if (healthText != null && playerStats != null)
                healthText.text = $"{Mathf.CeilToInt(playerStats.CurrentHealth)}";
        }

        private void UpdateCoins(int coins)
        {
            if (coinText != null) coinText.text = coins.ToString();
        }

        private void UpdatePassives()
        {
            if (inventory == null || passiveList == null) return;
            var list = inventory.Passives;
            if (list.Count == lastPassiveCount) return;
            lastPassiveCount = list.Count;

            foreach (Transform child in passiveList) Destroy(child.gameObject);

            foreach (var item in list)
            {
                var card = UIFactory.CreateImage(passiveList, new Color(0.07f, 0.07f, 0.10f, 0.78f),
                    new Vector2(260f, 26f), true);
                var row = UIFactory.CreateText(card.transform,
                    "<color=" + UIFactory.ColorHex(GameUtils.GetRarityColor(item.rarity)) + ">◆</color> " + item.itemName,
                    19, new Color(0.92f, 0.92f, 0.95f), TextAnchor.MiddleLeft);
                UIFactory.Anchor(row.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(12f, 0f), new Vector2(240f, 22f));
            }
        }

        private void UpdateActiveSlots()
        {
            if (inventory == null) return;
            var actives = inventory.Actives;

            for (int i = 0; i < activeSwatches.Count; i++)
            {
                bool filled = i < actives.Count && actives[i] != null;
                activeSwatches[i].color = filled
                    ? actives[i].iconColor
                    : new Color(0.10f, 0.10f, 0.14f, 0.85f);
            }
        }

        private void FillGameOverStats()
        {
            if (gameOverStats == null || GameManager.Instance == null) return;
            var s = GameManager.Instance.Stats;
            gameOverStats.text =
                $"到达层数 {s.Floor}　击杀 {s.Kills}\n清理房间 {s.RoomsCleared}　金币 {s.Coins}\n用时 {s.RunTime:0.0}s\n" +
                $"<color=#7fd8ff>获得魂晶 +{GameManager.Instance.LastShardReward}</color>";
        }
    }
}
