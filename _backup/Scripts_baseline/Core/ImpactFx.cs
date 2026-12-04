using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 打击反馈：程序化粒子迸溅 + 命中顿帧。全部用代码生成，不占资源包。
    /// 一次性短命对象，用完自行销毁；不做任何资源加载。
    /// </summary>
    public static class ImpactFx
    {
        private static Material sparkMaterial;

        private static Material SparkMaterial
        {
            get
            {
                if (sparkMaterial != null) return sparkMaterial;

                var shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Unlit/Transparent");
                sparkMaterial = new Material(shader);
                return sparkMaterial;
            }
        }

        /// <summary>普通命中：小范围火星。</summary>
        public static void Hit(Vector3 position, Color color, int count = 8, float speed = 4.5f)
            => Emit(position, color, count, speed, 0.10f, 0.32f);

        /// <summary>暴击 / 击杀：更大更亮的迸溅。</summary>
        public static void Burst(Vector3 position, Color color, int count = 18, float speed = 8f)
            => Emit(position, color, count, speed, 0.18f, 0.45f);

        /// <summary>爆炸：带一点上抛与更长的存活。</summary>
        public static void Explosion(Vector3 position, Color color, float radius = 2.5f)
            => Emit(position, color, 26, radius * 4f, 0.28f, 0.6f);

        private static void Emit(Vector3 position, Color color, int count, float speed,
            float size, float lifetime)
        {
            var go = new GameObject("Fx_Burst");
            go.transform.position = position;

            var system = go.AddComponent<ParticleSystem>();

            // Unity 不允许在播放中改 duration：先彻底停掉再配置，最后手动 Emit
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = false;
            main.duration = 0.32f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.5f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.45f, size);
            main.startColor = color;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0.55f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 96;

            var emission = system.emission;
            emission.enabled = false;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.08f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.material = SparkMaterial;
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            system.Emit(count);
            Object.Destroy(go, lifetime + 0.6f);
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
