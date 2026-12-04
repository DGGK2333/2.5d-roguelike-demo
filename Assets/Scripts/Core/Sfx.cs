using UnityEngine;

namespace RoguelikeGame.Core
{
    public enum SfxType { Shoot, Hit, EnemyDie, Hurt, Pickup, Explode, Boss, Clear, Deny, Hover, Click }

    /// <summary>
    /// 程序化音效：无音频资产，运行时合成波形，保证 Demo 有反馈。
    /// 日后接入正式音效时，只需替换本类的 Play 实现。
    /// </summary>
    public static class Sfx
    {
        private static AudioSource source;
        private static readonly System.Collections.Generic.Dictionary<SfxType, AudioClip> clips =
            new System.Collections.Generic.Dictionary<SfxType, AudioClip>();

        private const int SampleRate = 44100;

        public static void Init()
        {
            if (source != null) return;

            // 没有输出设备时不要碰 FMOD：创建/播放都会在主线程里卡死
            if (AudioSettings.outputSampleRate <= 0)
            {
                Debug.LogWarning("[Sfx] 未检测到音频输出设备，音效已禁用。");
                return;
            }

            var go = new GameObject("SfxSource");
            Object.DontDestroyOnLoad(go);
            source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0.35f;

            BuildClips();
        }

        private static void BuildClips()
        {
            clips[SfxType.Shoot] = Tone(760f, 0.07f, 0.32f, WaveType.Square, 0.55f);
            clips[SfxType.Hit] = Noise(0.05f, 0.22f);
            clips[SfxType.EnemyDie] = Tone(220f, 0.16f, 0.28f, WaveType.Sine, 0.75f, 110f);
            clips[SfxType.Hurt] = Tone(180f, 0.2f, 0.34f, WaveType.Saw, 0.65f, 90f);
            clips[SfxType.Pickup] = Tone(880f, 0.12f, 0.26f, WaveType.Sine, 0f, 1320f);
            clips[SfxType.Explode] = Noise(0.3f, 0.4f);
            clips[SfxType.Boss] = Tone(90f, 0.5f, 0.4f, WaveType.Saw, 0.4f, 60f);
            clips[SfxType.Clear] = Tone(520f, 0.28f, 0.24f, WaveType.Sine, 0f, 1040f);
            clips[SfxType.Deny] = Tone(160f, 0.12f, 0.22f, WaveType.Square, 0.3f);
            // 界面音：悬停极短极轻，点击稍亮，别盖过战斗音
            clips[SfxType.Hover] = Tone(1180f, 0.035f, 0.1f, WaveType.Sine, 0.08f);
            clips[SfxType.Click] = Tone(620f, 0.055f, 0.16f, WaveType.Sine, 0.15f, 900f);
        }

        private enum WaveType { Sine, Square, Saw }

        private static AudioClip Tone(float startFreq, float duration, float amplitude,
            WaveType wave, float noiseMix, float endFreq = -1f)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            var data = new float[count];
            if (endFreq < 0f) endFreq = startFreq;

            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / SampleRate;

                float v = wave switch
                {
                    WaveType.Square => Mathf.Sign(Mathf.Sin(phase)),
                    WaveType.Saw => 2f * (phase / (2f * Mathf.PI) % 1f) - 1f,
                    _ => Mathf.Sin(phase)
                };

                v = Mathf.Lerp(v, Random.Range(-1f, 1f), noiseMix);

                // 指数衰减包络
                float env = Mathf.Exp(-5f * t) * (1f - t * 0.2f);
                data[i] = v * env * amplitude;
            }

            var clip = AudioClip.Create("tone", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip Noise(float duration, float amplitude)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                data[i] = Random.Range(-1f, 1f) * Mathf.Exp(-8f * t) * amplitude;
            }
            var clip = AudioClip.Create("noise", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static void Play(SfxType type, float volumeScale = 1f)
        {
            if (source == null) return;
            if (!clips.TryGetValue(type, out var clip) || clip == null) return;
            source.PlayOneShot(clip, Mathf.Clamp01(volumeScale * GameAudioSettings.SfxVolume));
        }
    }
}
