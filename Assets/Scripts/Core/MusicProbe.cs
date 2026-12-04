using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 音频播放变体探针：只在命令行带 -musicprobe=N 时启用。
    /// 用来在真实运行时区分「哪种播放方式会卡死主线程」。
    /// 探针同步执行（不是等 Start），执行完打一行 [Probe]；
    /// 探针模式下背景音乐整体关闭，避免干扰。
    /// </summary>
    public static class MusicProbe
    {
        public static bool Active { get; private set; }

        public static int Variant()
        {
            foreach (var arg in System.Environment.GetCommandLineArgs())
            {
                if (arg.StartsWith("-musicprobe=") &&
                    int.TryParse(arg.Substring("-musicprobe=".Length), out int v))
                    return v;
            }
            return -1;
        }

        public static void Run(Transform parent)
        {
            int variant = Variant();
            if (variant < 0) return;

            Active = true;
            Music.Enabled = false;

            Debug.Log($"[Probe] 变体 {variant} 开始");

            var go = new GameObject("ProbeSource");
            if (parent != null) go.transform.SetParent(parent, false);

            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0.2f;
            src.loop = true;

            switch (variant)
            {
                case 0:
                    BuildClip(48000);
                    Debug.Log("[Probe] 仅创建，不播放");
                    return;
                case 1:
                    src.clip = BuildClip(48000);
                    Debug.Log("[Probe] 即将 Play(loop,48k)");
                    src.Play();
                    break;
                case 2:
                    src.loop = false;
                    src.clip = BuildClip(48000);
                    Debug.Log("[Probe] 即将 Play(noloop,48k)");
                    src.Play();
                    break;
                case 3:
                    src.clip = BuildClip(48000);
                    Debug.Log("[Probe] 即将 PlayOneShot(48k)");
                    src.PlayOneShot(src.clip, 0.2f);
                    break;
                case 4:
                    src.clip = BuildClip(22050);
                    Debug.Log("[Probe] 即将 Play(loop,22k)");
                    src.Play();
                    break;
                case 5:
                    src.clip = BuildClip(48000);
                    Debug.Log("[Probe] 即将 Play with mute-check");
                    src.mute = false;
                    src.Play();
                    break;
                case 6:
                    src.clip = BuildClip(48000);
                    Debug.Log("[Probe] 即将 PlayScheduled");
                    src.PlayScheduled(AudioSettings.dspTime + 0.2);
                    break;
                case 7:
                    // 长片段（14.5s @22050）+ 音量 0 + Play，最接近真实音乐路径
                    src.clip = BuildLongClip(322000);
                    src.volume = 0f;
                    Debug.Log("[Probe] 即将 Play(长片段)");
                    src.Play();
                    break;
                case 8:
                    // 直接跑真实的 Music 合成路径
                    Music.Trace = true;
                    Music.Enabled = true;
                    Debug.Log("[Probe] 即将 SetMood(Menu)");
                    Music.SetMood(MusicMood.Menu);
                    break;
                default:
                    Debug.Log("[Probe] 未知变体");
                    return;
            }

            Debug.Log($"[Probe] 变体 {variant} 调用返回");
        }

        /// <summary>2 秒 220Hz 正弦，不依赖 Music 的私有实现。</summary>
        private static AudioClip BuildClip(int rate)
        {
            int count = rate * 2;
            var data = new float[count];
            for (int i = 0; i < count; i++)
                data[i] = Mathf.Sin(2f * Mathf.PI * 220f * i / rate) * 0.2f;

            var clip = AudioClip.Create("probe", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>长片段：模拟真实音乐长度，检验是否是长度导致的问题。</summary>
        private static AudioClip BuildLongClip(int samples)
        {
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
                data[i] = Mathf.Sin(2f * Mathf.PI * 220f * i / 22050f) * 0.2f;

            var clip = AudioClip.Create("probe_long", samples, 1, 22050, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
