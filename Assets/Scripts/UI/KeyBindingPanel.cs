using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 按键重绑：点「改」进入捕获态，按任意键即生效，Esc 取消。
    /// 目标键若已被别的动作占用，两者自动互换 —— 不会出现两个动作同一个键。
    /// 手柄按钮固定（A/B/X/LB/RB/Start），不参与重绑，这里只显示出来供对照。
    /// </summary>
    public class KeyBindingPanel : MonoBehaviour
    {
        private static readonly GameAction[] Actions =
        {
            GameAction.MoveUp, GameAction.MoveDown, GameAction.MoveLeft, GameAction.MoveRight,
            GameAction.Fire, GameAction.Dash, GameAction.Interact,
            GameAction.Active1, GameAction.Active2, GameAction.Pause
        };

        private static readonly string[] ActionNames =
        {
            "上移", "下移", "左移", "右移",
            "射击", "冲刺", "交互 / 拾取",
            "主动 1", "主动 2", "暂停"
        };

        private readonly Dictionary<GameAction, Text> keyTexts = new Dictionary<GameAction, Text>();
        private readonly Dictionary<GameAction, Button> keyButtons = new Dictionary<GameAction, Button>();

        private int captureIndex = -1;
        private GameObject captureBadge;

        public static KeyBindingPanel Show(Transform parent)
        {
            if (FindObjectOfType<KeyBindingPanel>() != null) return null;

            var go = new GameObject("KeyBindingPanel");
            go.transform.SetParent(parent, false);

            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var panel = go.AddComponent<KeyBindingPanel>();
            panel.Build(go.transform);
            return panel;
        }

        private void Build(Transform canvas)
        {
            // 盖住下层：键盘捕获期间不能点到背后的设置项
            var blocker = canvas.gameObject.AddComponent<Image>();
            blocker.color = new Color(0.02f, 0.02f, 0.04f, 0.9f);
            blocker.raycastTarget = true;

            var card = UIFactory.CreateCard(canvas,
                new Color(0.08f, 0.08f, 0.11f, 0.98f),
                new Color(0.55f, 0.45f, 0.85f, 0.95f), 3f);
            UIFactory.Anchor(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(700f, 660f));

            var fit = card.gameObject.AddComponent<FitToScreen>();
            fit.designSize = new Vector2(700f, 660f);

            var title = UIFactory.CreateText(card.transform, "按 键 设 置", 40, Color.white,
                TextAnchor.MiddleCenter, true, true);
            UIFactory.Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -28f), new Vector2(560f, 50f));

            float y = -92f;
            for (int i = 0; i < Actions.Length; i++)
            {
                BuildRow(card.transform, Actions[i], ActionNames[i], y);
                y -= 47f;
            }

            var resetBtn = UIFactory.CreateButton(card.transform, "全部恢复默认", new Vector2(200f, 48f), () =>
            {
                GameInput.ResetBindings();
                Refresh();
                Toast.Show("按键已恢复默认");
            });
            UIFactory.Anchor(resetBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-108f, 32f), new Vector2(200f, 48f));

            var closeBtn = UIFactory.CreateButton(card.transform, "返回", new Vector2(200f, 48f), Close);
            UIFactory.Anchor(closeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(108f, 32f), new Vector2(200f, 48f));

            captureBadge = UIFactory.CreateText(card.transform, "", 22,
                new Color(1f, 0.9f, 0.55f), TextAnchor.MiddleCenter, true, true).gameObject;
            UIFactory.Anchor(captureBadge.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 92f), new Vector2(600f, 28f));
            captureBadge.SetActive(false);

            Refresh();

            UIFadeIn.Attach(card.gameObject);
            UIFocus.SelectDefault(card.gameObject);
        }

        private void BuildRow(Transform parent, GameAction action, string label, float y)
        {
            var row = UIFactory.CreateImage(parent, new Color(0.11f, 0.11f, 0.15f, 0.95f),
                new Vector2(600f, 42f), true);
            UIFactory.Anchor(row.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, y), new Vector2(600f, 42f));

            var name = UIFactory.CreateText(row.transform, label, 22,
                new Color(0.88f, 0.9f, 0.96f), TextAnchor.MiddleLeft);
            UIFactory.Anchor(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(20f, 0f), new Vector2(240f, 30f));

            var pad = UIFactory.CreateText(row.transform, GameInput.PadLabel(action), 19,
                new Color(0.55f, 0.6f, 0.7f), TextAnchor.MiddleLeft);
            UIFactory.Anchor(pad.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(250f, 0f), new Vector2(120f, 30f));

            var btn = UIFactory.CreateButton(row.transform, "", new Vector2(200f, 34f),
                () => BeginCapture(action), 20);
            UIFactory.Anchor(btn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-20f, 0f), new Vector2(200f, 34f));

            keyTexts[action] = btn.GetComponentInChildren<Text>();
            keyButtons[action] = btn;
        }

        private void BeginCapture(GameAction action)
        {
            captureIndex = System.Array.IndexOf(Actions, action);
            if (captureBadge != null) captureBadge.SetActive(true);
            Refresh();
        }

        private void Refresh()
        {
            foreach (var pair in keyTexts)
            {
                bool capturing = captureIndex >= 0 && Actions[captureIndex] == pair.Key;
                pair.Value.text = capturing ? "按任意键…" : GameInput.Label(pair.Key);
                pair.Value.color = capturing ? new Color(1f, 0.88f, 0.5f)
                    : GameInput.IsDefault(pair.Key) ? new Color(0.92f, 0.94f, 1f)
                    : new Color(0.6f, 0.95f, 0.85f);
            }

            if (captureBadge != null && captureIndex >= 0)
            {
                var text = captureBadge.GetComponent<Text>();
                if (text != null) text.text = $"正在设置「{ActionNames[captureIndex]}」，按 Esc 取消";
            }
        }

        private void Update()
        {
            if (captureIndex < 0)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) Close();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CancelCapture();
                return;
            }

            // 只捕获键盘/鼠标键；手柄按钮固定，不让它占掉键盘槽位
            foreach (KeyCode code in System.Enum.GetValues(typeof(KeyCode)))
            {
                if (code >= KeyCode.JoystickButton0) continue;
                if (!Input.GetKeyDown(code)) continue;

                GameInput.Rebind(Actions[captureIndex], code);
                Sfx.Play(SfxType.Pickup, 0.7f);
                captureIndex = -1;
                if (captureBadge != null) captureBadge.SetActive(false);
                Refresh();
                return;
            }
        }

        private void CancelCapture()
        {
            captureIndex = -1;
            if (captureBadge != null) captureBadge.SetActive(false);
            Sfx.Play(SfxType.Deny, 0.5f);
            Refresh();
        }

        private void Close()
        {
            Sfx.Play(SfxType.Hit, 0.3f);
            UIFocus.Clear();
            Destroy(gameObject);
        }
    }
}
