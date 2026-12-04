using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 门：战斗时关闭锁死，清理后打开；玩家穿过后传送到相邻房间。
    /// </summary>
    public class Door : MonoBehaviour
    {
        public CardinalDir Dir { get; private set; }
        public Vector2Int TargetGrid { get; private set; }

        private GameObject blocker;
        private BoxCollider trigger;
        private bool isLocked = true;
        private float cooldown;

        public static Door Create(Transform parent, CardinalDir dir, Vector2Int target)
        {
            var go = new GameObject($"Door_{dir}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = RoomBuilder.DoorLocalOffset(dir);

            // 朝向：让本地 Z 轴指向房间外
            go.transform.localRotation = dir switch
            {
                CardinalDir.North => Quaternion.identity,
                CardinalDir.South => Quaternion.Euler(0, 180, 0),
                CardinalDir.East => Quaternion.Euler(0, 90, 0),
                _ => Quaternion.Euler(0, -90, 0)
            };

            var door = go.AddComponent<Door>();
            door.Dir = dir;
            door.TargetGrid = target;
            door.Build();
            return door;
        }

        private void Build()
        {
            // 触发区（跨过门洞）
            var triggerGo = new GameObject("Trigger");
            triggerGo.transform.SetParent(transform, false);
            trigger = triggerGo.AddComponent<BoxCollider>();
            trigger.size = new Vector3(RoomBuilder.DoorWidth, 2f, 2.2f);
            trigger.center = new Vector3(0, 1f, 0f);
            trigger.isTrigger = true;
            var marker = triggerGo.AddComponent<DoorTrigger>();
            marker.Door = this;

            // 锁死时的阻挡板
            blocker = VisualFactory.CreatePrimitive(PrimitiveType.Cube, new Color(0.55f, 0.2f, 0.2f),
                transform, new Vector3(0, 1.4f, 0), new Vector3(RoomBuilder.DoorWidth, 2.8f, 0.45f));
            blocker.name = "Blocker";
            blocker.GetComponent<Collider>().isTrigger = false;

            // 门框柱
            float half = RoomBuilder.DoorWidth * 0.5f;
            for (int s = -1; s <= 1; s += 2)
            {
                var post = VisualFactory.CreatePrimitive(PrimitiveType.Cube, new Color(0.25f, 0.25f, 0.28f),
                    transform, new Vector3(half * s, 1.5f, 0), new Vector3(0.5f, 3f, 0.8f));
                post.name = "Post";
            }
        }

        private void Update()
        {
            if (cooldown > 0f) cooldown -= Time.deltaTime;
        }

        public void SetLocked(bool locked)
        {
            isLocked = locked;
            if (blocker != null) blocker.SetActive(locked);

            var r = blocker != null ? blocker.GetComponent<Renderer>() : null;
            if (r != null)
            {
                VisualFactory.SetColor(blocker, locked
                    ? new Color(0.55f, 0.2f, 0.2f)
                    : new Color(0.2f, 0.5f, 0.55f));
            }
        }

        /// <summary>玩家可否通过。</summary>
        public bool CanPass => !isLocked && cooldown <= 0f;

        public void OnPlayerEntered()
        {
            if (!CanPass) return;
            cooldown = 0.6f;
            DungeonManager.Instance?.Travel(this);
        }
    }

    /// <summary>门触发区标记。</summary>
    public class DoorTrigger : MonoBehaviour
    {
        public Door Door;

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            Door?.OnPlayerEntered();
        }
    }
}
