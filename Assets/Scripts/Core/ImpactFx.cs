using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 打击反馈：程序化粒子迸溅 + 命中顿帧 + 闪白。全部走对象池，命中不再分配。
    /// </summary>
    public static class ImpactFx
    {
        /// <summary>普通命中：小范围火星 + 一下短闪。</summary>
        public static void Hit(Vector3 position, Color color, int count = 8, float speed = 4.5f)
        {
            Emit(position, color, count, speed, 0.10f, 0.32f);
            Flash(position, color, 0.55f, 0.09f);
        }

        /// <summary>暴击 / 击杀：更大更亮的迸溅。</summary>
        public static void Burst(Vector3 position, Color color, int count = 18, float speed = 8f)
        {
            Emit(position, color, count, speed, 0.18f, 0.45f);
            Flash(position, Color.Lerp(color, Color.white, 0.5f), 1.05f, 0.12f);
        }

        /// <summary>爆炸：带一点上抛与更长的存活。</summary>
        public static void Explosion(Vector3 position, Color color, float radius = 2.5f)
        {
            Emit(position, color, 26, radius * 4f, 0.28f, 0.6f);
            Flash(position, color, radius * 1.7f, 0.22f);
        }

        /// <summary>纯闪白（撞墙、拾取这类没有粒子的场合）。</summary>
        public static void Flash(Vector3 position, Color color, float size, float life)
        {
            var glow = FxPool.TakeGlow();
            glow.transform.position = position;
            glow.transform.localScale = Vector3.one * size;
            VisualFactory.SetColor(glow, color);
            glow.GetComponent<FxTimer>().Play(life);
        }

        private static void Emit(Vector3 position, Color color, int count, float speed,
            float size, float lifetime)
        {
            var system = FxPool.TakeBurst();
            var go = system.gameObject;

            go.transform.position = position;
            go.SetActive(true);
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.5f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.45f, size);
            main.startColor = color;

            system.Clear(true);
            system.Emit(count);

            go.GetComponent<FxTimer>().Play(lifetime + 0.35f);
        }

        /// <summary>命中顿帧。只在游玩中生效，不会打断暂停 / 结算。</summary>
        public static void HitStop(float duration = 0.045f)
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;
            if (Time.timeScale <= 0f) return;

            var driver = HitStopDriver.Ensure();
            if (driver != null) driver.Play(duration);
        }
    }
}
