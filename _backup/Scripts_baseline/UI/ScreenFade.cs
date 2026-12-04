using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace RoguelikeGame.Core
{
    /// <summary>全屏淡入淡出，用于房间切换与场景过渡。</summary>
    public class ScreenFade : MonoBehaviour
    {
        private static ScreenFade instance;
        private Image overlay;

        public static void Ensure()
        {
            if (instance != null) return;

            var canvas = UIFactory.CreateCanvas("FadeCanvas", 800);
            var img = canvas.gameObject.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = false;

            instance = canvas.gameObject.AddComponent<ScreenFade>();
            instance.overlay = img;
        }

        /// <summary>盖黑 → 执行 → 撤黑。</summary>
        public static void Transition(Action onCovered, float coverTime = 0.10f, float revealTime = 0.18f)
        {
            if (instance == null) Ensure();
            if (instance == null)
            {
                onCovered?.Invoke();
                return;
            }
            instance.Run(onCovered, coverTime, revealTime);
        }

        private void Run(Action onCovered, float coverTime, float revealTime)
        {
            StopAllCoroutines();
            StartCoroutine(Sequence(onCovered, coverTime, revealTime));
        }

        private IEnumerator Sequence(Action onCovered, float coverTime, float revealTime)
        {
            yield return Fade(0f, 1f, coverTime);

            onCovered?.Invoke();
            yield return null;          // 让位置切换先结算一帧

            yield return Fade(1f, 0f, revealTime);
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            if (overlay == null) yield break;

            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float a = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
                overlay.color = new Color(0f, 0f, 0f, a);
                yield return null;
            }
            overlay.color = new Color(0f, 0f, 0f, to);
        }
    }
}
