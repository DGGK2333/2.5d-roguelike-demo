using System.Collections.Generic;
using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 一次性视觉特效的对象池。命中火星、命中闪白、爆炸光团都在这里复用，
    /// 不再「每次命中 new 一个 GameObject + ParticleSystem + 材质」，这是卡顿的主要来源。
    /// 池对象常驻在一个隐藏根节点下，用完只是 SetActive(false)。
    /// </summary>
    public static class FxPool
    {
        private const int BurstSize = 18;
        private const int GlowSize = 24;

        private static Transform root;

        private static readonly List<ParticleSystem> bursts = new List<ParticleSystem>(BurstSize);
        private static readonly List<GameObject> glows = new List<GameObject>(GlowSize);
        private static int burstCursor;
        private static int glowCursor;

        private static Material sparkMaterial;

        /// <summary>粒子用的加色材质（共享，按粒子顶点色着色）。</summary>
        public static Material SparkMaterial
        {
            get
            {
                if (sparkMaterial != null) return sparkMaterial;
                sparkMaterial = VisualFactory.GlowMaterial;
                return sparkMaterial;
            }
        }

        private static void EnsureRoot()
        {
            if (root != null) return;

            root = new GameObject("~FxPool").transform;
            Object.DontDestroyOnLoad(root.gameObject);
            // 池里的粒子即使暂时没播也不该参与渲染统计
            root.gameObject.hideFlags = HideFlags.None;
        }

        /// <summary>池根节点被场景卸载后，列表里的引用会变成「假 null」，这里重建。</summary>
        private static void Validate()
        {
            EnsureRoot();
            for (int i = bursts.Count - 1; i >= 0; i--) if (bursts[i] == null) bursts.RemoveAt(i);
            for (int i = glows.Count - 1; i >= 0; i--) if (glows[i] == null) glows.RemoveAt(i);
        }

        // ---------- 粒子迸溅 ----------

        public static ParticleSystem TakeBurst()
        {
            Validate();

            if (bursts.Count < BurstSize)
            {
                var ps = CreateBurst();
                bursts.Add(ps);
                return ps;
            }

            var picked = bursts[burstCursor];
            burstCursor = (burstCursor + 1) % bursts.Count;
            picked.gameObject.SetActive(true);
            return picked;
        }

        private static ParticleSystem CreateBurst()
        {
            var go = new GameObject("Fx_Burst");
            go.transform.SetParent(root, false);
            go.SetActive(false);

            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = false;
            main.duration = 1f;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 128;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0.55f;

            var emission = system.emission;
            emission.enabled = false;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.08f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = SparkMaterial;
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            go.AddComponent<FxTimer>();
            return system;
        }

        // ---------- 加色光团 ----------

        public static GameObject TakeGlow()
        {
            Validate();

            if (glows.Count < GlowSize)
            {
                var glow = VisualFactory.CreateGlow(Color.white, root, 1f);
                glow.name = "GlowFx";
                glow.AddComponent<FxTimer>();
                glows.Add(glow);
                return glow;
            }

            var picked = glows[glowCursor];
            glowCursor = (glowCursor + 1) % glows.Count;
            picked.SetActive(true);
            return picked;
        }
    }

    /// <summary>池对象自己的存活计时器：到点只是隐藏，不销毁。</summary>
    public class FxTimer : MonoBehaviour
    {
        private float hideAt;
        private bool armed;

        public void Play(float life)
        {
            hideAt = Time.unscaledTime + Mathf.Max(0.01f, life);
            armed = true;
            gameObject.SetActive(true);
            enabled = true;
        }

        private void Update()
        {
            if (!armed || Time.unscaledTime < hideAt) return;
            armed = false;
            enabled = false;
            gameObject.SetActive(false);
        }
    }
}
