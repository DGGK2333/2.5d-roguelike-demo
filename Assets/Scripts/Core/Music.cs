using System.Collections.Generic;
using UnityEngine;

namespace RoguelikeGame.Core
{
    public enum MusicMood { Silent, Menu, Explore, Boss, Victory, Death }

    /// <summary>
    /// 程序化背景音乐：不依赖音频资产，运行时合成可循环的乐句。
    /// 探索 / Boss / 菜单 / 通关 / 死亡各有一首，切换时交叉淡入淡出。
    ///
    /// 播放交给 MusicPlayer，合成只在这里做。所有 AudioClip 只在首次切到该情绪时生成并缓存，
    /// 之后切回来是零成本的。
    ///
    /// 安全阀：没有音频输出设备的机器（服务器 / 部分远程桌面）上，FMOD 会在 Play 时卡住主线程。
    /// 因此这里做了设备探测 + 一次性试播，失败就整体静默降级，不再拖累游戏。
    /// </summary>
    public static class Music
    {
        private const int SampleRate = 22050;

        private static MusicMood current = MusicMood.Silent;
        private static bool triedInit;
        private static bool audioUsable = true;

        private static readonly Dictionary<MusicMood, AudioClip> cache =
            new Dictionary<MusicMood, AudioClip>();

        // A 小调五声音阶（半音偏移）
        private static readonly int[] Pentatonic = { 0, 3, 5, 7, 10, 12, 15, 17 };

        private enum Wave { Sine, Square, Saw, Triangle }

        /// <summary>关掉这个开关即完全禁用音乐（也用于排查音频问题）。</summary>
        public static bool Enabled { get; set; } = true;

        /// <summary>合成阶段追踪（排查卡死时打开）。</summary>
        public static bool Trace;

        /// <summary>常规信息日志（采样率 / 合成耗时 / 播放切换）。默认关闭，避免每局刷屏。</summary>
        public static bool Verbose;

        /// <summary>常规信息日志入口：统一受 <see cref="Verbose"/> 控制。</summary>
        public static void Log(string message)
        {
            if (Verbose) Debug.Log("[Music] " + message);
        }

        private static void T(string stage)
        {
            if (Trace) Debug.Log("[MusicTrace] " + stage);
        }

        public static bool AudioUsable
        {
            get
            {
                InitProbe();
                return audioUsable;
            }
        }

        private static void InitProbe()
        {
            if (triedInit) return;
            triedInit = true;

            if (!Application.isPlaying) { audioUsable = false; return; }

            int rate = AudioSettings.outputSampleRate;
            Log($"输出采样率 {rate}");
            if (rate <= 0)
            {
                audioUsable = false;
                Debug.LogWarning("[Music] 无音频输出设备，音乐已禁用。");
                return;
            }

            if (MusicPlayer.Ensure() == null) audioUsable = false;
        }

        public static void Reset()
        {
            current = MusicMood.Silent;
            MusicPlayer.Instance?.StopAll();
        }

        /// <summary>切换情绪。同一情绪重复调用不会重播。</summary>
        public static void SetMood(MusicMood mood)
        {
            if (!Enabled) return;

            InitProbe();
            if (!audioUsable) return;
            if (mood == current) return;
            current = mood;

            var player = MusicPlayer.Ensure();
            if (player == null) return;

            if (mood == MusicMood.Silent)
            {
                player.FadeOutAll();
                return;
            }

            var sw = System.Diagnostics.Stopwatch.StartNew();
            var clip = Clip(mood);
            long synthMs = sw.ElapsedMilliseconds;

            if (clip == null) return;

            player.Play(clip);
            Log($"{mood} 合成 {synthMs}ms，采样 {clip.samples}，长度 {clip.length:0.0}s");
        }

        /// <summary>
        /// 预合成某个情绪。首次切到新情绪时是在主线程现算的（几十毫秒），
        /// 第一次进 Boss 房正好卡在战斗开始，所以在准备界面就先把探索/战斗曲做掉。
        /// </summary>
        public static void Warm(MusicMood mood)
        {
            if (!Enabled) return;
            InitProbe();
            if (!audioUsable) return;
            if (mood == MusicMood.Silent) return;
            if (cache.TryGetValue(mood, out var cached) && cached != null) return;
            Clip(mood);
        }

