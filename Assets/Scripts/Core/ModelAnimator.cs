using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 模型动画驱动：用 legacy Animation 播放 glTF 自带的剪辑（idle / walk / run / death）。
    /// 没有动画组件的占位块会自动跳过，不影响玩法。
    /// </summary>
    public class ModelAnimator : MonoBehaviour
    {
        private Animation anim;
        private string current;
        private float speedScale = 1f;

        private void Awake()
        {
            anim = GetComponent<Animation>();
            if (anim == null) anim = GetComponentInChildren<Animation>();
        }

        public bool HasAnimation
        {
            get
            {
                if (anim == null) return false;
                foreach (AnimationState _ in anim) return true;   // 至少有一条剪辑才算可用
                return false;
            }
        }

        /// <summary>按剪辑名播放，带淡入。找不到就静默忽略。</summary>
        public void Play(string clipName, float fade = 0.12f)
        {
            if (anim == null || string.IsNullOrEmpty(clipName)) return;

            string resolved = Resolve(clipName);
            if (resolved == null) return;              // 没有这条剪辑，保持当前姿势
            if (current == resolved) return;

            current = resolved;
            anim.CrossFade(resolved, fade);
        }

        public void SetSpeed(float scale)
        {
            speedScale = Mathf.Clamp(scale, 0.2f, 3f);
            var state = CurrentState();
            if (state != null) state.speed = speedScale;
        }

        /// <summary>
        /// 解析剪辑名：先精确匹配，再忽略大小写，最后按「以 _ . 或空格分隔的最后一段」匹配，
        /// 兼容 glTF 导入时带模型名前缀的剪辑（如 <c>hero_idle</c>）。
        /// </summary>
        private string Resolve(string clipName)
        {
            if (anim.GetClip(clipName) != null) return clipName;

            string lower = clipName.ToLowerInvariant();
            string suffixMatch = null;

            foreach (AnimationState s in anim)
            {
                if (s == null || string.IsNullOrEmpty(s.name)) continue;

                string n = s.name.ToLowerInvariant();
                if (n == lower) return s.name;                     // 忽略大小写命中
                if (n.EndsWith("_" + lower) || n.EndsWith("." + lower) || n.EndsWith(" " + lower))
                {
                    if (suffixMatch == null) suffixMatch = s.name;  // 记下第一个后缀命中
                }
            }

            return suffixMatch;
        }

        /// <summary>当前可用的 AnimationState；没有剪辑时返回 null（避免 anim[""] 取空后 NRE）。</summary>
        private AnimationState CurrentState()
        {
            if (anim == null) return null;

            if (!string.IsNullOrEmpty(current))
            {
                var active = anim.GetClip(current) != null ? anim[current] : null;
                if (active != null) return active;
            }

            foreach (AnimationState s in anim) return s;
            return null;
        }

        public void Idle() => Play("idle");
        public void Walk() => Play("walk");
        public void Run() => Play("run");

        public void Death()
        {
            Play("death", 0.05f);
            var state = CurrentState();
            if (state != null) state.speed = 1f;    // 死亡动画不跟着移动速度变速
        }
    }
}
