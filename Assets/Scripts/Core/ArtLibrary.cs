using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 美术资源库：按「分类 + 键名」从 Resources/Art 下自动取预制体，
    /// 找不到就返回 null，调用方继续用占位几何体。
    ///
    /// 约定路径：Resources/Art/{分类}/{键名}.prefab
    ///   例：Resources/Art/Player/Player.prefab
    ///       Resources/Art/Enemies/crawler.prefab
    ///       Resources/Art/Items/lucky_coin.prefab
    ///
    /// 这样美术替换不需要改任何玩法代码，也不需要往场景里拖东西。
    /// </summary>
    public static class ArtLibrary
    {
        public const string Root = "Art/";

        /// <summary>排查用：打开后打印每个模型的对齐计算。</summary>
        public static bool debug;

        public enum Category
        {
            Player,
            Enemies,
            Items,
            Projectiles,
            Props,
            Effects
        }

        /// <summary>取预制体；没有就返回 null。</summary>
        public static GameObject Load(Category category, string key)
        {
            if (string.IsNullOrEmpty(key)) return null;

            string path = $"{Root}{category}/{key}";
            var prefab = Resources.Load<GameObject>(path);
            return prefab;
        }

        public static bool Exists(Category category, string key) => Load(category, key) != null;

        /// <summary>
        /// 实例化并归一化到目标高度，底部对齐 localPos。
        /// 低模包尺寸五花八门，这一步保证换任何模型都不会忽大忽小。
        /// </summary>
        public static GameObject Spawn(Category category, string key, Transform parent,
            float targetHeight, Vector3 localPos, float yaw = 0f, string childName = null,
            bool alignToColliderBottom = true)
        {
            var prefab = Load(category, key);
            if (prefab == null) return null;

            var instance = Object.Instantiate(prefab, parent, false);
            instance.name = string.IsNullOrEmpty(childName) ? prefab.name : childName;
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            instance.transform.localPosition = Vector3.zero;

            // 目标「地面」世界高度：优先父级碰撞体底面，其次父物体自身高度
            float groundY = parent != null ? parent.position.y : 0f;
            if (alignToColliderBottom)
            {
                var anchor = FindColliderAnchor(parent, out var parentCollider);
                if (anchor != null && parentCollider != null)
                {
                    // 注意：Collider.bounds 在改完缩放的当帧仍是旧值（要等物理步），
                    // 所以这里用碰撞体参数解析算底面。
                    groundY = WorldColliderBottom(anchor, parentCollider);
                }
            }

            NormalizeToGround(instance, targetHeight, groundY);

            if (localPos != Vector3.zero)
            {
                instance.transform.localPosition += new Vector3(localPos.x, localPos.y, localPos.z);
            }

            // 模型自带碰撞体常常坏事，统一去掉（玩法层会自己加）
            foreach (var col in instance.GetComponentsInChildren<Collider>(true))
            {
                Object.Destroy(col);
            }

            return instance;
        }

        /// <summary>
        /// 按世界地面高度缩放并贴合：模型底面落到 groundY。
        /// 用「绕父原点等比缩放」的解析解，避免二次读 bounds 带来的时序误差。
        /// </summary>
        public static void NormalizeToGround(GameObject instance, float targetHeight, float groundY)
        {
            if (instance == null) return;

            if (!TryGetBounds(instance, out var bounds) || bounds.size.y < 0.0001f)
                return;

            var t = instance.transform;
            var parent = t.parent;
            float parentScaleY = parent != null && Mathf.Abs(parent.lossyScale.y) > 0.0001f
                ? parent.lossyScale.y
                : 1f;

            float scaleFactor = targetHeight > 0f ? targetHeight / bounds.size.y : 1f;

            // 父物体原点（模型缩放围绕它发生）
            float pivotY = parent != null ? parent.position.y : 0f;
            float newBottom = pivotY + (bounds.min.y - pivotY) * scaleFactor;

            t.localScale = t.localScale * scaleFactor;
            t.localPosition += new Vector3(0f, (groundY - newBottom) / parentScaleY, 0f);

            if (debug)
            {
                Debug.Log($"[Art] {instance.name} key parent=" + (parent != null ? parent.name : "-") +
                          $" groundY={groundY:0.000} bmin={bounds.min.y:0.000} bh={bounds.size.y:0.000}" +
                          $" k={scaleFactor:0.000} pScaleY={parentScaleY:0.000}" +
                          $" newBottom={newBottom:0.000} localY={t.localPosition.y:0.000}");
            }
        }

        /// <summary>把模型缩放到目标高度，并让包围盒底面落在 localPos.y。</summary>
        public static void Normalize(GameObject instance, float targetHeight, Vector3 localPos)
        {
            if (instance == null) return;

            if (!TryGetBounds(instance, out var bounds))
            {
                instance.transform.localPosition = localPos;
                return;
            }

            if (targetHeight > 0f && bounds.size.y > 0.0001f)
            {
                float scale = targetHeight / bounds.size.y;
                instance.transform.localScale = instance.transform.localScale * scale;
            }

            // 重新量一次，按包围盒把底面对齐
            if (TryGetBounds(instance, out var after))
            {
                Vector3 delta = new Vector3(
                    localPos.x - after.center.x,
                    localPos.y - after.min.y,
                    localPos.z - after.center.z);
                instance.transform.position += delta;
            }
            else
            {
                instance.transform.localPosition = localPos;
            }
        }

        /// <summary>从父节点往上找第一个带 Collider 的物体，作为贴地对齐锚点。</summary>
        private static Transform FindColliderAnchor(Transform start, out Collider collider)
        {
            collider = null;
            var t = start;
            while (t != null)
            {
                if (t.TryGetComponent<Collider>(out collider)) return t;
                t = t.parent;
            }
            return null;
        }

        /// <summary>解析式计算碰撞体底面的世界高度（不读 PhysX 缓存）。</summary>
        private static float WorldColliderBottom(Transform anchor, Collider collider)
        {
            float localBottom;

            switch (collider)
            {
                case CapsuleCollider capsule:
                    localBottom = capsule.center.y - capsule.height * 0.5f;
                    break;
                case BoxCollider box:
                    localBottom = box.center.y - box.size.y * 0.5f;
                    break;
                case SphereCollider sphere:
                    localBottom = sphere.center.y - sphere.radius;
                    break;
                case CharacterController cc:
                    localBottom = cc.center.y - cc.height * 0.5f;
                    break;
                default:
                    localBottom = collider.bounds.min.y - anchor.position.y;
                    break;
            }

            return anchor.TransformPoint(new Vector3(0f, localBottom, 0f)).y;
        }

        private static bool TryGetBounds(GameObject instance, out Bounds bounds)
        {
            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            bool has = false;
            bounds = new Bounds(instance.transform.position, Vector3.zero);

            foreach (var r in renderers)
            {
                if (r == null) continue;
                if (!has)
                {
                    bounds = r.bounds;
                    has = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }
            return has;
        }

        /// <summary>把模型挂到指定父物体并位置归零（用于已有视觉根的场合）。</summary>
        public static GameObject AttachAsChild(Category category, string key, Transform parent, float targetHeight)
        {
            return Spawn(category, key, parent, targetHeight, Vector3.zero);
        }
    }
}
