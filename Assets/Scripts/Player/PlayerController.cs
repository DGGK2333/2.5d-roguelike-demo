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

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            moveDirection = new Vector3(h, 0f, v).normalized;

            RotateTowardsMouse();

            if (modelAnim != null)
            {
                if (IsDashing) modelAnim.Run();
                else if (IsMoving()) modelAnim.Walk();
                else modelAnim.Idle();
            }

            if (Input.GetKeyDown(KeyCode.LeftShift) && Time.time >= nextDashTime)
            {
                Vector3 dir = moveDirection.sqrMagnitude > 0.01f ? moveDirection : transform.forward;
                dashDir = dir;
                dashUntil = Time.time + stats.DashDuration;
                nextDashTime = Time.time + stats.DashDuration + stats.DashCooldown;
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
            if (mainCamera == null) return;

            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            var plane = new Plane(Vector3.up, transform.position);
            if (!plane.Raycast(ray, out float dist)) return;

            Vector3 point = ray.GetPoint(dist);
            Vector3 dir = point - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;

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
