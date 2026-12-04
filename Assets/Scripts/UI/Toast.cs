using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RoguelikeGame.Core
{
    /// <summary>屏幕中央上方的短提示（获得道具、金币不足等）。</summary>
    public static class Toast
    {
        private static RectTransform container;
        private static readonly List<Text> active = new List<Text>();

        public static void Show(string message, Color? color = null)
        {
            EnsureCanvas();

            var text = UIFactory.CreateText(container, message, 30,
                color ?? new Color(1f, 0.95f, 0.75f), TextAnchor.MiddleCenter);

            var rt = text.rectTransform;
            UIFactory.Anchor(rt, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(900f, 50f));

            // 往下堆叠
            float offset = 0f;
            foreach (var t in active)
            {
                if (t != null) offset += 42f;
            }
            rt.anchoredPosition = new Vector2(0f, -offset);

            active.Add(text);
            var notifier = text.gameObject.AddComponent<ToastItem>();
            notifier.Init(text, active);
        }

        private static void EnsureCanvas()
        {
            if (container != null) return;

            var canvas = UIFactory.CreateCanvas("ToastCanvas", 500);
            Object.DontDestroyOnLoad(canvas.gameObject);

            var panel = UIFactory.CreatePanel(canvas.transform, "Toasts");
            container = panel;
        }
    }

    /// <summary>单条 Toast 的生命周期。</summary>
    public class ToastItem : MonoBehaviour
    {
        private Text text;
        private List<Text> registry;
        private float life = 1.9f;
        private float startY;

        public void Init(Text t, List<Text> reg)
        {
            text = t;
            registry = reg;
            startY = t.rectTransform.anchoredPosition.y;
        }

        private void Update()
        {
            life -= Time.deltaTime;

            if (text != null)
            {
                var c = text.color;
                c.a = Mathf.Clamp01(life / 0.7f);
                text.color = c;

                var rt = text.rectTransform;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x,
                    startY + (1.9f - life) * 26f);
            }

            if (life <= 0f)
            {
                registry?.Remove(text);
                Destroy(gameObject);
            }
        }
    }
}