        /// <summary>Boss 房切战斗曲，回普通房切回探索曲。</summary>
        public static void SetBoss(bool boss)
        {
            if (current == MusicMood.Menu || current == MusicMood.Victory ||
                current == MusicMood.Death || current == MusicMood.Silent) return;
            SetMood(boss ? MusicMood.Boss : MusicMood.Explore);
        }

        public static void SetPaused(bool value)
        {
            var player = MusicPlayer.Instance;
            if (player != null) player.SetPaused(value);
        }

        // ---------------- 曲目 ----------------

        private static AudioClip Clip(MusicMood mood)
        {
            if (cache.TryGetValue(mood, out var cached) && cached != null) return cached;

            AudioClip clip;
            switch (mood)
            {
                case MusicMood.Menu: clip = BuildMenu(); break;
                case MusicMood.Explore: clip = BuildExplore(); break;
                case MusicMood.Boss: clip = BuildBoss(); break;
                case MusicMood.Victory: clip = BuildVictory(); break;
                case MusicMood.Death: clip = BuildDeath(); break;
                default: return null;
            }

            if (clip != null) cache[mood] = clip;
            return clip;
        }

        /// <summary>菜单：稀疏的八音盒式分解和弦，慢速。</summary>
        private static AudioClip BuildMenu()
        {
            const float bpm = 66f;
            const int beats = 16;
            int total = LoopSamples(bpm, beats);
            T($"menu 分配 {total} 采样");
            var buffer = new float[total];
            int beat = BeatSamples(bpm);
            T($"menu 每拍 {beat}");

            // 低音铺底：两小节换一次
            AddNote(buffer, 0, beat * 8, 55f, 0.30f, Wave.Sine, 0.15f, 0.35f);
            T("menu 低音1");
            AddNote(buffer, beat * 8, beat * 8, 65.4f, 0.26f, Wave.Sine, 0.15f, 0.35f);
            T("menu 低音2");

            // 分解和弦 A - F - C - G
            float[][] chords =
            {
                new[] { 220f, 261.6f, 329.6f, 261.6f },
                new[] { 174.6f, 220f, 261.6f, 220f },
                new[] { 261.6f, 329.6f, 392f, 329.6f },
                new[] { 196f, 246.9f, 293.7f, 246.9f }
            };

            for (int bar = 0; bar < 4; bar++)
            {
                for (int step = 0; step < 4; step++)
                {
                    float freq = chords[bar][step];
                    int start = bar * beat * 4 + step * beat;
                    AddNote(buffer, start, beat * 1.6f, freq, 0.16f, Wave.Triangle, 1.1f, 0.6f);
                    AddNote(buffer, start, beat * 0.9f, freq * 2f, 0.05f, Wave.Sine, 1.8f, 0.6f);
                }
                T($"menu 小节 {bar} 完成");
            }

            return Finish(buffer, "music_menu");
        }

        /// <summary>探索：轻鼓点 + 稳定低音 + 五声音阶琶音。</summary>
        private static AudioClip BuildExplore()
        {
            const float bpm = 96f;
            const int beats = 16;
            int total = LoopSamples(bpm, beats);
            var buffer = new float[total];
            int beat = BeatSamples(bpm);
            int half = beat / 2;

            float[] bass = { 110f, 130.8f, 164.8f, 98f };
            for (int i = 0; i < 8; i++)
                AddNote(buffer, i * beat * 2, beat * 1.7f, bass[i % 4], 0.34f, Wave.Sine, 0.5f, 0.25f);

            for (int i = 0; i < 4; i++)
            {
                int bar = i * beat * 4;
                Kick(buffer, bar);
                Snare(buffer, bar + beat * 2);
                for (int h = 0; h < 4; h++)
                    Hat(buffer, bar + beat * 2 + h * half, h % 2 == 0 ? 0.10f : 0.05f);
            }

            for (int i = 0; i < 32; i++)
            {
                int degree = Pentatonic[(i * 3) % Pentatonic.Length];
                int octave = (i / 8) % 2 == 0 ? 0 : 12;
                float freq = 220f * Mathf.Pow(2f, (degree + octave) / 12f);
                int start = i * half;
                float amp = 0.085f * (i % 4 == 0 ? 1.25f : 1f);
                AddNote(buffer, start, half * 1.4f, freq, amp, Wave.Triangle, 2.4f, 0.5f);
            }

            return Finish(buffer, "music_explore");
        }

