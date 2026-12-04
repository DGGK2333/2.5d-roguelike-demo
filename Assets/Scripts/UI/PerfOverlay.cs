using UnityEngine;
using UnityEngine.UI;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 帧率/绘制读数（左下角，可开关）。给调参与验收用：
    /// 光看截图判断不了卡顿，得有个能读的数字。
    /// </summary>
    public class PerfOverlay : MonoBehaviour
    {
        private const float SampleSeconds = 0.35f;

        private Text label;
        private float elapsed;
        private int frames;
        private int worstMs;

        public static PerfOverlay Create(Transform parent)
        {
            var go = new GameObject("PerfOverlay");
            go.transform.SetParent(parent, false);

            var rt = go.AddComponent<RectTransform>();
            UIFactory.Anchor(rt, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-18f, 18f), new Vector2(230f, 46f));

            var overlay = go.AddComponent<PerfOverlay>();

            var card = UIFactory.CreateCard(go.transform, new Color(0.03f, 0.03f, 0.05f, 0.72f),
                new Color(0.35f, 0.4f, 0.5f, 0.65f), 1f);
            var crt = card.rectTransform;
            crt.anchorMin = Vector2.zero;
            crt.anchorMax = Vector2.one;
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;

            overlay.label = UIFactory.CreateText(go.transform, "", 17,
                new Color(0.72f, 0.88f, 1f, 0.92f), TextAnchor.MiddleRight);
            var lrt = overlay.label.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(8f, 4f);
            lrt.offsetMax = new Vector2(-8f, -4f);

            return overlay;
        }

        private void Update()
        {
            if (!GameSettings.ShowFps)
            {
                if (label != null && label.enabled) label.enabled = false;
                return;
            }

            if (label != null && !label.enabled) label.enabled = true;

            elapsed += Time.unscaledDeltaTime;
            frames++;
            worstMs = Mathf.Max(worstMs, Mathf.RoundToInt(Time.unscaledDeltaTime * 1000f));

            if (elapsed < SampleSeconds) return;

            float fps = frames / elapsed;
            var color = fps >= 55f ? new Color(0.62f, 0.95f, 0.7f)
                : fps >= 35f ? new Color(0.98f, 0.88f, 0.5f)
                : new Color(1f, 0.55f, 0.5f);

            if (label != null)
            {
                label.color = color;
                label.text = $"{fps:0} FPS · 峰值 {worstMs}ms";
            }

            elapsed = 0f;
            frames = 0;
            worstMs = 0;
        }
    }
}
