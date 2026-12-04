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
        private Image challengeCard;
        private Image challengeFill;
        private Text challengeText;
        private RectTransform passiveList;
        private readonly List<GameObject> activeSlots = new List<GameObject>();
        private readonly List<Image> activeSwatches = new List<Image>();
        private readonly List<Image> activeCooldowns = new List<Image>();
        private readonly List<Text> activeCooldownTexts = new List<Text>();
        private PlayerStats playerStats;
        private PlayerInventory inventory;
        private PlayerController playerController;
        private Image dashFill;
        private Text seedText;

        private GameObject pausePanel;
        private GameObject gameOverPanel;
        private Text gameOverStats;
        private GameObject victoryPanel;
        private Text victoryStats;
        private Image damageFlash;
        private Image vignette;
        private Image bossCard;
        private Image bossFill;
        private Text bossLabel;

        private int lastPassiveCount = -1;

        // 数值滚动显示（血量 / 金币），避免数字瞬间跳变
        private float shownHealth = -1f;
        private float shownCoins = -1f;

        public static HUD Create(Transform parent, PlayerStats stats, PlayerInventory inv)
        {
            EnsureEventSystem();

            var canvas = UIFactory.CreateCanvas("HUDCanvas", 100);
            canvas.transform.SetParent(parent, false);

            var hud = canvas.gameObject.AddComponent<HUD>();
            hud.playerStats = stats;
            hud.inventory = inv;
            hud.playerController = stats != null ? stats.GetComponent<PlayerController>() : null;
            hud.Build(canvas.transform);
            return hud;
        }

        /// <summary>覆盖层按钮需要事件系统；菜单可能已经建过，存在就复用。</summary>
        private static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<UnityEngine.EventSystems.EventSystem>();
            go.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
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

            // 右上角：本局种子（方便复现/报 bug）
            seedText = UIFactory.CreateText(canvas, "", 18, new Color(0.58f, 0.6f, 0.68f), TextAnchor.MiddleRight);
            UIFactory.Anchor(seedText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24f, -16f), new Vector2(240f, 24f));

            curseCard = UIFactory.CreateImage(canvas, new Color(0.22f, 0.10f, 0.32f, 0.8f),
                new Vector2(560f, 34f), true);
            UIFactory.Anchor(curseCard.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -60f), new Vector2(560f, 34f));
            curseCard.gameObject.SetActive(false);

            curseText = UIFactory.CreateText(curseCard.transform, "", 22, new Color(0.9f, 0.72f, 1f), TextAnchor.MiddleCenter);
            UIFactory.Anchor(curseText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(540f, 30f));

            // 挑战倒计时（限时房）
            challengeCard = UIFactory.CreateCard(canvas,
                new Color(0.04f, 0.13f, 0.14f, 0.92f),
                new Color(0.35f, 0.85f, 0.8f, 0.95f), 2f);
            UIFactory.Anchor(challengeCard.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -60f), new Vector2(620f, 46f));
            challengeCard.gameObject.SetActive(false);

            challengeFill = UIFactory.CreateImage(challengeCard.transform,
                new Color(0.25f, 0.8f, 0.75f), new Vector2(600f, 34f), true);
            UIFactory.Anchor(challengeFill.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(10f, 0f), new Vector2(600f, 34f));

            challengeText = UIFactory.CreateText(challengeCard.transform, "", 24,
                new Color(0.94f, 1f, 0.98f), TextAnchor.MiddleCenter, true, true);
            UIFactory.Anchor(challengeText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(600f, 30f));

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

            // 冲刺就绪条（放在血条上方，就绪=亮蓝，冷却中=暗蓝）
            var dashBg = UIFactory.CreateImage(canvas, new Color(0.09f, 0.09f, 0.12f, 0.85f),
                new Vector2(324f, 10f), true);
            UIFactory.Anchor(dashBg.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(30f, 96f), new Vector2(324f, 10f));

            dashFill = UIFactory.CreateImage(dashBg.transform, new Color(0.45f, 0.85f, 1f, 0.95f),
                new Vector2(324f, 10f), true);
            var dfrt = dashFill.rectTransform;
            dfrt.anchorMin = new Vector2(0f, 0f);
            dfrt.anchorMax = new Vector2(0f, 1f);
            dfrt.pivot = new Vector2(0f, 0.5f);
            dfrt.offsetMin = Vector2.zero;
            dfrt.sizeDelta = new Vector2(324f, 0f);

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

                // 冷却遮罩：从下往上缩，剩余时间叠在上面
                var cd = UIFactory.CreateImage(slot.transform, new Color(0f, 0f, 0f, 0.66f),
                    new Vector2(58f, 58f), true);
                var cdRt = cd.rectTransform;
                cdRt.anchorMin = new Vector2(0.5f, 0f);
                cdRt.anchorMax = new Vector2(0.5f, 0f);
                cdRt.pivot = new Vector2(0.5f, 0f);
                cdRt.anchoredPosition = new Vector2(0f, 10f);
                cdRt.sizeDelta = new Vector2(58f, 58f);
                cd.gameObject.SetActive(false);
                activeCooldowns.Add(cd);

                var cdText = UIFactory.CreateText(slot.transform, "", 22,
                    new Color(0.95f, 0.95f, 1f), TextAnchor.MiddleCenter, true, true);
                UIFactory.Anchor(cdText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 2f), new Vector2(58f, 30f));
                cdText.text = "";
                activeCooldownTexts.Add(cdText);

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
                new Vector2(10f, 0f), new Vector2(260f, 24f));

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
            pausePanel = BuildOverlay(canvas, "暂停", "ESC 继续", new Color(0.35f, 0.62f, 0.95f, 0.95f),
                out _, 240,
                ("继续", () => GameManager.Instance?.Resume()),
                ("设置", () => SettingsPanel.Show(canvas)),
                ("重开本局", () => GameManager.Instance?.RestartRun()),
                ("返回主菜单", () => GameManager.Instance?.ReturnToMenu()));
            pausePanel.SetActive(false);

            gameOverPanel = BuildOverlay(canvas, "你死了", "R 重开 · M 返回主菜单", new Color(0.55f, 0.22f, 0.25f, 0.95f),
                out gameOverStats, 250,
                ("重新开始", () => GameManager.Instance?.RestartRun()),
                ("返回主菜单", () => GameManager.Instance?.ReturnToMenu()));
            gameOverPanel.SetActive(false);

            victoryPanel = BuildOverlay(canvas, "通 关", "R 再来一局 · M 返回主菜单", new Color(0.28f, 0.72f, 0.45f, 0.95f),
                out victoryStats, 300,
                ("再来一局", () => GameManager.Instance?.RestartRun()),
                ("返回主菜单", () => GameManager.Instance?.ReturnToMenu()));
            victoryPanel.SetActive(false);

            EventManager.OnPlayerHealthChanged.AddListener(UpdateHealth);
            EventManager.OnCoinsChanged.AddListener(UpdateCoins);
            EventManager.OnPlayerDamaged.AddListener(OnDamaged);

            // 拾取弹窗：自订阅 OnItemPickedUp，HUD 只创建一次
            ItemPopupUI.Create(canvas);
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

        private GameObject BuildOverlay(Transform canvas, string title, string hint, Color accent,
            out Text statsOut, int height, params (string label, System.Action action)[] buttons)
        {
            var panel = UIFactory.CreatePanel(canvas, title);
            var bg = panel.gameObject.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.03f, 0.05f, 0.86f);
            bg.raycastTarget = true;      // 挡住下层，避免点到战场

            var card = UIFactory.CreateCard(panel,
                new Color(0.09f, 0.09f, 0.12f, 0.96f), accent, 3f);
            UIFactory.Anchor(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(620f, height + 60f));

            var t = UIFactory.CreateText(card.transform, title, 62, Color.white, TextAnchor.MiddleCenter);
            UIFactory.Anchor(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -26f), new Vector2(560f, 80f));

            var s = UIFactory.CreateText(card.transform, "", 24, new Color(0.92f, 0.9f, 0.62f), TextAnchor.MiddleCenter);
            UIFactory.Anchor(s.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -20f), new Vector2(560f, height - 60f));
            statsOut = s;

            float hintY = 24f;

            if (buttons != null && buttons.Length > 0)
            {
                const float gap = 14f;
                // 按钮多的时候自动变窄，避免超出卡片宽度
                float buttonWidth = Mathf.Min(168f, (580f - (buttons.Length - 1) * gap) / buttons.Length);
                float totalWidth = buttons.Length * buttonWidth + (buttons.Length - 1) * gap;

                for (int i = 0; i < buttons.Length; i++)
                {
                    var btn = UIFactory.CreateButton(card.transform, buttons[i].label,
                        new Vector2(buttonWidth, 54f), buttons[i].action);
                    float x = -totalWidth * 0.5f + buttonWidth * 0.5f + i * (buttonWidth + gap);
                    UIFactory.Anchor(btn.GetComponent<RectTransform>(),
                        new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                        new Vector2(x, 28f), new Vector2(buttonWidth, 54f));
                }

                hintY = 100f;
            }

            var h = UIFactory.CreateText(card.transform, hint, 24, new Color(0.8f, 0.8f, 0.86f), TextAnchor.MiddleCenter);
            UIFactory.Anchor(h.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, hintY), new Vector2(560f, 32f));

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

            UpdateNumberRoll();

            if (floorText != null)
            {
                int max = GameManager.Instance.maxFloors;
                floorText.text = max > 0
                    ? $"第 {GameManager.Instance.Stats.Floor} / {max} 层"
                    : $"第 {GameManager.Instance.Stats.Floor} 层";
            }

            UpdateCurse();
            UpdateChallenge();
            UpdateBossBar();
            UpdatePassives();
            UpdateActiveSlots();
            UpdateFlash();
            PulseLowHealth();
            UpdateDash();
            UpdateSeed();

            pausePanel.SetActive(GameManager.Instance.State == GameState.Paused);

            bool dead = GameManager.Instance.State == GameState.Dead;
            if (gameOverPanel.activeSelf != dead)
            {
                gameOverPanel.SetActive(dead);
                if (dead) FillGameOverStats();
            }

            bool won = GameManager.Instance.State == GameState.Victory;
            if (victoryPanel.activeSelf != won)
            {
                victoryPanel.SetActive(won);
                if (won) FillVictoryStats();
            }

            if (dead || won)
            {
                if (Input.GetKeyDown(KeyCode.R)) GameManager.Instance.RestartRun();
                if (Input.GetKeyDown(KeyCode.M)) GameManager.Instance.ReturnToMenu();
            }

            // 结算/通关时把暗角让位给覆盖层
            if (vignette != null) vignette.enabled = !(dead || won);
        }

        private void UpdateCurse()
        {
            var curse = CurseSystem.Instance;
            bool active = curse != null && curse.Active != null;
            if (curseCard.gameObject.activeSelf != active) curseCard.gameObject.SetActive(active);

            // 挑战条占住第一行时，诅咒让到下面一行
            curseCard.rectTransform.anchoredPosition =
                new Vector2(0f, ChallengeHud.Active ? -108f : -60f);

            if (active && curseText != null)
                curseText.text = $"{curse.ActiveLabel}：{curse.ActiveDesc}　剩 {curse.RoomsRemaining} 房";
        }

        private void UpdateChallenge()
        {
            bool active = ChallengeHud.Active;
            if (challengeCard.gameObject.activeSelf != active) challengeCard.gameObject.SetActive(active);
            if (!active) return;

            float f = ChallengeHud.Fraction;
            challengeFill.rectTransform.sizeDelta = new Vector2(600f * f, 34f);
            challengeFill.color = Color.Lerp(new Color(0.95f, 0.35f, 0.32f),
                new Color(0.25f, 0.8f, 0.75f), f);

            challengeText.text = $"{ChallengeHud.Label}　{ChallengeHud.Remaining:0.0}s";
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

            if (bossLabel != null && boss.Data != null)
                bossLabel.text = string.IsNullOrEmpty(boss.Data.enemyName) ? "BOSS" : boss.Data.enemyName;
            bossFill.rectTransform.sizeDelta = new Vector2(700f * Mathf.Clamp01(boss.HealthPercent), 20f);
        }

        private void UpdateDash()
        {
            if (dashFill == null || playerController == null) return;

            float f = playerController.DashReadyFraction;
            dashFill.rectTransform.sizeDelta = new Vector2(324f * f, 0f);
            dashFill.color = f >= 0.999f
                ? new Color(0.45f, 0.85f, 1f, 0.95f)
                : new Color(0.32f, 0.46f, 0.58f, 0.8f);
        }

        /// <summary>右上角显示本局种子（便于复现）。</summary>
        private void UpdateSeed()
        {
            if (seedText == null) return;

            var boot = GameManager.Instance != null ? GameManager.Instance.Bootstrap : null;
            seedText.text = boot != null ? "种子 " + boot.seed : string.Empty;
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
        }

        /// <summary>
        /// 血量与金币数字滚动：实际值跳变，显示值追过去。
        /// 差距过大（换局 / 重开）时直接吸附，不做长动画。
        /// </summary>
        private void UpdateNumberRoll()
        {
            if (playerStats != null && healthText != null)
            {
                float target = playerStats.CurrentHealth;
                if (shownHealth < 0f || Mathf.Abs(target - shownHealth) > 200f) shownHealth = target;
                else shownHealth = Mathf.MoveTowards(shownHealth, target,
                    Mathf.Max(24f, Mathf.Abs(target - shownHealth) * 9f) * Time.unscaledDeltaTime);

                healthText.text = Mathf.RoundToInt(shownHealth).ToString();
            }

            if (GameManager.Instance != null && coinText != null)
            {
                float target = GameManager.Instance.Stats.Coins;
                if (shownCoins < 0f || Mathf.Abs(target - shownCoins) > 400f) shownCoins = target;
                else shownCoins = Mathf.MoveTowards(shownCoins, target,
                    Mathf.Max(16f, Mathf.Abs(target - shownCoins) * 7f) * Time.unscaledDeltaTime);

                coinText.text = Mathf.RoundToInt(shownCoins).ToString();
            }
        }

        private void UpdateCoins(int coins)
        {
            // 数字由 UpdateNumberRoll 平滑推进；这里只在需要时把起点对齐
            if (shownCoins < 0f) shownCoins = coins;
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

                float fraction = filled ? inventory.GetCooldownFraction(i) : 0f;
                float remain = filled ? inventory.GetCooldown(i) : 0f;

                if (i < activeCooldowns.Count && activeCooldowns[i] != null)
                {
                    bool show = fraction > 0.01f;
                    if (activeCooldowns[i].gameObject.activeSelf != show)
                        activeCooldowns[i].gameObject.SetActive(show);

                    if (show)
                    {
                        activeCooldowns[i].rectTransform.sizeDelta = new Vector2(58f, 58f * fraction);
                    }
                }

                if (i < activeCooldownTexts.Count && activeCooldownTexts[i] != null)
                {
                    activeCooldownTexts[i].text = remain > 0.05f ? remain.ToString("0.0") : "";
                }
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

        private void FillVictoryStats()
        {
            if (victoryStats == null || GameManager.Instance == null) return;
            var s = GameManager.Instance.Stats;
            int bonus = GameManager.Instance.LastVictoryBonus;
            victoryStats.text =
                $"抵达第 {s.Floor} 层并击败终焉守卫\n击杀 {s.Kills}　清理房间 {s.RoomsCleared}\n用时 {s.RunTime:0.0}s\n" +
                $"<color=#7fd8ff>获得魂晶 +{GameManager.Instance.LastShardReward}</color>　" +
                $"<color=#8ff0a8>通关奖励 +{bonus}</color>";
        }
    }
}
