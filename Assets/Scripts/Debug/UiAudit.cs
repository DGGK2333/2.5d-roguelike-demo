using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// UI 几何审计（开发用、只读）：把所有 ScreenSpaceOverlay 画布上的控件量一遍，
    /// 找出出屏、文字撑破父级、同级控件互相压住、过小字号、事件系统重复。
    ///
    /// 判定原则：只报「结构上真的错了」的，不报「本来就该叠在一起」的。
    ///  - 文字压在自己的底板上 = 正常；文字比底板还宽 = 报。
    ///  - 父子关系、卡片底图与其内层 = 正常；同级之间互相压住 = 报。
    ///
    /// 用法：进 Play 后走菜单 Roguelike → 调试 → UI 审计，报告写 Assets/_UiAuditReport.txt。
    /// </summary>
    public class UiAudit : MonoBehaviour
    {
        private const string ReportPath = "Assets/_UiAuditReport.txt";

        // 文字允许超出父级的内边距（描边/投影留白）
        private const float ParentPadding = 6f;
        private const int MinReadableFont = 15;
        private const int MaxIssuesPerKind = 60;

        private readonly StringBuilder report = new StringBuilder();
        private readonly Dictionary<string, int> perKind = new Dictionary<string, int>();
        private int issues;

        private struct Entry
        {
            public RectTransform rt;
            public Rect rect;
            public string path;
            public bool isText;
            public float localFontSize;
        }

        public static void RunFull()
        {
            var go = Boot();
            var audit = go.AddComponent<UiAudit>();
            audit.report.AppendLine("# UI audit " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            audit.StartCoroutine(audit.RunAll());
        }

        public static void RunHere(string label)
        {
            var go = Boot();
            var audit = go.AddComponent<UiAudit>();
            audit.report.AppendLine("# UI audit " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            audit.StartCoroutine(audit.RunSingle(label));
        }

        private static GameObject Boot()
        {
            var go = new GameObject("~UiAudit");
            DontDestroyOnLoad(go);
            return go;
        }

        private IEnumerator RunSingle(string label)
        {
            yield return null;
            yield return null;
            AuditCurrentState(label);
            Finish();
        }

        private IEnumerator RunAll()
        {
            yield return null;
            yield return null;

            // 布局压力：改 CanvasScaler 参考分辨率，等价于把画布局部尺寸压到该宽度，
            // 不用动 Game View 就能露出「窄屏 / 超宽屏下会撞车」的锚点写法。
            yield return Sweep("menu", MenuPhases());

            // 图鉴
            var codex = ItemCodex.Show(null, null);
            yield return Sweep("codex", MenuPhases());
            if (codex != null) Destroy(codex.gameObject);

            // 设置
            var settings = SettingsPanel.Show(null);
            yield return Sweep("settings", MenuPhases());
            if (settings != null) Destroy(settings.gameObject);

            // 按键重绑（排在设置之后，铺在设置画布上）
            var keys = KeyBindingPanel.Show(null);
            yield return Sweep("keybind", MenuPhases());
            if (keys != null) Destroy(keys.gameObject);

            var boot = FindObjectOfType<GameBootstrap>();
            if (boot == null)
            {
                report.AppendLine("# 找不到 GameBootstrap，只审计当前画面");
            }
            else
            {
                foreach (var menu in FindObjectsOfType<MetaMenu>()) Destroy(menu.gameObject);
                boot.BeginRun();
                yield return new WaitForSecondsRealtime(2.0f);
                yield return Sweep("run", RunPhases());

                // 长文案弹窗 + 拾取卡片 + 暂停面板
                Toast.Show("生命不足（需要 25），金币也不足（需要 40）——这条是长文案压力样本");
                if (GameDatabase.Items.Count > 0) EventManager.OnItemPickedUp.Invoke(GameDatabase.Items[0]);
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Sweep("popup", RunPhases());

                GameManager.Instance?.Pause();
                yield return new WaitForSecondsRealtime(0.2f);
                yield return Sweep("pause", RunPhases());
                GameManager.Instance?.Resume();

                // 审计过程中已经开局，收尾回到准备界面：
                // 否则紧接着跑验收 drill 时，A3/A4「开局前状态为 Menu」会误报。
                GameManager.Instance?.ReturnToMenu();
                yield return new WaitForSecondsRealtime(0.4f);
            }

            Finish();
        }

        private static Vector2[] MenuPhases() => new[]
        {
            new Vector2(1920f, 1080f),   // 基准
            new Vector2(1280f, 720f),    // 窄屏
            new Vector2(2560f, 1080f),   // 超宽
        };

        private static Vector2[] RunPhases() => new[]
        {
            new Vector2(1920f, 1080f),
            new Vector2(1280f, 720f),
        };

        private IEnumerator Sweep(string label, Vector2[] resolutions)
        {
            foreach (var res in resolutions)
            {
                ApplyReferenceResolution(res);
                yield return null;
                yield return null;
                AuditCurrentState($"{label}@{res.x:0}x{res.y:0}");
            }
            ApplyReferenceResolution(new Vector2(1920f, 1080f));
            yield return null;
        }

        private void ApplyReferenceResolution(Vector2 res)
        {
            foreach (var scaler in FindObjectsOfType<CanvasScaler>(true))
            {
                if (scaler != null) scaler.referenceResolution = res;
            }
        }

        private void Finish()
        {
            var kinds = new List<string>(perKind.Keys);
            kinds.Sort();
            report.AppendLine("# 汇总：" + (kinds.Count == 0 ? "无" : string.Join("  ", Convert(kinds))));
            report.AppendLine("# 总计 issue=" + issues);
            System.IO.File.WriteAllText(ReportPath, report.ToString());
            Debug.Log("[UIAUDIT] 报告已写入 " + ReportPath + " issues=" + issues);
            Destroy(gameObject);
        }

        private IEnumerable<string> Convert(List<string> kinds)
        {
            foreach (var k in kinds) yield return $"{k}×{perKind[k]}";
        }

        private void Note(string kind, string path, string detail)
        {
            issues++;
            perKind.TryGetValue(kind, out int n);
            perKind[kind] = n + 1;
            if (n >= MaxIssuesPerKind) return;
            report.AppendLine("ISSUE " + kind + " | " + path + " | " + detail);
        }

        private void AuditCurrentState(string phase)
        {
            int w = Screen.width;
            int h = Screen.height;
            report.AppendLine($"## {phase}  {w}x{h}");

            var canvases = FindObjectsOfType<Canvas>(true);
            var targets = new List<Canvas>();
            foreach (var c in canvases)
            {
                if (c != null && c.isActiveAndEnabled && c.renderMode == RenderMode.ScreenSpaceOverlay) targets.Add(c);
            }
            report.AppendLine("# 可见 Overlay 画布：" + targets.Count);

            var systems = FindObjectsOfType<EventSystem>(true);
            if (systems.Length > 1) Note("DUPLICATE_EVENTSYSTEM", "EventSystem", systems.Length + " 个");

            var entries = new List<Entry>();

            foreach (var c in targets)
            {
                float scale = Mathf.Max(0.01f, c.scaleFactor);   // 屏幕像素 / 画布局部单位

                foreach (var g in c.GetComponentsInChildren<Graphic>(false))
                {
                    if (g == null || !g.isActiveAndEnabled) continue;
                    if (EffectiveAlpha(g) <= 0.02f) continue;

                    var rt = g.rectTransform;
                    if (rt == null) continue;

                    var corners = new Vector3[4];
                    rt.GetWorldCorners(corners);
                    var rect = Rect.MinMaxRect(
                        Mathf.Min(corners[0].x, corners[2].x), Mathf.Min(corners[0].y, corners[2].y),
                        Mathf.Max(corners[0].x, corners[2].x), Mathf.Max(corners[0].y, corners[2].y));

                    string path = PathOf(rt);
                    var text = g as Text;

                    entries.Add(new Entry
                    {
                        rt = rt,
                        rect = rect,
                        path = path,
                        isText = text != null && !string.IsNullOrEmpty(text.text),
                        localFontSize = text != null ? text.fontSize : 0f
                    });

                    // ---- 出屏（留 2px 容差）----
                    float offL = Mathf.Max(0f, -rect.xMin), offR = Mathf.Max(0f, rect.xMax - w);
                    float offB = Mathf.Max(0f, -rect.yMin), offT = Mathf.Max(0f, rect.yMax - h);
                    float worst = Mathf.Max(Mathf.Max(offL, offR), Mathf.Max(offB, offT));
                    if (worst > 2f) Note("OFFSCREEN", path, $"超出 {worst:0.#}px");

                    if (rect.width < 1f || rect.height < 1f) Note("ZERO_SIZE", path, Dim(rect));

                    if (text == null || string.IsNullOrEmpty(text.text)) continue;

                    if (text.fontSize < MinReadableFont)
                        Note("SMALL_FONT", path, $"fontSize={text.fontSize} \"{Trim(text.text)}\"");

                    // ---- 文字撑破最近的底板（局部单位换算回屏幕像素比较）----
                    var host = NearestImage(rt.parent);
                    if (host != null)
                    {
                        var hc = new Vector3[4];
                        host.rectTransform.GetWorldCorners(hc);
                        var hostRect = Rect.MinMaxRect(
                            Mathf.Min(hc[0].x, hc[2].x), Mathf.Min(hc[0].y, hc[2].y),
                            Mathf.Max(hc[0].x, hc[2].x), Mathf.Max(hc[0].y, hc[2].y));

                        // 该文字在自身 rect 内的实际占位要按 preferred 量，而不是 rect
                        float needW = text.preferredWidth * scale;
                        float needH = text.preferredHeight * scale;
                        float slack = ParentPadding * scale;

                        bool wide = needW > hostRect.width + slack;
                        bool tall = needH > hostRect.height + slack;
                        // 换行文本算的是高度，宽度由宿主决定，不算越界
                        if (text.horizontalOverflow == HorizontalWrapMode.Wrap) wide = false;

                        if (wide || tall)
                        {
                            Note("TEXT_OVERFLOWS_HOST", path,
                                $"文字 {needW:0}x{needH:0}px > 底板 {hostRect.width:0}x{hostRect.height:0}px " +
                                $"\"{Trim(text.text)}\"");
                        }
                    }
                }
            }

            report.AppendLine("# 控件数：" + entries.Count);

            // ---- 同级互相压住：同一父级下两块真内容重叠 ----
            for (int i = 0; i < entries.Count; i++)
            {
                var a = entries[i];
                if (!a.isText) continue;

                for (int j = 0; j < entries.Count; j++)
                {
                    if (i == j) continue;
                    var b = entries[j];
                    if (a.rt.parent != b.rt.parent) continue;
                    if (!a.rect.Overlaps(b.rect)) continue;

                    float iw = Mathf.Min(a.rect.xMax, b.rect.xMax) - Mathf.Max(a.rect.xMin, b.rect.xMin);
                    float ih = Mathf.Min(a.rect.yMax, b.rect.yMax) - Mathf.Max(a.rect.yMin, b.rect.yMin);
                    if (iw <= 0f || ih <= 0f) continue;
                    float inter = iw * ih;
                    float smaller = Mathf.Min(a.rect.width * a.rect.height, b.rect.width * b.rect.height);
                    if (smaller < 60f) continue;
                    if (inter / smaller < 0.35f) continue;

                    // 只记一次（i<j），但两边都得是文本才算硬冲突
                    if (j < i && b.isText) continue;
                    if (!b.isText) continue;

                    Note("SIBLING_TEXT_OVERLAP",
                        $"\"{Trim(TextOf(a.rt))}\" <-> \"{Trim(TextOf(b.rt))}\"",
                        $"{a.path} / {b.path} 重叠 {inter / smaller * 100f:0}% of smaller");
                }
            }

            // ---- 同级按钮互相压住 ----
            var buttons = new List<Entry>();
            foreach (var e in entries)
            {
                if (e.rt.GetComponent<Button>() != null) buttons.Add(e);
            }
            for (int i = 0; i < buttons.Count; i++)
            {
                for (int j = i + 1; j < buttons.Count; j++)
                {
                    if (buttons[i].rt.parent != buttons[j].rt.parent) continue;
                    if (!buttons[i].rect.Overlaps(buttons[j].rect)) continue;
                    Note("BUTTON_OVERLAP", buttons[i].path + " <-> " + buttons[j].path, "");
                }
            }
        }

        private static Image NearestImage(Transform start)
        {
            for (var t = start; t != null; t = t.parent)
            {
                var img = t.GetComponent<Image>();
                if (img != null && t.GetComponent<Canvas>() == null) return img;
            }
            return null;
        }

        /// <summary>自身颜色 × 祖先 CanvasGroup 的 alpha，隐藏的弹窗不参与判定。</summary>
        private static float EffectiveAlpha(Graphic g)
        {
            float a = g.color.a;
            for (var t = g.transform; t != null; t = t.parent)
            {
                var cg = t.GetComponent<CanvasGroup>();
                if (cg != null) a *= cg.alpha;
            }
            return a;
        }

        private static string PathOf(Transform t)
        {
            var parts = new List<string>();
            for (var cur = t; cur != null && parts.Count < 6; cur = cur.parent) parts.Add(cur.name);
            parts.Reverse();
            var sb = new StringBuilder();
            for (int i = 0; i < parts.Count; i++)
            {
                if (i > 0) sb.Append('/');
                sb.Append(parts[i]);
            }
            return sb.ToString();
        }

        private static string Dim(Rect r) => $"{r.width:0.#}x{r.height:0.#}";

        private static string TextOf(RectTransform rt)
        {
            var t = rt != null ? rt.GetComponent<Text>() : null;
            return t != null ? t.text : "?";
        }

        private static string Trim(string s)
        {
            s = s.Replace("\n", "\\n");
            return s.Length <= 34 ? s : s.Substring(0, 34) + "…";
        }
    }
}
