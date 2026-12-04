using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>玩家移动：WASD + 鼠标朝向 + 冲刺（Shift）。</summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(PlayerStats))]
    public class PlayerController : MonoBehaviour
    {
        private Rigidbody rb;
        private PlayerStats stats;
        private Vector3 moveDirection;
        private Camera mainCamera;
        private float dashUntil;
        private float nextDashTime;
        private Vector3 dashDir;
        private ModelAnimator modelAnim;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            stats = GetComponent<PlayerStats>();
            rb.freezeRotation = true;
            mainCamera = Camera.main;
            modelAnim = GetComponentInChildren<ModelAnimator>();
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            float h = GameInput.Move.x;
            float v = GameInput.Move.y;
            moveDirection = new Vector3(h, 0f, v).normalized;

            RotateTowardsMouse();

            if (modelAnim != null)
            {
                if (IsDashing) modelAnim.Run();
                else if (IsMoving()) modelAnim.Walk();
                else modelAnim.Idle();
            }

            // 冲刺键可重绑（默认左右 Shift 都行），手柄是 B
            if (GameInput.DashPressed && Time.time >= nextDashTime)
            {
                Vector3 dir = moveDirection.sqrMagnitude > 0.01f ? moveDirection : transform.forward;
                dashDir = dir;
                dashUntil = Time.time + stats.DashDuration;
                nextDashTime = Time.time + stats.DashDuration + stats.DashCooldown;

                // 冲刺全程无敌：位移本身就是靠它穿过弹幕，没有无敌帧就只能原地吃伤害
                stats.GrantInvuln(stats.DashDuration + 0.05f);
            }
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
            {
                rb.velocity = new Vector3(0f, rb.velocity.y, 0f);
                return;
            }

            if (Time.time < dashUntil)
            {
                rb.velocity = new Vector3(dashDir.x * stats.DashSpeed, rb.velocity.y, dashDir.z * stats.DashSpeed);
                return;
            }

            Vector3 target = moveDirection * (stats.MoveSpeed * stats.BuffMoveSpeedMultiplier);
            rb.velocity = Vector3.Lerp(rb.velocity,
                new Vector3(target.x, rb.velocity.y, target.z), 20f * Time.fixedDeltaTime);
        }

        private void RotateTowardsMouse()
        {
            // 鼠标射线或右摇杆，由输入层决定；两者都没拿到就保持当前朝向
            if (!GameInput.TryAimDirection(transform.position, mainCamera, out Vector3 dir)) return;

            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(dir), 18f * Time.deltaTime);
        }

        /// <summary>冲刺就绪度 0~1（1 = 可用），给 HUD 画条用。</summary>
        public float DashReadyFraction
        {
            get
            {
                if (stats == null) return 1f;
                float total = Mathf.Max(0.01f, stats.DashDuration + stats.DashCooldown);
                float remain = Mathf.Max(0f, nextDashTime - Time.time);
                return Mathf.Clamp01(1f - remain / total);
            }
        }

        public Vector3 GetMoveDirection() => moveDirection;
        public bool IsMoving() => moveDirection.sqrMagnitude > 0.01f;
        public bool IsDashing => Time.time < dashUntil;
    }
}
