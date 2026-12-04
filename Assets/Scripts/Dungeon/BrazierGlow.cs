using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 壁灯火苗：轻微跳动的亮度/缩放，同时按玩家距离开关点光源。
    /// 整张地牢有 28 个壁灯，全开在正向下每个物体都要多跑几趟光照，
    /// 只把玩家附近的点亮着即可，远处房间本来也看不见。
    /// </summary>
    public class BrazierGlow : MonoBehaviour
    {
        /// <summary>玩家离得比这个远就关灯（房间间距 30，等于只亮当前和隔壁半间）。</summary>
        private const float LightCullDistance = 24f;
        private const float CullInterval = 0.25f;

        private Light lamp;
        private Transform core;
        private float baseIntensity = 1.5f;
        private float baseScale = 0.34f;
        private float seed;
        private float nextCull;

        public void Configure(Light pointLight, float intensity, float glowScale)
        {
            lamp = pointLight;
            baseIntensity = intensity;
            baseScale = glowScale;
            core = transform;
            seed = Random.value * 100f;
        }

        private void Update()
        {
            float t = Time.time + seed;

            // 双层正弦 + 少量噪声：像火而不是像呼吸灯
            float flicker = 0.82f + Mathf.Sin(t * 11.3f) * 0.07f + Mathf.Sin(t * 4.1f) * 0.06f;
            if (core != null)
            {
                core.localScale = Vector3.one * (baseScale * flicker);
            }

            if (lamp != null && lamp.enabled)
            {
                lamp.intensity = baseIntensity * flicker;
            }

            if (Time.time < nextCull) return;
            nextCull = Time.time + CullInterval;

            if (lamp == null) return;
            var player = GameUtils.Player;
            bool near = player == null ||
                        (player.transform.position - transform.position).sqrMagnitude <
                        LightCullDistance * LightCullDistance;

            if (lamp.enabled != near) lamp.enabled = near;
        }
    }
}
