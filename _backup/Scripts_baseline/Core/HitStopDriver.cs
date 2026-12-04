using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 顿帧执行器：把 timeScale 压到极低再弹回，让命中瞬间有"咬合感"。
    /// 顶层组件，由 ImpactFx 按需创建；不挂在任何玩法物体上。
    /// </summary>
    public class HitStopDriver : MonoBehaviour
    {
        private float restoreAt;
        private bool running;

        private static HitStopDriver instance;

        public static HitStopDriver Ensure()
        {
            if (instance != null) return instance;
            if (!Application.isPlaying) return null;

            var go = new GameObject("HitStopDriver");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<HitStopDriver>();
            return instance;
        }

        public void Play(float duration)
        {
            Time.timeScale = 0.06f;
            restoreAt = Time.unscaledTime + duration;
            running = true;
        }

        private void Update()
        {
            if (!running) return;
            if (Time.unscaledTime < restoreAt) return;

            running = false;
            if (GameManager.Instance == null || GameManager.Instance.IsPlaying)
                Time.timeScale = 1f;
        }

        /// <summary>场景重载时清掉常驻实例，避免出现第二个驱动器。</summary>
        public void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