        /// <summary>Boss：更快的鼓、低音锯齿持续音、半音化的紧张琶音。</summary>
        private static AudioClip BuildBoss()
        {
            const float bpm = 138f;
            const int beats = 16;
            int total = LoopSamples(bpm, beats);
            var buffer = new float[total];
            int beat = BeatSamples(bpm);
            int half = beat / 2;

            for (int i = 0; i < 8; i++)
            {
                float freq = i % 4 < 2 ? 55f : 51.9f;
                AddNote(buffer, i * beat * 2, beat * 1.95f, freq, 0.30f, Wave.Saw, 0.25f, 0.2f);
                AddNote(buffer, i * beat * 2, beat * 1.95f, freq * 2f, 0.12f, Wave.Saw, 0.25f, 0.2f);
            }

            for (int i = 0; i < 4; i++)
            {
                int bar = i * beat * 4;
                Kick(buffer, bar);
                Kick(buffer, bar + beat * 2);
                Snare(buffer, bar + beat);
                Snare(buffer, bar + beat * 3);
                for (int h = 0; h < 8; h++)
                    Hat(buffer, bar + h * half, h % 2 == 0 ? 0.12f : 0.06f);
            }

            for (int i = 0; i < 32; i++)
            {
                int[] tension = { 0, 1, 3, 5, 6, 8, 6, 3 };
                float freq = 220f * Mathf.Pow(2f, tension[i % 8] / 12f);
                AddNote(buffer, i * half, half * 1.1f, freq, 0.075f, Wave.Square, 3.2f, 0.45f);
            }

            return Finish(buffer, "music_boss");
        }

        /// <summary>通关：上行大调号角。</summary>
        private static AudioClip BuildVictory()
        {
            const float bpm = 108f;
            const int beats = 8;
            int total = LoopSamples(bpm, beats);
            var buffer = new float[total];
            int beat = BeatSamples(bpm);

            float[] melody = { 261.6f, 329.6f, 392f, 523.3f, 392f, 523.3f, 659.3f, 523.3f };
            for (int i = 0; i < melody.Length; i++)
            {
                AddNote(buffer, i * beat, beat * 0.95f, melody[i], 0.22f, Wave.Triangle, 1.6f, 0.45f);
                AddNote(buffer, i * beat, beat * 0.95f, melody[i] * 2f, 0.06f, Wave.Sine, 1.9f, 0.4f);
            }

            float[] roots = { 65.4f, 98f, 87.3f, 98f };
            for (int i = 0; i < 4; i++)
                AddNote(buffer, i * beat * 2, beat * 1.9f, roots[i], 0.30f, Wave.Sine, 0.4f, 0.25f);

            for (int i = 0; i < 8; i++) Kick(buffer, i * beat, 0.55f);

            return Finish(buffer, "music_victory");
        }

        /// <summary>死亡：下沉的小调长音。</summary>
        private static AudioClip BuildDeath()
        {
            const float bpm = 54f;
            const int beats = 8;
            int total = LoopSamples(bpm, beats);
            var buffer = new float[total];
            int beat = BeatSamples(bpm);

            float[] notes = { 220f, 207.7f, 196f, 174.6f, 164.8f, 146.8f, 130.8f, 110f };
            for (int i = 0; i < notes.Length; i++)
            {
                AddNote(buffer, i * beat, beat * 1.2f, notes[i], 0.20f, Wave.Sine, 0.8f, 0.5f);
                AddNote(buffer, i * beat, beat * 1.2f, notes[i] * 0.5f, 0.16f, Wave.Saw, 0.6f, 0.5f);
            }

            return Finish(buffer, "music_death");
        }

