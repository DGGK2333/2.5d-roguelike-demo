using System;
using UnityEngine;
using UnityEngine.UI;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 设置界面：音乐 / 音效音量、全屏开关、恢复默认。
    /// 主菜单和暂停界面都能打开（覆盖在最上层，关闭后回到原状态）。
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        private Text musicValue;
        private Text sfxValue;
        private Text fullscreenValue;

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
                Vector2.zero, new Vector2(660f, 480f));

            var title = UIFactory.CreateText(card.transform, "设 置", 44, Color.white, TextAnchor.MiddleCenter, true, true);
            UIFactory.Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -36f), new Vector2(560f, 56f));

            musicValue = BuildVolumeRow(card.transform, 0, "音乐音量",
                () => GameAudioSettings.MusicVolume, v => GameAudioSettings.MusicVolume = v);

            sfxValue = BuildVolumeRow(card.transform, 1, "音效音量",
                () => GameAudioSettings.SfxVolume, v => GameAudioSettings.SfxVolume = v);

            // 全屏
            var fullRow = UIFactory.CreateImage(card.transform, new Color(0.11f, 0.11f, 0.15f, 0.95f),
                new Vector2(560f, 62f), true);
            UIFactory.Anchor(fullRow.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -272f), new Vector2(560f, 62f));

            var fullLabel = UIFactory.CreateText(fullRow.transform, "全屏", 26,
                new Color(0.88f, 0.9f, 0.96f), TextAnchor.MiddleLeft);
            UIFactory.Anchor(fullLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(20f, 0f), new Vector2(200f, 34f));

            var fullBtn = UIFactory.CreateButton(fullRow.transform, "", new Vector2(180f, 44f), () =>
            {
                GameAudioSettings.Fullscreen = !GameAudioSettings.Fullscreen;
                Refresh();
            });
            UIFactory.Anchor(fullBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-20f, 0f), new Vector2(180f, 44f));

            fullscreenValue = fullBtn.GetComponentInChildren<Text>();
            var fullCol = fullBtn.GetComponent<Image>();
            var marker = new GameObject("Marker");
            marker.hideFlags = HideFlags.None;
            // 用按钮文字承载状态，额外组件的刷新在 Refresh 里做
            _ = fullCol;

            // 底部按钮
            var resetBtn = UIFactory.CreateButton(card.transform, "恢复默认", new Vector2(180f, 50f), () =>
            {
                GameAudioSettings.ResetDefaults();
                Music.SetMood(MusicMood.Menu);
                Refresh();
                Toast.Show("已恢复默认设置");
            });
            UIFactory.Anchor(resetBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-104f, 34f), new Vector2(180f, 50f));

            var closeBtn = UIFactory.CreateButton(card.transform, "关闭", new Vector2(180f, 50f), Close);
            UIFactory.Anchor(closeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(104f, 34f), new Vector2(180f, 50f));

            var hint = UIFactory.CreateText(card.transform, "Esc 关闭", 18,
                new Color(0.6f, 0.6f, 0.68f), TextAnchor.MiddleCenter);
            UIFactory.Anchor(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 8f), new Vector2(300f, 20f));

            Refresh();
        }

        private Text BuildVolumeRow(Transform parent, int index, string label,
            Func<float> getter, Action<float> setter)
        {
            float y = -120f - index * 76f;

            var row = UIFactory.CreateImage(parent, new Color(0.11f, 0.11f, 0.15f, 0.95f),
                new Vector2(560f, 62f), true);
            UIFactory.Anchor(row.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, y), new Vector2(560f, 62f));

            var name = UIFactory.CreateText(row.transform, label, 24,
                new Color(0.88f, 0.9f, 0.96f), TextAnchor.MiddleLeft);
            UIFactory.Anchor(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(20f, 0f), new Vector2(150f, 34f));

            var minus = UIFactory.CreateButton(row.transform, "−", new Vector2(46f, 42f), () =>
            {
                setter(Mathf.Clamp01(getter() - 0.1f));
                Refresh();
            });
            UIFactory.Anchor(minus.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-236f, 0f), new Vector2(46f, 42f));

            var plus = UIFactory.CreateButton(row.transform, "＋", new Vector2(46f, 42f), () =>
            {
                setter(Mathf.Clamp01(getter() + 0.1f));
                Refresh();
            });
            UIFactory.Anchor(plus.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-20f, 0f), new Vector2(46f, 42f));

            var value = UIFactory.CreateText(row.transform, "", 22,
                new Color(0.6f, 0.9f, 1f), TextAnchor.MiddleCenter);
            UIFactory.Anchor(value.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(60f, 0f), new Vector2(230f, 34f));

            return value;
        }

        private void Refresh()
        {
            if (musicValue != null)
                musicValue.text = GameAudioSettings.Bar(GameAudioSettings.MusicVolume) +
                                  $"  {GameAudioSettings.MusicVolume * 100f:0}%";

            if (sfxValue != null)
                sfxValue.text = GameAudioSettings.Bar(GameAudioSettings.SfxVolume) +
                                $"  {GameAudioSettings.SfxVolume * 100f:0}%";

            if (fullscreenValue != null)
                fullscreenValue.text = GameAudioSettings.Fullscreen ? "开" : "关";
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        private void Close()
        {
            Sfx.Play(SfxType.Hit, 0.3f);
            Destroy(gameObject);
        }
    }
}
