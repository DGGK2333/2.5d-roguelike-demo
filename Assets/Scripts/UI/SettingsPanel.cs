using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 设置界面：音量、屏幕震动、伤害数字、准星、帧率、全屏、按键。
    /// 主菜单和暂停界面都能打开（覆盖在最上层，关闭后回到原状态）。
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        private const float CardWidth = 720f;
        private const float CardHeight = 690f;

        private readonly List<Action> refreshers = new List<Action>();

        public static SettingsPanel Show(Transform parent)
        {
            if (FindObjectOfType<SettingsPanel>() != null) return null;

            EnsureEventSystem();

            var canvas = UIFactory.CreateCanvas("SettingsCanvas", 960);
            if (parent != null) canvas.transform.SetParent(parent, false);

            var bg = canvas.gameObject.AddComponent<Image>();
            bg.color = new Color(0.02f, 0.02f, 0.04f, 0.82f);
            bg.raycastTarget = true;

            var panel = canvas.gameObject.AddComponent<SettingsPanel>();
            panel.Build(canvas.transform);
            return panel;
        }

        private static void EnsureEventSystem()
        {
            if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<UnityEngine.EventSystems.EventSystem>();
            go.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        private void Build(Transform canvas)
        {
            var card = UIFactory.CreateCard(canvas,
                new Color(0.08f, 0.08f, 0.11f, 0.97f),
                new Color(0.4f, 0.55f, 0.85f, 0.95f), 3f);
            UIFactory.Anchor(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(CardWidth, CardHeight));

            // 窄屏/超宽下整张卡片等比缩小，绝不越界
            var fit = card.gameObject.AddComponent<FitToScreen>();
            fit.designSize = new Vector2(CardWidth, CardHeight);

            var title = UIFactory.CreateText(card.transform, "设 置", 44, Color.white, TextAnchor.MiddleCenter, true, true);
            UIFactory.Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -34f), new Vector2(560f, 56f));

            float y = -112f;
            const float step = 68f;

            AddSliderRow(card.transform, y, "音乐音量", () => GameAudioSettings.Bar(GameAudioSettings.MusicVolume),
                () => GameAudioSettings.MusicVolume * 100f + "%",
                () => GameAudioSettings.MusicVolume,
                v => GameAudioSettings.MusicVolume = v);

            AddSliderRow(card.transform, y -= step, "音效音量", () => GameAudioSettings.Bar(GameAudioSettings.SfxVolume),
                () => GameAudioSettings.SfxVolume * 100f + "%",
                () => GameAudioSettings.SfxVolume,
                v => GameAudioSettings.SfxVolume = v);

            AddSliderRow(card.transform, y -= step, "屏幕震动", () => GameAudioSettings.Bar(GameSettings.ShakeScale),
                () => Mathf.Approximately(GameSettings.ShakeScale, 0f) ? "关闭" : GameSettings.ShakeScale * 100f + "%",
                () => GameSettings.ShakeScale,
                v => GameSettings.ShakeScale = v);

            AddToggleRow(card.transform, y -= step, "伤害飘字", () => GameSettings.DamageNumbers,
                v => GameSettings.DamageNumbers = v);

            AddToggleRow(card.transform, y -= step, "瞄准准星", () => GameSettings.Reticle,
                v => GameSettings.Reticle = v);

            AddToggleRow(card.transform, y -= step, "帧率读数", () => GameSettings.ShowFps,
                v => GameSettings.ShowFps = v);

            AddToggleRow(card.transform, y -= step, "全屏", () => GameAudioSettings.Fullscreen,
                v => GameAudioSettings.Fullscreen = v);

            AddToggleRow(card.transform, y - step, "手柄", () => GameInput.JoystickConnected, null, readOnly: true);

            // 底部按钮
            var resetBtn = UIFactory.CreateButton(card.transform, "恢复默认", new Vector2(176f, 50f), () =>
            {
                GameAudioSettings.ResetDefaults();
                GameSettings.ResetDefaults();
                Music.SetMood(MusicMood.Menu);
                Refresh();
                Toast.Show("已恢复默认设置（含按键）");
            });
            UIFactory.Anchor(resetBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-192f, 34f), new Vector2(176f, 50f));

            var keysBtn = UIFactory.CreateButton(card.transform, "按键设置", new Vector2(176f, 50f),
                () => KeyBindingPanel.Show(transform));
            UIFactory.Anchor(keysBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 34f), new Vector2(176f, 50f));

            var closeBtn = UIFactory.CreateButton(card.transform, "关闭", new Vector2(176f, 50f), Close);
            UIFactory.Anchor(closeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(192f, 34f), new Vector2(176f, 50f));

            var hint = UIFactory.CreateText(card.transform, "Esc 关闭　·　手柄 / 键盘方向键可导航", 18,
                new Color(0.6f, 0.6f, 0.68f), TextAnchor.MiddleCenter);
            UIFactory.Anchor(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 8f), new Vector2(560f, 20f));

            Refresh();

            UIFadeIn.Attach(card.gameObject);
            UIFocus.SelectDefault(card.gameObject);
        }

        private void AddSliderRow(Transform parent, float y, string label, Func<string> bar, Func<string> value,
            Func<float> getter, Action<float> setter)
        {
            var row = MakeRow(parent, y, label);

            var minus = UIFactory.CreateButton(row.transform, "−", new Vector2(46f, 42f), () =>
            {
                setter(Mathf.Clamp01(getter() - 0.1f));
                Refresh();
            });
            UIFactory.Anchor(minus.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-256f, 0f), new Vector2(46f, 42f));

            var plus = UIFactory.CreateButton(row.transform, "＋", new Vector2(46f, 42f), () =>
            {
                setter(Mathf.Clamp01(getter() + 0.1f));
                Refresh();
            });
            UIFactory.Anchor(plus.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-20f, 0f), new Vector2(46f, 42f));

            var valueText = UIFactory.CreateText(row.transform, "", 21,
                new Color(0.6f, 0.9f, 1f), TextAnchor.MiddleCenter);
            UIFactory.Anchor(valueText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-140f, 0f), new Vector2(200f, 32f));

            refreshers.Add(() => valueText.text = bar() + "  " + value());
        }

        private void AddToggleRow(Transform parent, float y, string label, Func<bool> getter, Action<bool> setter,
            bool readOnly = false)
        {
            var row = MakeRow(parent, y, label);

            if (readOnly)
            {
                var text = UIFactory.CreateText(row.transform, "", 21,
                    new Color(0.66f, 0.7f, 0.78f), TextAnchor.MiddleRight);
                UIFactory.Anchor(text.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-20f, 0f), new Vector2(200f, 32f));
                refreshers.Add(() => text.text = getter() ? "已连接" : "未检测到");
                return;
            }

            var btn = UIFactory.CreateButton(row.transform, "", new Vector2(120f, 42f), () =>
            {
                setter(!getter());
                Refresh();
            });
            UIFactory.Anchor(btn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-20f, 0f), new Vector2(120f, 42f));

            var btnText = btn.GetComponentInChildren<Text>();
            refreshers.Add(() =>
            {
                bool on = getter();
                btnText.text = on ? "开" : "关";
                btnText.color = on ? new Color(0.62f, 1f, 0.72f) : new Color(0.85f, 0.7f, 0.7f);
            });
        }

        private Image MakeRow(Transform parent, float y, string label)
        {
            var row = UIFactory.CreateImage(parent, new Color(0.11f, 0.11f, 0.15f, 0.95f),
                new Vector2(600f, 58f), true);
            UIFactory.Anchor(row.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, y), new Vector2(600f, 58f));

            var name = UIFactory.CreateText(row.transform, label, 24,
                new Color(0.88f, 0.9f, 0.96f), TextAnchor.MiddleLeft);
            UIFactory.Anchor(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(20f, 0f), new Vector2(220f, 34f));

            return row;
        }

        private void Refresh()
        {
            for (int i = 0; i < refreshers.Count; i++) refreshers[i]?.Invoke();
        }

        private void Update()
        {
            // 按键面板开着时 Esc 归它（取消捕获 / 关面板），别再顺带关设置
            if (Input.GetKeyDown(KeyCode.Escape) && FindObjectOfType<KeyBindingPanel>() == null) Close();
        }

        private void Close()
        {
            Sfx.Play(SfxType.Hit, 0.3f);
            UIFocus.Clear();
            Destroy(gameObject);
        }
    }
}
