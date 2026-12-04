using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>跟随相机（正交俯视 + 屏幕震动）。</summary>
    public class CameraFollower : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 18f, -11f);
        [SerializeField] private float smoothSpeed = 6f;

        private Camera cam;
        private static float shakeUntil;
        private static float shakeStrength;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            transform.rotation = Quaternion.Euler(58f, 0f, 0f);
        }

        private void Start()
        {
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 11f;
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 120f;
                cam.backgroundColor = new Color(0.06f, 0.06f, 0.08f);
                cam.clearFlags = CameraClearFlags.SolidColor;
            }

            if (target == null)
            {
                var playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null) target = playerObj.transform;
            }

            SnapTo();
        }

        public void SetTarget(Transform t) => target = t;

        public void SnapTo()
        {
            if (target == null) return;
            transform.position = target.position + offset;
        }

        /// <summary>屏幕震动。强度再乘一次玩家设置的倍率（0 = 关闭）。</summary>
        public static void Shake(float strength, float duration)
        {
            float scale = GameSettings.ShakeScale;
            if (scale <= 0.001f) return;

            shakeStrength = Mathf.Max(shakeStrength, strength * scale);
            shakeUntil = Mathf.Max(shakeUntil, Time.unscaledTime + duration);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 basePos = Vector3.Lerp(transform.position, target.position + offset,
                smoothSpeed * Time.deltaTime);

            if (Time.unscaledTime < shakeUntil)
            {
                float falloff = Mathf.InverseLerp(shakeUntil, shakeUntil - 0.25f, Time.unscaledTime);
                Vector2 jitter = Random.insideUnitCircle * shakeStrength * Mathf.Clamp01(falloff);
                basePos += new Vector3(jitter.x, jitter.y, 0f);
            }
            else
            {
                shakeStrength = 0f;
            }

            transform.position = basePos;
        }
    }
}
