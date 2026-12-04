using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 道具图鉴：花魂晶把非普通稀有度道具永久解锁进随机池。
    ///
    /// 为什么需要它：GameDatabase.RollItem 只从「已解锁」的池子里抽，而默认只解锁普通道具；
    /// MetaProgress.UnlockItem / UnlockCost 早就写好了却没有任何 UI 入口，
    /// 结果是 22 件非普通道具永远抽不到，祭坛/诅咒/赌徒/限时房的稀有度保底
    /// 也会因为池子为空而退化回普通道具。
    /// </summary>
    public class ItemCodex : MonoBehaviour
    {
        private const int RowsPerPage = 6;

        private readonly List<ItemData> entries = new List<ItemData>();
        private Transform listRoot;
        private Text shardText;
        private Text pageText;
        private Button prevButton;
        private Button nextButton;
        private Action onChanged;
        private int page;

        public static ItemCodex Show(Transform parent, Action onChanged = null)
        {
            var existing = FindObjectOfType<ItemCodex>();
            if (existing != null) return existing;

            EnsureEventSystem();

            var canvas = UIFactory.CreateCanvas("ItemCodexCanvas", 920);
            if (parent != null) canvas.transform.SetParent(parent, false);

            var bg = canvas.gameObject.AddComponent<Image>();
            bg.color = new Color(0.02f, 0.02f, 0.04f, 0.86f);
            bg.raycastTarget = true;      // 挡住下层菜单，避免点穿

            var codex = canvas.gameObject.AddComponent<ItemCodex>();
            codex.onChanged = onChanged;
            codex.Build(canvas.transform);
            return codex;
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
                new Color(0.08f, 0.08f, 0.11f, 0.98f),
                new Color(0.45f, 0.42f, 0.72f, 0.95f), 3f);
            UIFactory.Anchor(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1180f, 680f));

            // 1180x680 是设计尺寸，窄屏下等比缩下去，不出屏也不裁内容
            var fit = card.gameObject.AddComponent<FitToScreen>();
            fit.designSize = new Vector2(1180f, 680f);

            var title = UIFactory.CreateText(card.transform, "道 具 图 鉴", 48, Color.white,
                TextAnchor.MiddleCenter, true, true);
            UIFactory.Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -44f), new Vector2(760f, 60f));

            shardText = UIFactory.CreateText(card.transform, "", 23, new Color(0.6f, 0.9f, 1f),
                TextAnchor.MiddleCenter);
            UIFactory.Anchor(shardText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -100f), new Vector2(1000f, 30f));

            var hint = UIFactory.CreateText(card.transform,
                "解锁后该道具才会进入随机池 · 普通品质默认可用 · 角色专属主动由角色开局发放，不在此列",
                17, new Color(0.58f, 0.58f, 0.66f), TextAnchor.MiddleCenter);
            UIFactory.Anchor(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -132f), new Vector2(1100f, 26f));

            var list = UIFactory.CreatePanel(card.transform, "List");
            UIFactory.Anchor(list, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -150f), new Vector2(1060f, 372f));
            listRoot = list;

            prevButton = UIFactory.CreateButton(card.transform, "◀ 上一页", new Vector2(160f, 46f),
                () => TurnPage(-1));
            UIFactory.Anchor(prevButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(-220f, 96f), new Vector2(160f, 46f));

            pageText = UIFactory.CreateText(card.transform, "", 22, new Color(0.85f, 0.85f, 0.92f),
                TextAnchor.MiddleCenter);
            UIFactory.Anchor(pageText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 96f), new Vector2(240f, 46f));

            nextButton = UIFactory.CreateButton(card.transform, "下一页 ▶", new Vector2(160f, 46f),
                () => TurnPage(1));
            UIFactory.Anchor(nextButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(220f, 96f), new Vector2(160f, 46f));

            var closeButton = UIFactory.CreateButton(card.transform, "关闭  (Esc)", new Vector2(200f, 46f), Close);
            UIFactory.Anchor(closeButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(200f, 46f));

            CollectEntries();
            Refresh();
        }

        /// <summary>只收录可解锁的道具（角色专属主动不在池子里，不列）。</summary>
        private void CollectEntries()
        {
            entries.Clear();
            foreach (var item in GameDatabase.Items)
            {
                if (item == null || item.exclusive) continue;
                entries.Add(item);
            }

            entries.Sort((a, b) =>
            {
                int byRarity = a.rarity.CompareTo(b.rarity);
                return byRarity != 0 ? byRarity : string.CompareOrdinal(a.itemName, b.itemName);
            });
        }

        private void TurnPage(int delta)
        {
            int pages = PageCount;
            if (pages <= 1) return;

            page = Mathf.Clamp(page + delta, 0, pages - 1);
            Sfx.Play(SfxType.Hit, 0.3f);
            RebuildCells();
        }

        private int PageCount => Mathf.Max(1, Mathf.CeilToInt(entries.Count / (float)RowsPerPage));

        /// <summary>当前页实际列出的条目数（验收 drill 用）。</summary>
        public int VisibleRows => listRoot != null ? listRoot.childCount : 0;

        /// <summary>当前页行容器（布局验收用）。</summary>
        public RectTransform ListArea => listRoot as RectTransform;

        private void Refresh()
        {
            if (shardText != null)
                shardText.text = $"◆ 魂晶 {MetaProgress.SoulShards}　·　已解锁 {UnlockedCount()} / {entries.Count}";

            page = Mathf.Clamp(page, 0, PageCount - 1);
            RebuildCells();
        }

        private int UnlockedCount()
        {
            int n = 0;
            foreach (var item in entries)
            {
                if (MetaProgress.IsItemUnlocked(item.itemName)) n++;
            }
            return n;
        }

        private void RebuildCells()
        {
            if (listRoot == null) return;

            // 先脱离父级再销毁：Destroy 是延迟的，不脱离会在同一帧里叠出两页
            foreach (Transform child in listRoot)
            {
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }

            int start = page * RowsPerPage;
            for (int i = 0; i < RowsPerPage; i++)
            {
                int index = start + i;
                if (index >= entries.Count) break;
                BuildRow(entries[index], i);
            }

            if (pageText != null) pageText.text = $"{page + 1} / {PageCount}";
            if (prevButton != null) prevButton.interactable = page > 0;
            if (nextButton != null) nextButton.interactable = page < PageCount - 1;
        }

        private void BuildRow(ItemData item, int row)
        {
            bool unlocked = MetaProgress.IsItemUnlocked(item.itemName);
            int cost = MetaProgress.UnlockCost(item.rarity);
            Color rarityColor = GameUtils.GetRarityColor(item.rarity);

            var cell = UIFactory.CreateImage(listRoot,
                unlocked ? new Color(0.10f, 0.14f, 0.12f, 0.92f) : new Color(0.10f, 0.10f, 0.14f, 0.92f),
                new Vector2(1040f, 54f), true);
            UIFactory.Anchor(cell.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -6f - row * 62f), new Vector2(1040f, 54f));

            // 稀有度色块
            var chip = UIFactory.CreateImage(cell.transform, rarityColor, new Vector2(20f, 20f), true);
            UIFactory.Anchor(chip.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(14f, 0f), new Vector2(20f, 20f));

            var name = UIFactory.CreateText(cell.transform, item.itemName, 21, rarityColor,
                TextAnchor.MiddleLeft, true);
            UIFactory.Anchor(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(44f, 0f), new Vector2(220f, 40f));

            var desc = UIFactory.CreateText(cell.transform,
                item.description + "　·　" + TypeTag(item.itemType), 18,
                new Color(0.78f, 0.78f, 0.84f), TextAnchor.MiddleLeft);
            UIFactory.Anchor(desc.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(276f, 0f), new Vector2(600f, 40f));

            var button = UIFactory.CreateButton(cell.transform, unlocked ? "已解锁" : $"◆ {cost}",
                new Vector2(120f, 40f), () => TryUnlock(item));
            UIFactory.Anchor(button.GetComponent<RectTransform>(), new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(120f, 40f));
            button.interactable = !unlocked;

            var buttonLabel = button.GetComponentInChildren<Text>();
            if (buttonLabel != null)
            {
                buttonLabel.fontSize = 20;
                buttonLabel.color = unlocked
                    ? new Color(0.55f, 0.85f, 0.6f)
                    : MetaProgress.SoulShards >= cost
                        ? new Color(0.62f, 0.88f, 1f)
                        : new Color(0.85f, 0.55f, 0.5f);
            }
        }

        private static string TypeTag(ItemType type) => type switch
        {
            ItemType.Active => "主动",
            ItemType.Consumable => "消耗品",
            _ => "被动"
        };

        private void TryUnlock(ItemData item)
        {
            if (item == null) return;

            int cost = MetaProgress.UnlockCost(item.rarity);
            if (MetaProgress.IsItemUnlocked(item.itemName))
            {
                Sfx.Play(SfxType.Deny, 0.5f);
                return;
            }

            if (!MetaProgress.UnlockItem(item.itemName, cost))
            {
                Sfx.Play(SfxType.Deny, 0.65f);
                Toast.Show($"魂晶不足（需要 {cost}）", new Color(1f, 0.6f, 0.5f));
                return;
            }

            Sfx.Play(SfxType.Pickup, 0.85f);
            Toast.Show($"解锁：{item.itemName}", GameUtils.GetRarityColor(item.rarity));
            Refresh();
            onChanged?.Invoke();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Close();
            if (Input.GetKeyDown(KeyCode.LeftArrow)) TurnPage(-1);
            if (Input.GetKeyDown(KeyCode.RightArrow)) TurnPage(1);
        }

        private void Close()
        {
            Sfx.Play(SfxType.Hit, 0.3f);
            onChanged?.Invoke();
            Destroy(gameObject);
        }
    }
}