        // ---------------- 合成基元 ----------------

        private static int LoopSamples(float bpm, int beats)
            => Mathf.RoundToInt(beats * 60f / bpm * SampleRate);

        private static int BeatSamples(float bpm)
            => Mathf.RoundToInt(60f / bpm * SampleRate);

        /// <summary>
        /// 加一个音。durationSamples 与 start 都是采样数（与调用方的 beat/half 同单位），
        /// attackSec 是秒。索引取模，跨越循环末尾的尾音自然回卷，保证无缝。
        /// </summary>
        private static void AddNote(float[] buffer, int start, float durationSamples, float freq,
            float amplitude, Wave wave, float decay, float attackSec)
        {
            if (buffer == null || buffer.Length == 0) return;

            int length = buffer.Length;
            int count = Mathf.Max(1, Mathf.RoundToInt(durationSamples));
            int attackSamples = Mathf.Max(1, Mathf.RoundToInt(attackSec * SampleRate));

            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float norm = i / (float)count;
                float attack = Mathf.Min(1f, i / (float)attackSamples);
                float env = attack * Mathf.Exp(-decay * norm);

                phase += 2f * Mathf.PI * freq / SampleRate;

                float v;
                switch (wave)
                {
                    case Wave.Square:
                        v = Mathf.Sign(Mathf.Sin(phase)) * 0.6f;
                        break;
                    case Wave.Saw:
                        v = (2f * ((phase / (2f * Mathf.PI)) % 1f) - 1f) * 0.7f;
                        break;
                    case Wave.Triangle:
                        float t = (phase / (2f * Mathf.PI)) % 1f;
                        v = (Mathf.Abs(t * 4f - 2f) - 1f) * 0.8f;
                        break;
                    default:
                        v = Mathf.Sin(phase);
                        break;
                }

                int idx = (start + i) % length;
                buffer[idx] += v * env * amplitude;
            }
        }

        private static void Kick(float[] buffer, int start, float amplitude = 1f)
        {
            int length = buffer.Length;
            int count = Mathf.RoundToInt(0.20f * SampleRate);
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float freq = Mathf.Lerp(132f, 44f, Mathf.Sqrt(t));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = Mathf.Exp(-7f * t);
                buffer[(start + i) % length] += Mathf.Sin(phase) * env * 0.55f * amplitude;
            }
        }

        private static void Snare(float[] buffer, int start)
        {
            int length = buffer.Length;
            int count = Mathf.RoundToInt(0.14f * SampleRate);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float env = Mathf.Exp(-14f * t);
                buffer[(start + i) % length] += Random.Range(-1f, 1f) * env * 0.18f;
            }
        }

        private static void Hat(float[] buffer, int start, float amplitude)
        {
            int length = buffer.Length;
            int count = Mathf.RoundToInt(0.045f * SampleRate);
            float prev = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                // 一阶差分 = 粗糙高通，听感更接近镲
                float n = Random.Range(-1f, 1f);
                float v = n - prev;
                prev = n;
                buffer[(start + i) % length] += v * Mathf.Exp(-22f * t) * amplitude;
            }
        }

        /// <summary>归一化 + 首尾极短淡变，避免循环接缝爆音。</summary>
        private static AudioClip Finish(float[] buffer, string name)
        {
            T($"{name} 归一化开始");
            float peak = 0.0001f;
            for (int i = 0; i < buffer.Length; i++)
            {
                float a = Mathf.Abs(buffer[i]);
                if (a > peak) peak = a;
            }

            float gain = 0.9f / peak;
            for (int i = 0; i < buffer.Length; i++) buffer[i] *= gain;

            int fade = Mathf.Min(buffer.Length / 64, Mathf.RoundToInt(0.006f * SampleRate));
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                buffer[i] *= k;
                buffer[buffer.Length - 1 - i] *= k;
            }

            T($"{name} 建 AudioClip {buffer.Length} 采样 @{SampleRate}");
            var clip = AudioClip.Create(name, buffer.Length, 1, SampleRate, false);
            T($"{name} SetData");
            clip.SetData(buffer, 0);
            T($"{name} 完成");
            return clip;
        }
    }
}
