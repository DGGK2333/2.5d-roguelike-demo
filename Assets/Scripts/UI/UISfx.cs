using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 全局 UI 音效：悬停轻响、点击确认、无效拒绝。
    /// 比以前"只有部分按钮自己播一声"统一，且带节流 ——
    /// 鼠标快速扫过一列按钮时不会变成一串爆音。
    /// </summary>
    public static class UISfx
    {
        private static float nextHoverTime;

        public static void Hover()
        {
            if (Time.unscaledTime < nextHoverTime) return;
            nextHoverTime = Time.unscaledTime + 0.045f;
            Sfx.Play(SfxType.Hover, 0.35f);
        }

        public static void Click()
        {
            Sfx.Play(SfxType.Click, 0.5f);
        }

        /// <summary>给一个按钮挂上悬停/点击音。重复调用无副作用。</summary>
        public static void Attach(Button button)
        {
            if (button == null) return;
            if (button.GetComponent<ButtonAudio>() != null) return;
            button.gameObject.AddComponent<ButtonAudio>();
        }
    }

    /// <summary>按钮上的音效与悬停缩放。</summary>
    public class ButtonAudio : MonoBehaviour,
        IPointerEnterHandler, IPointerClickHandler, ISelectHandler, ISubmitHandler
    {
        private const float HoverScale = 1.035f;

        private Vector3 baseScale;
        private bool hovering;

        private void Awake() => baseScale = transform.localScale;

        private void OnDisable()
        {
            hovering = false;
            transform.localScale = baseScale;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovering = true;
            UISfx.Hover();
        }

        public void OnPointerClick(PointerEventData eventData) => UISfx.Click();

        public void OnSelect(BaseEventData eventData)
        {
            // 手柄/键盘选中（EventSystem 导航）时也给一点反馈
            hovering = true;
            UISfx.Hover();
        }

        public void OnSubmit(BaseEventData eventData) => UISfx.Click();

        private void Update()
        {
            // 只有真的能点的按钮才放大，禁用态别抖
            var selectable = GetComponent<Selectable>();
            bool canHover = hovering && (selectable == null || selectable.IsInteractable());
            var target = canHover ? baseScale * HoverScale : baseScale;
            transform.localScale = Vector3.Lerp(transform.localScale, target,
                Mathf.Clamp01(Time.unscaledDeltaTime * 14f));
        }
    }

    /// <summary>
    /// 面板入场：从下方轻微上浮 + 淡入，关闭时反向。
    /// 单纯为了不再"啪"地一整个弹出来。
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UIFadeIn : MonoBehaviour
    {
        private const float InSeconds = 0.16f;

        private CanvasGroup group;
        private RectTransform rt;
        private Vector2 home;
        private float t;
        private bool ready;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            rt = transform as RectTransform;
            if (rt != null) home = rt.anchoredPosition;
            group.alpha = 0f;
        }

        private void OnEnable()
        {
            t = 0f;
            ready = true;
        }

        private void Update()
        {
            if (!ready || group == null) return;

            t = Mathf.Min(t + Time.unscaledDeltaTime, InSeconds);
            float k = Mathf.SmoothStep(0f, 1f, t / InSeconds);
            group.alpha = k;
            if (rt != null) rt.anchoredPosition = home + new Vector2(0f, (1f - k) * -18f);

            if (t >= InSeconds)
            {
                group.alpha = 1f;
                if (rt != null) rt.anchoredPosition = home;
                ready = false;
            }
        }

        /// <summary>给面板挂入场动画（需要已存在的 CanvasGroup）。</summary>
        public static void Attach(GameObject panel)
        {
            if (panel == null) return;
            if (panel.GetComponent<CanvasGroup>() == null) panel.AddComponent<CanvasGroup>();
            if (panel.GetComponent<UIFadeIn>() == null) panel.AddComponent<UIFadeIn>();
        }
    }

    /// <summary>
    /// 让 EventSystem 有一个可用焦点：手柄/键盘玩家打开菜单后能直接推摇杆导航。
    /// EventSystem 不会自己找初始选中项，不设就永远只有鼠标能用。
    /// </summary>
    public static class UIFocus
    {
        public static void SelectDefault(GameObject panel, System.Func<Selectable> picker = null)
        {
            if (panel == null) return;

            var select = picker != null ? picker() : FirstSelectable(panel);
            if (select == null || !select.IsInteractable()) return;

            var es = EventSystem.current;
            if (es == null) return;
            es.SetSelectedGameObject(select.gameObject);
        }

        private static Selectable FirstSelectable(GameObject panel)
        {
            foreach (var s in panel.GetComponentsInChildren<Selectable>(true))
            {
                if (s != null && s.IsInteractable() && s.gameObject.activeInHierarchy) return s;
            }
            return null;
        }

        public static void Clear()
        {
            var es = EventSystem.current;
            if (es != null) es.SetSelectedGameObject(null);
        }
    }
}
