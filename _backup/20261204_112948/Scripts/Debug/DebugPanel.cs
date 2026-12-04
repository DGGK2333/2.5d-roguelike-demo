using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 调试面板（F1 开关显示）。仅在编辑器与开发版里附加。
    /// </summary>
    public class DebugPanel : MonoBehaviour
    {
        private bool visible;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) visible = !visible;
            if (!visible) return;

            var gm = GameManager.Instance;
            if (gm == null) return;

            if (Input.GetKeyDown(KeyCode.F2)) ToggleGod(gm);
            if (Input.GetKeyDown(KeyCode.F3)) KillAll();
            if (Input.GetKeyDown(KeyCode.F4)) GiveCoins(gm);
            if (Input.GetKeyDown(KeyCode.F5)) GiveItem();
            if (Input.GetKeyDown(KeyCode.F6)) NextFloor(gm);
            if (Input.GetKeyDown(KeyCode.F7)) AddShards();
            if (Input.GetKeyDown(KeyCode.F8)) ResetMeta();
        }

        private void AddShards()
        {
            MetaProgress.AddShards(30);
            Toast.Show("+30 魂晶");
        }

        private void ResetMeta()
        {
            MetaProgress.ResetAll();
            Toast.Show("局外进度已重置（需重开场景生效）", new Color(1f, 0.6f, 0.6f));
        }

        private void ToggleGod(GameManager gm)
        {
            gm.godMode = !gm.godMode;
            Toast.Show(gm.godMode ? "无敌：开" : "无敌：关");
        }

        private void KillAll()
        {
            var enemies = Object.FindObjectsOfType<EnemyBase>();
            foreach (var e in enemies) e.TakeDamage(99999f);
        }

        private void GiveCoins(GameManager gm)
        {
            gm.Stats.AddCoins(50);
            Toast.Show("+50 金币");
        }

        private void GiveItem()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            var inv = player != null ? player.GetComponent<PlayerInventory>() : null;
            if (inv == null) return;
            var item = GameDatabase.RollItem(0f);
            inv.AddItem(item);
            Toast.Show($"注入：{item.itemName}");
        }

        private void NextFloor(GameManager gm)
        {
            gm.Stats.Floor++;
            gm.Bootstrap?.BuildFloor(gm.Stats.Floor);
        }

        private void OnGUI()
        {
            if (!visible) return;

            var gm = GameManager.Instance;
            if (gm == null) return;

            GUI.Box(new Rect(12, 12, 250, 190), "调试面板 (F1)");
            GUI.Label(new Rect(22, 38, 230, 22), $"状态：{gm.State}");
            GUI.Label(new Rect(22, 60, 230, 22), $"层数：{gm.Stats.Floor}　金币：{gm.Stats.Coins}");
            GUI.Label(new Rect(22, 82, 230, 22), $"击杀：{gm.Stats.Kills}　房间：{gm.Stats.RoomsCleared}");
            GUI.Label(new Rect(22, 108, 230, 22), "F2 无敌　F3 清屏");
            GUI.Label(new Rect(22, 130, 230, 22), "F4 加金币　F5 给道具");
            GUI.Label(new Rect(22, 152, 230, 22), "F6 下一层　F7 +魂晶");
        }
    }
}
