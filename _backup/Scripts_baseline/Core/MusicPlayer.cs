using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 音乐播放器：两条 AudioSource 交叉淡入淡出。
    /// 独立顶层组件（不是嵌套类型），运行期由 Music 创建并驱动。
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        private const float BaseVolume = 0.30f;
        private const float PauseDuck = 0.42f;
        private const float FadeInSpeed = 0.85f;
        private const float FadeOutSpeed = 1.4f;

        private AudioSource sourceA;
        private AudioSource sourceB;
        private AudioSource active;
        private AudioSource fading;
        private bool paused;

        private static MusicPlayer instance;

        public static MusicPlayer Instance => instance;

        public bool Ready => sourceA != null && sourceB != null;

        /// <summary>取一个可用的播放器；没有就创建一个常驻实例。</summary>
        public static MusicPlayer Ensure()
        {
            if (instance != null) return instance;
            if (!Application.isPlaying) return null;

            var go = new GameObject("MusicPlayer");
            DontDestroyOnLoad(go);

            instance = go.AddComponent<MusicPlayer>();
            instance.sourceA = go.AddComponent<AudioSource>();
            instance.sourceB = go.AddComponent<AudioSource>();

            foreach (var src in new[] { instance.sourceA, instance.sourceB })
            {
                src.playOnAwake = false;
                src.loop = true;
                src.spatialBlend = 0f;
                src.volume = 0f;
            }

            Debug.Log("[Music] 播放器已创建");
            return instance;
        }

        public void Play(AudioClip clip)
        {
            if (clip == null || sourceA == null) return;

            var next = active == sourceA ? sourceB : sourceA;
            if (next == null) next = sourceA;

            if (active != null && active != next) fading = active;

            next.clip = clip;
            next.volume = 0f;
            next.Play();
            active = next;

            Debug.Log($"[Music] 开始播放 {clip.name}");
        }

        public void StopAll()
        {
            if (sourceA != null) { sourceA.Stop(); sourceA.volume = 0f; }
            if (sourceB != null) { sourceB.Stop(); sourceB.volume = 0f; }
            active = null;
            fading = null;
        }

        public void FadeOutAll()
        {
            fading = active;
            active = null;
        }

        public void SetPaused(bool value) => paused = value;

        private void Update()
        {
            float targetVolume = BaseVolume * GameAudioSettings.MusicVolume * (paused ? PauseDuck : 1f);

            if (active != null)
                active.volume = Mathf.MoveTowards(active.volume, targetVolume,
                    FadeInSpeed * Time.unscaledDeltaTime);

            if (fading != null)
            {
                fading.volume = Mathf.MoveTowards(fading.volume, 0f,
                    FadeOutSpeed * Time.unscaledDeltaTime);
                if (fading.volume <= 0.0005f)
                {
                    fading.Stop();
                    fading = null;
                }
            }
        }
    }
}

// touch
