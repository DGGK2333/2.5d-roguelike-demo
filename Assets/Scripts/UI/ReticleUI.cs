using UnityEngine;
using UnityEngine.UI;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 准星。鼠标模式下跟着光标；手柄右摇杆接手时收成屏幕中心的"摇杆环"提示 ——
    /// 手柄没有光标，留着鼠标准星会骗人。
    ///
    /// 结构：全屏容器（左伸到右，不参与位移）→ 枢轴节点（锚在左下角、尺寸 0）→ 四角括号 + 圆点。
    /// 容器本身是拉伸矩形，给它写 anchoredPosition 会把整块全屏矩形搬出屏幕，
    /// 所以必须搬里面的枢轴节点，而不是容器。
    /// </summary>
    public class ReticleUI : MonoBehaviour
    {
        private RectTransform root;
        private RectTransform pivotNode;
        private RectTransform ring;
        private CanvasGroup group;
        private Canvas canvas;

        public static ReticleUI Create(Transform parent)
        {
            var go = new GameObject("Reticle");
            go.transform.SetParent(parent, false);

            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var reticle = go.AddComponent<ReticleUI>();
            reticle.root = rt;
            reticle.canvas = parent.GetComponentInParent<Canvas>();

            var cg = go.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;
            reticle.group = cg;

            // 枢轴节点：死锚在左下角、尺寸 0，位移只影响它自己
            var pivotGo = new GameObject("Pivot");
            pivotGo.transform.SetParent(go.transform, false);
            var pivotRt = pivotGo.AddComponent<RectTransform>();
            pivotRt.anchorMin = Vector2.zero;
            pivotRt.anchorMax = Vector2.zero;
            pivotRt.pivot = new Vector2(0.5f, 0.5f);
            pivotRt.sizeDelta = Vector2.zero;
            reticle.pivotNode = pivotRt;

            // 中心点 + 四角括号
            Arm(pivotRt, Vector2.zero, new Vector2(6f, 6f), 1f, 0f);
            Arm(pivotRt, new Vector2(-11f, 11f), new Vector2(9f, 2f), 0.95f, 45f);
            Arm(pivotRt, new Vector2(11f, 11f), new Vector2(9f, 2f), 0.95f, -45f);
            Arm(pivotRt, new Vector2(-11f, -11f), new Vector2(9f, 2f), 0.95f, -45f);
            Arm(pivotRt, new Vector2(11f, -11f), new Vector2(9f, 2f), 0.95f, 45f);

            var ringImage = UIFactory.CreateImage(pivotRt, new Color(0.75f, 0.92f, 1f, 0.28f), new Vector2(26f, 26f));
            ringImage.sprite = UIFactory.Circle;
            ringImage.rectTransform.anchorMin = new Vector2(0f, 0f);
            ringImage.rectTransform.anchorMax = new Vector2(0f, 0f);
            ringImage.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            ringImage.rectTransform.anchoredPosition = Vector2.zero;
            ringImage.rectTransform.sizeDelta = new Vector2(26f, 26f);
            reticle.ring = ringImage.rectTransform;
            reticle.ring.gameObject.SetActive(false);

            return reticle;
        }

        private static RectTransform Arm(Transform parent, Vector2 pos, Vector2 size, float alpha, float angle)
        {
            var img = UIFactory.CreateImage(parent, new Color(1f, 1f, 1f, alpha), size);
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
            return rt;
        }

        private void LateUpdate()
        {
            if (root == null || pivotNode == null) return;

            bool visible = GameSettings.Reticle
                && GameManager.Instance != null
                && GameManager.Instance.IsPlaying
                && Cursor.visible;

            group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            if (group.alpha <= 0.001f) return;

            bool padAim = GameInput.GamepadAiming;
            if (ring != null) ring.gameObject.SetActive(padAim);

            // 手柄瞄准时收在屏幕正中；否则跟光标
            Vector2 screen = padAim
                ? new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)
                : (Vector2)Input.mousePosition;

            var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera
                : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, cam, out var local)) return;

            // 夹在画面内，留 16px 边距保证四角括号不顶出去
            const float margin = 16f;
            var r = root.rect;
            local.x = Mathf.Clamp(local.x, r.xMin + margin, r.xMax - margin);
            local.y = Mathf.Clamp(local.y, r.yMin + margin, r.yMax - margin);

            // 枢轴节点死锚在左下角，锚点就是 r.xMin / r.yMin
            var target = new Vector2(local.x - r.xMin, local.y - r.yMin);
            if ((pivotNode.anchoredPosition - target).sqrMagnitude >= 0.01f) pivotNode.anchoredPosition = target;
        }
    }
}
