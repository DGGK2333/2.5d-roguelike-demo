using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 音量与全屏设置。PlayerPrefs 持久化，主菜单与暂停界面共用。
    /// </summary>
    public static class GameAudioSettings
    {
        private const string KeyMusic = "roguelike_vol_music";
        private const string KeySfx = "roguelike_vol_sfx";
        private const string KeyFullscreen = "roguelike_fullscreen";

        private static float cachedMusic = -1f;
        private static float cachedSfx = -1f;

        public static float MusicVolume
        {
            get
            {
                if (cachedMusic < 0f) cachedMusic = PlayerPrefs.GetFloat(KeyMusic, 0.7f);
                return cachedMusic;
            }
            set
            {
                cachedMusic = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(KeyMusic, cachedMusic);
                PlayerPrefs.Save();
            }
        }

        public static float SfxVolume
        {
            get
            {
                if (cachedSfx < 0f) cachedSfx = PlayerPrefs.GetFloat(KeySfx, 0.8f);
                return cachedSfx;
            }
            set
            {
                cachedSfx = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(KeySfx, cachedSfx);
                PlayerPrefs.Save();
            }
        }

        public static bool Fullscreen
        {
            get => PlayerPrefs.GetInt(KeyFullscreen, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(KeyFullscreen, value ? 1 : 0);
                PlayerPrefs.Save();
                Apply();
            }
        }

        /// <summary>把设置应用到运行时。</summary>
        public static void Apply()
        {
            Screen.fullScreen = Fullscreen;
        }

        public static void ResetDefaults()
        {
            cachedMusic = 0.7f;
            cachedSfx = 0.8f;
            PlayerPrefs.SetFloat(KeyMusic, cachedMusic);
            PlayerPrefs.SetFloat(KeySfx, cachedSfx);
            PlayerPrefs.SetInt(KeyFullscreen, 1);
            PlayerPrefs.Save();
            Apply();
        }

        /// <summary>音量条用的方块串。</summary>
        public static string Bar(float value, int segments = 10)
        {
            int filled = Mathf.Clamp(Mathf.RoundToInt(value * segments), 0, segments);
            var sb = new System.Text.StringBuilder(segments);
            for (int i = 0; i < segments; i++) sb.Append(i < filled ? '■' : '□');
            return sb.ToString();
        }
    }
}
