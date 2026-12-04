using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 挑战类房间（限时讨伐等）的顶部倒计时数据。
    /// HUD 每帧读取，房间组件负责写入；不依赖 UI 实现。
    /// </summary>
    public static class ChallengeHud
    {
        public static bool Active { get; private set; }
        public static string Label { get; private set; } = string.Empty;
        public static float Remaining { get; private set; }
        public static float Total { get; private set; }

        /// <summary>剩余比例（0~1），给进度条用。</summary>
        public static float Fraction => Total <= 0.01f ? 0f : Mathf.Clamp01(Remaining / Total);

        public static void Start(string label, float seconds)
        {
            Active = true;
            Label = label;
            Total = Mathf.Max(0.01f, seconds);
            Remaining = Total;
        }

        public static void SetRemaining(float seconds)
        {
            if (!Active) return;
            Remaining = Mathf.Max(0f, seconds);
        }

        public static void Hide()
        {
            Active = false;
            Remaining = 0f;
            Total = 0f;
            Label = string.Empty;
        }
    }
}
