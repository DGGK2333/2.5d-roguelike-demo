using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 祭坛：用生命 / 金币 / 一件被动换取更高稀有度的道具。
    /// 安全房间，门不锁。
    /// </summary>
    public class Altar : MonoBehaviour
    {
        private DungeonRoom room;
        private TextMesh label;
        private Transform flame;
        private int uses;
        private const int MaxUses = 3;

        public static void Build(DungeonRoom owner)
        {
            var root = new GameObject("Altar");
            root.transform.SetParent(owner.transform, false);
            root.transform.position = owner.Center;

            var altar = root.AddComponent<Altar>();
            altar.room = owner;
            altar.BuildVisual();
        }

        private void BuildVisual()
        {
            var model = ArtLibrary.Spawn(ArtLibrary.Category.Props, "Altar",
                transform, 2.4f, Vector3.zero);
            if (model != null)
            {
                AddGlow();
                label = MakeLabel();
                return;
            }

            var pillar = VisualFactory.CreatePrimitive(PrimitiveType.Cylinder,
                new Color(0.24f, 0.22f, 0.28f), transform,
                new Vector3(0f, 0.7f, 0f), new Vector3(1.6f, 0.7f, 1.6f));
            pillar.name = "Pillar";

            var bowl = VisualFactory.CreatePrimitive(PrimitiveType.Cylinder,
                new Color(0.5f, 0.35f, 0.15f), transform,
                new Vector3(0f, 1.5f, 0f), new Vector3(1.1f, 0.16f, 1.1f));
            bowl.name = "Bowl";

            flame = VisualFactory.CreateGlow(new Color(0.75f, 0.35f, 1f), transform, 0.7f).transform;
            flame.localPosition = new Vector3(0f, 1.9f, 0f);

            AddGlow();
            label = MakeLabel();
        }

        private void AddGlow()
        {
            var light = gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.7f, 0.4f, 1f);
            light.range = 8f;
            light.intensity = 2.2f;
        }

        private TextMesh MakeLabel()
        {
            var go = new GameObject("AltarLabel");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 2.9f, 0f);

            var tm = go.AddComponent<TextMesh>();
            tm.font = UIFactory.Font;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontSize = 42;
            tm.characterSize = 0.055f;
            tm.color = new Color(0.85f, 0.75f, 1f);
            tm.text = "祭坛\nF 献祭 25 生命 → 史诗道具\n生命不足时改用 40 金币 → 稀有道具";

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && tm.font != null) mr.sharedMaterial = tm.font.material;
            return tm;
        }

        private void Update()
        {
            if (flame != null)
            {
                float s = 0.7f + Mathf.Sin(Time.time * 4f) * 0.08f;
                flame.localScale = Vector3.one * s;
            }

            var cam = Camera.main;
            if (cam != null && label != null) label.transform.rotation = cam.transform.rotation;

            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;

            var player = GameUtils.Player != null ? GameUtils.Player.gameObject : null;
            if (player == null) return;
            if (Vector3.Distance(player.transform.position, transform.position) > 3f) return;

            if (!GameInput.InteractPressed) return;

            // 单键交互：生命够就献祭生命（史诗），否则自动改用金币（稀有）
            var ps = player.GetComponent<PlayerStats>();
            bool lifeOk = ps != null && ps.CurrentHealth > 25f;
            if (lifeOk) Use(player);
            else if (GameManager.Instance != null && GameManager.Instance.Stats.Coins >= 40) UseCoins(player);
            else Toast.Show("生命不足（需要 25），金币也不足（需要 40）", new Color(1f, 0.5f, 0.45f));
        }

        private void Use(GameObject player)
        {
            if (uses >= MaxUses)
            {
                Toast.Show("祭坛已经沉寂", new Color(0.7f, 0.7f, 0.75f));
                return;
            }

            var stats = player.GetComponent<PlayerStats>();
            var inv = player.GetComponent<PlayerInventory>();
            if (stats == null || inv == null) return;

            if (stats.CurrentHealth <= 25f)
            {
                Toast.Show("生命不足（需要 25）", new Color(1f, 0.5f, 0.45f));
                Sfx.Play(SfxType.Deny, 0.6f);
                return;
            }

            stats.TakeDamage(25f);
            uses++;

            var item = GameDatabase.RollItemAtLeast(ItemRarity.Epic, stats.Luck);
            inv.AddItem(item);
            Sfx.Play(SfxType.Boss, 0.7f);
            Toast.Show($"祭坛回应：{item.itemName}", GameUtils.GetRarityColor(item.rarity));

            RefreshLabel();
        }

        private void UseCoins(GameObject player)
        {
            var gm = GameManager.Instance;
            var inv = player.GetComponent<PlayerInventory>();
            if (gm == null || inv == null) return;

            if (gm.Stats.Coins < 40)
            {
                Toast.Show("金币不足（需要 40）", new Color(1f, 0.5f, 0.45f));
                Sfx.Play(SfxType.Deny, 0.6f);
                return;
            }

            gm.Stats.AddCoins(-40);
            uses++;

            var stats = player.GetComponent<PlayerStats>();
            var item = GameDatabase.RollItemAtLeast(ItemRarity.Rare, stats != null ? stats.Luck : 0f);
            inv.AddItem(item);
            Sfx.Play(SfxType.Pickup, 0.7f);
            Toast.Show($"祭坛回应：{item.itemName}", GameUtils.GetRarityColor(item.rarity));

            RefreshLabel();
        }

        private void RefreshLabel()
        {
            if (label == null) return;
            int left = MaxUses - uses;
            label.text = left <= 0
                ? "祭坛\n已沉寂"
                : "祭坛\nF 献祭 25 生命 → 史诗道具\n生命不足时改用 40 金币 → 稀有道具";
        }
    }
}
