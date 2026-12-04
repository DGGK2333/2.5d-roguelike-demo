using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 画面与手感设置（音量/全屏在 <see cref="GameAudioSettings"/>）。
    /// 全部 PlayerPrefs 持久化，默认值就是"现在这个样子"。
    /// </summary>
    public static class GameSettings
    {
        private const string KeyShake = "roguelike_shake";
        private const string KeyDamageNumbers = "roguelike_damage_numbers";
        private const string KeyReticle = "roguelike_reticle";
        private const string KeyShowFps = "roguelike_show_fps";

        private static float cachedShake = -1f;

        /// <summary>屏幕震动强度倍率 0~1（0 = 完全关闭，眩晕症友好）。</summary>
        public static float ShakeScale
        {
            get
            {
                if (cachedShake < 0f) cachedShake = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyShake, 1f));
                return cachedShake;
            }
            set
            {
                cachedShake = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(KeyShake, cachedShake);
                PlayerPrefs.Save();
            }
        }

        public static bool DamageNumbers
        {
            get => PlayerPrefs.GetInt(KeyDamageNumbers, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(KeyDamageNumbers, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool Reticle
        {
            get => PlayerPrefs.GetInt(KeyReticle, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(KeyReticle, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool ShowFps
        {
            get => PlayerPrefs.GetInt(KeyShowFps, 0) != 0;
            set
            {
                PlayerPrefs.SetInt(KeyShowFps, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static void ResetDefaults()
        {
            cachedShake = 1f;
            PlayerPrefs.SetFloat(KeyShake, 1f);
            PlayerPrefs.SetInt(KeyDamageNumbers, 1);
            PlayerPrefs.SetInt(KeyReticle, 1);
            PlayerPrefs.SetInt(KeyShowFps, 0);
            PlayerPrefs.Save();
            GameInput.ResetBindings();
        }
    }
}
