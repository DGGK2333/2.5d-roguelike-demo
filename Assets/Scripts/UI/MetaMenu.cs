using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 局外准备界面：选角色、花魂晶买永久升级、开始一局。
    /// </summary>
    public class MetaMenu : MonoBehaviour
    {
        private Transform upgradeRoot;
        private Transform characterRoot;
        private Text shardText;
        private Text statsText;
        private Text charDescText;
        private Action onStart;

        public static MetaMenu Show(Transform parent, Action onStart)
        {
            EnsureEventSystem();

            var canvas = UIFactory.CreateCanvas("MetaMenuCanvas", 900);
            canvas.transform.SetParent(parent, false);

            var bg = canvas.gameObject.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.05f, 0.08f, 0.78f);   // 透出背后的场景，不做纯黑

            var menu = canvas.gameObject.AddComponent<MetaMenu>();
            menu.onStart = onStart;
            menu.Build(canvas.transform);
            return menu;
        }

        private static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindObjectOfType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        private void Build(Transform canvas)
        {
            var title = UIFactory.CreateText(canvas, "深 渊 回 响", 68, new Color(0.94f, 0.92f, 1f), TextAnchor.MiddleCenter, true, true);
            UIFactory.Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -54f), new Vector2(900f, 80f));

            shardText = UIFactory.CreateText(canvas, "", 28, new Color(0.6f, 0.9f, 1f), TextAnchor.MiddleCenter);
            UIFactory.Anchor(shardText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -118f), new Vector2(900f, 36f));

            statsText = UIFactory.CreateText(canvas, "", 20, new Color(0.62f, 0.62f, 0.7f), TextAnchor.MiddleCenter);
            UIFactory.Anchor(statsText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -148f), new Vector2(900f, 28f));

            // 角色行
            var charPanel = UIFactory.CreatePanel(canvas, "Characters");
            UIFactory.Anchor(charPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -182f), new Vector2(820f, 108f));
            var chlg = charPanel.gameObject.AddComponent<HorizontalLayoutGroup>();
            chlg.spacing = 10f;
            chlg.childControlHeight = false;
            chlg.childControlWidth = false;
            chlg.childForceExpandHeight = false;
            chlg.childForceExpandWidth = false;
            chlg.childAlignment = TextAnchor.MiddleCenter;
            characterRoot = charPanel;

            charDescText = UIFactory.CreateText(canvas, "", 20, new Color(0.8f, 0.8f, 0.88f), TextAnchor.MiddleCenter);
            UIFactory.Anchor(charDescText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -294f), new Vector2(1100f, 48f));

            // 升级列表
            var list = UIFactory.CreatePanel(canvas, "Upgrades");
            UIFactory.Anchor(list, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -36f), new Vector2(760f, 330f));
            var vlg = list.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlHeight = false;
            vlg.childControlWidth = false;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childAlignment = TextAnchor.UpperCenter;
            upgradeRoot = list;

            BuildCharacterCards();
            BuildUpgradeRows();

            var startBtn = MakeButton(canvas, "开始一局  (Enter)", new Color(0.2f, 0.55f, 0.4f), BeginRun);
            UIFactory.Anchor(startBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 112f), new Vector2(360f, 62f));

            var settingsBtn = MakeButton(canvas, "设置", new Color(0.24f, 0.30f, 0.42f),
                () => SettingsPanel.Show(canvas));
            UIFactory.Anchor(settingsBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-40f, 112f), new Vector2(140f, 62f));

            var hint = UIFactory.CreateText(canvas,
                "WASD 移动 · 鼠标瞄准 · 自动开火 · Shift 冲刺 · F 拾取 / 交互 · Q/E 主动道具 · Esc 暂停",
                19, new Color(0.5f, 0.5f, 0.58f), TextAnchor.MiddleCenter);
            UIFactory.Anchor(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 50f), new Vector2(1400f, 28f));

            Refresh();
        }

        private void BuildCharacterCards()
        {
            foreach (var character in CharacterDatabase.All)
            {
                var data = character;
                var card = new GameObject($"Char_{data.id}");
                card.transform.SetParent(characterRoot, false);
                var rt = card.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(152f, 100f);

                var img = card.AddComponent<Image>();
                img.color = new Color(0.11f, 0.11f, 0.15f, 0.95f);

                var btn = card.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() => OnCharacterClicked(data));

                var nameText = UIFactory.CreateText(card.transform, data.name, 22,
                    Color.white, TextAnchor.MiddleCenter);
                UIFactory.Anchor(nameText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 16f), new Vector2(146f, 30f));

                var stateText = UIFactory.CreateText(card.transform, "", 17,
                    new Color(0.8f, 0.8f, 0.85f), TextAnchor.MiddleCenter);
                UIFactory.Anchor(stateText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -20f), new Vector2(146f, 24f));

                card.AddComponent<CharacterCard>().Bind(data, img, nameText, stateText);
            }
        }

        private void OnCharacterClicked(CharacterData data)
        {
            if (MetaProgress.IsCharacterUnlocked(data.id))
            {
                MetaProgress.SelectCharacter(data.id);
                Sfx.Play(SfxType.Hit, 0.35f);
            }
            else if (MetaProgress.UnlockCharacter(data.id))
            {
                MetaProgress.SelectCharacter(data.id);
                Sfx.Play(SfxType.Pickup, 0.8f);
                Toast.Show($"解锁角色：{data.name}");
            }
            else
            {
                Sfx.Play(SfxType.Deny, 0.6f);
                Toast.Show($"魂晶不足（需要 {data.unlockCost}）", new Color(1f, 0.6f, 0.5f));
            }
            Refresh();
        }

        private void BuildUpgradeRows()
        {
            for (int i = 0; i < MetaProgress.UpgradeNames.Length; i++)
            {
                int index = i;
                var row = new GameObject($"Row_{i}");
                row.transform.SetParent(upgradeRoot, false);
                var rowRt = row.AddComponent<RectTransform>();
                rowRt.sizeDelta = new Vector2(740f, 58f);

                var bgImg = row.AddComponent<Image>();
                bgImg.color = new Color(0.10f, 0.10f, 0.14f, 0.9f);

                var nameText = UIFactory.CreateText(row.transform, "", 24,
                    new Color(0.92f, 0.92f, 0.97f), TextAnchor.MiddleLeft);
                UIFactory.Anchor(nameText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(20f, 0f), new Vector2(470f, 38f));

                var buyBtn = MakeButton(row.transform, "升级", new Color(0.24f, 0.38f, 0.62f),
                    () => TryBuy(index));
                UIFactory.Anchor(buyBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-20f, 0f), new Vector2(120f, 42f));

                row.AddComponent<UpgradeRow>().Bind(index, nameText, buyBtn.GetComponentInChildren<Text>());
            }
        }

        private void TryBuy(int index)
        {
            if (MetaProgress.BuyUpgrade(index))
            {
                Sfx.Play(SfxType.Pickup, 0.8f);
                Refresh();
            }
            else
            {
                Sfx.Play(SfxType.Deny, 0.6f);
            }
        }

        private void Refresh()
        {
            if (shardText != null)
                shardText.text = $"◆ 魂晶 {MetaProgress.SoulShards}";

            if (statsText != null)
            {
                var d = MetaProgress.Data;
                statsText.text = $"最佳层数 {d.bestFloor} · 总击杀 {d.totalKills} · 出局 {d.runsCompleted} 次" +
                                 (d.runsWon > 0 ? $" · <color=#8ff0a8>通关 {d.runsWon} 次</color>" : "");
            }

            if (charDescText != null)
            {
                var selected = CharacterDatabase.Get(MetaProgress.SelectedCharacter);
                charDescText.text = string.IsNullOrEmpty(selected.perk)
                    ? selected.desc
                    : $"{selected.desc}\n<color=#8fd8ff>【特性】{selected.perk}</color>";
            }

            foreach (var card in GetComponentsInChildren<CharacterCard>(true)) card.Refresh();
            foreach (var row in GetComponentsInChildren<UpgradeRow>(true)) row.Refresh();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                BeginRun();
            }
        }

        private void BeginRun()
        {
            if (onStart == null) return;
            var cb = onStart;
            onStart = null;
            cb.Invoke();
            Destroy(gameObject);
        }

        private Button MakeButton(Transform parent, string label, Color color, Action onClick)
        {
            var go = new GameObject("Button_" + label);
            go.transform.SetParent(parent, false);

            var img = go.AddComponent<Image>();
            img.color = color;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => { Sfx.Play(SfxType.Hit, 0.35f); onClick(); });

            var txt = UIFactory.CreateText(go.transform, label, 23, Color.white, TextAnchor.MiddleCenter);
            UIFactory.Anchor(txt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(340f, 44f));

            return btn;
        }
    }

    /// <summary>角色卡片：名称 + 选中/解锁状态。</summary>
    public class CharacterCard : MonoBehaviour
    {
        private CharacterData data;
        private Image background;
        private Text nameText;
        private Text stateText;

        public void Bind(CharacterData character, Image bg, Text name, Text state)
        {
            data = character;
            background = bg;
            nameText = name;
            stateText = state;
        }

        public void Refresh()
        {
            if (data == null) return;

            bool unlocked = MetaProgress.IsCharacterUnlocked(data.id);
            bool selected = MetaProgress.SelectedCharacter == data.id;

            if (nameText != null)
            {
                nameText.text = data.name;
                nameText.color = unlocked ? data.color : new Color(0.55f, 0.55f, 0.6f);
            }

            if (stateText != null)
            {
                stateText.text = selected ? "▶ 已选中"
                    : unlocked ? "可选"
                    : $"◆ {data.unlockCost}";
                stateText.color = selected ? new Color(0.6f, 1f, 0.6f)
                    : unlocked ? new Color(0.75f, 0.75f, 0.8f)
                    : new Color(1f, 0.75f, 0.4f);
            }

            if (background != null)
            {
                background.color = selected
                    ? new Color(0.18f, 0.32f, 0.26f, 0.98f)
                    : unlocked
                        ? new Color(0.12f, 0.12f, 0.17f, 0.95f)
                        : new Color(0.09f, 0.09f, 0.11f, 0.95f);
            }
        }
    }

    /// <summary>升级行刷新。</summary>
    public class UpgradeRow : MonoBehaviour
    {
        private int index;
        private Text nameText;
        private Text buttonText;

        public void Bind(int idx, Text name, Text button)
        {
            index = idx;
            nameText = name;
            buttonText = button;
        }

        public void Refresh()
        {
            int level = MetaProgress.GetLevel(index);
            int cost = MetaProgress.UpgradeCost(index);

            if (nameText != null)
            {
                string bonus = index switch
                {
                    0 => $"+{MetaProgress.UpgradeStep[0] * level:0.#} 伤害",
                    1 => $"+{MetaProgress.UpgradeStep[1] * level:0} 生命上限",
                    2 => $"+{MetaProgress.UpgradeStep[2] * level * 100:0}% 移速",
                    3 => $"+{MetaProgress.UpgradeStep[3] * level:0} 幸运",
                    _ => $"+{MetaProgress.UpgradeStep[4] * level * 100:0}% 冲刺速度"
                };
                nameText.text = $"{MetaProgress.UpgradeNames[index]}　Lv.{level}/{MetaProgress.MaxUpgradeLevel}　{bonus}";
            }

            if (buttonText != null)
            {
                buttonText.text = level >= MetaProgress.MaxUpgradeLevel ? "已满级" : $"◆ {cost}";
            }
        }
    }
}
