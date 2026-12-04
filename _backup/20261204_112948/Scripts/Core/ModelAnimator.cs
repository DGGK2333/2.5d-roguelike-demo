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

        public bool HasAnimation => anim != null;

        /// <summary>按剪辑名播放，带淡入。找不到就静默忽略。</summary>
        public void Play(string clipName, float fade = 0.12f)
        {
            if (anim == null || string.IsNullOrEmpty(clipName)) return;
            if (current == clipName) return;
            if (anim.GetClip(clipName) == null) return;

            current = clipName;
            anim.CrossFade(clipName, fade);
        }

        public void SetSpeed(float scale)
        {
            speedScale = Mathf.Clamp(scale, 0.2f, 3f);
            if (anim != null) anim[PlayNameOrFirst()].speed = speedScale;
        }

        private string PlayNameOrFirst()
        {
            if (!string.IsNullOrEmpty(current) && anim.GetClip(current) != null) return current;
            foreach (AnimationState s in anim) return s.name;
            return string.Empty;
        }

        public void Idle() => Play("idle");
        public void Walk() => Play("walk");
        public void Run() => Play("run");

        public void Death()
        {
            Play("death", 0.05f);
            if (anim != null) anim[PlayNameOrFirst()].speed = 1f;
        }
    }
}
