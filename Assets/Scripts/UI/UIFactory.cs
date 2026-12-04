using UnityEngine;
using UnityEngine.UI;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// UI 运行时工厂：字体、Canvas、圆角九宫格、带阴影文本。
    /// 统一走这里，保证全项目排版一致。
    /// </summary>
    public static class UIFactory
    {
        private static Font cachedFont;
        private static Font cachedBold;
        private static Sprite roundedSprite;
        private static Sprite circleSprite;

        public static Font Font
        {
            get
            {
                if (cachedFont != null) return cachedFont;

                // 随包的思源黑体静态字形（OFL），保证中文与字重一致
                cachedFont = Resources.Load<Font>("Fonts/NotoSansSC-Regular");
                if (cachedFont == null) cachedFont = Resources.Load<Font>("Fonts/NotoSansSC");
                if (cachedFont == null)
                    cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (cachedFont == null)
                    cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                return cachedFont;
            }
        }

        public static Font FontBold
        {
            get
            {
                if (cachedBold != null) return cachedBold;
                cachedBold = Resources.Load<Font>("Fonts/NotoSansSC-Bold");
                return cachedBold != null ? cachedBold : Font;
            }
        }

        /// <summary>圆角九宫格底图（白色，靠 Image.color 上色）。</summary>
        public static Sprite Rounded
        {
            get
            {
                if (roundedSprite != null) return roundedSprite;
                roundedSprite = BuildRounded(12, 48);
                return roundedSprite;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (circleSprite != null) return circleSprite;
                circleSprite = BuildCircle(64);
                return circleSprite;
            }
        }

        private static Sprite BuildRounded(int radius, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(radius - x, x - (size - 1 - radius), 0f);
                    float dy = Mathf.Max(radius - y, y - (size - 1 - radius), 0f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(radius - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();

            var border = new Vector4(radius + 1, radius + 1, radius + 1, radius + 1);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, border);
        }

        private static Sprite BuildCircle(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float r = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    float a = Mathf.Clamp01(r - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        public static Canvas CreateCanvas(string name, int sortOrder = 0)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static Text CreateText(Transform parent, string content, int size, Color color,
            TextAnchor anchor = TextAnchor.UpperLeft, bool shadow = true, bool bold = false)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);

            var text = go.AddComponent<Text>();
            text.font = bold ? FontBold : Font;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            // 文字投影：亮地面上也能读
            if (shadow)
            {
                var sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
                sh.effectDistance = new Vector2(1.5f, -1.5f);
                sh.useGraphicAlpha = true;
            }

            return text;
        }

        public static Image CreateImage(Transform parent, Color color, Vector2 size, bool rounded = false)
        {
            var go = new GameObject("Image");
            go.transform.SetParent(parent, false);

            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (rounded) image.sprite = Rounded;
            if (rounded) image.type = Image.Type.Sliced;

            image.rectTransform.sizeDelta = size;
            return image;
        }

        /// <summary>带圆角与描边的卡片底。</summary>
        public static Image CreateCard(Transform parent, Color fill, Color border, float borderWidth)
        {
            var outer = CreateImage(parent, border, new Vector2(10f, 10f), true);
            var inner = CreateImage(outer.transform, fill, new Vector2(10f, 10f), true);

            var irt = inner.rectTransform;
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(borderWidth, borderWidth);
            irt.offsetMax = new Vector2(-borderWidth, -borderWidth);

            return outer;
        }

        public static RectTransform CreatePanel(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
        }

        /// <summary>标准按钮：圆角底 + 居中文字 + 高亮/按下配色。</summary>
        public static Button CreateButton(Transform parent, string label, Vector2 size, System.Action onClick,
            int fontSize = 26)
        {
            var image = CreateImage(parent, new Color(0.19f, 0.20f, 0.25f, 0.97f), size, true);
            image.raycastTarget = true;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;

            var colors = button.colors;
            colors.normalColor = new Color(0.82f, 0.84f, 0.92f, 1f);
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.66f, 0.70f, 0.82f, 1f);
            colors.selectedColor = colors.normalColor;
            colors.disabledColor = new Color(0.4f, 0.4f, 0.45f, 0.6f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            var text = CreateText(image.transform, label, fontSize, Color.white, TextAnchor.MiddleCenter, true, true);
            var rt = text.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            if (onClick != null) button.onClick.AddListener(() => onClick());

            // 统一的悬停/点击音与悬停缩放（原先只有零散几处自己播一声）
            UISfx.Attach(button);
            return button;
        }

        public static string ColorHex(Color c)
        {
            return "#" + ColorUtility.ToHtmlStringRGB(c);
        }
    }

    /// <summary>
    /// 让固定尺寸的卡片在窄比例下整体等比缩小，永远不越界。
    /// 卡片内部版式是按设计尺寸排好的，缩放比逐个改数值安全得多。
    /// </summary>
    public class FitToScreen : MonoBehaviour
    {
        public Vector2 designSize = new Vector2(1180f, 680f);
        public float margin = 24f;

        private RectTransform rt;
        private Vector2 lastParentSize;

        private void Awake()
        {
            rt = (RectTransform)transform;
        }

        private void LateUpdate()
        {
            if (rt == null || rt.parent == null) return;

            var parent = rt.parent as RectTransform;
            if (parent == null) return;

            var size = parent.rect.size;
            if (size.x < 1f || size.y < 1f) return;
            if (Vector2.Distance(size, lastParentSize) < 0.5f) return;
            lastParentSize = size;

            float sx = (size.x - margin * 2f) / designSize.x;
            float sy = (size.y - margin * 2f) / designSize.y;
            float s = Mathf.Clamp(Mathf.Min(sx, sy), 0.35f, 1f);
            rt.localScale = new Vector3(s, s, 1f);
        }
    }
}
