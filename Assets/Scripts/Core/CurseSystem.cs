using UnityEngine;

namespace RoguelikeGame.Core
{
    public enum CurseType { Weakness, Frenzy, Poverty, Frailty, Blindness }

    /// <summary>
    /// 诅咒系统：诅咒房道具附带的代价，持续若干房间，清理房间逐步消退。
    /// </summary>
    public class CurseSystem : MonoBehaviour
    {
        public static CurseSystem Instance { get; private set; }

        public CurseType? Active { get; private set; }
        public int RoomsRemaining { get; private set; }
        public string ActiveLabel { get; private set; }
        public string ActiveDesc { get; private set; }

        private void Awake()
        {
            Instance = this;
            EventManager.OnRoomCleared.AddListener(OnRoomCleared);
        }

        private void OnDestroy()
        {
            EventManager.OnRoomCleared.RemoveListener(OnRoomCleared);
        }

        public static string LabelOf(CurseType t) => t switch
        {
            CurseType.Weakness => "虚弱",
            CurseType.Frenzy => "狂热",
            CurseType.Poverty => "贫瘠",
            CurseType.Frailty => "脆弱",
            _ => "盲目"
        };

        public static string DescOf(CurseType t) => t switch
        {
            CurseType.Weakness => "伤害 -30%",
            CurseType.Frenzy => "敌人移速 +35%",
            CurseType.Poverty => "金币掉落 -60%",
            CurseType.Frailty => "最大生命 -25",
            _ => "视野收窄"
        };

        public static float EnemySpeedMultiplier =>
            Instance != null && Instance.Active == CurseType.Frenzy ? 1.35f : 1f;

        public static float CoinMultiplier =>
            Instance != null && Instance.Active == CurseType.Poverty ? 0.4f : 1f;

        public void Apply(CurseType curse, int rooms = 3)
        {
            Clear();

            Active = curse;
            RoomsRemaining = rooms;
            ActiveLabel = LabelOf(curse);
            ActiveDesc = DescOf(curse);

            var player = GameObject.FindGameObjectWithTag("Player");
            var stats = player != null ? player.GetComponent<PlayerStats>() : null;

            if (curse == CurseType.Weakness) stats?.ModifyStat("damage", 0.7f, true);
            if (curse == CurseType.Frailty) stats?.ModifyStat("maxhealth", -25f, false);

            Toast.Show($"受到诅咒：{ActiveLabel}（{RoomsRemaining} 个房间）", new Color(0.8f, 0.45f, 1f));
            Sfx.Play(SfxType.Boss, 0.5f);
        }

        /// <summary>
        /// 从存档回填诅咒：直接写字段，不走 Apply。
        /// 走 Apply 会把虚弱再乘一次 0.7，而存档里的伤害已经含过那一次了。
        /// </summary>
        public void Restore(CurseType? curse, int rooms)
        {
            if (curse == null)
            {
                Active = null;
                RoomsRemaining = 0;
                ActiveLabel = null;
                ActiveDesc = null;
                return;
            }

            Active = curse;
            RoomsRemaining = Mathf.Max(0, rooms);
            ActiveLabel = LabelOf(curse.Value);
            ActiveDesc = DescOf(curse.Value);
        }

        private void OnRoomCleared()
        {
            if (Active == null) return;

            RoomsRemaining--;
            if (RoomsRemaining > 0)
            {
                Toast.Show($"诅咒削弱中…还剩 {RoomsRemaining} 个房间", new Color(0.75f, 0.6f, 1f));
                return;
            }

            Toast.Show($"诅咒解除：{ActiveLabel}", new Color(0.6f, 1f, 0.7f));
            Clear();
        }

        /// <summary>解除诅咒并回滚一次性属性改动。</summary>
        public void Clear()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            var stats = player != null ? player.GetComponent<PlayerStats>() : null;

            if (Active == CurseType.Weakness && stats != null)
                stats.ModifyStat("damage", 1f / 0.7f, true);
            if (Active == CurseType.Frailty && stats != null)
                stats.ModifyStat("maxhealth", 25f, false);

            Active = null;
            RoomsRemaining = 0;
            ActiveLabel = null;
            ActiveDesc = null;
        }
    }
}
